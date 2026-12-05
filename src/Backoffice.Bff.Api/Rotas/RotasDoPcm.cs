using System.Net;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Qualidade;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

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
        ["listarOcorrencias"] = ListarOcorrencias,
        ["obterOcorrencia"] = ObterOcorrencia,
        ["mudarEstadoDaOcorrencia"] = MudarEstado,
        ["listarIndicadoresPcm"] = Indicadores,
        ["obterDetalheDaChamada"] = DetalheDaChamada,
    };

    public const string ChaveDaTransicao = "pcm.ocorrencias.transicoes";

    private static readonly string[] FiltrosDasOcorrencias = ["severidade", "nivel", "estado", "validacao", "role", "organizacao", "endpoint", "dia", "limite", "cursor"];

    /// <summary>T22: a lista do PCM, com o nome do banco e o <c>ocorrenciaId</c> do contrato do BFF.</summary>
    private static async Task<object> ListarOcorrencias(HttpContext contexto)
    {
        var resposta = await LerModulo(contexto, $"/api/v1/ocorrencias{Consulta(contexto, FiltrosDasOcorrencias)}", nomes: true).ConfigureAwait(false);
        if (resposta.Corpo is not { } corpo)
        {
            return resposta.Problema!;
        }

        foreach (var item in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            ParaOContrato(item, resposta.Nomes);
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>T22: o detalhe com o histórico; o <c>ETag</c> do PCM volta para o <c>If-Match</c> da transição (RN31).</summary>
    private static async Task<object> ObterOcorrencia(HttpContext contexto)
    {
        var id = contexto.Request.RouteValues["ocorrenciaId"]?.ToString() ?? "";
        var resposta = await LerModulo(contexto, $"/api/v1/ocorrencias/{Uri.EscapeDataString(id)}", nomes: true).ConfigureAwait(false);
        if (resposta.Corpo is not { } corpo)
        {
            return resposta.Problema!;
        }

        if (resposta.Versao is { } versao)
        {
            contexto.Response.Headers.ETag = versao;
        }

        ParaOContrato(corpo, resposta.Nomes);
        return new RespostaDoBff(corpo);
    }

    /// <summary>T22: a transição com motivo (X-Motivo no PCM) e If-Match, registrada na auditoria do BFF como operação (RN47).</summary>
    private static async Task<object> MudarEstado(HttpContext contexto)
    {
        JsonNode? pedido;
        try
        {
            pedido = await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false);
        }
        catch (Exception erro) when (erro is System.Text.Json.JsonException or InvalidOperationException)
        {
            pedido = null;
        }

        string? Texto(string nome)
        {
            try
            {
                return pedido?[nome] is JsonValue v && v.TryGetValue<string>(out var t) ? t : null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        var para = Texto("para");
        var motivo = Texto("motivo");
        var erros = new List<ErroDoProblema>();
        if (string.IsNullOrEmpty(para))
        {
            erros.Add(new ErroDoProblema("para", "Escolha o estado novo."));
        }

        if (PedidosDoMqd.ConferirMotivo(motivo) is { } frase)
        {
            erros.Add(new ErroDoProblema("motivo", frase));
        }

        if (erros.Count > 0)
        {
            return Problemas.Invalido(contexto, erros[0].Mensagem, erros);
        }

        if (contexto.Request.Headers.IfMatch.ToString() is not { Length: > 0 } versao)
        {
            return Problemas.SemVersao(contexto);
        }

        var id = contexto.Request.RouteValues["ocorrenciaId"]?.ToString() ?? "";
        var quem = Quem(contexto);
        var extras = new Dictionary<string, string>(StringComparer.Ordinal) { ["X-Motivo"] = Uri.EscapeDataString(motivo!.Trim()), ["If-Match"] = versao.Trim() };
        var cliente = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var (status, json, versaoNova) = await cliente.EnviarComVersao(ModulosHttp.Pcm, HttpMethod.Post, $"/api/v1/ocorrencias/{Uri.EscapeDataString(id)}/transicoes",
            new JsonObject { ["para"] = para }, quem, contexto.RequestAborted, extras).ConfigureAwait(false);
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var sucesso = (int)status is >= 200 and < 300;
        var detalhe = sucesso ? null : json?["detail"]?.ToString() ?? json?["title"]?.ToString();
        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, ModulosHttp.Pcm, ChaveDaTransicao, "mudar-estado",
            new JsonObject { ["ocorrenciaId"] = id, ["versao"] = versao.Trim(), ["para"] = para }, sucesso ? json?.DeepClone() : null, motivo.Trim(),
            sucesso ? "aplicada" : "recusada_pelo_modulo", null, null, quem.CorrelationId, detalhe, "operacao"), contexto.RequestAborted).ConfigureAwait(false);
        if (sucesso && json is JsonObject corpo)
        {
            if (versaoNova is not null)
            {
                contexto.Response.Headers.ETag = versaoNova;
            }

            ParaOContrato(corpo, []);
            return new RespostaDoBff(corpo);
        }

        return status switch
        {
            HttpStatusCode.NotFound => Problemas.NaoEncontrado(contexto),
            HttpStatusCode.PreconditionFailed => Problemas.VersaoMudou(contexto),
            HttpStatusCode.PreconditionRequired => Problemas.SemVersao(contexto),
            HttpStatusCode.Conflict => Problemas.Conflito(contexto, "Esta mudança não é permitida para o estado atual da ocorrência.", detalhe),
            _ => Problemas.RecusadaPeloModulo(contexto, "O Validador PCM recusou a mudança.", detalhe),
        };
    }

    /// <summary>T20: os indicadores do dia por transmissora (P-04), com o nome do banco; sem <c>dia</c>, o dia corrente (UTC).</summary>
    private static async Task<object> Indicadores(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var dia = consulta.ContainsKey("dia")
            ? consulta["dia"].ToString()
            : contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var outros = Consulta(contexto, ["organizacao", "indicador"]);
        var caminho = $"/api/v1/indicadores?dia={Uri.EscapeDataString(dia)}{(outros.Length == 0 ? "" : "&" + outros[1..])}";
        var resposta = await LerModulo(contexto, caminho, nomes: true).ConfigureAwait(false);
        if (resposta.Corpo is not { } corpo)
        {
            return resposta.Problema!;
        }

        foreach (var item in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            item["organizacaoNome"] = item["organizacao"] is JsonValue org && resposta.Nomes.TryGetValue(org.ToString(), out var nome) ? nome : null;
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>
    /// T23: a investigação de uma chamada (RN42), com as medições e as ocorrências do PCM e a validação do MQD. O item do
    /// lote, a resposta oficial, o pareamento e a contraparte esperam o lote do fornecedor (PA25): saem nulos. Se só um dos
    /// dois módulos responde, a parte do outro sai vazia com um aviso; 404 quando nenhum conhece a chamada.
    /// </summary>
    private static async Task<object> DetalheDaChamada(HttpContext contexto)
    {
        var fapi = (contexto.Request.RouteValues["fapiInteractionId"]?.ToString() ?? "").ToLowerInvariant();
        var quem = Quem(contexto);
        var cliente = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var caminho = Uri.EscapeDataString(fapi);
        var pcm = cliente.Enviar(ModulosHttp.Pcm, HttpMethod.Get, $"/api/v1/chamadas/{caminho}", null, quem, contexto.RequestAborted);
        var mqd = LerValidacao(cliente, caminho, quem, contexto.RequestAborted);
        var cadastro = cliente.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, contexto.RequestAborted);
        await Task.WhenAll(pcm, mqd, cadastro).ConfigureAwait(false);
        var (statusPcm, jsonPcm) = pcm.Result;
        var (statusMqd, jsonMqd) = mqd.Result;
        var pcmConhece = statusPcm == HttpStatusCode.OK && jsonPcm is JsonObject;
        var mqdConhece = statusMqd == HttpStatusCode.OK && jsonMqd is JsonObject;
        var pcmFalhou = !pcmConhece && statusPcm != HttpStatusCode.NotFound;
        var mqdFalhou = !mqdConhece && statusMqd != HttpStatusCode.NotFound;
        if (!pcmConhece && !mqdConhece)
        {
            return pcmFalhou || mqdFalhou ? Problemas.ModuloIndisponivel(contexto) : Problemas.NaoEncontrado(contexto);
        }

        var nomes = NomesDasTransmissoras(cadastro.Result.Item2);
        var ocorrencias = new JsonArray();
        foreach (var o in (jsonPcm?["ocorrencias"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var copia = (JsonObject)o.DeepClone();
            ParaOContrato(copia, nomes);
            ocorrencias.Add(copia);
        }

        var avisos = new JsonArray();
        if (pcmFalhou)
        {
            avisos.Add(new JsonObject { ["modulo"] = ModulosHttp.Pcm, ["texto"] = "O Validador PCM está indisponível: as medições e as ocorrências não aparecem agora." });
        }

        if (mqdFalhou)
        {
            avisos.Add(new JsonObject { ["modulo"] = ModulosHttp.Mqd, ["texto"] = "O Validador MQD está indisponível: a validação da resposta não aparece agora." });
        }

        return new RespostaDoBff(new JsonObject
        {
            ["fapiInteractionId"] = fapi,
            ["medicoes"] = new JsonArray([.. (jsonPcm?["medicoes"] as JsonArray ?? []).OfType<JsonObject>().Select(m => (JsonNode)Medicao(m))]),
            ["itemDoLote"] = null,
            ["respostaOficial"] = null,
            ["previsaoDePareamento"] = null,
            ["contraparteEstimada"] = null,
            ["ocorrencias"] = ocorrencias,
            ["mqd"] = mqdConhece ? Validacao((JsonObject)jsonMqd!) : null,
            ["avisos"] = avisos,
        });
    }

    /// <summary>A validação no MQD; com a chamada nos dois papéis (409), a do papel de cliente, que é o da instituição.</summary>
    private static async Task<(HttpStatusCode?, JsonNode?)> LerValidacao(ClienteDosModulos cliente, string fapi, QuemPede quem, CancellationToken cancelamento)
    {
        var resposta = await cliente.Enviar(ModulosHttp.Mqd, HttpMethod.Get, $"/api/v1/validacoes/{fapi}", null, quem, cancelamento).ConfigureAwait(false);
        return resposta.Item1 == HttpStatusCode.Conflict
            ? await cliente.Enviar(ModulosHttp.Mqd, HttpMethod.Get, $"/api/v1/validacoes/{fapi}?role=CLIENT", null, quem, cancelamento).ConfigureAwait(false)
            : resposta;
    }

    /// <summary>A medição do PCM nos nomes da <c>ChamadaTecnica</c>: <c>errorCodes</c> e <c>consentId</c> saem do <c>additionalInfo</c>.</summary>
    private static JsonObject Medicao(JsonObject m)
    {
        var copia = (JsonObject)m.DeepClone();
        var info = m["additionalInfo"] as JsonObject;
        copia["errorCodes"] = info?["errorCodes"] is JsonArray codigos ? codigos.DeepClone() : new JsonArray();
        copia["consentId"] = info?["consentId"]?.DeepClone();
        copia["mqd"] = null;
        return copia;
    }

    private static JsonObject Validacao(JsonObject v) => new()
    {
        ["resultado"] = v["resultado"]?.DeepClone(),
        ["motivo"] = v["motivo"]?.DeepClone(),
        ["regua"] = v["regua"]?.DeepClone(),
        ["erros"] = v["erros"]?.DeepClone() ?? new JsonArray(),
        ["corpoDisponivelAte"] = v["corpoDisponivelAte"]?.DeepClone(),
    };

    /// <summary>O <c>id</c> do PCM vira o <c>ocorrenciaId</c> do contrato do BFF, e a organização ganha o nome.</summary>
    private static void ParaOContrato(JsonObject ocorrencia, Dictionary<string, string> nomes)
    {
        if (ocorrencia["id"] is JsonValue id)
        {
            ocorrencia["ocorrenciaId"] = id.ToString();
        }

        ocorrencia["organizacaoNome"] = ocorrencia["organizacao"] is JsonValue org && nomes.TryGetValue(org.ToString(), out var nome) ? nome : null;
    }

    private static string Consulta(HttpContext contexto, string[] parametros)
    {
        var consulta = contexto.Request.Query;
        var partes = parametros.Where(consulta.ContainsKey).Select(p => $"{p}={Uri.EscapeDataString(consulta[p].ToString())}").ToList();
        return partes.Count == 0 ? "" : "?" + string.Join('&', partes);
    }

    /// <summary>Uma leitura do PCM com o cadastro de nomes do Coletor; o problema pronto quando falha (422 com os campos, 404, 503).</summary>
    private static async Task<(JsonObject? Corpo, Dictionary<string, string> Nomes, string? Versao, object? Problema)> LerModulo(HttpContext contexto, string caminho, bool nomes)
    {
        var quem = Quem(contexto);
        var cliente = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var leitura = cliente.EnviarComVersao(ModulosHttp.Pcm, HttpMethod.Get, caminho, null, quem, contexto.RequestAborted);
        var cadastro = nomes
            ? cliente.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, contexto.RequestAborted)
            : Task.FromResult<(HttpStatusCode?, JsonNode?)>((null, null));
        await Task.WhenAll(leitura, cadastro).ConfigureAwait(false);
        var (status, json, versao) = leitura.Result;
        if (status == HttpStatusCode.UnprocessableEntity)
        {
            return (null, [], null, Recusa(contexto, json));
        }

        if (status == HttpStatusCode.NotFound)
        {
            return (null, [], null, Problemas.NaoEncontrado(contexto));
        }

        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return (null, [], null, Problemas.ModuloIndisponivel(contexto));
        }

        return (corpo, NomesDasTransmissoras(cadastro.Result.Item2), versao, null);
    }

    private static object Recusa(HttpContext contexto, JsonNode? json)
    {
        var erros = (json?["errors"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(e => new ErroDoProblema(e["campo"]?.ToString() ?? "", e["mensagem"]?.ToString() ?? ""))
            .ToList();
        return Problemas.RecusadaPeloModulo(contexto, "Confira os filtros.", json?["title"]?.ToString(), erros);
    }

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
            return Recusa(contexto, json);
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
