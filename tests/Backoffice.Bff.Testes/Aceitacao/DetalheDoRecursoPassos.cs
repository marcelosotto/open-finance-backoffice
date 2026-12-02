using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos dos recursos do produto e do payload da última coleta em atendimento.feature (T02, ADR-013).</summary>
[Binding]
public sealed class DetalheDoRecursoPassos(ContextoDaBusca c)
{
    // Um texto que só existe no payload: não pode aparecer no log do BFF.
    private const string Marcador = "payload-guardado-7f3a";

    private DateTimeOffset Agora => c.Relogio.GetUtcNow();

    private static string FluxoId(string resourceId) => $"{BancosDeTeste.Pelo("Banco Alfa").Org}:cartao:{resourceId}:faturas";

    [Given("que a última coleta das faturas do cartão {string} no Banco Alfa guardou {int} registros")]
    public void DadoAsFaturasGuardadas(string resourceId, int quantidade)
    {
        var fluxo = ContextoDaBusca.Fluxo("cartao", "faturas", "ativo", Agora.AddHours(-2), "sucesso", dataCoberta: "2026-11-23");
        fluxo["fluxoId"] = FluxoId(resourceId);
        fluxo["resourceId"] = resourceId;
        c.Consentimento("Banco Alfa", "AUTHORISED", Agora.AddDays(-5), null, null, [], [fluxo]);
        c.Modulos.Consentimentos[^1]["recursos"] = new JsonArray(
            new JsonObject { ["resourceId"] = resourceId, ["type"] = "CREDIT_CARD_ACCOUNT", ["status"] = "AVAILABLE" });
        Guardar(FluxoId(resourceId), resourceId, quantidade);
        // Um fluxo de outro cliente, que existe no Coletor mas não é desta busca.
        Guardar(FluxoId("outro-recurso"), "outro-recurso", 1);
    }

    private void Guardar(string fluxoId, string resourceId, int quantidade) =>
        c.Modulos.Registros[fluxoId] = new JsonObject
        {
            ["fluxoId"] = fluxoId,
            ["transmissora"] = BancosDeTeste.Pelo("Banco Alfa").Org,
            ["familia"] = "cartao",
            ["fluxo"] = "faturas",
            ["resourceId"] = resourceId,
            ["coletadoEm"] = ContextoDaBusca.Data(Agora.AddHours(-2)),
            ["correlationId"] = "coleta-1",
            ["total"] = quantidade,
            ["registros"] = new JsonArray([.. Enumerable.Range(1, quantidade).Select(i => (JsonNode)new JsonObject
            {
                ["pagina"] = 1,
                ["registro"] = new JsonObject
                {
                    ["billId"] = $"fatura-{i}",
                    ["descricao"] = Marcador,
                    ["billTotalAmount"] = new JsonObject { ["amount"] = "100.00", ["currency"] = "BRL" },
                },
            })]),
        };

    [Given("que a base de transações do Coletor está desligada")]
    public void DadoABaseDesligada() => c.Modulos.BaseDeTransacoesDesligada = true;

    [Given("que o Coletor falha ao devolver os registros")]
    public void DadoOColetorFalha() => c.Modulos.RegistrosFalham = true;

    [When("Bruna abre o payload das faturas do recurso {string}")]
    public Task QuandoAbreOPayload(string resourceId) => Pedir(FluxoId(resourceId));

    [When("Bruna pede o payload de um fluxo que não é desta busca")]
    public Task QuandoPedeOutroFluxo() => Pedir(FluxoId("outro-recurso"));

    [When("Bruna pede o payload com o limite {int}")]
    public Task QuandoPedeComOLimite(int limite) => Pedir(FluxoId("hml-p-r100x0"), limite);

    private Task Pedir(string fluxoId, int? limite = null) =>
        c.Obter($"/v1/atendimento/buscas/{c.BuscaId}/registros?fluxoId={Uri.EscapeDataString(fluxoId)}" + (limite is { } l ? $"&limite={l}" : string.Empty));

