using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Infra.Modulos;

/// <summary>Opções dos clientes dos módulos (T-02, RN14).</summary>
public sealed class OpcoesDosModulosHttp
{
    /// <summary>Token de serviço; no local, o token de teste fixo.</summary>
    public string TokenDeServico { get; set; } = string.Empty;

    public int TempoMaximoMs { get; set; } = 3000;

    public int CacheDosNomesMinutos { get; set; } = 10;
}

/// <summary>
/// Os pedidos da busca aos módulos (C-04, P-02, P-08, M-03). Qualquer falha, 4xx/5xx, corpo inválido ou
/// demora além do tempo máximo vira "sem informação" (RN14). O corpo leva só pseudônimos (PR05).
/// </summary>
public sealed class ModulosHttp(IHttpClientFactory clientes, OpcoesDosModulosHttp opcoes, TimeProvider relogio) : IModulosDaBusca
{
    public const string Coletor = "coletor";
    public const string Pcm = "pcm";
    public const string Mqd = "mqd";
    private const int Limite = 500;

    private readonly ClienteDosModulos _envio = new(clientes, opcoes);
    private readonly object _trava = new();
    private (IReadOnlyDictionary<string, string> Nomes, DateTimeOffset Ate)? _cacheDosNomes;

    public async Task<RespostaDoModulo<ConsentimentoDoColetor>> Consentimentos(CriterioParaOsModulos criterio, QuemPede quem, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(criterio);
        var corpo = Criterio(criterio, incluirProtocolo: false);
        var (status, json) = await Enviar(Coletor, HttpMethod.Post, "/api/v1/consentimentos/consultas", corpo, quem, cancelamento).ConfigureAwait(false);
        return status == HttpStatusCode.OK ? Itens(json, LerConsentimento) : RespostaDoModulo.SemInformacao<ConsentimentoDoColetor>();
    }

    public async Task<RespostaDoModulo<ChamadaMedida>> Chamadas(CriterioParaOsModulos criterio, DateTimeOffset de, DateTimeOffset ate, QuemPede quem, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(criterio);
        var (status, json) = await Enviar(Pcm, HttpMethod.Post, "/api/v1/chamadas/consultas", ComPeriodo(criterio, de, ate, null), quem, cancelamento).ConfigureAwait(false);
        return status == HttpStatusCode.OK ? Itens(json, LerChamada) : RespostaDoModulo.SemInformacao<ChamadaMedida>();
    }

    public async Task<RespostaDoModulo<ValidacaoDoMqd>> Validacoes(CriterioParaOsModulos criterio, DateTimeOffset de, DateTimeOffset ate, QuemPede quem, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(criterio);
        var (status, json) = await Enviar(Mqd, HttpMethod.Post, "/api/v1/validacoes/consultas", ComPeriodo(criterio, de, ate, null), quem, cancelamento).ConfigureAwait(false);
        if (status == HttpStatusCode.OK)
        {
            return Itens(json, LerValidacao);
        }

        if (status != HttpStatusCode.Conflict)
        {
            // Inclusive o 422 criterio-indisponivel: gravação de pseudônimo desligada no MQD (M-01).
            return RespostaDoModulo.SemInformacao<ValidacaoDoMqd>();
        }

        // Pedido ambíguo sem role: consulta os dois papéis (sequência 01).
        var cliente = Enviar(Mqd, HttpMethod.Post, "/api/v1/validacoes/consultas", ComPeriodo(criterio, de, ate, "CLIENT"), quem, cancelamento);
        var servidor = Enviar(Mqd, HttpMethod.Post, "/api/v1/validacoes/consultas", ComPeriodo(criterio, de, ate, "SERVER"), quem, cancelamento);
        await Task.WhenAll(cliente, servidor).ConfigureAwait(false);
        if (cliente.Result.Status != HttpStatusCode.OK || servidor.Result.Status != HttpStatusCode.OK)
        {
            return RespostaDoModulo.SemInformacao<ValidacaoDoMqd>();
        }

        var doCliente = Itens(cliente.Result.Json, LerValidacao).Itens;
        var doServidor = Itens(servidor.Result.Json, LerValidacao).Itens;
        return doCliente is null || doServidor is null
            ? RespostaDoModulo.SemInformacao<ValidacaoDoMqd>()
            : new RespostaDoModulo<ValidacaoDoMqd>([.. doCliente, .. doServidor]);
    }

