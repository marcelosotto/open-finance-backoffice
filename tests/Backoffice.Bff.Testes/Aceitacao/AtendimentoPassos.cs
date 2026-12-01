using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de atendimento.feature (busca e resultado) e privacidade.feature (UC02, UC03, ADR-009).</summary>
[Binding]
public sealed partial class AtendimentoPassos(ContextoDaBusca c)
{
    private const string Protocolo = "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34";
    private JsonNode? _produtoConferido;
    private string? _documentoBuscado;

    private DateTimeOffset Agora => c.Relogio.GetUtcNow();

    // ---------- Dado

    [Given("que Bruna entrou no portal com o perfil {string}")]
    public void DadoQueBrunaEntrou(string perfil)
    {
        c.Usuario = "bruna.teste";
        c.Perfil = perfil;
    }

    [Given("que o Banco Alfa e o Banco Beta estão no cadastro de participantes")]
    public void DadoOsParticipantes() => c.Participantes("Banco Alfa", "Banco Beta");

    [Given("que a biblioteca de captura envia o HMAC da conta")]
    public static void DadoQueABibliotecaEnviaOHmacDaConta()
    {
        // O accountHash já chega aos módulos pelo contrato de envio 0.5.0 (C-01): nada a montar aqui.
    }

    [Given("que o cliente tem conta e cartão de crédito no Banco Alfa")]
    public void DadoContaECartao()
    {
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), recursos: ["ACCOUNT", "CREDIT_CARD_ACCOUNT"]);
        c.Chamada("Banco Alfa", "accounts", 200, Agora.AddHours(-2));
        c.Chamada("Banco Alfa", "credit-cards-accounts", 200, Agora.AddHours(-2));
    }

    [Given("que a gravação de pseudônimos do Validador MQD está desligada")]
    public void DadoMqdSemPseudonimo()
    {
        c.Modulos.MqdSemPseudonimo = true;
        DadoUmClienteComTudoCerto();
    }

    [Given("que o Validador MQD não responde")]
    public void DadoMqdNaoResponde()
    {
        c.Modulos.AtrasoDoMqd = TimeSpan.FromSeconds(3);
        DadoUmClienteComTudoCerto();
    }

    private void DadoUmClienteComTudoCerto()
    {
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), recursos: ["ACCOUNT"]);
        c.Chamada("Banco Alfa", "accounts", 200, Agora.AddHours(-1));
    }

    [Given("que, ontem, o Banco Alfa respondeu 429 às buscas do cartão de crédito do cliente")]
    public void DadoQueOntemRespondeu429() =>
        // Ontem às 10:15 em Brasília, dentro da janela de 24 horas.
        c.Chamada("Banco Alfa", "credit-cards-accounts", 429, new DateTimeOffset(2026, 11, 22, 13, 15, 0, TimeSpan.Zero));

    [Given("que o consentimento do Banco Beta está {string} com o motivo {string}")]
    public void DadoConsentimentoDoBeta(string status, string motivo) =>
        c.Consentimento("Banco Beta", status, new DateTimeOffset(2026, 11, 21, 21, 40, 0, TimeSpan.Zero), motivo, "USER", "ACCOUNT", "CREDIT_CARD_ACCOUNT");

    [Given("que o Banco Alfa respondeu 423 à busca da conta do cliente")]
    public void DadoQueRespondeu423() => c.Chamada("Banco Alfa", "accounts", 423, Agora.AddHours(-1));

    [Given("que, nas últimas 24 horas, todas as buscas de conta no Banco Alfa deram certo")]
    public void DadoTudoCerto()
    {
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), recursos: ["ACCOUNT"]);
        for (var hora = 1; hora <= 6; hora++)
        {
            c.Chamada("Banco Alfa", "accounts", 200, Agora.AddHours(-hora));
        }
    }

    // Agora é 09:00 em Brasília (12:00 UTC).
    [Given(@"que a última coleta das transações da conta no Banco Alfa deu certo hoje às 07:00, com os dados até 23\/11\/2026")]
    public void DadoColetaComSucesso() =>
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), null, null, ["ACCOUNT"],
            [ContextoDaBusca.Fluxo("contas", "transacoes", "ativo", Agora.AddHours(-2), "sucesso", dataCoberta: "2026-11-23", proximoVencimento: Agora.AddHours(22))]);

    [Given("que a última coleta do cartão de crédito no Banco Beta falhou hoje às 08:00 com o banco fora do ar, pela 3ª vez seguida")]
    public void DadoColetaComFalha() =>
        c.Consentimento("Banco Beta", "AUTHORISED", Agora.AddDays(-5), null, null, ["CREDIT_CARD_ACCOUNT"],
            [ContextoDaBusca.Fluxo("cartao", "transacoes", "ativo", Agora.AddHours(-1), "falha_transitoria", "503", 3, proximoVencimento: Agora.AddMinutes(30))]);

    [Given("que a coleta da conta no Banco Alfa entrou em quarentena depois de {int} falhas seguidas")]
    public void DadoColetaEmQuarentena(int falhas) =>
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), null, null, ["ACCOUNT"],
            [ContextoDaBusca.Fluxo("contas", "transacoes", "em_quarentena", Agora.AddHours(-1), "falha_transitoria", "503", falhas)]);

    [Given("que a última coleta da conta no Banco Alfa terminou em timeout hoje às 07:00")]
    public void DadoColetaComTimeout() =>
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), null, null, ["ACCOUNT"],
            [ContextoDaBusca.Fluxo("contas", "transacoes", "ativo", Agora.AddHours(-2), "timeout", "timeout", 1)]);

    [Given("que o PCM mediu o mesmo timeout")]
    public void DadoQueOPcmMediuOTimeout() =>
        c.Chamada("Banco Alfa", "accounts", null, Agora.AddHours(-2).AddMinutes(-1), outcome: "timeout");

    [Given("que o Banco Gama buscou na instituição os dados de conta do cliente")]
    public void DadoQueOGamaBuscou() => c.Chamada("Banco Gama", "accounts", 200, Agora.AddHours(-3), role: "SERVER");

    [Given("um caso com o pior produto amarelo por lentidão do Banco Alfa")]
    public void DadoLentidao()
    {
        c.Chamada("Banco Alfa", "accounts", 200, Agora.AddHours(-3));
        c.Chamada("Banco Alfa", "credit-cards-accounts", null, Agora.AddHours(-1), outcome: "timeout");
    }

    [Given("um CPF sem nenhum registro nos últimos 30 dias")]
    public void DadoUmCpfSemRegistro() => _documentoBuscado = ContextoDaBusca.CpfSemRegistro;

    [Given("que Bruna fez {int} buscas nos últimos 10 minutos")]
    public async Task DadoQueBrunaFezBuscas(int quantidade)
    {
        for (var i = 0; i < quantidade; i++)
        {
            await c.BuscarCpf(ContextoDaBusca.Cpf);
            Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
            c.Relogio.Advance(TimeSpan.FromSeconds(10));
        }
    }

    // ---------- Quando

    [When("Bruna busca pelo {word} {string}")]
    public async Task QuandoBrunaBuscaPelo(string criterio, string valor)
    {
        var tipo = criterio switch
        {
            "CPF" => "cpf",
            "CNPJ" => "cnpj",
            _ => "protocolo",
        };
        if (tipo == "protocolo" && c.Modulos.Chamadas.Count == 0)
        {
            // A chamada daquele protocolo: cartão de crédito no Banco Alfa, com o consentimento dela.
            c.Chamada("Banco Alfa", "credit-cards-accounts", 200, Agora.AddHours(-4), fapiInteractionId: valor, consentId: "urn:bancoalfa:C1DD33123");
            c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-3), recursos: ["CREDIT_CARD_ACCOUNT"]);
        }

        _documentoBuscado = valor;
        await c.Buscar(new JsonObject { ["tipo"] = tipo, ["valor"] = valor });
    }

    [When("Bruna busca pela conta {string} do {string}")]
    public async Task QuandoBrunaBuscaPelaConta(string conta, string banco)
    {
        var partes = Conta().Match(conta);
        Assert.True(partes.Success, conta);
        await c.BuscarConta(banco, partes.Groups["agencia"].Value, partes.Groups["numero"].Value, partes.Groups["digito"].Value);
    }

    [When("Bruna busca pela conta do cliente no {string}")]
    public Task QuandoBrunaBuscaPelaContaDoCliente(string banco) => c.BuscarConta(banco, "1234", ContextoDaBusca.NumeroDaConta, "0");

    [When("Bruna busca por esse CPF")]
    public Task QuandoBrunaBuscaPorEsseCpf() => c.BuscarCpf(_documentoBuscado!);

    [When("Bruna faz mais uma busca")]
    [When("Bruna busca por um CPF")]
    [When("o portal faz uma busca por CPF")]
    public Task QuandoBrunaBuscaUmCpf()
    {
        _documentoBuscado = ContextoDaBusca.Cpf;
        return c.BuscarCpf(ContextoDaBusca.Cpf);
    }

    [When("Bruna abre o resultado")]
    public async Task QuandoBrunaAbreOResultado()
    {
        await c.BuscarCpf(ContextoDaBusca.Cpf);
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        // Reabre pelo buscaId, como o portal faz depois da busca (RN15).
        await c.Reabrir();
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
    }

    // ---------- Então

    [Then("o BFF deve consultar os módulos só com o HMAC do CPF")]
    public void EntaoSoComOHmacDoCpf()
    {
        var esperado = ContextoDaBusca.HmacsDoDocumento(ContextoDaBusca.Cpf, c.Versoes);
        ConferirConsultas("documentHashes", esperado);
    }

    [Then("o BFF deve consultar os módulos só com o HMAC da conta")]
    public void EntaoSoComOHmacDaConta() =>
        ConferirConsultas("accountHashes", [ContextoDaBusca.HmacDaConta(BancosDeTeste.Pelo("Banco Alfa").Compe, "1234", "56789", "0")]);

    [Then("o BFF deve consultar os módulos com o HMAC das duas versões")]
    public void EntaoComAsDuasVersoes()
    {
        var esperado = ContextoDaBusca.HmacsDoDocumento(ContextoDaBusca.Cpf, c.Versoes);
        Assert.Equal(2, esperado.Count);
        ConferirConsultas("documentHashes", esperado);
        var versoes = Consultas().SelectMany(p => p["documentHashes"]!.AsArray().Select(h => h!["hmacKeyVersion"]!.GetValue<string>())).Distinct();
        Assert.Equal(["k1", "k2"], versoes.Order());
    }

    private IEnumerable<JsonNode> Consultas() =>
        c.Modulos.Pedidos.Where(p => p.Metodo == "POST").Select(p => JsonNode.Parse(p.Corpo)!);

    private void ConferirConsultas(string campo, IReadOnlyList<string> esperado)
    {
        var consultas = c.Modulos.Pedidos.Where(p => p.Metodo == "POST").ToList();
        Assert.Equal(["coletor", "mqd", "pcm"], consultas.Select(p => p.Modulo).Distinct().Order());
        foreach (var pedido in consultas)
        {
            var corpo = JsonNode.Parse(pedido.Corpo)!.AsObject();
            Assert.Equal(esperado.Order(), corpo[campo]!.AsArray().Select(h => h!["hash"]!.GetValue<string>()).Order());
            Assert.False(corpo.ContainsKey("valor"));
            Assert.False(corpo.ContainsKey("conta"));
        }
    }

    [Then("a tela deve mostrar o cliente como {string}")]
    [Then("a tela deve mostrar a conta como {string}")]
    public void EntaoATelaDeveMostrar(string mascarado)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(mascarado, c.Corpo!["criterioMascarado"]!.GetValue<string>());
    }

    [Then("nenhum log, trace ou registro do BFF deve conter {string}")]
    public async Task EntaoNenhumLogDeveConter(string valor)
    {
        Assert.Contains(valor, ContextoDaBusca.ValoresProibidos);
        Assert.Empty(await c.Ocorrencias());
    }

    [Then("ela deve ver a mensagem {string}")]
    public void EntaoElaDeveVerAMensagem(string mensagem)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, c.Resposta!.StatusCode);
        Assert.Equal("application/problem+json", c.Resposta.Content.Headers.ContentType!.MediaType);
        Assert.Equal(mensagem, c.Corpo!["title"]!.GetValue<string>());
        Assert.NotEmpty(c.Corpo["errors"]!.AsArray());
    }

    [Then("ela deve ver o produto {string} do {string}")]
    public void EntaoElaDeveVerOProduto(string produto, string banco) => Assert.NotNull(c.Produto(banco, produto));

    [Then("não deve ver o produto {string}, porque só a conta tem pseudônimo")]
    public void EntaoNaoDeveVerOProduto(string produto) =>
        Assert.DoesNotContain(c.Produtos(), p => p["produto"]!.GetValue<string>() == produto);

    [Then("ela deve ver o aviso {string}")]
    public void EntaoElaDeveVerOAviso(string aviso)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Contains(c.Corpo!["avisos"]!.AsArray(), a => a!["texto"]!.GetValue<string>().StartsWith(aviso, StringComparison.Ordinal));
        Assert.True(c.Corpo["informacaoFaltando"]!.GetValue<bool>());
    }

    [Then("a qualidade dos dados não deve deixar nenhum produto verde")]
    [Then("nenhum produto deve estar verde só por falta de informação")]
    public void EntaoNenhumProdutoVerde()
    {
        Assert.NotEmpty(c.Produtos());
        Assert.DoesNotContain(c.Produtos(), p => p["cor"]!.GetValue<string>() == "verde");
        Assert.NotEqual("verde", c.Corpo!["corGeral"]!.GetValue<string>());
    }

    [Then("ela deve ver o banco e o produto daquela chamada")]
    public void EntaoOBancoEOProdutoDaChamada() => Assert.NotNull(c.Produto("Banco Alfa", "Cartão de crédito"));

    [Then("não deve ver o texto {string} em nenhum outro lugar da tela")]
    public void EntaoNaoDeveVerOTexto(string texto)
    {
        Assert.Equal("protocolo " + texto, c.Corpo!["criterioMascarado"]!.GetValue<string>());
        var semCabecalho = c.Corpo.DeepClone().AsObject();
        semCabecalho.Remove("criterioMascarado");
        Assert.DoesNotContain(texto, semCabecalho.ToJsonString(), StringComparison.Ordinal);
    }

    [Then("{string} do {string} deve estar {word}")]
    public void EntaoOProdutoDeveEstar(string produto, string banco, string cor)
    {
        _produtoConferido = c.Produto(banco, produto);
        Assert.Equal(cor, _produtoConferido["cor"]!.GetValue<string>());
    }

    // Agora é 09:00 em Brasília (12:00 UTC): 07:00 é 10:00 UTC e 09:30 é 12:30 UTC.
    [Then(@"a tabela do {string} deve mostrar {string} como {string}, com a última coleta hoje às 07:00 e os dados até 23\/11\/2026")]
    public void EntaoATabelaMostraAColeta(string banco, string produto, string situacao)
    {
        var p = c.Produto(banco, produto);
        Assert.Equal(situacao, p["situacao"]!.GetValue<string>());
        Assert.Equal("2026-11-23T10:00:00.000Z", p["coleta"]!["ultimaColetaEm"]!.GetValue<string>());
        Assert.Equal("2026-11-23", p["coleta"]!["dadosAte"]!.GetValue<string>());
        Assert.True(p["coleta"]!["deuCerto"]!.GetValue<bool>());
    }

    [Then("a tabela do {string} deve mostrar {string} como {string}, com a próxima tentativa hoje às 09:30")]
    public void EntaoATabelaMostraAFalha(string banco, string produto, string situacao)
    {
        var p = c.Produto(banco, produto);
        Assert.Equal(situacao, p["situacao"]!.GetValue<string>());
        Assert.False(p["coleta"]!["deuCerto"]!.GetValue<bool>());
        Assert.Equal(3, p["coleta"]!["falhasSeguidas"]!.GetValue<int>());
        Assert.Equal("2026-11-23T12:30:00.000Z", p["coleta"]!["proximaTentativa"]!.GetValue<string>());
    }

    [Then("todos os produtos do {string} devem estar vermelhos")]
    public void EntaoTodosVermelhos(string banco)
    {
        Assert.NotEmpty(c.Produtos(banco));
        Assert.All(c.Produtos(banco), p => Assert.Equal("vermelho", p["cor"]!.GetValue<string>()));
    }

    [Then("a linha do tempo deve ter a frase {string}")]
    public void EntaoALinhaDoTempoDeveTerAFrase(string frase) =>
        Assert.Contains(c.LinhaDoTempo, f => f["texto"]!.GetValue<string>() == frase);

    [Then("a linha do tempo deve dizer que {string}")]
    public void EntaoALinhaDoTempoDeveDizer(string trecho) =>
        Assert.Contains(c.LinhaDoTempo, f => f["texto"]!.GetValue<string>().Contains(trecho, StringComparison.Ordinal));

    [Then("a frase deve dizer que o limite de atualizações do mês para esses dados foi atingido")]
    public void EntaoAFraseDoLimite() =>
        Assert.Contains("o limite de atualizações do mês", _produtoConferido!["motivo"]!["texto"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase);

    [Then("a linha do tempo deve ter uma só frase que diz que {string}")]
    public void EntaoUmaSoFraseQueDiz(string trecho) =>
        Assert.Single(c.LinhaDoTempo, f => f["texto"]!.GetValue<string>().Contains(trecho, StringComparison.Ordinal));

    [Then("a linha do tempo deve ter uma só frase com a contagem das buscas do dia")]
    public void EntaoUmaSoFraseComAContagem()
    {
        var frase = Assert.Single(c.LinhaDoTempo, f => f["codigo"]!.GetValue<string>() == "FR-11");
        Assert.Equal("Hoje, buscamos os dados de Conta no Banco Alfa 6 vezes e deu tudo certo.", frase["texto"]!.GetValue<string>());
    }

    [Then("o Banco Gama deve aparecer em {string}")]
    public void EntaoOGamaDeveAparecerEm(string secao)
    {
        Assert.Equal("Dados que o cliente levou para outros bancos", secao);
        Assert.Contains(c.Bancos("levou"), b => b["banco"]!.GetValue<string>() == "Banco Gama");
        Assert.DoesNotContain(c.Bancos("trouxe"), b => b["banco"]!.GetValue<string>() == "Banco Gama");
    }

    [Then("o texto {string} deve citar o {string}")]
    public void EntaoOTextoDeveCitar(string bloco, string banco)
    {
        Assert.Equal("o que dizer ao cliente", bloco);
        Assert.Contains(banco, c.Corpo!["oQueDizer"]!["texto"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Then("não deve conter número de status, nome de campo, JSON nem identificador técnico")]
    public void EntaoSemNadaTecnico()
    {
        var texto = c.Corpo!["oQueDizer"]!["texto"]!.GetValue<string>();
        Assert.DoesNotMatch(NadaTecnico(), texto);
    }

    [Then("ela deve ver {string}")]
    public void EntaoElaDeveVer(string frase)
    {
        if (frase.StartsWith("Não encontramos nada", StringComparison.Ordinal))
        {
            // O estado "Nada encontrado" da T02: o portal mostra essa frase quando não há seção, com o OD-10.
            Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
            Assert.Empty(c.Corpo!["secoes"]!.AsArray());
            Assert.Equal("OD-10", c.Corpo["oQueDizer"]!["codigo"]!.GetValue<string>());
            return;
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, c.Resposta!.StatusCode);
        Assert.Equal(frase, c.Corpo!["title"]!.GetValue<string>());
        Assert.True(c.Resposta.Headers.RetryAfter is not null || c.Resposta.Headers.Contains("Retry-After"));
    }

    // ---------- privacidade.feature

    [Then("o CPF deve ir no corpo de um {string}")]
    public void EntaoOCpfNoCorpoDeUm(string metodo)
    {
        Assert.Equal(metodo, c.UltimoMetodoAoBff);
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
    }

    [Then("a URL, os cabeçalhos e o log de acesso do BFF não devem ter o CPF")]
    public async Task EntaoSemCpfNaUrlNemNoLog()
    {
        Assert.DoesNotContain("12345678909", c.UltimaUrlAoBff!, StringComparison.Ordinal);
        Assert.NotEmpty(c.Log.Linhas);
        Assert.Empty(await c.Ocorrencias());
    }

    [Given("que a chave do HMAC tem as versões {string} e {string} válidas")]
    public void DadoDuasVersoes(string primeira, string segunda)
    {
        c.Versoes.Clear();
        c.Versoes.Add((primeira, "ativa", ContextoDaBusca.ChaveLocal));
        c.Versoes.Add((segunda, "so-busca", ContextoDaBusca.ChaveK2));
    }

    [Given("que todos os cenários Gherkin rodaram no ambiente local")]
    public async Task DadoQueOsCenariosRodaram()
    {
        // Neste cenário, as três buscas com documento e conta de teste: CPF, CNPJ e conta.
        DadoUmClienteComTudoCerto();
        await c.BuscarCpf(ContextoDaBusca.Cpf);
        await c.Buscar(new JsonObject { ["tipo"] = "cnpj", ["valor"] = ContextoDaBusca.Cnpj });
        await c.BuscarConta("Banco Alfa", "1234", ContextoDaBusca.NumeroDaConta, "0");
        await c.Buscar(new JsonObject { ["tipo"] = "cpf", ["valor"] = "123.456.789-00" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, c.Resposta!.StatusCode);
    }

    private IReadOnlyList<string>? _ocorrencias;

    [When("a varredura procura CPF, CNPJ e conta usados nos testes")]
    public async Task QuandoAVarreduraProcura() => _ocorrencias = await c.Ocorrencias();

    [Then("não deve haver nenhuma ocorrência nos logs, nos traces e no MongoDB do BFF")]
    public async Task EntaoNenhumaOcorrencia()
    {
        Assert.Empty(_ocorrencias!);
        Assert.True(await c.Banco.GetCollection<BsonDocument>("buscas").CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty) >= 3);
    }

    [Given("uma busca registrada há {int} horas, sem escalar")]
    public async Task DadoUmaBuscaRegistradaHa(int horas)
    {
        await c.BuscarCpf(ContextoDaBusca.Cpf);
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        c.Relogio.Advance(TimeSpan.FromHours(horas));
    }

    [When("alguém abre o {string}")]
    public Task QuandoAlguemAbreOBuscaId(string campo)
    {
        Assert.Equal("buscaId", campo);
        return c.Reabrir();
    }

    [Then("a resposta deve ser {int} com {string}")]
    public void EntaoARespostaDeveSerCom(int status, string frase)
    {
        Assert.Equal(status, (int)c.Resposta!.StatusCode);
        Assert.Equal(frase, c.Corpo!["title"]!.GetValue<string>());
    }

    [Then("deve ficar registrado quem buscou, quando, o tipo de critério e a quantidade de resultados")]
    public async Task EntaoDeveFicarRegistrado()
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("registros_de_acesso").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal("bruna.teste", registro["usuario"].AsString);
        Assert.Equal("atendimento", registro["perfil"].AsString);
        Assert.Equal("cpf", registro["tipoDeCriterio"].AsString);
        Assert.Equal(c.Relogio.GetUtcNow().UtcDateTime, registro["em"].ToUniversalTime());
        Assert.True(registro.Contains("resultados"));
        Assert.Equal(c.BuscaId, registro["buscaId"].AsString);
    }

    [Then("o registro não deve ter o CPF em claro")]
    public async Task EntaoORegistroSemOCpf()
    {
        var registro = (await c.Banco.GetCollection<BsonDocument>("registros_de_acesso").Find(FilterDefinition<BsonDocument>.Empty).FirstAsync()).ToJson();
        Assert.DoesNotContain("12345678909", registro, StringComparison.Ordinal);
        Assert.DoesNotContain(ContextoDaBusca.Cpf, registro, StringComparison.Ordinal);
        Assert.Contains(ContextoDaBusca.HmacsDoDocumento(ContextoDaBusca.Cpf, c.Versoes)[0], registro, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"agência (?<agencia>\d{4}), conta (?<numero>\d+)-(?<digito>\w)")]
    private static partial Regex Conta();

    // Status HTTP de três dígitos, nome de campo em camelCase ou com ponto, JSON, UUID ou URN (PR06).
    [GeneratedRegex(@"\b[1-5]\d\d\b|[a-z]+[A-Z][a-zA-Z]*|[{}\[\]""]|[0-9a-f]{8}-[0-9a-f]{4}|urn:")]
    private static partial Regex NadaTecnico();
}
