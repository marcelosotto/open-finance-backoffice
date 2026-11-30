using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de simulador-massa-e-consentimentos.feature (T43, T44, T45; spec 007).</summary>
[Binding]
public sealed class SimuladorMassaPassos(ContextoDaBusca c)
{
    private int _escritasAntes;

    private void Responder(string chave, HttpStatusCode status, string json) =>
        c.Modulos.RespostasDoSimulador[chave] = (status, JsonNode.Parse(json));

    private void RespostasPadrao()
    {
        Responder("POST /admin/massa/lotes", HttpStatusCode.Accepted, """{"id":"lote-1","quantidade":50,"situacao":"em_andamento"}""");
        Responder("GET /admin/massa/clientes/95000000080", HttpStatusCode.OK,
            """{"cliente":{"documento":"95000000080","tipo":"PF","nome":"[HML] Elisa Prado"},"consentimentos":[{"consentId":"urn:hml:c1"}],"recursos":[]}""");
        Responder("POST /admin/receptoras", HttpStatusCode.Created,
            """{"organisationId":"hml-p-app","nome":"App de testes","usuario":"teste-ab12","senha":"teste-senha-cd34","criadaEm":"2026-11-28T10:00:00Z","credencialDeTeste":true}""");
        Responder("GET /admin/receptoras", HttpStatusCode.OK,
            """[{"organisationId":"hml-p-app","nome":"App de testes","usuario":"teste-ab12","senha":"teste-senha-cd34"}]""");
        Responder("POST /admin/consentimentos/urn%3Ahml%3Ac1/revogar", HttpStatusCode.OK, """{"consentId":"urn:hml:c1","estado":"REJECTED"}""");
        Responder("POST /admin/massa/limpezas", HttpStatusCode.OK, """{"alvo":"lote","id":"lote-0","clientes":300,"consentimentos":600}""");
        Responder("GET /admin/massa/resumo", HttpStatusCode.OK, """{"clientes":300,"consentimentos":600,"recursos":900,"lotes":1}""");
        Responder("GET /admin/massa/distribuicoes", HttpStatusCode.OK, "[]");
        Responder("GET /admin/massa/clientes", HttpStatusCode.OK, """{"clientes":[],"inicio":0,"quantidade":50,"temMais":false}""");
    }

    private int Escritas() => c.Modulos.Pedidos.Count(p => p.Modulo == "simulador" && p.Metodo != "GET");

    private Task Pedir(string usuario, string perfil, HttpMethod metodo, string caminho, JsonObject? corpo, string? motivo)
    {
        RespostasPadrao();
        c.Usuario = usuario;
        c.Perfil = perfil;
        _escritasAntes = Escritas();
        var cabecalhos = new Dictionary<string, string>();
        if (motivo is not null)
        {
            cabecalhos["X-Motivo"] = Uri.EscapeDataString(motivo);
        }

        return c.Pedir(metodo, caminho, corpo, cabecalhos);
    }

    private static JsonObject Lote(int quantidade) => new()
    {
        ["quantidade"] = quantidade,
        ["distribuicao"] = new JsonObject { ["bancos"] = new JsonObject { ["banco-alfa"] = 100 }, ["perfis"] = new JsonObject { ["cliente-comum"] = 100 } },
    };

    [Given("que o Simulador recusa consentimentos com {string}")]
    public void DadoRecusa(string codigo)
    {
        RespostasPadrao();
        Responder("POST /admin/consentimentos", HttpStatusCode.UnprocessableEntity, $$"""{"erros":["{{codigo}}"]}""");
    }

    [Given("que o Simulador está fora do ar")]
    public void DadoFora() => c.Modulos.SimuladorFora = true;

