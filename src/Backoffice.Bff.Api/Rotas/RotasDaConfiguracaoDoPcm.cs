using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Configuracao;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// O item <c>pcm.metas</c> (T25, spec 016): as metas internas do Validador PCM (P-09). A versão é o <c>ETag</c> do PCM,
/// que confere o <c>If-Match</c> e a regra de não afrouxar a meta oficial (RN61); o BFF confere o motivo e a forma do
/// valor e grava a auditoria de toda tentativa que chegou ao PCM (RN36).
/// </summary>
internal static class RotasDaConfiguracaoDoPcm
{
    public const string ChaveDasMetas = "pcm.metas";
    private const string Modulo = ModulosHttp.Pcm;
    private const string Caminho = "/api/v1/metas";

    public static bool Atende(string? chave) => chave == ChaveDasMetas;

    public static async Task<object> Obter(HttpContext contexto)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var (status, json, versao) = await envio.EnviarComVersao(Modulo, HttpMethod.Get, Caminho, null, RotasDaConfiguracao.Quem(contexto), contexto.RequestAborted)
            .ConfigureAwait(false);
        if (status != HttpStatusCode.OK || json is not JsonObject valor)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var ultima = (await contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>().Listar(ChaveDasMetas, 50, contexto.RequestAborted).ConfigureAwait(false))
            .OfType<JsonObject>()
            .FirstOrDefault(r => r["resultado"]?.ToString() == "aplicada");
        contexto.Response.Headers.ETag = versao;
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = ChaveDasMetas,
            ["modulo"] = Modulo,
            ["nome"] = "Metas internas do desempenho",
            ["somenteLeitura"] = false,
            ["versao"] = versao,
            ["valor"] = valor.DeepClone(),
            ["ultimaMudanca"] = ultima is null ? null : new JsonObject
            {
                ["usuario"] = ultima["usuario"]?.DeepClone(),
                ["motivo"] = ultima["motivo"]?.DeepClone(),
                ["em"] = ultima["em"]?.DeepClone(),
            },
        });
    }

    public static async Task<object> Alterar(HttpContext contexto)
    {
        var motivo = Uri.UnescapeDataString(contexto.Request.Headers["X-Motivo"].ToString()).Trim();
        if (ItemDoSimulador.ConferirMotivo(motivo) is { } frase)
        {
            return Problemas.Invalido(contexto, frase, [new ErroDoProblema("X-Motivo", frase)]);
        }

        var ifMatch = contexto.Request.Headers.IfMatch.ToString().Trim();
        if (ifMatch.Length == 0)
        {
            return Problemas.SemVersao(contexto);
        }

        if (await Itens(contexto).ConfigureAwait(false) is not { } itens)
        {
            return Problemas.Invalido(contexto, "Confira as metas.", [new ErroDoProblema("valor.itens", "Mande as metas em valor.itens, com indicador e metaInterna.")]);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = RotasDaConfiguracao.Quem(contexto);
        var (lido, antes, versaoAnterior) = await envio.EnviarComVersao(Modulo, HttpMethod.Get, Caminho, null, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (lido != HttpStatusCode.OK || antes is not JsonObject)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var extras = new Dictionary<string, string>(StringComparer.Ordinal) { ["X-Motivo"] = Uri.EscapeDataString(motivo), ["If-Match"] = ifMatch };
        var (status, json, versaoNova) = await envio.EnviarComVersao(Modulo, HttpMethod.Put, Caminho, new JsonObject { ["itens"] = itens }, quem, contexto.RequestAborted, extras)
            .ConfigureAwait(false);
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        if (status == HttpStatusCode.PreconditionFailed)
        {
            return Problemas.VersaoMudou(contexto);
        }

        if (status == HttpStatusCode.PreconditionRequired)
        {
            return Problemas.SemVersao(contexto);
        }

        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if (status != HttpStatusCode.OK)
        {
            var detalhe = json?["detail"]?.ToString() ?? json?["title"]?.ToString();
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, ChaveDasMetas, "alterar", antes.DeepClone(), null, motivo,
                "recusada_pelo_modulo", versaoAnterior, null, quem.CorrelationId, detalhe), contexto.RequestAborted).ConfigureAwait(false);
            var campos = (json?["errors"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .Select(e => new ErroDoProblema("valor.itens." + e["campo"], e["mensagem"]?.ToString() ?? string.Empty))
                .ToList();
            return Problemas.RecusadaPeloModulo(contexto, "O Validador PCM recusou as metas.", detalhe, campos);
        }

        var id = await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, ChaveDasMetas, "alterar", antes.DeepClone(), json?.DeepClone(), motivo,
            "aplicada", versaoAnterior, versaoNova, quem.CorrelationId), contexto.RequestAborted).ConfigureAwait(false);
        contexto.Response.Headers.ETag = versaoNova;
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = ChaveDasMetas,
            ["versao"] = versaoNova,
            ["resultado"] = json?.DeepClone(),
            ["auditoriaId"] = id,
        });
    }

    /// <summary>Os itens do valor novo, só com <c>indicador</c> e <c>metaInterna</c>; nulo se a forma não serve.</summary>
    private static async Task<JsonArray?> Itens(HttpContext contexto)
    {
        try
        {
            if (await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) is not JsonObject corpo
                || corpo["valor"]?["itens"] is not JsonArray itens || itens.Count == 0)
            {
                return null;
            }

            var limpos = new JsonArray();
            foreach (var item in itens)
            {
                if (item?["indicador"] is not JsonValue indicador || !indicador.TryGetValue<string>(out var codigo)
                    || item["metaInterna"] is not JsonValue meta || !meta.TryGetValue<double>(out var valor))
                {
                    return null;
                }

                limpos.Add(new JsonObject { ["indicador"] = codigo, ["metaInterna"] = valor });
            }

            return limpos;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