    [Then("o {string} do {string} deve mostrar o recurso {string} com o fluxo {string}, que tem payload")]
    public void EntaoMostraORecurso(string produto, string banco, string resourceId, string nome)
    {
        var recurso = Assert.Single(c.Produto(banco, produto)["recursos"]!.AsArray())!;
        Assert.Equal(resourceId, recurso["resourceId"]!.GetValue<string>());
        Assert.Equal("CREDIT_CARD_ACCOUNT", recurso["tipo"]!.GetValue<string>());
        Assert.Equal("AVAILABLE", recurso["status"]!.GetValue<string>());
        var fluxo = Assert.Single(recurso["fluxos"]!.AsArray())!;
        Assert.Equal(FluxoId(resourceId), fluxo["fluxoId"]!.GetValue<string>());
        Assert.Equal("faturas", fluxo["fluxo"]!.GetValue<string>());
        Assert.Equal(nome, fluxo["nome"]!.GetValue<string>());
        Assert.Equal("2026-11-23T10:00:00.000Z", fluxo["ultimaColetaEm"]!.GetValue<string>());
        Assert.True(fluxo["deuCerto"]!.GetValue<bool>());
        Assert.Equal("2026-11-23", fluxo["dadosAte"]!.GetValue<string>());
        Assert.True(fluxo["temPayload"]!.GetValue<bool>());
    }

    [Then("ela deve ver os {int} registros da última coleta, como vieram do banco")]
    public void EntaoVeOsRegistros(int quantidade)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var corpo = c.Corpo!;
        Assert.Equal(FluxoId("hml-p-r100x0"), corpo["fluxoId"]!.GetValue<string>());
        Assert.Equal("hml-p-r100x0", corpo["resourceId"]!.GetValue<string>());
        Assert.Equal("faturas", corpo["fluxo"]!.GetValue<string>());
        Assert.Equal("Faturas", corpo["nome"]!.GetValue<string>());
        Assert.Equal("2026-11-23T10:00:00.000Z", corpo["coletadoEm"]!.GetValue<string>());
        Assert.Equal(quantidade, corpo["total"]!.GetValue<int>());
        Assert.Equal(quantidade, corpo["mostrados"]!.GetValue<int>());
        var registros = corpo["registros"]!.AsArray();
        Assert.Equal(quantidade, registros.Count);
        Assert.Equal(1, registros[0]!["pagina"]!.GetValue<int>());
        Assert.Equal(
            """{"billId":"fatura-1","descricao":"payload-guardado-7f3a","billTotalAmount":{"amount":"100.00","currency":"BRL"}}""",
            registros[0]!["registro"]!.ToJsonString());
        var pedido = Assert.Single(c.Modulos.Pedidos, p => p.Url.Contains("/api/v1/fluxos/registros", StringComparison.Ordinal));
        Assert.Equal("GET", pedido.Metodo);
        var consulta = System.Web.HttpUtility.ParseQueryString(new Uri(pedido.Url).Query);
        Assert.Equal(FluxoId("hml-p-r100x0"), consulta["id"]);
        Assert.Equal("50", consulta["limite"]);
    }

    [Then("deve ficar registrado o acesso ao payload das faturas, com {int} resultados")]
    public async Task EntaoRegistraOAcesso(int resultados)
    {
        var acessos = await c.Banco.GetCollection<BsonDocument>("registros_de_acesso").Find(new BsonDocument("tipo", "registros")).ToListAsync();
        var acesso = Assert.Single(acessos);
        Assert.Equal("bruna.teste", acesso["usuario"].AsString);
        Assert.Equal("atendimento", acesso["perfil"].AsString);
        Assert.Equal("cpf", acesso["tipoDeCriterio"].AsString);
        Assert.Equal(c.BuscaId, acesso["buscaId"].AsString);
        Assert.Equal(FluxoId("hml-p-r100x0"), acesso["fluxoId"].AsString);
        Assert.Equal(resultados, acesso["resultados"].AsInt32);
    }

    [Then("nenhum log do BFF deve conter o payload")]
    public void EntaoSemPayloadNoLog()
    {
        Assert.NotEmpty(c.Log.Linhas);
        Assert.DoesNotContain(c.Log.Linhas, l => l.Contains(Marcador, StringComparison.Ordinal) || l.Contains("fatura-1", StringComparison.Ordinal));
    }

    [Then("o BFF não deve ter pedido os registros ao Coletor")]
    public void EntaoSemPedidoDosRegistros() =>
        Assert.DoesNotContain(c.Modulos.Pedidos, p => p.Url.Contains("/api/v1/fluxos/registros", StringComparison.Ordinal));
}