    public async Task<IReadOnlyDictionary<string, string>> NomesDosBancos(QuemPede quem, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        lock (_trava)
        {
            if (_cacheDosNomes is { } cache && cache.Ate > agora)
            {
                return cache.Nomes;
            }
        }

        var (status, json) = await Enviar(Pcm, HttpMethod.Get, $"/api/v1/participantes?limite={Limite}", null, quem, cancelamento).ConfigureAwait(false);
        var nomes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (status != HttpStatusCode.OK || json?["itens"] is not JsonArray itens)
        {
            return nomes;
        }

        foreach (var item in itens.OfType<JsonObject>())
        {
            if (Texto(item, "organisationId") is { } id && Texto(item, "nome") is { } nome)
            {
                nomes[id] = nome;
            }
        }

        lock (_trava)
        {
            _cacheDosNomes = (nomes, agora.AddMinutes(opcoes.CacheDosNomesMinutos));
        }

        return nomes;
    }

    public async Task<RespostaDosRegistros> Registros(string fluxoId, int limite, QuemPede quem, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(fluxoId);
        var caminho = string.Create(CultureInfo.InvariantCulture, $"/api/v1/fluxos/registros?id={Uri.EscapeDataString(fluxoId)}&limite={limite}");
        var (status, json) = await Enviar(Coletor, HttpMethod.Get, caminho, null, quem, cancelamento).ConfigureAwait(false);
        return status switch
        {
            HttpStatusCode.OK when LerRegistros(json) is { } registros => new RespostaDosRegistros.Prontos(registros),
            HttpStatusCode.NotFound => new RespostaDosRegistros.FluxoInexistente(),
            HttpStatusCode.ServiceUnavailable => new RespostaDosRegistros.BaseDesligada(),
            _ => new RespostaDosRegistros.Indisponivel(),
        };
    }

