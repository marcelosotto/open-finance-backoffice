using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de metas-indicadores-e-investigacao.feature (T20, T23 e T25; spec 016).</summary>
[Binding]
public sealed class MetasEIndicadoresPassos(ContextoDaBusca c)
{
    private string _motivo = "";

    private static JsonObject Metas(double diaria = 0.98) => new()
    {
        ["itens"] = new JsonArray(
            new JsonObject { ["indicador"] = "disponibilidade_diaria", ["nome"] = "Disponibilidade do dia", ["sentido"] = "maior-melhor", ["metaOficial"] = 0.95, ["metaInterna"] = diaria },
            new JsonObject { ["indicador"] = "limites_por_dia", ["nome"] = "Limites no dia", ["sentido"] = "menor-melhor", ["metaOficial"] = null, ["metaInterna"] = 50 }),
    };

    private void ComoIgor()
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
    }

    [Given("que o Validador PCM tem o indicador {string} da transmissora {string} com valor {string} e cor {string}")]
    public void DadoOIndicador(string indicador, string organizacao, string valor, string cor) =>
        c.Modulos.RespostasDoPcm["/api/v1/indicadores"] = (HttpStatusCode.OK, new JsonObject
        {
            ["itens"] = new JsonArray(new JsonObject
            {
                ["dia"] = "2026-12-03",
                ["role"] = "CLIENT",
                ["organizacao"] = organizacao,
                ["endpoint"] = null,
                ["httpMethod"] = null,
                ["indicador"] = indicador,
                ["valor"] = double.Parse(valor, CultureInfo.InvariantCulture),
                ["metaInterna"] = 0.98,
                ["metaOficial"] = 0.95,
                ["cor"] = cor,
                ["situacao"] = "fechado",
                ["base"] = "medicao-da-instituicao",
            }),
        });

    [Given("que o Validador PCM mediu a chamada {string} com o erro {string} e uma ocorrência da {string}")]
    public void DadoAMedicao(string fapi, string erro, string validacao) =>
        c.Modulos.RespostasDoPcm[$"/api/v1/chamadas/{fapi}"] = (HttpStatusCode.OK, new JsonObject
        {
            ["fapiInteractionId"] = fapi,
            ["medicoes"] = new JsonArray(new JsonObject
            {
                ["eventId"] = "11111111-0000-4000-8000-0000000000aa",
                ["fapiInteractionId"] = fapi,
                ["role"] = "CLIENT",
                ["source"] = "trafego",
                ["timestamp"] = "2026-12-03T10:00:00.000Z",
                ["endpoint"] = "/open-banking/accounts/v2/accounts",
                ["httpMethod"] = "GET",
                ["statusCode"] = 504,
                ["processTimespan"] = 3100,
                ["outcome"] = "response",
                ["attempt"] = 1,
                ["clientOrgId"] = "11111111-0000-4000-8000-0000000000c1",
                ["serverOrgId"] = "5a17c312-66de-4249-a161-e8939fa6b129",
                ["additionalInfo"] = new JsonObject { ["consentId"] = "urn:consent:1", ["errorCodes"] = new JsonArray(erro) },
                ["documentHashPrefixo"] = "abcd1234",
            }),
            ["ocorrencias"] = new JsonArray(new JsonObject
            {
                ["id"] = "11111111-0000-4000-8000-000000000001",
                ["validacao"] = validacao,
                ["estado"] = "ABERTA",
                ["organizacao"] = "5a17c312-66de-4249-a161-e8939fa6b129",
            }),
        });

    [Given("que o Validador MQD validou a chamada {string} como {string}")]
    public void DadoAValidacao(string fapi, string resultado) =>
        c.Modulos.RespostasDoMqd[$"/api/v1/validacoes/{fapi}"] = new JsonObject
        {
            ["fapiInteractionId"] = fapi,
            ["resultado"] = resultado,
            ["motivo"] = null,
            ["regua"] = new JsonObject { ["reguaId"] = "r1", ["commitSpecs"] = "abc", ["schemaHash"] = "h", ["versaoSpec"] = "2.0.0" },
            ["erros"] = new JsonArray(),
        };

    [Given("que o Validador PCM não conhece a chamada {string}")]
    public void DadoDesconhecida(string fapi) =>
        c.Modulos.RespostasDoPcm[$"/api/v1/chamadas/{fapi}"] = (HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 });

    [Given("que o Validador PCM tem as metas na versão {string}")]
    public void DadoAsMetas(string versao)
    {
        c.Modulos.RespostasDoPcm["/api/v1/metas"] = (HttpStatusCode.OK, Metas());
        c.Modulos.VersaoDoPcm = $"\"{versao}\"";
    }

    [Given("que o Validador PCM recusa a meta de {string} por ser mais frouxa que a oficial")]
    public void DadoRecusa(string indicador) =>
        c.Modulos.RespostasDoPcm["PUT /api/v1/metas"] = (HttpStatusCode.UnprocessableEntity, new JsonObject
        {
            ["title"] = "Confira as metas",
            ["status"] = 422,
            ["errors"] = new JsonArray(new JsonObject { ["campo"] = indicador, ["mensagem"] = "não pode ser mais frouxa que a oficial" }),
        });

    [When("Igor abre os indicadores do dia {string}")]
    public Task QuandoAbre(string dia)
    {
        ComoIgor();
        return c.Pedir(HttpMethod.Get, $"/v1/pcm/indicadores?dia={dia}");
    }

    [When("Igor investiga a chamada {string}")]
    public Task QuandoInvestiga(string fapi)
    {
        ComoIgor();
        return c.Pedir(HttpMethod.Get, $"/v1/engenharia/chamadas/{fapi}");
    }

    [When("Igor muda a meta interna de {string} para {string} na versão {string} com o motivo {string}")]
    public Task QuandoMuda(string indicador, string valor, string versao, string motivo)
    {
        ComoIgor();
        _motivo = motivo;
        var corpo = new JsonObject
        {
            ["valor"] = new JsonObject
            {
                ["itens"] = new JsonArray(new JsonObject { ["indicador"] = indicador, ["metaInterna"] = double.Parse(valor, CultureInfo.InvariantCulture) }),
            },
        };
        return c.Pedir(HttpMethod.Put, "/v1/configuracao/itens/pcm.metas", corpo,
            new Dictionary<string, string> { ["If-Match"] = $"\"{versao}\"", ["X-Motivo"] = Uri.EscapeDataString(motivo) });
    }

    [Then("ele deve ver o indicador {string} do {string} em {string}")]
    public void EntaoVeOIndicador(string indicador, string nome, string cor)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var item = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal((indicador, nome, cor, "medicao-da-instituicao"),
            (item["indicador"]!.GetValue<string>(), item["organizacaoNome"]!.GetValue<string>(), item["cor"]!.GetValue<string>(), item["base"]!.GetValue<string>()));
    }

    [Then("ele deve ver a medição com o erro {string} e o consentimento")]
    public void EntaoVeAMedicao(string erro)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var medicao = Assert.Single(c.Corpo!["medicoes"]!.AsArray())!;
        Assert.Equal(erro, Assert.Single(medicao["errorCodes"]!.AsArray())!.GetValue<string>());
        Assert.Equal("urn:consent:1", medicao["consentId"]!.GetValue<string>());
        Assert.Null(medicao["documentHashPrefixo"]);
    }

    [Then("ele deve ver a ocorrência da {string} e o resultado {string} do MQD")]
    public void EntaoVeAOcorrencia(string validacao, string resultado)
    {
        var ocorrencia = Assert.Single(c.Corpo!["ocorrencias"]!.AsArray())!;
        Assert.Equal(validacao, ocorrencia["validacao"]!.GetValue<string>());
        Assert.Equal("11111111-0000-4000-8000-000000000001", ocorrencia["ocorrenciaId"]!.GetValue<string>());
        Assert.Equal(resultado, c.Corpo!["mqd"]!["resultado"]!.GetValue<string>());
        Assert.Equal("2.0.0", c.Corpo!["mqd"]!["regua"]!["versaoSpec"]!.GetValue<string>());
    }

    [Then("o item do lote deve vir vazio")]
    public void EntaoSemLote() => Assert.Null(c.Corpo!["itemDoLote"]);

    [Then("o Validador PCM deve receber as metas com o If-Match {string} e o motivo")]
    public void EntaoOPcmRecebeAsMetas(string versao)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var (cabecalhos, corpo) = c.Modulos.UltimaEscritaNoPcm!.Value;
        Assert.Equal($"\"{versao}\"", cabecalhos["If-Match"]);
        Assert.Equal(_motivo, Uri.UnescapeDataString(cabecalhos["X-Motivo"]));
        var item = Assert.Single(JsonNode.Parse(corpo!)!["itens"]!.AsArray())!;
        Assert.Equal(0.99, item["metaInterna"]!.GetValue<double>());
    }

    [Then("a auditoria deve registrar a mudança de {string}")]
    public async Task EntaoAuditado(string chave)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal((chave, "igor.teste", _motivo, "aplicada"),
            (registro["chave"].AsString, registro["usuario"].AsString, registro["motivo"].AsString, registro["resultado"].AsString));
    }
}