    [When("{string} cria um lote de {int} clientes com o motivo {string}")]
    public Task QuandoCriaLote(string usuario, int quantidade, string motivo) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, "/v1/simulador/massa/lotes", Lote(quantidade), motivo);

    [When("{string} cria um lote de {int} clientes sem motivo")]
    public Task QuandoCriaLoteSemMotivo(string usuario, int quantidade) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, "/v1/simulador/massa/lotes", Lote(quantidade), null);

    [When("{string} com o perfil {string} cria um lote de {int} clientes com o motivo {string}")]
    public Task QuandoPerfilCriaLote(string usuario, string perfil, int quantidade, string motivo) =>
        Pedir(usuario, perfil, HttpMethod.Post, "/v1/simulador/massa/lotes", Lote(quantidade), motivo);

    [When("{string} com o perfil {string} consulta o cliente fictício {string}")]
    public Task QuandoConsulta(string usuario, string perfil, string documento) =>
        Pedir(usuario, perfil, HttpMethod.Post, "/v1/simulador/massa/clientes/consultas", new JsonObject { ["documento"] = documento }, null);

    [When("{string} com o perfil {string} lista os clientes do lote {string} no banco {string}")]
    public Task QuandoListaDoLote(string usuario, string perfil, string lote, string banco) =>
        Pedir(usuario, perfil, HttpMethod.Post, "/v1/simulador/massa/clientes/consultas", new JsonObject { ["banco"] = banco, ["lote"] = lote }, null);

    [When("{string} cadastra a receptora {string} com o motivo {string}")]
    public Task QuandoCadastraReceptora(string usuario, string nome, string motivo) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, "/v1/simulador/receptoras", new JsonObject { ["nome"] = nome }, motivo);

    [When("{string} com o perfil {string} lista as receptoras")]
    public Task QuandoListaReceptoras(string usuario, string perfil) =>
        Pedir(usuario, perfil, HttpMethod.Get, "/v1/simulador/receptoras", null, null);

    [When("{string} cria um consentimento com o motivo {string}")]
    public Task QuandoCriaConsentimento(string usuario, string motivo) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, "/v1/simulador/consentimentos",
            new JsonObject { ["cliente"] = "95000000080", ["banco"] = "banco-alfa", ["permissoes"] = new JsonArray("ACCOUNTS_READ") }, motivo);

    [When("{string} revoga o consentimento {string} pelo banco com o motivo {string}")]
    public Task QuandoRevoga(string usuario, string consentId, string motivo) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, $"/v1/simulador/consentimentos/{Uri.EscapeDataString(consentId)}/revogacao", new JsonObject { ["motivo"] = "fraude" }, motivo);

    [When("{string} pede a prévia da limpeza do lote {string}")]
    public Task QuandoPrevia(string usuario, string lote) =>
        Pedir(usuario, "configuracao", HttpMethod.Post, "/v1/simulador/massa/limpezas", new JsonObject { ["alvo"] = "lote", ["id"] = lote, ["confirmar"] = false }, null);

    [When("{string} com o perfil {string} abre a massa do Simulador")]
    public Task QuandoAbreAMassa(string usuario, string perfil) => Pedir(usuario, perfil, HttpMethod.Get, "/v1/simulador/massa", null, null);

    [Then("o Simulador deve receber o lote com {string} igual a {string}")]
    public void EntaoRecebeuOLote(string cabecalho, string usuario)
    {
        var pedido = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Metodo == "POST" && p.Url.EndsWith("/admin/massa/lotes", StringComparison.Ordinal));
        Assert.Contains($"{cabecalho}: {usuario}", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Motivo: massa%20para%20o%20teste%20de%20carga", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Equal(50, JsonNode.Parse(pedido.Corpo)!["quantidade"]!.GetValue<int>());
    }

    [Then("a resposta deve trazer o lote do Simulador")]
    public void EntaoTrazOLote()
    {
        Assert.Equal(HttpStatusCode.Accepted, c.Resposta!.StatusCode);
        Assert.Equal("lote-1", c.Corpo!["id"]!.GetValue<string>());
    }

    [Then("a auditoria deve registrar {string} como {string} com o motivo {string}")]
    public async Task EntaoAuditoria(string chave, string resultado, string motivo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(chave, registro["chave"].AsString);
        Assert.Equal(resultado, registro["resultado"].AsString);
        Assert.Equal(motivo, registro["motivo"].AsString);
        Assert.Equal("simulador", registro["modulo"].AsString);
    }

    [Then("o pedido ao Simulador deve ser recusado com {int} e {string}")]
    public void EntaoRecusado(int status, string frase)
    {
        Assert.Equal(status, (int)c.Resposta!.StatusCode);
        Assert.Equal(frase, c.Corpo!["title"]!.GetValue<string>());
    }

    [Then("o pedido ao Simulador deve ser recusado com {int}")]
    public void EntaoRecusadoSoStatus(int status) => Assert.Equal(status, (int)c.Resposta!.StatusCode);

    [Then("nada deve ser escrito no Simulador")]
    public void EntaoNada() => Assert.Equal(_escritasAntes, Escritas());

    [Then("o Simulador deve receber o pedido em {string}")]
    public void EntaoCaminho(string caminho) =>
        Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && new Uri(p.Url).AbsolutePath == caminho);

    [Then("o Simulador deve receber a consulta {string}")]
    public void EntaoConsulta(string caminhoEConsulta) =>
        Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && new Uri(p.Url).PathAndQuery == caminhoEConsulta);

    [Then("a resposta deve trazer os consentimentos do cliente")]
    public void EntaoConsentimentos() => Assert.Equal("urn:hml:c1", c.Corpo!["consentimentos"]![0]!["consentId"]!.GetValue<string>());

    [Then("a resposta deve trazer o usuário e a senha de teste, sem cache")]
    public void EntaoCredenciais()
    {
        Assert.Equal(HttpStatusCode.Created, c.Resposta!.StatusCode);
        Assert.Equal("teste-ab12", c.Corpo!["usuario"]!.GetValue<string>());
        Assert.Equal("teste-senha-cd34", c.Corpo["senha"]!.GetValue<string>());
        Assert.True(c.Resposta.Headers.CacheControl!.NoStore);
    }

    [Then("a auditoria não deve guardar o usuário nem a senha")]
    public async Task EntaoAuditoriaSemCredenciais()
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.DoesNotContain("teste-senha-cd34", registro.ToJson(), StringComparison.Ordinal);
        Assert.DoesNotContain("teste-ab12", registro.ToJson(), StringComparison.Ordinal);
        Assert.Equal("App de testes", registro["depois"]["resultado"]["nome"].AsString);
    }

    [Then("a lista não deve trazer usuário nem senha")]
    public void EntaoListaSemCredenciais()
    {
        var receptora = Assert.Single(c.Corpo!["itens"]!.AsArray())!.AsObject();
        Assert.Equal("App de testes", receptora["nome"]!.GetValue<string>());
        Assert.False(receptora.ContainsKey("usuario"));
        Assert.False(receptora.ContainsKey("senha"));
    }

    [Then("a resposta deve trazer {string}")]
    public void EntaoTraz(string texto) => Assert.Contains(texto, c.Corpo!["detail"]!.GetValue<string>(), StringComparison.Ordinal);

    [Then("o Simulador deve receber a revogação de {string} com o motivo {string}")]
    public void EntaoRevogacao(string consentId, string motivo)
    {
        var pedido = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Url.EndsWith("/revogar", StringComparison.Ordinal));
        Assert.Contains(Uri.EscapeDataString(consentId), pedido.Url, StringComparison.Ordinal);
        Assert.Equal(motivo, JsonNode.Parse(pedido.Corpo)!["motivo"]!.GetValue<string>());
    }

    [Then("o Simulador deve receber a limpeza sem confirmar")]
    public void EntaoPrevia()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var pedido = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Url.EndsWith("/admin/massa/limpezas", StringComparison.Ordinal));
        Assert.False(JsonNode.Parse(pedido.Corpo)!["confirmar"]!.GetValue<bool>());
        Assert.Equal(300, c.Corpo!["clientes"]!.GetValue<int>());
    }

    [Then("a auditoria não deve ter registro")]
    public async Task EntaoSemAuditoria() =>
        Assert.Empty(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());

    [Then("ele deve ver o resumo da massa")]
    public void EntaoResumo()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(300, c.Corpo!["resumo"]!["clientes"]!.GetValue<int>());
        Assert.Null(c.Corpo["mundoVirtual"]);
    }
}
