using System.Net;
using System.Text.Json.Nodes;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de zoom-dos-erros.feature (T30 com o zoom dos erros, T34; spec 013).</summary>
[Binding]
public sealed class ZoomDosErrosPassos(ContextoDaBusca c)
{
    private const string Endpoint = "/accounts/v2/accounts/{accountId}/transactions";

    private static string Beta => BancosDeTeste.Pelo("Banco Beta").Org;

    private DateTimeOffset Agora => c.Relogio.GetUtcNow();

    // ---------- Dado

    [Given("que o Coletor tem {int} coletas com o código {string} no Banco Beta na última hora")]
    public void DadoOsErros(int ocorrencias, string codigo) => c.Modulos.ErrosDoColetor = new JsonObject
    {
        ["atualizadoEm"] = ContextoDaBusca.Data(Agora),
        ["de"] = ContextoDaBusca.Data(Agora.AddHours(-1)),
        ["ate"] = ContextoDaBusca.Data(Agora),
        ["horas"] = 1,
        ["totais"] = new JsonObject { ["coletas"] = 13890, ["comFalha"] = ocorrencias, ["semSucesso"] = ocorrencias, ["taxaDeErro"] = 0.2637 },
        ["itens"] = new JsonArray(new JsonObject
        {
            // Sem cadastro do lado do Coletor, o nome vem igual ao id; o BFF põe o nome cadastrado.
            ["transmissora"] = Beta,
            ["nome"] = Beta,
            ["familia"] = "contas",
            ["fluxo"] = "transacoes",
            ["endpoint"] = Endpoint,
            ["desfecho"] = "falha_transitoria",
            ["codigo"] = codigo,
            ["contaFalha"] = true,
            ["ocorrencias"] = ocorrencias,
            ["coletasDoEndpoint"] = 4100,
            ["fluxosAfetados"] = 812,
            ["ultimaEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-1)),
            ["aindaAcontecendo"] = true,
            ["explicacao"] = "A transmissora respondeu 500; a coleta volta pelo backoff.",
            ["regra"] = "RN50",
            ["campoQueOContratoNaoTem"] = "x",
        }),
    };

    [Given("que o Coletor tem a evolução de um erro desde {int} horas atrás")]
    public void DadoAEvolucao(int horas)
    {
        var horaCorrente = new DateTimeOffset(Agora.UtcDateTime.Date.AddHours(Agora.UtcDateTime.Hour), TimeSpan.Zero);
        c.Modulos.EvolucaoDosErros = new JsonObject
        {
            ["de"] = ContextoDaBusca.Data(horaCorrente.AddHours(-23)),
            ["ate"] = ContextoDaBusca.Data(Agora),
            ["horas"] = 24,
            ["itens"] = new JsonArray([.. Enumerable.Range(0, 24).Select(i => (JsonNode)new JsonObject
            {
                ["hora"] = ContextoDaBusca.Data(horaCorrente.AddHours(i - 23)),
                ["coletas"] = 4100,
                ["comFalha"] = i >= 23 - horas ? 1200 : 10,
                ["ocorrencias"] = i >= 23 - horas ? 1200 : 0,
            })]),
            ["inicioDoProblema"] = ContextoDaBusca.Data(horaCorrente.AddHours(-horas)),
            ["comecouAntesDaJanela"] = false,
            ["ultimaEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-1)),
            ["aindaAcontecendo"] = true,
        };
    }

    [Given("que o Banco Beta tem um fluxo com falha {string} e um fluxo com sucesso")]
    public void DadoFluxosComESemFalha(string codigo)
    {
        c.Modulos.Fluxos.Add(Fluxo("f-beta-falha", "falha_transitoria", codigo, 2));
        c.Modulos.Fluxos.Add(Fluxo("f-beta-ok", "sucesso", null, 0));
    }

    [Given("que o fluxo {string} do Banco Beta falhou com 500 na chamada ao endpoint de transações")]
    public void DadoAUltimaFalha(string fluxoId) => c.Modulos.FalhasDosFluxos[fluxoId] = new JsonObject
    {
        ["fluxoId"] = fluxoId,
        ["transmissora"] = Beta,
        ["consentId"] = "urn:bancobeta:B7731",
        ["resourceId"] = "r-beta-conta",
        ["familia"] = "contas",
        ["fluxo"] = "transacoes",
        ["estado"] = "ativo",
        ["falhasSeguidas"] = 2,
        ["faltamParaQuarentena"] = 3,
        ["proximoVencimento"] = ContextoDaBusca.Data(Agora.AddMinutes(4)),
        ["ultimaFalha"] = new JsonObject
        {
            ["em"] = ContextoDaBusca.Data(Agora.AddMinutes(-1)),
            ["desfecho"] = "falha_transitoria",
            ["codigo"] = "500",
            ["explicacao"] = "A transmissora respondeu 500; a coleta volta pelo backoff.",
            ["regra"] = "RN50",
            ["chamada"] = new JsonObject
            {
                ["metodo"] = "GET",
                ["url"] = "/open-banking/accounts/v2/accounts/r-beta-conta/transactions?fromBookingDate=2026-11-22",
                ["endpoint"] = Endpoint,
                ["status"] = 500,
                ["timeout"] = false,
                ["fapiInteractionId"] = "6f1c0a52-5b0e-4c4e-9a43-2a1f5e0c7d11",
                ["fapiRecebido"] = "6f1c0a52-5b0e-4c4e-9a43-2a1f5e0c7d11",
                ["correlationId"] = "c-beta-500",
                ["repeticoes"] = 1,
                ["inicioEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-1)),
                ["duracaoMs"] = 812,
                ["errosOficiais"] = new JsonArray("INTERNAL_ERROR"),
                ["corpo"] = """{"errors":[{"code":"INTERNAL_ERROR","title":"Erro interno","detail":"Erro interno"}]}""",
                ["corpoTruncado"] = false,
                ["motivoSemCorpo"] = null,
                ["campoQueOContratoNaoTem"] = "x",
            },
        },
    };

    private JsonObject Fluxo(string fluxoId, string desfecho, string? codigo, int falhas) => new()
    {
        ["fluxoId"] = fluxoId,
        ["transmissora"] = Beta,
        ["consentId"] = "urn:bancobeta:B7731",
        ["resourceId"] = $"r-{fluxoId}",
        ["familia"] = "contas",
        ["fluxo"] = "transacoes",
        ["estado"] = "ativo",
        ["ultimoDesfecho"] = desfecho,
        ["ultimoCodigoDeErro"] = codigo,
        ["falhasSeguidas"] = falhas,
        ["ultimoCorrelationId"] = $"c-{fluxoId}",
        ["ultimaFalhaEm"] = falhas > 0 ? ContextoDaBusca.Data(Agora.AddMinutes(-2)) : null,
        ["faltamParaQuarentena"] = falhas > 0 ? 5 - falhas : null,
    };

    // ---------- Quando

    [When("Igor abre os erros da coleta do Banco Beta nas últimas {int} horas")]
    public Task QuandoAbreOsErrosDoBeta(int horas) => Igor($"/v1/coletor/erros?transmissora={Beta}&horas={horas}");

    [When("Igor abre os erros da coleta")]
    public Task QuandoAbreOsErros() => Igor("/v1/coletor/erros");

    [When("Igor abre a evolução pela consulta {string}")]
    public Task QuandoAbreAEvolucao(string consulta) => Igor($"/v1/coletor/erros/evolucao?{consulta}");

    [When("Igor abre a última falha do fluxo {string}")]
    public Task QuandoAbreAFalha(string fluxoId) => Igor($"/v1/coletor/fluxos/falha?fluxoId={Uri.EscapeDataString(fluxoId)}");

    [When("Igor abre {string} pela consulta {string}")]
    public Task QuandoAbrePelaConsulta(string rota, string consulta) => Igor(consulta.Length == 0 ? rota : $"{rota}?{consulta}");

    [When("Bruna, do Atendimento, abre {string}")]
    public Task QuandoBrunaAbre(string rota)
    {
        c.Usuario = "bruna.teste";
        c.Perfil = "atendimento";
        return c.Obter(rota);
    }

    [When("{string} com o perfil {string} pede os menus")]
    public Task QuandoPedeOsMenus(string usuario, string perfil)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Obter("/v1/eu");
    }

    private Task Igor(string caminho)
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.Obter(caminho);
    }

    // ---------- Então

    private System.Collections.Specialized.NameValueCollection Consulta(string caminho)
    {
        var pedido = c.Modulos.Pedidos.Single(p => p.Modulo == "coletor" && new Uri(p.Url).AbsolutePath == caminho);
        return System.Web.HttpUtility.ParseQueryString(new Uri(pedido.Url).Query);
    }

    [Then("o Coletor deve receber {string} em {string}")]
    public void EntaoOColetorRecebe(string filtros, string caminho)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var consulta = Consulta(caminho);
        var pares = filtros.Split(", ");
        foreach (var par in pares)
        {
            var igual = par.IndexOf('=', StringComparison.Ordinal);
            Assert.Equal(par[(igual + 1)..], consulta[par[..igual]]);
        }

        Assert.Equal(pares.Length, consulta.Count);
    }

