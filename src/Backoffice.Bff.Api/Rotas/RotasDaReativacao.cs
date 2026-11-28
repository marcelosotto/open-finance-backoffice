using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Coleta;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// <c>POST /v1/coletor/fluxos/reativacoes</c> (spec 006, T31, C-06, RN47): a Engenharia reativa fluxos em quarentena
/// ou bloqueados, com motivo. Sem <c>If-Match</c>: o Coletor só reativa o que ainda está parado. O resultado vem por
/// fluxo, e a ação fica na auditoria do BFF com o tipo "operacao".
/// </summary>
internal static class RotasDaReativacao
{
    public const string Chave = "coletor.fluxos.reativacoes";

    public static async Task<object> Reativar(HttpContext contexto)
    {
        var (fluxoIds, motivo) = await Pedido(contexto).ConfigureAwait(false);
        var erros = ReativacaoDeFluxos.Conferir(fluxoIds, motivo);
        if (erros.Count > 0)
        {
            var titulo = erros.Any(e => e.Campo == "motivo") ? erros.First(e => e.Campo == "motivo").Mensagem : "Escolha os fluxos para reativar.";
            return Problemas.Invalido(contexto, titulo, [.. erros.Select(e => new ErroDoProblema(e.Campo, e.Mensagem))]);
        }

        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        var quem = new QuemPede(usuario.Id, Perfis.Codigo(Perfil.Engenharia), Correlacao.Ler(contexto));
        var ids = new JsonArray([.. fluxoIds!.Select(f => (JsonNode)f!.Trim())]);
        var extras = new Dictionary<string, string>(StringComparer.Ordinal) { ["X-Motivo"] = Uri.EscapeDataString(motivo!.Trim()) };
        var (status, json) = await contexto.RequestServices.GetRequiredService<ClienteDosModulos>()
            .Enviar(ModulosHttp.Coletor, HttpMethod.Post, "/api/v1/fluxos/reativacoes", new JsonObject { ["fluxoIds"] = ids.DeepClone() }, quem, contexto.RequestAborted, extras)
            .ConfigureAwait(false);
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if (status != HttpStatusCode.OK)
        {
            var detalhe = json?["detail"]?.ToString();
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, ModulosHttp.Coletor, Chave, "reativar",
                new JsonObject { ["fluxoIds"] = ids }, null, motivo.Trim(), "recusada_pelo_modulo", null, null, quem.CorrelationId, detalhe, "operacao"),
                contexto.RequestAborted).ConfigureAwait(false);
            return Problemas.RecusadaPeloModulo(contexto, "O Coletor recusou a reativação.", detalhe);
        }

        var resultados = new JsonArray([.. (json?["resultados"] as JsonArray ?? []).OfType<JsonObject>().Select(r => (JsonNode)new JsonObject
        {
            ["fluxoId"] = r["fluxoId"]?.ToString(),
            ["resultado"] = ReativacaoDeFluxos.Traduzir(r["resultado"]?.ToString()),
        })]);
        var id = await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, ModulosHttp.Coletor, Chave, "reativar",
            new JsonObject { ["fluxoIds"] = ids }, new JsonObject { ["resultados"] = resultados.DeepClone() }, motivo.Trim(), "aplicada", null, null,
            quem.CorrelationId, null, "operacao"), contexto.RequestAborted).ConfigureAwait(false);
        return new RespostaDoBff(new JsonObject { ["resultados"] = resultados, ["auditoriaId"] = id });
    }

    private static async Task<(List<string?>? FluxoIds, string? Motivo)> Pedido(HttpContext contexto)
    {
        try
        {
            if (await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) is not JsonObject corpo)
            {
                return (null, null);
            }

            List<string?>? ids = corpo["fluxoIds"] is JsonArray lista
                ? [.. lista.Select(f => f is JsonValue v && v.TryGetValue<string>(out var s) ? s : null)]
                : null;
            var motivo = corpo["motivo"] is JsonValue m && m.TryGetValue<string>(out var texto) ? texto : null;
            return (ids, motivo);
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException)
        {
            // InvalidOperationException: texto que não é UTF-8 válido dentro do JSON. Vira 422, não 500.
            return (null, null);
        }
    }
}
