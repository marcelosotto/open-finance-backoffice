using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Testes.Infra;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MongoDB.Bson;
using MongoDB.Driver;
using OpenFinance.Coletor.Pseudonimo.Dominio;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Os bancos fictícios dos cenários (estratégia de testes, dados de teste).</summary>
public static class BancosDeTeste
{
    public static readonly (string Nome, string Org, string Compe)[] Todos =
    [
        ("Banco Alfa", "a1a1a1a1-0000-4000-8000-000000000001", "101"),
        ("Banco Beta", "b2b2b2b2-0000-4000-8000-000000000002", "102"),
        ("Banco Gama", "c3c3c3c3-0000-4000-8000-000000000003", "103"),
        ("Banco Lento", "e5e5e5e5-0000-4000-8000-000000000005", "105"),
    ];

    public const string Instituicao = "d4d4d4d4-0000-4000-8000-000000000004";

    public static (string Nome, string Org, string Compe) Pelo(string nome) => Todos.Single(b => b.Nome == nome);
}

/// <summary>Estado de um cenário da busca: o BFF em memória, os módulos falsos, o relógio e o MongoDB.</summary>
public sealed partial class ContextoDaBusca : IDisposable
{
    public const string ChaveLocal = "Y29sZXRvci1jaGF2ZS1mYWxzYS1kby1hbWJpZW50ZS1sb2NhbA==";
    public const string ChaveK2 = "b3V0cmEtY2hhdmUtZmFsc2EtZGUtdGVzdGUtazI=";

    // CPF, CNPJ e conta de teste: gerados, nunca de pessoas reais.
    public const string Cpf = "123.456.789-09";
    public const string CpfSemRegistro = "529.982.247-25";
    public const string Cnpj = "11.222.333/0001-81";
    public const string NumeroDaConta = "56789";

    private static readonly SemaphoreSlim Inicio = new(1, 1);
    private static MongoDoTeste? _mongo;

    private FabricaDoBff? _fabrica;
    private readonly string _banco = "bff-" + Guid.NewGuid().ToString("N")[..12];

