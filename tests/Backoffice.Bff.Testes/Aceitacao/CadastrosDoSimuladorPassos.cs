using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de cadastros-do-simulador.feature (T40, T41, T42; spec 008).</summary>
[Binding]
public sealed class CadastrosDoSimuladorPassos(ContextoDaBusca c)
{
    private const string Itens = "/v1/configuracao/itens/";
    private const string Colecoes = "/v1/configuracao/colecoes/";
    private string? _versaoLida;

    [Given("que o {string} tem clientes fictícios")]
    public void DadoClientes(string endereco) => c.Modulos.BancosComClientes.Add(endereco);

    [Given("que o Simulador tem o perfil de dados {string}")]
    public void DadoOPerfil(string nome) => c.Modulos.PerfisDeDados.Add(Perfil(nome, 0, 4));

    [Given("que o Simulador tem a regra {string} ligada")]
    public void DadoARegra(string id) => c.Modulos.RegrasDeCenario.Add(new JsonObject
    {
        ["id"] = id,
        ["nome"] = "regra-teste",
        ["instituicao"] = "banco-lento",
        ["efeito"] = new JsonObject { ["tipo"] = "latencia", ["latenciaMs"] = 100 },
        ["frequenciaPct"] = 100,
        ["ligada"] = true,
        ["criadaEm"] = "2026-11-28T10:00:00Z",
    });

    [Given("que {string} abriu a regra {string}")]
    public async Task DadoQueAbriu(string usuario, string id)
    {
        await Abrir(usuario, "configuracao", "simulador.cenarios-regras." + id);
        _versaoLida = c.Resposta!.Headers.ETag!.Tag;
    }

    [Given("que a regra {string} mudou no Simulador")]
    public void DadoQueMudou(string id) =>
        c.Modulos.RegrasDeCenario.Single(r => r["id"]!.GetValue<string>() == id)["frequenciaPct"] = 50;

    [When("{string} com o perfil {string} cria o banco {string} com o motivo {string}")]
    public Task QuandoCriaOBanco(string usuario, string perfil, string nome, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Post, Colecoes + "simulador.instituicoes", new JsonObject { ["nome"] = nome }, motivo, null);

    [When("{string} com o perfil {string} cria o banco {string} sem motivo")]
    public Task QuandoCriaSemMotivo(string usuario, string perfil, string nome) =>
        Enviar(usuario, perfil, HttpMethod.Post, Colecoes + "simulador.instituicoes", new JsonObject { ["nome"] = nome }, null, null);

    [When("{string} com o perfil {string} muda o {string} para o público {string}, os produtos {string} e a capacidade {int} com o motivo {string}")]
    public Task QuandoMudaOBanco(string usuario, string perfil, string endereco, string publico, string produtos, int capacidade, string motivo) =>
        Mudar(usuario, perfil, "simulador.instituicoes." + endereco, new JsonObject
        {
            ["publico"] = publico,
            ["produtos"] = new JsonArray([.. produtos.Split(',').Select(p => (JsonNode)p.Trim())]),
            ["limites"] = new JsonObject { ["capacidadeTps"] = capacidade },
        }, motivo);

    [When("{string} com o perfil {string} inativa o {string} com o motivo {string}")]
    public Task QuandoInativa(string usuario, string perfil, string endereco, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Delete, Itens + "simulador.instituicoes." + endereco, null, motivo, null);

    [When("{string} com o perfil {string} reativa o {string} com o motivo {string}")]
    public Task QuandoReativa(string usuario, string perfil, string endereco, string motivo) =>
        Mudar(usuario, perfil, "simulador.instituicoes." + endereco, new JsonObject { ["situacao"] = "ativa" }, motivo);

    [When("{string} com o perfil {string} cria o perfil de dados {string} de {int} a {int} transações por dia com o motivo {string}")]
    public Task QuandoCriaOPerfil(string usuario, string perfil, string nome, int minimo, int maximo, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Post, Colecoes + "simulador.massa-perfis", Perfil(nome, minimo, maximo), motivo, null);

    [When("{string} com o perfil {string} muda o perfil de dados {string} para {int} a {int} transações por dia com o motivo {string}")]
    public Task QuandoMudaOPerfil(string usuario, string perfil, string nome, int minimo, int maximo, string motivo) =>
        Mudar(usuario, perfil, "simulador.massa-perfis." + nome, new JsonObject { ["transacoesMin"] = minimo, ["transacoesMax"] = maximo }, motivo);

    [When("{string} com o perfil {string} apaga o perfil de dados {string} com o motivo {string}")]
    public Task QuandoApagaOPerfil(string usuario, string perfil, string nome, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Delete, Itens + "simulador.massa-perfis." + nome, null, motivo, null);