    /// <summary>A resposta de <c>GET /api/v1/fluxos/registros</c>; nula se o corpo não tiver a forma combinada.</summary>
    private static RegistrosDoColetor? LerRegistros(JsonNode? json)
    {
        if (json is not JsonObject corpo || corpo["registros"] is not JsonArray registros)
        {
            return null;
        }

        try
        {
            return new RegistrosDoColetor(
                Texto(corpo, "resourceId"),
                Texto(corpo, "fluxo"),
                Instante(corpo, "coletadoEm"),
                corpo["total"]?.GetValue<int>() ?? registros.Count,
                [.. registros.OfType<JsonObject>().Select(r => new RegistroGuardado(r["pagina"]?.GetValue<int>() ?? 0, r["registro"]?.DeepClone()))]);
        }
        catch (Exception erro) when (erro is FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    private Task<(HttpStatusCode? Status, JsonNode? Json)> Enviar(string modulo, HttpMethod metodo, string caminho, JsonObject? corpo, QuemPede quem, CancellationToken cancelamento) =>
        _envio.Enviar(modulo, metodo, caminho, corpo, quem, cancelamento);

    private static JsonObject Criterio(CriterioParaOsModulos criterio, bool incluirProtocolo)
    {
        var corpo = new JsonObject { ["limite"] = Limite };
        if (criterio.DocumentHashes.Count > 0)
        {
            corpo["documentHashes"] = Hashes(criterio.DocumentHashes);
        }
        else if (criterio.AccountHashes.Count > 0)
        {
            corpo["accountHashes"] = Hashes(criterio.AccountHashes);
        }
        else if (criterio.ConsentId is not null)
        {
            corpo["consentId"] = criterio.ConsentId;
        }
        else if (incluirProtocolo)
        {
            corpo["fapiInteractionId"] = criterio.FapiInteractionId;
        }

        return corpo;
    }

    private static JsonObject ComPeriodo(CriterioParaOsModulos criterio, DateTimeOffset de, DateTimeOffset ate, string? role)
    {
        var corpo = Criterio(criterio, incluirProtocolo: true);
        corpo["de"] = Data(de);
        corpo["ate"] = Data(ate);
        if (role is not null)
        {
            corpo["role"] = role;
        }

        return corpo;
    }

    private static string Data(DateTimeOffset data) =>
        data.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static JsonArray Hashes(IReadOnlyList<PseudonimoDaBusca> hashes) =>
        [.. hashes.Select(h => (JsonNode)new JsonObject { ["hash"] = h.Hash, ["hmacKeyVersion"] = h.Versao })];

    private static RespostaDoModulo<T> Itens<T>(JsonNode? json, Func<JsonObject, T?> ler)
        where T : class
    {
        if (json?["itens"] is not JsonArray itens)
        {
            return RespostaDoModulo.SemInformacao<T>();
        }

        try
        {
            return new RespostaDoModulo<T>([.. itens.OfType<JsonObject>().Select(ler).OfType<T>()]);
        }
        catch (Exception erro) when (erro is FormatException or InvalidOperationException)
        {
            return RespostaDoModulo.SemInformacao<T>();
        }
    }

    private static ConsentimentoDoColetor? LerConsentimento(JsonObject c) => new(
        Texto(c["transmissora"], "organisationId"),
        Texto(c["transmissora"], "nome"),
        Texto(c, "status"),
        Texto(c["rejection"], "rejectedBy"),
        Texto(c["rejection"]?["reason"], "code"),
        Instante(c, "atualizadoEm") ?? DateTimeOffset.MinValue,
        [.. (c["recursos"] as JsonArray ?? []).OfType<JsonObject>().Select(r => new RecursoDoColetor(Texto(r, "type"), Texto(r, "status"), Texto(r, "resourceId")))],
        [.. (c["fluxos"] as JsonArray ?? []).OfType<JsonObject>().Select(LerFluxo)]);

    private static FluxoDoColetor LerFluxo(JsonObject f) => new(
        Produtos.FamiliaDoFluxo(Texto(f, "familia")),
        Texto(f, "estado"),
        Instante(f, "ultimaColetaEm"),
        f["atrasoMinutos"]?.GetValue<int>() ?? 0,
        Texto(f, "fluxo"),
        Texto(f, "ultimoDesfecho"),
        Texto(f, "ultimoCodigoDeErro"),
        f["falhasSeguidas"]?.GetValue<int>() ?? 0,
        Texto(f, "dataCoberta") is { } coberta ? DateOnly.ParseExact(coberta, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        Instante(f, "proximoVencimento"),
        Texto(f, "motivo"),
        Texto(f, "fluxoId"),
        Texto(f, "resourceId"));

    private static ChamadaMedida? LerChamada(JsonObject c) => Instante(c, "timestamp") is not { } quando ? null : new(
        Texto(c, "role"),
        quando,
        Texto(c, "family"),
        c["statusCode"]?.GetValue<int>(),
        Texto(c, "outcome"),
        Texto(c, "statusOrigin"),
        Texto(c, "clientOrgId"),
        Texto(c, "serverOrgId"),
        Texto(c["additionalInfo"], "consentId"));

    private static ValidacaoDoMqd? LerValidacao(JsonObject v) => Instante(v, "timestamp") is not { } quando ? null : new(
        Texto(v, "role"), quando, Texto(v, "family"), Texto(v, "clientOrgId"), Texto(v, "serverOrgId"), Texto(v, "resultado"));

    private static string? Texto(JsonNode? no, string nome) =>
        no is JsonObject objeto && objeto[nome] is JsonValue valor && valor.TryGetValue<string>(out var texto) ? texto : null;

    private static DateTimeOffset? Instante(JsonObject objeto, string nome) =>
        Texto(objeto, nome) is { } texto ? DateTimeOffset.Parse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal) : null;
}