    public FakeTimeProvider Relogio { get; } = new(new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero)); // 09:00 em Brasília

    public ModulosFalsos Modulos { get; } = new();

    public CapturaDeLog Log { get; } = new();

    public string Usuario { get; set; } = "bruna.teste";

    public string Perfil { get; set; } = "atendimento";

    /// <summary>Ambiente sem Simulador (RN40): o endereço dele não é configurado.</summary>
    public bool SemSimulador { get; set; }

    public TimeSpan UltimaDuracao { get; private set; }

    public List<(string Versao, string Estado, string Chave)> Versoes { get; } = [("local-1", "ativa", ChaveLocal)];

    public HttpResponseMessage? Resposta { get; private set; }

    public JsonNode? Corpo { get; private set; }

    public string? BuscaId { get; private set; }

    public string? UltimaUrlAoBff { get; private set; }

    public string? UltimoMetodoAoBff { get; private set; }

    public static async Task IniciarMongo()
    {
        await Inicio.WaitAsync();
        try
        {
            if (_mongo is null)
            {
                var mongo = new MongoDoTeste();
                await mongo.InitializeAsync();
                _mongo = mongo;
            }
        }
        finally
        {
            Inicio.Release();
        }
    }

    public static async Task PararMongo()
    {
        if (_mongo is not null)
        {
            await _mongo.DisposeAsync();
        }
    }

    public IMongoDatabase Banco => new MongoClient(_mongo!.Conexao).GetDatabase(_banco);

    private FabricaDoBff Fabrica => _fabrica ??= CriarFabrica();

    private FabricaDoBff CriarFabrica()
    {
        var configuracao = new Dictionary<string, string?>
        {
            ["Bff:Ambiente"] = "local",
            ["Bff:ModoLocal"] = "true",
            ["Bff:Mongo:Conexao"] = _mongo!.Conexao,
            ["Bff:Mongo:Banco"] = _banco,
            ["Bff:Modulos:Simulador:Url"] = SemSimulador ? string.Empty : "http://simulador.teste",
            ["Bff:Modulos:coletor:Url"] = "http://coletor.teste",
            ["Bff:Modulos:pcm:Url"] = "http://pcm.teste",
            ["Bff:Modulos:mqd:Url"] = "http://mqd.teste",
            ["Bff:Modulos:TokenDeServico"] = "token-de-servico-local",
            ["Bff:Modulos:TempoMaximoMs"] = "400",
        };
        for (var i = 0; i < Versoes.Count; i++)
        {
            configuracao[$"Bff:Pseudonimo:Versoes:{i}:Versao"] = Versoes[i].Versao;
            configuracao[$"Bff:Pseudonimo:Versoes:{i}:Estado"] = Versoes[i].Estado;
            configuracao[$"Bff:Pseudonimo:Versoes:{i}:Chave"] = Versoes[i].Chave;
        }

        return new FabricaDoBff(configuracao, servicos =>
        {
            servicos.AddSingleton<TimeProvider>(Relogio);
            foreach (var modulo in new[] { ModulosHttp.Coletor, ModulosHttp.Pcm, ModulosHttp.Mqd, ClienteDosModulos.Simulador })
            {
                servicos.AddHttpClient(modulo).ConfigurePrimaryHttpMessageHandler(() => Modulos.Manipulador(modulo));
            }
        }, Log);
    }

    // ---------- Dados dos módulos

    public void Participantes(params string[] nomes)
    {
        foreach (var nome in nomes)
        {
            var banco = BancosDeTeste.Pelo(nome);
            if (!Modulos.Participantes.Any(p => p["nome"]!.GetValue<string>() == nome))
            {
                Modulos.Participantes.Add(new JsonObject { ["organisationId"] = banco.Org, ["nome"] = banco.Nome, ["papeis"] = new JsonArray("DADOS") });
            }
        }
    }

    public static string Data(DateTimeOffset instante) => instante.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    public void Chamada(string banco, string familia, int? status, DateTimeOffset quando, string role = "CLIENT",
        string outcome = "response", string? fapiInteractionId = null, string? consentId = null)
    {
        var org = BancosDeTeste.Pelo(banco).Org;
        Participantes(banco);
        Modulos.Chamadas.Add(new JsonObject
        {
            ["eventId"] = Guid.NewGuid().ToString(),
            ["fapiInteractionId"] = fapiInteractionId ?? Guid.NewGuid().ToString(),
            ["role"] = role,
            ["source"] = "coleta",
            ["timestamp"] = Data(quando),
            ["processTimespan"] = 120,
            ["httpMethod"] = "GET",
            ["endpoint"] = "/open-banking/" + familia,
            ["family"] = familia,
            ["statusCode"] = status,
            ["outcome"] = outcome,
            ["statusOrigin"] = "counterparty",
            ["attempt"] = 1,
            ["clientOrgId"] = role == "CLIENT" ? BancosDeTeste.Instituicao : org,
            ["serverOrgId"] = role == "CLIENT" ? org : BancosDeTeste.Instituicao,
            ["additionalInfo"] = new JsonObject { ["consentId"] = consentId },
        });
    }

    public void Consentimento(string banco, string status, DateTimeOffset atualizadoEm, string? motivo = null, string? rejeitadoPor = null, params string[] recursos) =>
        Consentimento(banco, status, atualizadoEm, motivo, rejeitadoPor, recursos, []);

    /// <summary>Um fluxo do consentimento como o Coletor devolve (C-04), com a família no nome dele (<c>contas</c>, <c>cartao</c>).</summary>
    public static JsonObject Fluxo(string familia, string fluxo, string estado, DateTimeOffset ultimaColetaEm, string desfecho,
        string? erro = null, int falhas = 0, string? dataCoberta = null, DateTimeOffset? proximoVencimento = null) => new()
        {
            ["fluxoId"] = Guid.NewGuid().ToString(),
            ["familia"] = familia,
            ["fluxo"] = fluxo,
            ["estado"] = estado,
            ["motivo"] = estado == "em_quarentena" ? "falhas_seguidas" : null,
            ["periodicidade"] = "P1D",
            ["dataCoberta"] = dataCoberta,
            ["ultimaColetaEm"] = Data(ultimaColetaEm),
            ["ultimoDesfecho"] = desfecho,
            ["ultimoCodigoDeErro"] = erro,
            ["falhasSeguidas"] = falhas,
            ["proximoVencimento"] = proximoVencimento is { } proximo ? Data(proximo) : null,
            ["atrasoMinutos"] = 0,
        };

    public void Consentimento(string banco, string status, DateTimeOffset atualizadoEm, string? motivo, string? rejeitadoPor, string[] recursos, JsonObject[] fluxos)
    {
        var org = BancosDeTeste.Pelo(banco).Org;
        Participantes(banco);
        Modulos.Consentimentos.Add(new JsonObject
        {
            ["consentId"] = $"urn:banco{Modulos.Consentimentos.Count + 1}:C1",
            ["transmissora"] = new JsonObject { ["organisationId"] = org, ["nome"] = banco },
            ["status"] = status,
            ["rejection"] = motivo is null ? null : new JsonObject { ["rejectedBy"] = rejeitadoPor, ["reason"] = new JsonObject { ["code"] = motivo } },
            ["permissions"] = new JsonArray("ACCOUNTS_READ"),
            ["atualizadoEm"] = Data(atualizadoEm),
            ["recursos"] = new JsonArray([.. recursos.Select(r => (JsonNode)new JsonObject { ["resourceId"] = Guid.NewGuid().ToString(), ["type"] = r, ["status"] = "AVAILABLE" })]),
            ["fluxos"] = new JsonArray([.. fluxos]),
        });
    }

    // ---------- Pedidos ao BFF

    public Task BuscarCpf(string cpf) => Buscar(new JsonObject { ["tipo"] = "cpf", ["valor"] = cpf });

    public Task BuscarConta(string banco, string agencia, string numero, string digito)
    {
        var b = BancosDeTeste.Pelo(banco);
        return Buscar(new JsonObject
        {
            ["tipo"] = "conta",
            ["conta"] = new JsonObject { ["organisationId"] = b.Org, ["compeCode"] = b.Compe, ["agencia"] = agencia, ["numero"] = numero, ["digito"] = digito },
        });
    }

    public async Task Buscar(JsonObject corpo)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, "/v1/atendimento/buscas") { Content = JsonContent.Create(corpo) };
        await Enviar(pedido);
        BuscaId = Corpo?["buscaId"]?.GetValue<string>() ?? BuscaId;
    }

    public async Task Obter(string caminho)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, caminho);
        var relogio = System.Diagnostics.Stopwatch.StartNew();
        await Enviar(pedido);
        UltimaDuracao = relogio.Elapsed;
    }

    /// <summary>Um pedido qualquer ao BFF, com corpo e cabeçalhos (If-Match, X-Motivo).</summary>
    public async Task Pedir(HttpMethod metodo, string caminho, JsonObject? corpo = null, IReadOnlyDictionary<string, string>? cabecalhos = null)
    {
        using var pedido = new HttpRequestMessage(metodo, caminho);
        if (corpo is not null)
        {
            pedido.Content = JsonContent.Create(corpo);
        }

        foreach (var (nome, valor) in cabecalhos ?? new Dictionary<string, string>())
        {
            pedido.Headers.TryAddWithoutValidation(nome, valor);
        }

        await Enviar(pedido);
    }

    /// <summary>Um pedido com um conteúdo qualquer (o multipart do retorno oficial do MQD).</summary>
    public async Task PedirConteudo(HttpMethod metodo, string caminho, HttpContent conteudo, IReadOnlyDictionary<string, string>? cabecalhos = null)
    {
        using var pedido = new HttpRequestMessage(metodo, caminho) { Content = conteudo };
        foreach (var (nome, valor) in cabecalhos ?? new Dictionary<string, string>())
        {
            pedido.Headers.TryAddWithoutValidation(nome, valor);
        }

        await Enviar(pedido);
    }

    public async Task Reabrir(string? buscaId = null)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, $"/v1/atendimento/buscas/{buscaId ?? BuscaId}");
        await Enviar(pedido);
    }

    private async Task Enviar(HttpRequestMessage pedido)
    {
        pedido.Headers.Add("X-Perfil-Teste", Perfil);
        pedido.Headers.Add("X-Usuario-Teste", Usuario);
        UltimaUrlAoBff = pedido.RequestUri!.ToString();
        UltimoMetodoAoBff = pedido.Method.Method;
        Resposta?.Dispose();
        Resposta = await Fabrica.CreateClient().SendAsync(pedido);
        var texto = await Resposta.Content.ReadAsStringAsync();
        Corpo = string.IsNullOrWhiteSpace(texto) ? null : JsonNode.Parse(texto);
    }

    // ---------- Leitura do resultado

    public IEnumerable<JsonNode> Bancos(string? direcao = null) =>
        (Corpo?["secoes"]?.AsArray() ?? [])
            .Where(s => direcao is null || s!["direcao"]!.GetValue<string>() == direcao)
            .SelectMany(s => s!["bancos"]!.AsArray())!;

    public IEnumerable<JsonNode> Produtos(string? banco = null) =>
        Bancos()
            .Where(b => banco is null || b["banco"]!.GetValue<string>() == banco)
            .SelectMany(b => b["produtos"]!.AsArray())!;

    public JsonNode Produto(string banco, string produto) =>
        Produtos(banco).Single(p => p["produto"]!.GetValue<string>() == produto);

    public IEnumerable<JsonNode> LinhaDoTempo => (Corpo?["linhaDoTempo"]?.AsArray() ?? [])!;

    public static IReadOnlyList<string> HmacsDoDocumento(string documento, IEnumerable<(string Versao, string Estado, string Chave)> versoes) =>
        [.. new Pseudonimizador(VersoesDaChave.De(versoes)).DocumentoEmTodasAsVersoes(documento).Select(p => p.Hash)];

    public static string HmacDaConta(string compe, string agencia, string numero, string digito) =>
        new Pseudonimizador(VersoesDaChave.De([("local-1", "ativa", ChaveLocal)])).Conta(compe, agencia, numero, digito)!.Hash;

    // ---------- Varredura de privacidade (RNF02)

    /// <summary>Os valores em claro usados nos testes, em todos os formatos.</summary>
    public static readonly string[] ValoresProibidos =
        [Cpf, "12345678909", CpfSemRegistro, "52998224725", Cnpj, "11222333000181", NumeroDaConta];

    /// <summary>O que sobrou do BFF depois do cenário: log, MongoDB e pedidos aos módulos.</summary>
    public async Task<IReadOnlyList<string>> Ocorrencias()
    {
        var achados = new List<string>();
        void Procurar(string onde, string texto)
        {
            // Os pseudônimos são 64 caracteres hexadecimais e podem conter dígitos por acaso.
            var semHash = Hash().Replace(texto, "<hash>");
            achados.AddRange(ValoresProibidos.Where(v => semHash.Contains(v, StringComparison.Ordinal)).Select(v => $"{onde}: {v}"));
        }

        foreach (var linha in Log.Linhas)
        {
            Procurar("log", linha);
        }

        foreach (var pedido in Modulos.Pedidos)
        {
            Procurar($"pedido ao {pedido.Modulo}", pedido.Url + "\n" + pedido.Cabecalhos + "\n" + pedido.Corpo);
        }

        if (_fabrica is not null)
        {
            foreach (var colecao in await (await Banco.ListCollectionNamesAsync()).ToListAsync())
            {
                foreach (var documento in await Banco.GetCollection<BsonDocument>(colecao).Find(FilterDefinition<BsonDocument>.Empty).ToListAsync())
                {
                    Procurar($"MongoDB {colecao}", documento.ToJson());
                }
            }
        }

        return achados;
    }

    [GeneratedRegex("[0-9a-f]{64}")]
    private static partial Regex Hash();

    public void Dispose()
    {
        Resposta?.Dispose();
        _fabrica?.Dispose();
    }
}

[Binding]
public sealed class GanchosDaBusca(ContextoDaBusca contexto)
{
    [BeforeTestRun]
    public static Task Iniciar() => ContextoDaBusca.IniciarMongo();

    [AfterTestRun]
    public static Task Parar() => ContextoDaBusca.PararMongo();

    /// <summary>Depois de cada cenário, nada de documento ou conta em claro no BFF (RNF02, ADR-009).</summary>
    [AfterScenario]
    public async Task Varrer(ScenarioContext cenario)
    {
        ArgumentNullException.ThrowIfNull(cenario);
        if (cenario.TestError is null)
        {
            Assert.Empty(await contexto.Ocorrencias());
        }
    }
}