    [Then("o Coletor deve receber o pedido {string} sem consulta")]
    public void EntaoSemConsulta(string caminho)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Empty(Consulta(caminho));
    }

    [Then("nada deve chegar ao Coletor em {string}")]
    public void EntaoNadaChega(string caminho) =>
        Assert.DoesNotContain(c.Modulos.Pedidos, p => p.Modulo == "coletor" && new Uri(p.Url).AbsolutePath == caminho);

    [Then("o erro {string} deve vir do {string} com o organisationId, {int} ocorrências e o endpoint")]
    public void EntaoOErro(string codigo, string nome, int ocorrencias)
    {
        var item = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal(codigo, item["codigo"]!.GetValue<string>());
        Assert.Equal(nome, item["transmissora"]!.GetValue<string>());
        Assert.Equal(BancosDeTeste.Pelo(nome).Org, item["organisationId"]!.GetValue<string>());
        Assert.Equal(ocorrencias, item["ocorrencias"]!.GetValue<int>());
        Assert.Equal(Endpoint, item["endpoint"]!.GetValue<string>());
        Assert.Equal(812, item["fluxosAfetados"]!.GetValue<int>());
        Assert.True(item["aindaAcontecendo"]!.GetValue<bool>());
        Assert.Equal("RN50", item["regra"]!.GetValue<string>());
    }

    [Then("os totais dos erros devem ser {int} coletas e {int} com falha")]
    public void EntaoOsTotais(int coletas, int comFalha)
    {
        Assert.Equal(coletas, c.Corpo!["totais"]!["coletas"]!.GetValue<int>());
        Assert.Equal(comFalha, c.Corpo["totais"]!["comFalha"]!.GetValue<int>());
        Assert.Equal(comFalha, c.Corpo["totais"]!["semSucesso"]!.GetValue<int>());
    }

    [Then("o erro não deve trazer campo fora do contrato")]
    public void EntaoSemCampoForaDoContrato()
    {
        var item = c.Corpo!["itens"]![0]!.AsObject();
        Assert.False(item.ContainsKey("campoQueOContratoNaoTem"));
        // O nome do Coletor fica na transmissora; o contrato do BFF não tem o campo nome.
        Assert.False(item.ContainsKey("nome"));
    }

    [Then("a evolução deve trazer as horas com o começo do problema {int} horas atrás")]
    public void EntaoAEvolucao(int horas)
    {
        var itens = c.Corpo!["itens"]!.AsArray();
        Assert.Equal(24, itens.Count);
        Assert.Equal(1200, itens[^1]!["ocorrencias"]!.GetValue<int>());
        Assert.Equal(0, itens[0]!["ocorrencias"]!.GetValue<int>());
        Assert.Equal(itens[23 - horas]!["hora"]!.GetValue<string>(), c.Corpo["inicioDoProblema"]!.GetValue<string>());
        Assert.False(c.Corpo["comecouAntesDaJanela"]!.GetValue<bool>());
        Assert.True(c.Corpo["aindaAcontecendo"]!.GetValue<bool>());
    }

    [Then("só o fluxo com falha deve vir, com o correlationId, a hora da falha e {int} falhas para a quarentena")]
    public void EntaoOFluxoComFalha(int faltam)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var fluxo = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal("f-beta-falha", fluxo["fluxoId"]!.GetValue<string>());
        Assert.Equal("Banco Beta", fluxo["transmissora"]!.GetValue<string>());
        Assert.Equal("c-f-beta-falha", fluxo["ultimoCorrelationId"]!.GetValue<string>());
        Assert.Equal(ContextoDaBusca.Data(Agora.AddMinutes(-2)), fluxo["ultimaFalhaEm"]!.GetValue<string>());
        Assert.Equal(faltam, fluxo["faltamParaQuarentena"]!.GetValue<int>());
    }

    [Then("a última falha deve vir do {string} com o organisationId, o status {int}, a URL e o envelope de erro")]
    public void EntaoAUltimaFalha(string nome, int status)
    {
        var corpo = c.Corpo!;
        Assert.Equal(nome, corpo["transmissora"]!.GetValue<string>());
        Assert.Equal(BancosDeTeste.Pelo(nome).Org, corpo["organisationId"]!.GetValue<string>());
        Assert.Equal(3, corpo["faltamParaQuarentena"]!.GetValue<int>());
        var falha = corpo["ultimaFalha"]!;
        Assert.Equal("500", falha["codigo"]!.GetValue<string>());
        var chamada = falha["chamada"]!.AsObject();
        Assert.Equal(status, chamada["status"]!.GetValue<int>());
        Assert.StartsWith("/open-banking/accounts/v2/accounts/r-beta-conta/transactions?", chamada["url"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(Endpoint, chamada["endpoint"]!.GetValue<string>());
        Assert.Equal("6f1c0a52-5b0e-4c4e-9a43-2a1f5e0c7d11", chamada["fapiInteractionId"]!.GetValue<string>());
        Assert.Equal("c-beta-500", chamada["correlationId"]!.GetValue<string>());
        Assert.Equal(["INTERNAL_ERROR"], chamada["errosOficiais"]!.AsArray().Select(e => e!.GetValue<string>()));
        Assert.Contains("INTERNAL_ERROR", chamada["corpo"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.True(chamada.ContainsKey("motivoSemCorpo"));
        Assert.False(chamada.ContainsKey("campoQueOContratoNaoTem"));
    }

    private JsonArray Menus()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        return c.Corpo!["menus"]!.AsArray();
    }

    [Then("o menu {string} deve ter as telas {string}")]
    public void EntaoAsTelas(string menu, string telas)
    {
        var doMenu = Menus().Single(m => m!["nome"]!.GetValue<string>() == menu)!;
        Assert.Equal(telas.Split(", "), doMenu["telas"]!.AsArray().Select(t => t!["codigo"]!.GetValue<string>()));
    }

    [Then("a tela {string} deve se chamar {string} e só ver")]
    public void EntaoATela(string codigo, string nome)
    {
        var tela = Menus().SelectMany(m => m!["telas"]!.AsArray()).Single(t => t!["codigo"]!.GetValue<string>() == codigo)!;
        Assert.Equal(nome, tela["nome"]!.GetValue<string>());
        Assert.Equal(["ver"], tela["acoes"]!.AsArray().Select(a => a!.GetValue<string>()));
    }

    [Then("não deve haver o menu {string}")]
    public void EntaoSemOMenu(string menu) =>
        Assert.DoesNotContain(Menus(), m => m!["nome"]!.GetValue<string>() == menu);
}