    [When("{string} com o perfil {string} cria a regra {string} de atraso de {int} ms no {string} com o motivo {string}")]
    public Task QuandoCriaARegra(string usuario, string perfil, string nome, int atraso, string banco, string motivo)
    {
        var regra = new JsonObject { ["nome"] = nome, ["efeito"] = new JsonObject { ["tipo"] = "latencia", ["latenciaMs"] = atraso } };
        if (banco.Length > 0)
        {
            regra["instituicao"] = banco;
        }

        return Enviar(usuario, perfil, HttpMethod.Post, Colecoes + "simulador.cenarios-regras", regra, motivo, null);
    }

    [When("{string} com o perfil {string} desliga a regra {string} com o motivo {string}")]
    public Task QuandoDesliga(string usuario, string perfil, string id, string motivo) =>
        Mudar(usuario, perfil, "simulador.cenarios-regras." + id, new JsonObject { ["ligada"] = false }, motivo);

    [When("{string} com o perfil {string} apaga a regra {string} com o motivo {string}")]
    public Task QuandoApagaARegra(string usuario, string perfil, string id, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Delete, Itens + "simulador.cenarios-regras." + id, null, motivo, null);

    [When("{string} desliga a regra lida com o motivo {string}")]
    public Task QuandoDesligaALida(string usuario, string motivo) =>
        Enviar(usuario, "configuracao", HttpMethod.Put, Itens + "simulador.cenarios-regras.r-abc123", new JsonObject { ["ligada"] = false }, motivo, _versaoLida);

