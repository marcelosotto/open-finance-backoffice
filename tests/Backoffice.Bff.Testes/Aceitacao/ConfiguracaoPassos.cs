using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de alteracao-do-simulador.feature (T40, T42, T53; spec 004).</summary>
[Binding]
public sealed class ConfiguracaoPassos(ContextoDaBusca c)
{
    private const string Item = "/v1/configuracao/itens/simulador.instituicoes.";
    private string? _versaoLida;
    private int _pedidosAntes;

    [Given("que o Simulador tem o banco {string} com o perfil {string} e sem anomalias")]
    public void DadoOBanco(string endereco, string perfil) => c.Modulos.BancosDoSimulador.Add(new JsonObject
    {
        ["endereco"] = endereco,
        ["nome"] = "Banco Lento",
        ["perfil"] = perfil,
        ["situacao"] = "ativa",
        ["comportamento"] = Comportamento(perfil),
        ["anomaliasLigadas"] = new JsonArray(),
    });

    private JsonNode Comportamento(string perfil) =>
        c.Modulos.PerfisDeComportamento.Single(p => p["nome"]!.GetValue<string>() == perfil)["comportamento"]!.DeepClone();

    [Given("que o Simulador recusa mudanças no {string}")]
    public void DadoQueORecusa(string endereco)
    {
        Assert.Equal("banco-lento", endereco);
        c.Modulos.SimuladorRecusa = true;
    }

    [Given("que {string} abriu o {string}")]
    public async Task DadoQueAbriu(string usuario, string endereco)
    {
        await Abrir(usuario, "configuracao", endereco);
        _versaoLida = c.Resposta!.Headers.ETag!.Tag;
    }

    [Given("que {string} mudou o perfil do {string} para {string} com o motivo {string}")]
    public async Task DadoQueOutroMudou(string usuario, string endereco, string perfil, string motivo)
    {
        var versaoDoCaio = _versaoLida;
        await QuandoMudaOPerfil(usuario, "configuracao", endereco, perfil, motivo);
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        _versaoLida = versaoDoCaio;
    }

