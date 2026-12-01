using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de reativacao-de-fluxos.feature (T31; spec 006).</summary>
[Binding]
public sealed class ReativacaoPassos(ContextoDaBusca c)
{
    private const string Rota = "/v1/coletor/fluxos/reativacoes";
    private int _escritasAntes;

    [Given("um fluxo {string} do Banco Alfa em quarentena")]
    public void DadoEmQuarentena(string fluxoId) => c.Modulos.Fluxos.Add(Fluxo(fluxoId, "em_quarentena"));

    [Given("um fluxo {string} do Banco Alfa já ativo")]
    public void DadoAtivo(string fluxoId) => c.Modulos.Fluxos.Add(Fluxo(fluxoId, "ativo"));

    [Given("que o Coletor não responde à reativação")]
    public void DadoColetorFora() => c.Modulos.ReativacaoFora = true;

    private const string Alfa = "5a17c312-66de-4249-a161-e8939fa6b129";

    [Given("que a transmissora dos fluxos está cadastrada no Coletor como {string}")]
    public void DadoCadastrada(string nome) =>
        c.Modulos.TransmissorasDoColetor[Alfa] = (new JsonObject { ["organisationId"] = Alfa, ["nome"] = nome, ["ativa"] = true }, 1);

    [When("Igor lista os fluxos em quarentena")]
    public Task QuandoLista()
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.Pedir(HttpMethod.Get, "/v1/coletor/fluxos?estado=em_quarentena");
    }

    [Then("ele deve ver o fluxo {string} da transmissora {string}")]
    public void EntaoVeONome(string fluxoId, string nome)
    {
        var fluxo = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal(fluxoId, fluxo["fluxoId"]!.GetValue<string>());
        Assert.Equal(nome, fluxo["transmissora"]!.GetValue<string>());
    }

    private static JsonObject Fluxo(string fluxoId, string estado) => new()
    {
        ["fluxoId"] = fluxoId,
        ["transmissora"] = Alfa,
        ["consentId"] = "urn:bancoalfa:C1",
        ["resourceId"] = "r1",
        ["familia"] = "contas",
        ["estado"] = estado,
    };

    [When("Igor reativa o fluxo {string} com o motivo {string}")]
    public Task QuandoReativa(string fluxoId, string motivo) => Reativar("igor.teste", "engenharia", [fluxoId], motivo);

    [When("Igor reativa os fluxos {string}, {string} e {string} com o motivo {string}")]
    public Task QuandoReativaEmLote(string a, string b, string d, string motivo) => Reativar("igor.teste", "engenharia", [a, b, d], motivo);

    [When("Igor reativa o fluxo {string} sem motivo")]
    public Task QuandoReativaSemMotivo(string fluxoId) => Reativar("igor.teste", "engenharia", [fluxoId], null);

    [When("Bruna, do Atendimento, reativa o fluxo {string} com o motivo {string}")]
    public Task QuandoBrunaReativa(string fluxoId, string motivo) => Reativar("bruna.teste", "atendimento", [fluxoId], motivo);

    private Task Reativar(string usuario, string perfil, string[] fluxoIds, string? motivo)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        _escritasAntes = Escritas();
        var corpo = new JsonObject { ["fluxoIds"] = new JsonArray([.. fluxoIds.Select(f => (JsonNode)f)]) };
        if (motivo is not null)
        {
            corpo["motivo"] = motivo;
        }

        return c.Pedir(HttpMethod.Post, Rota, corpo);
    }

    private int Escritas() => c.Modulos.Pedidos.Count(p => p.Modulo == "coletor" && p.Metodo == "POST" && p.Url.Contains("reativacoes", StringComparison.Ordinal));

    [Then("o Coletor deve receber a reativação com o usuário de Igor e o motivo")]
    public void EntaoOColetorRecebeu()
    {
        var pedido = Assert.Single(c.Modulos.Pedidos, p => p.Url.EndsWith("/api/v1/fluxos/reativacoes", StringComparison.Ordinal));
        Assert.Contains("X-Usuario: igor.teste", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Perfil: engenharia", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Motivo: banco%20confirmou%20a%20corre%C3%A7%C3%A3o", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Equal("""{"fluxoIds":["f-alfa-1"]}""", pedido.Corpo);
    }

    [Then("ele deve ver {string} em {string}")]
    public void EntaoVeOResultado(string resultado, string fluxoId)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var item = c.Corpo!["resultados"]!.AsArray().Single(r => r!["fluxoId"]!.GetValue<string>() == fluxoId)!;
        Assert.Equal(resultado, item["resultado"]!.GetValue<string>());
    }

    [Then("a auditoria deve registrar a reativação com o tipo {string}")]
    public async Task EntaoAuditoria(string tipo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(tipo, registro["tipo"].AsString);
        Assert.Equal("igor.teste", registro["usuario"].AsString);
        Assert.Equal("banco confirmou a correção", registro["motivo"].AsString);
        Assert.Equal("coletor.fluxos.reativacoes", registro["chave"].AsString);
        Assert.Equal("reativado", registro["depois"]["resultados"][0]["resultado"].AsString);
        Assert.Equal(registro["_id"].ToString(), c.Corpo!["auditoriaId"]!.GetValue<string>());
    }

    [Then("a reativação deve ser recusada com {int} e {string}")]
    public void EntaoRecusada(int status, string frase)
    {
        Assert.Equal(status, (int)c.Resposta!.StatusCode);
        Assert.Equal(frase, c.Corpo!["title"]!.GetValue<string>());
    }

    [Then("a reativação deve ser recusada com {int}")]
    public void EntaoRecusadaSoStatus(int status) => Assert.Equal(status, (int)c.Resposta!.StatusCode);

    [Then("nada deve ir ao Coletor")]
    public void EntaoNada() => Assert.Equal(_escritasAntes, Escritas());
}