    [When("{string} com o perfil {string} abre os cenários do Simulador")]
    public Task QuandoAbreOsCenarios(string usuario, string perfil)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, "/v1/simulador/cenarios");
    }

    [When("{string} com o perfil {string} abre os perfis do Simulador")]
    public Task QuandoAbreOsPerfis(string usuario, string perfil)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, "/v1/simulador/perfis");
    }

    [Then("o item deve ser criado com a chave {string}")]
    public void EntaoCriado(string chave)
    {
        Assert.Equal(HttpStatusCode.Created, c.Resposta!.StatusCode);
        Assert.Equal(chave, c.Corpo!["chave"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(c.Corpo["auditoriaId"]!.GetValue<string>()));
    }

    [Then("o item deve ser criado numa chave de {string}")]
    public void EntaoCriadoNaColecao(string colecao)
    {
        Assert.Equal(HttpStatusCode.Created, c.Resposta!.StatusCode);
        Assert.StartsWith(colecao + ".r-", c.Corpo!["chave"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Then("o Simulador deve receber o cadastro do banco com {string} igual a {string}")]
    public void EntaoOCadastro(string cabecalho, string usuario)
    {
        var post = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Metodo == "POST");
        Assert.EndsWith("/admin/instituicoes", post.Url, StringComparison.Ordinal);
        Assert.Contains($"{cabecalho}: {usuario}", post.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Motivo: banco%20para%20teste%20novo", post.Cabecalhos, StringComparison.Ordinal);
        Assert.Equal("""{"nome":"Banco Novo"}""", post.Corpo);
    }

    [Then("a auditoria deve registrar a criação de {string} com o motivo {string}")]
    public async Task EntaoAuditoriaDaCriacao(string chave, string motivo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(chave, registro["chave"].AsString);
        Assert.Equal("simulador", registro["modulo"].AsString);
        Assert.Equal("criar", registro["operacao"].AsString);
        Assert.Equal("aplicada", registro["resultado"].AsString);
        Assert.Equal(motivo, registro["motivo"].AsString);
    }

    [Then("o Simulador deve receber só o que mudou no {string}")]
    public void EntaoSoOQueMudou(string endereco)
    {
        var escrita = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Metodo != "GET");
        Assert.Equal("PATCH", escrita.Metodo);
        Assert.EndsWith("/admin/instituicoes/" + endereco, escrita.Url, StringComparison.Ordinal);
        Assert.Equal("""{"publico":"PF","produtos":["contas","cartoes"],"limites":{"capacidadeTps":500}}""", escrita.Corpo);
        Assert.Equal("PF", c.Corpo!["resultado"]!["publico"]!.GetValue<string>());
        Assert.Equal(500, c.Corpo["resultado"]!["limites"]!["capacidadeTps"]!.GetValue<int>());
    }

    [Then("o Simulador deve dizer que o banco foi {string}")]
    public void EntaoResultadoDoBanco(string resultado)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(resultado, c.Corpo!["resultado"]!["resultado"]!.GetValue<string>());
    }

    [Then("o {string} deve estar {string} no Simulador")]
    public void EntaoSituacao(string endereco, string situacao) =>
        Assert.Equal(situacao, c.Modulos.BancosDoSimulador.Single(b => b["endereco"]!.GetValue<string>() == endereco)["situacao"]!.GetValue<string>());

    [Then("o Simulador deve ter o perfil de dados {string}")]
    public void EntaoTemOPerfil(string nome)
    {
        var perfil = Assert.Single(c.Modulos.PerfisDeDados, p => p["nome"]!.GetValue<string>() == nome);
        Assert.Null(perfil["origem"]);
        Assert.Equal("criado", c.Corpo!["resultado"]!["origem"]!.GetValue<string>());
    }

    [Then("o Simulador não deve ter o perfil de dados {string}")]
    public void EntaoNaoTemOPerfil(string nome) => Assert.DoesNotContain(c.Modulos.PerfisDeDados, p => p["nome"]!.GetValue<string>() == nome);

    [Then("a remoção deve valer na hora")]
    public void EntaoRemovido()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.False(string.IsNullOrEmpty(c.Corpo!["auditoriaId"]!.GetValue<string>()));
    }

    [Then("o Simulador deve ter a regra {string} ligada")]
    public void EntaoTemARegra(string nome)
    {
        var regra = Assert.Single(c.Modulos.RegrasDeCenario, r => r["nome"]!.GetValue<string>() == nome);
        Assert.True(regra["ligada"]!.GetValue<bool>());
        Assert.Equal("banco-lento", regra["instituicao"]!.GetValue<string>());
    }

    [Then("o Simulador deve receber só o pedido de desligar a regra {string}")]
    public void EntaoSoDesligou(string id)
    {
        var escrita = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Metodo != "GET");
        Assert.EndsWith($"/admin/cenarios/regras/{id}/desligar", escrita.Url, StringComparison.Ordinal);
        Assert.False(c.Modulos.RegrasDeCenario.Single()["ligada"]!.GetValue<bool>());
    }

    [Then("ele deve ver os endpoints do catálogo e os defeitos de dado")]
    public void EntaoVeOsCatalogos()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var endpoint = Assert.Single(c.Corpo!["endpoints"]!.AsArray())!;
        Assert.Equal("accountsGetAccounts", endpoint["operationId"]!.GetValue<string>());
        Assert.Equal("/{banco}/open-banking/accounts/v2/accounts", endpoint["caminho"]!.GetValue<string>());
        Assert.Equal("enum-invalido", c.Corpo["catalogoDeDefeitos"]![0]!["nome"]!.GetValue<string>());
    }

    [Then("ele deve ver a origem de cada perfil de dados")]
    public void EntaoVeAOrigem()
    {
        var origens = c.Corpo!["massa"]!.AsArray().ToDictionary(p => p!["nome"]!.GetValue<string>(), p => p!["origem"]!.GetValue<string>());
        Assert.Equal("pronto", origens["cliente-comum"]);
        Assert.Equal("criado", origens["meu-perfil"]);
    }

    [Then("o pedido deve ser negado com {int}")]
    public void EntaoNegado(int status) => Assert.Equal(status, (int)c.Resposta!.StatusCode);

    private static JsonObject Perfil(string nome, int minimo, int maximo) => new()
    {
        ["nome"] = nome,
        ["transacoesMin"] = minimo,
        ["transacoesMax"] = maximo,
        ["valorMin"] = 10,
        ["valorMax"] = 2000,
        ["saldoInicial"] = 5000,
        ["tiposDeLancamento"] = new JsonArray("PIX", "TED"),
        ["produtos"] = new JsonArray("contas"),
    };

    private Task Abrir(string usuario, string perfil, string chave)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, Itens + chave);
    }

    private async Task Mudar(string usuario, string perfil, string chave, JsonObject valor, string motivo)
    {
        // Como a tela: lê o item (com a versão calculada pelo BFF) e manda a mudança com If-Match (RN31).
        await Abrir(usuario, "configuracao", chave);
        _versaoLida = c.Resposta!.Headers.ETag!.Tag;
        await Enviar(usuario, perfil, HttpMethod.Put, Itens + chave, valor, motivo, _versaoLida);
    }

    private Task Enviar(string usuario, string perfil, HttpMethod metodo, string caminho, JsonObject? valor, string? motivo, string? versao)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        var cabecalhos = new Dictionary<string, string>();
        if (versao is not null)
        {
            cabecalhos["If-Match"] = versao;
        }

        if (motivo is not null)
        {
            cabecalhos["X-Motivo"] = Uri.EscapeDataString(motivo);
        }

        return c.Pedir(metodo, caminho, valor is null ? null : new JsonObject { ["valor"] = valor }, cabecalhos);
    }
}