    [When("{string} com o perfil {string} abre o {string}")]
    public Task Abrir(string usuario, string perfil, string endereco)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, Item + endereco);
    }

    [When("{string} com o perfil {string} muda o perfil do {string} para {string} com o motivo {string}")]
    public Task QuandoMudaOPerfil(string usuario, string perfil, string endereco, string novo, string motivo) =>
        Mudar(usuario, perfil, endereco, new JsonObject { ["perfil"] = novo }, motivo);

    [When("{string} com o perfil {string} muda o perfil do {string} para {string} sem motivo")]
    public Task QuandoMudaSemMotivo(string usuario, string perfil, string endereco, string novo) =>
        Mudar(usuario, perfil, endereco, new JsonObject { ["perfil"] = novo }, null);

    [When("{string} com o perfil {string} liga a anomalia {string} no {string} com o motivo {string}")]
    public Task QuandoLigaAAnomalia(string usuario, string perfil, string anomalia, string endereco, string motivo) =>
        Mudar(usuario, perfil, endereco, new JsonObject { ["anomaliasLigadas"] = new JsonArray(anomalia) }, motivo);

    [When("{string} salva o perfil {string} com o motivo {string}")]
    public Task QuandoSalva(string usuario, string novo, string motivo) =>
        Enviar(usuario, "configuracao", "banco-lento", new JsonObject { ["perfil"] = novo }, motivo, _versaoLida!);

    private async Task Mudar(string usuario, string perfil, string endereco, JsonObject valor, string? motivo)
    {
        // Como a tela: lê o item (com a versão) e manda a mudança com If-Match (RN31).
        await Abrir(usuario, "configuracao", endereco);
        var versao = c.Resposta!.Headers.ETag!.Tag;
        await Enviar(usuario, perfil, endereco, valor, motivo, versao);
    }

    private Task Enviar(string usuario, string perfil, string endereco, JsonObject valor, string? motivo, string versao)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        _pedidosAntes = c.Modulos.Pedidos.Count(p => p.Metodo != "GET");
        var cabecalhos = new Dictionary<string, string> { ["If-Match"] = versao };
        if (motivo is not null)
        {
            cabecalhos["X-Motivo"] = motivo;
        }

        return c.Pedir(HttpMethod.Put, Item + endereco, new JsonObject { ["valor"] = valor }, cabecalhos);
    }

    [Then("a mudança deve valer na hora")]
    public void EntaoValeNaHora()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.False(string.IsNullOrEmpty(c.Corpo!["auditoriaId"]!.GetValue<string>()));
        Assert.Equal(c.Resposta.Headers.ETag!.Tag, c.Corpo["versao"]!.GetValue<string>());
    }

    [Then("o Simulador deve receber a mudança com {string} igual a {string}")]
    public void EntaoOSimuladorRecebeu(string cabecalho, string usuario)
    {
        var patch = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "simulador" && p.Metodo == "PATCH");
        Assert.Contains($"{cabecalho}: {usuario}", patch.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Motivo: ", patch.Cabecalhos, StringComparison.Ordinal);
        // O perfil é fixo no Simulador: o que muda é o comportamento, o do perfil escolhido.
        Assert.Equal(8, c.Modulos.BancosDoSimulador.Single()["comportamento"]!["taxaDeErroPct"]!.GetValue<int>());
        Assert.Contains("\"comportamento\"", patch.Corpo, StringComparison.Ordinal);
    }

    [Then("o Simulador deve receber só o pedido de ligar {string}")]
    public void EntaoSoLigou(string anomalia)
    {
        var escritas = c.Modulos.Pedidos.Where(p => p.Modulo == "simulador" && p.Metodo != "GET").ToList();
        var ligar = Assert.Single(escritas);
        Assert.EndsWith($"/admin/cenarios/anomalias/banco-lento/{anomalia}/ligar", ligar.Url, StringComparison.Ordinal);
        Assert.Equal($"[\"{anomalia}\"]", c.Corpo!["resultado"]!["anomaliasLigadas"]!.ToJsonString());
    }

    [Then("a auditoria deve registrar {string}, a hora, o antes, o depois e o motivo {string}")]
    public async Task EntaoAAuditoriaRegistrou(string usuario, string motivo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(usuario, registro["usuario"].AsString);
        Assert.Equal(motivo, registro["motivo"].AsString);
        Assert.Equal("aplicada", registro["resultado"].AsString);
        Assert.Equal("lento", registro["antes"]["perfil"].AsString);
        Assert.Equal("instavel", registro["depois"]["perfil"].AsString);
        Assert.Equal(c.Relogio.GetUtcNow().UtcDateTime, registro["em"].ToUniversalTime());

        // E a tela da auditoria (T53) lê o registro.
        await c.Pedir(HttpMethod.Get, "/v1/configuracao/auditoria?chave=simulador.instituicoes.banco-lento");
        Assert.Equal(motivo, c.Corpo!["itens"]![0]!["motivo"]!.GetValue<string>());
    }

    [Then("a mudança deve ser recusada com {int} e {string}")]
    public void EntaoRecusada(int status, string frase)
    {
        Assert.Equal(status, (int)c.Resposta!.StatusCode);
        Assert.Equal(frase, c.Corpo!["title"]!.GetValue<string>());
    }

    [Then("nada deve ser enviado ao Simulador")]
    public void EntaoNadaEnviado() =>
        Assert.Equal(_pedidosAntes, c.Modulos.Pedidos.Count(p => p.Metodo != "GET"));

    [Then("a auditoria deve registrar a tentativa como {string}")]
    public async Task EntaoTentativaRegistrada(string resultado)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(resultado, registro["resultado"].AsString);
        Assert.Contains("instituição inativa", registro["detalhe"].AsString, StringComparison.Ordinal);
        Assert.Contains("instituição inativa", c.Corpo!["detail"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Then("ele deve ver o perfil {string}")]
    public void EntaoVeOPerfil(string perfil)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(perfil, c.Corpo!["valor"]!["perfil"]!.GetValue<string>());
    }
}
