using System.Net;
using System.Text.Json.Nodes;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de desempenho-das-transmissoras.feature (T27; spec 014).</summary>
[Binding]
public sealed class DesempenhoPassos(ContextoDaBusca c)
{
    [Given("que o Validador PCM tem a transmissora {string} com {int} endpoints não conformes em {string}")]
    public void DadoATransmissora(string organisationId, int naoConformes, string mes) =>
        c.Modulos.RespostasDoPcm["/api/v1/desempenho/transmissoras"] = (HttpStatusCode.OK, new JsonObject
        {
            ["base"] = "medicao-da-instituicao",
            ["mes"] = mes,
            ["situacao"] = "provisorio",
            ["itens"] = new JsonArray(new JsonObject
            {
                ["organisationId"] = organisationId,
                ["chamadas"] = 1200,
                ["conformes"] = 10,
                ["dentroDaTolerancia"] = 2,
                ["naoConformes"] = naoConformes,
                ["disponibilidadeDoMes"] = 0.97,
                ["disponibilidadeLonga"] = 0.98,
                ["situacaoDaDisponibilidadeLonga"] = "nao-conforme",
                ["validacoes"] = new JsonArray("VAL-68"),
                ["piorP95"] = new JsonObject { ["p95"] = 9038, ["sla"] = 4000, ["endpoint"] = "/x", ["httpMethod"] = "GET", ["versao"] = "v2" },
                ["limites"] = new JsonObject { ["429"] = 0, ["423"] = 0, ["529"] = 0, ["202"] = 3 },
                ["campoQueNaoEstaNoContrato"] = 1,
            }),
        });

    [Given("que o Validador PCM tem os dias de um endpoint")]
    public void DadoOsDias() =>
        c.Modulos.RespostasDoPcm["/api/v1/desempenho/dias"] = (HttpStatusCode.OK, new JsonObject { ["base"] = "medicao-da-instituicao", ["mes"] = "2026-12", ["itens"] = new JsonArray() });

    [Given("que o Validador PCM recusa o mês")]
    public void DadoRecusa() =>
        c.Modulos.RespostasDoPcm["/api/v1/desempenho/transmissoras"] = (HttpStatusCode.UnprocessableEntity, new JsonObject
        {
            ["title"] = "Pedido inválido",
            ["status"] = 422,
            ["errors"] = new JsonArray(new JsonObject { ["campo"] = "mes", ["mensagem"] = "mes deve ser AAAA-MM" }),
        });

    [When("Igor abre o desempenho das transmissoras de {string}")]
    public Task QuandoIgorAbre(string mes) => Pedir("igor.teste", "engenharia", $"/v1/pcm/desempenho/transmissoras?mes={mes}");

    [When("Bruna, do Atendimento, abre o desempenho das transmissoras de {string}")]
    public Task QuandoBrunaAbre(string mes) => Pedir("bruna.teste", "atendimento", $"/v1/pcm/desempenho/transmissoras?mes={mes}");

    [When("Igor abre os dias do endpoint {string} {string} {string} do banco {string} em {string}")]
    public Task QuandoAbreOsDias(string endpoint, string metodo, string versao, string banco, string mes) =>
        Pedir("igor.teste", "engenharia", $"/v1/pcm/desempenho/dias?mes={mes}&transmissora={banco}&endpoint={Uri.EscapeDataString(endpoint)}&metodo={metodo}&versao={versao}");

    private Task Pedir(string usuario, string perfil, string caminho)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, caminho);
    }

    [Then("ele deve ver o {string} com {int} endpoints não conformes")]
    public void EntaoVe(string nome, int naoConformes)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var item = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal(nome, item["nome"]!.GetValue<string>());
        Assert.Equal(naoConformes, item["naoConformes"]!.GetValue<int>());
        Assert.Equal(9038, item["piorP95"]!["p95"]!.GetValue<int>());
        Assert.Null(item["campoQueNaoEstaNoContrato"]);
    }

    [Then("o desempenho deve vir pela medição da instituição")]
    public void EntaoBase() => Assert.Equal("medicao-da-instituicao", c.Corpo!["base"]!.GetValue<string>());

    [Then("o Validador PCM deve receber {string}")]
    public void EntaoOPcmRecebe(string caminho) => Assert.Equal(caminho, Assert.Single(c.Modulos.PedidosAoPcm));

    [Then("o erro deve apontar o campo {string}")]
    public void EntaoOCampo(string campo) =>
        Assert.Contains(campo, c.Corpo!["errors"]!.AsArray().Select(e => e!["campo"]!.GetValue<string>()));
}
