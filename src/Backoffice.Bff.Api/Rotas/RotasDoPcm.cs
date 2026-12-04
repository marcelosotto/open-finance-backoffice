using System.Net;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Infra.Modulos;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// O desempenho das transmissoras (T27, spec 014): as leituras repassam o JSON da API P-11 do Validador PCM, com o nome
/// do banco tirado do cadastro de transmissoras do Coletor. Quem confere os parâmetros é o PCM: o 422 dele volta com os
/// mesmos campos.
/// </summary>
internal static class RotasDoPcm
{
    public static Dictionary<string, Func<HttpContext, Task<object>>> Operacoes() => new(StringComparer.Ordinal)
    {
        ["listarDesempenhoDasTransmissoras"] = c => Ler(c, "transmissoras", ["mes"], nomes: true),
        ["listarDesempenhoDosEndpoints"] = c => Ler(c, "endpoints", ["mes", "transmissora"], nomes: true),
        ["listarDesempenhoDosDias"] = c => Ler(c, "dias", ["mes", "transmissora", "endpoint", "metodo", "versao"], nomes: false),
        ["listarDesempenhoDasHoras"] = c => Ler(c, "horas", ["dia", "transmissora", "endpoint", "metodo", "versao"], nomes: false),
        ["listarErrosDoDesempenho"] = c => Ler(c, "erros", ["de", "ate", "transmissora", "endpoint", "metodo"], nomes: false),
        ["listarEvidenciasDoDesempenho"] = c => Ler(c, "evidencias", ["dia", "transmissora", "endpoint", "metodo", "versao", "statusCode", "errorCode", "outcome", "lentas"], nomes: false),
    };

    /// <summary>
    /// Uma leitura do desempenho: os parâmetros presentes vão como vieram (um <c>endpoint</c> vazio é o endpoint
    /// desconhecido); 422 do PCM vira 422 com os mesmos campos; outro erro, 503.
    /// </summary>
    private static async Task<object> Ler(HttpContext contexto, string rota, string[] parametros, bool nomes)
    {
        var consulta = contexto.Request.Query;
        var partes = parametros.Where(consulta.ContainsKey).Select(p => $"{p}={Uri.EscapeDataString(consulta[p].ToString())}").ToList();
        var caminho = $"/api/v1/desempenho/{rota}{(partes.Count == 0 ? "" : "?" + string.Join('&', partes))}";
        var quem = Quem(contexto);
        var cliente = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var leitura = cliente.Enviar(ModulosHttp.Pcm, HttpMethod.Get, caminho, null, quem, contexto.RequestAborted);
        var cadastro = nomes
            ? cliente.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, contexto.RequestAborted)
            : Task.FromResult<(HttpStatusCode?, JsonNode?)>((null, null));
        await Task.WhenAll(leitura, cadastro).ConfigureAwait(false);
        var (status, json) = leitura.Result;
        if (status == HttpStatusCode.UnprocessableEntity)
        {
            var erros = (json?["errors"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .Select(e => new ErroDoProblema(e["campo"]?.ToString() ?? "", e["mensagem"]?.ToString() ?? ""))
                .ToList();
            return Problemas.RecusadaPeloModulo(contexto, "Confira os filtros do desempenho.", json?["title"]?.ToString(), erros);
        }

        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        if (nomes)
        {
            Nomear(corpo, NomesDasTransmissoras(cadastro.Result.Item2));
        }

        return new RespostaDoBff(corpo);
    }

    private static Dictionary<string, string> NomesDasTransmissoras(JsonNode? cadastro) =>
        (cadastro?["itens"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(t => t["organisationId"] is JsonValue && t["nome"] is JsonValue)
            .GroupBy(t => t["organisationId"]!.ToString(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First()["nome"]!.ToString(), StringComparer.OrdinalIgnoreCase);

    /// <summary>Põe <c>nome</c> no objeto que tem <c>organisationId</c> e em cada item que tem; sem cadastro, nulo.</summary>
    private static void Nomear(JsonObject corpo, Dictionary<string, string> nomes)
    {
        IEnumerable<JsonObject> alvos = [corpo, .. (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>()];
        foreach (var alvo in alvos.Where(a => a["organisationId"] is JsonValue))
        {
            alvo["nome"] = nomes.TryGetValue(alvo["organisationId"]!.ToString(), out var nome) ? nome : null;
        }
    }

    private static QuemPede Quem(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        return new QuemPede(usuario.Id, Perfis.Codigo(Perfil.Engenharia), Correlacao.Ler(contexto));
    }
}
