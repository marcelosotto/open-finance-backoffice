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
/// Os itens do Coletor (spec 005, T32 e T33): as seções da configuração (C-07) e as transmissoras (C-08). A versão é
/// o <c>ETag</c> do Coletor, que confere o <c>If-Match</c> (RN31); o BFF confere o motivo e os limites da tela antes
/// de chamar (RN35, RN38) e grava a auditoria de toda tentativa que chegou ao Coletor (RN36).
/// </summary>
internal static class RotasDaConfiguracaoDoColetor
{
    private const string Modulo = ModulosHttp.Coletor;
    private const string Recusa = "O Coletor recusou a mudança.";

    /// <summary>Verdadeiro se a chave é de um item do Coletor.</summary>
    public static bool Atende(string? chave) => ItemDoColetor.Secao(chave) is not null || ItemDoColetor.Transmissora(chave) is not null;

    public static async Task<object> Obter(HttpContext contexto, string chave)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var (status, json, versao) = await envio.EnviarComVersao(Modulo, HttpMethod.Get, Caminho(chave), null, RotasDaConfiguracao.Quem(contexto), contexto.RequestAborted)
            .ConfigureAwait(false);
        if (status != HttpStatusCode.OK || json is not JsonObject valor)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var ultima = await UltimaMudanca(contexto, chave).ConfigureAwait(false);
        contexto.Response.Headers.ETag = versao;
        return new RespostaDoBff(Item(chave, valor, versao, ultima));
    }

    public static async Task<object> Alterar(HttpContext contexto, string chave)
    {
        if (Motivo(contexto) is not { } motivo)
        {
            return SemMotivo(contexto);
        }

        var ifMatch = contexto.Request.Headers.IfMatch.ToString();
        if (ifMatch.Length == 0)
        {
            return Problemas.SemVersao(contexto);
        }

        if (await Corpo(contexto).ConfigureAwait(false) is not { } novo)
        {
            return Problemas.Invalido(contexto, "Confira o valor.", [new ErroDoProblema("valor", "Mande o valor novo do item em valor.")]);
        }

        var secao = ItemDoColetor.Secao(chave);
        var erros = secao is null ? ItemDoColetor.ConferirTransmissora(novo, nova: false) : ItemDoColetor.Conferir(secao, novo);
        if (erros.Count > 0)
        {
            return Problemas.Invalido(contexto, "Confira os valores.", [.. erros.Select(e => new ErroDoProblema("valor." + e.Campo, e.Mensagem))]);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = RotasDaConfiguracao.Quem(contexto);
        var (lido, antes, versaoAnterior) = await envio.EnviarComVersao(Modulo, HttpMethod.Get, Caminho(chave), null, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (lido != HttpStatusCode.OK || antes is not JsonObject)
        {
            return lido == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        if (secao is null)
        {
            // A transmissora não muda o organisationId (T33): o merge patch leva só o nome e a situação.
            novo.Remove("organisationId");
        }

        var extras = Extras(motivo);
        extras["If-Match"] = ifMatch.Trim();
        var (status, json, versaoNova) = await envio.EnviarComVersao(Modulo, secao is null ? HttpMethod.Patch : HttpMethod.Put, Caminho(chave), novo, quem, contexto.RequestAborted, extras)
            .ConfigureAwait(false);
        return await Responder(contexto, chave, "alterar", motivo, quem, antes, versaoAnterior, (status, json, versaoNova), HttpStatusCode.OK).ConfigureAwait(false);
    }

    /// <summary>Cadastra uma transmissora (coleção <c>coletor.transmissoras</c>, C-08).</summary>
    public static async Task<object> Criar(HttpContext contexto)
    {
        if (Motivo(contexto) is not { } motivo)
        {
            return SemMotivo(contexto);
        }

        if (await Corpo(contexto).ConfigureAwait(false) is not { } nova)
        {
            return Problemas.Invalido(contexto, "Confira o valor.", [new ErroDoProblema("valor", "Mande a transmissora nova em valor.")]);
        }

        var erros = ItemDoColetor.ConferirTransmissora(nova, nova: true);
        if (erros.Count > 0)
        {
            return Problemas.Invalido(contexto, "Confira os valores.", [.. erros.Select(e => new ErroDoProblema("valor." + e.Campo, e.Mensagem))]);
        }

        var corpo = new JsonObject
        {
            ["organisationId"] = nova["organisationId"]!.GetValue<string>().ToLowerInvariant(),
            ["nome"] = nova["nome"]!.GetValue<string>().Trim(),
            ["ativa"] = nova["ativa"]?.GetValue<bool>() ?? true,
        };
        var chave = ItemDoColetor.PrefixoDaTransmissora + corpo["organisationId"]!.GetValue<string>();
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = RotasDaConfiguracao.Quem(contexto);
        var resposta = await envio.EnviarComVersao(Modulo, HttpMethod.Post, "/api/v1/transmissoras", corpo, quem, contexto.RequestAborted, Extras(motivo))
            .ConfigureAwait(false);
        return await Responder(contexto, chave, "criar", motivo, quem, null, null, resposta, HttpStatusCode.Created).ConfigureAwait(false);
    }

    /// <summary>Uma transmissora não é apagada: sai da coleta com <c>ativa = false</c> (T33, C-08).</summary>
    public static object Remover(HttpContext contexto) => Problemas.RecusadaPeloModulo(contexto, "Uma transmissora não é apagada. Use Inativar.", null);

    /// <summary>O catálogo dos itens do Coletor: as seções e as transmissoras cadastradas, com o valor de cada um.</summary>
    public static async Task<object> Listar(HttpContext contexto)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = RotasDaConfiguracao.Quem(contexto);
        var leituras = ItemDoColetor.Secoes
            .Select(async s => (Chave: ItemDoColetor.Prefixo + s.Key, Resposta: await envio.EnviarComVersao(Modulo, HttpMethod.Get, "/api/v1/configuracao/" + s.Key, null, quem, contexto.RequestAborted).ConfigureAwait(false)))
            .ToList();
        var (status, transmissoras) = await envio.Enviar(Modulo, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, contexto.RequestAborted).ConfigureAwait(false);
        var secoes = await Task.WhenAll(leituras).ConfigureAwait(false);
        if (status != HttpStatusCode.OK || secoes.Any(s => s.Resposta.Status != HttpStatusCode.OK))
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var itens = new JsonArray();
        foreach (var (chave, (_, json, versao)) in secoes)
        {
            itens.Add(Item(chave, json as JsonObject, versao, await UltimaMudanca(contexto, chave).ConfigureAwait(false)));
        }

        foreach (var t in (transmissoras?["itens"] as JsonArray ?? []).OfType<JsonObject>().OrderBy(t => t["nome"]?.ToString(), StringComparer.CurrentCulture))
        {
            itens.Add(Item(ItemDoColetor.PrefixoDaTransmissora + t["organisationId"], t, null, null));
        }

        return new RespostaDoBff(new JsonObject { ["itens"] = itens });
    }

    private static async Task<object> Responder(
        HttpContext contexto, string chave, string operacao, string motivo, QuemPede quem, JsonNode? antes, string? versaoAnterior,
        (HttpStatusCode? Status, JsonNode? Json, string? Versao) resposta, HttpStatusCode sucesso)
    {
        var (status, json, versaoNova) = resposta;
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
        if (status != sucesso)
        {
            var detalhe = json?["detail"]?.ToString();
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, chave, operacao, antes?.DeepClone(), null, motivo,
                "recusada_pelo_modulo", versaoAnterior, null, quem.CorrelationId, detalhe), contexto.RequestAborted).ConfigureAwait(false);
            return status == HttpStatusCode.Conflict
                ? Problemas.Conflito(contexto, "Já existe uma transmissora com esse organisationId.", detalhe)
                : status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto)
                : Problemas.RecusadaPeloModulo(contexto, Recusa, detalhe, Campos(json));
        }

        var id = await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, chave, operacao, antes?.DeepClone(), json?.DeepClone(), motivo,
            "aplicada", versaoAnterior, versaoNova, quem.CorrelationId), contexto.RequestAborted).ConfigureAwait(false);
        contexto.Response.Headers.ETag = versaoNova;
        // O status de sucesso (200 ou 201) sai do contrato, no filtro da matriz.
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = chave,
            ["versao"] = versaoNova,
            ["resultado"] = json?.DeepClone(),
            ["auditoriaId"] = id,
        });
    }

    /// <summary>A última mudança aplicada no item, lida da auditoria do BFF (RN36); nula se não houve.</summary>
    private static async Task<JsonObject?> UltimaMudanca(HttpContext contexto, string chave) =>
        (await contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>().Listar(chave, 50, contexto.RequestAborted).ConfigureAwait(false))
            .OfType<JsonObject>()
            .FirstOrDefault(r => r["resultado"]?.ToString() == "aplicada");

    private static JsonObject Item(string chave, JsonObject? valor, string? versao, JsonObject? ultima) => new()
    {
        ["chave"] = chave,
        ["modulo"] = Modulo,
        ["nome"] = ItemDoColetor.Secao(chave) is { } secao ? ItemDoColetor.NomeDaSecao(secao) : valor?["nome"]?.ToString(),
        ["somenteLeitura"] = false,
        ["versao"] = versao,
        ["valor"] = valor?.DeepClone(),
        ["ultimaMudanca"] = ultima is null ? null : new JsonObject
        {
            ["usuario"] = ultima["usuario"]?.DeepClone(),
            ["motivo"] = ultima["motivo"]?.DeepClone(),
            ["em"] = ultima["em"]?.DeepClone(),
        },
    };

    private static string Caminho(string chave) => ItemDoColetor.Secao(chave) is { } secao
        ? "/api/v1/configuracao/" + secao
        : "/api/v1/transmissoras/" + ItemDoColetor.Transmissora(chave);

    /// <summary>
    /// O motivo, já decodificado (o portal manda por percentual, como o contrato diz). Ao Coletor ele vai de novo
    /// por percentual, porque o cabeçalho HTTP não leva acento.
    /// </summary>
    private static string? Motivo(HttpContext contexto)
    {
        var motivo = Uri.UnescapeDataString(contexto.Request.Headers["X-Motivo"].ToString());
        return ItemDoSimulador.ConferirMotivo(motivo) is null ? motivo.Trim() : null;
    }

    private static IResult SemMotivo(HttpContext contexto)
    {
        var frase = ItemDoSimulador.ConferirMotivo(null)!;
        return Problemas.Invalido(contexto, frase, [new ErroDoProblema("X-Motivo", frase)]);
    }

    private static Dictionary<string, string> Extras(string motivo) =>
        new(StringComparer.Ordinal) { ["X-Motivo"] = Uri.EscapeDataString(motivo) };

    private static async Task<JsonObject?> Corpo(HttpContext contexto)
    {
        try
        {
            return await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) is JsonObject { } corpo
                && corpo["valor"] is JsonObject valor
                ? (JsonObject)valor.DeepClone()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static List<ErroDoProblema>? Campos(JsonNode? json) => json?["errors"] is JsonArray erros
        ? [.. erros.OfType<JsonObject>().Select(e => new ErroDoProblema("valor." + e["campo"], e["mensagem"]?.ToString() ?? string.Empty))]
        : null;
}
