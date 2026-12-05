using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de ocorrencias-do-pcm.feature (T22; spec 015).</summary>
[Binding]
public sealed class OcorrenciasPassos(ContextoDaBusca c)
{
    private string _motivo = "";

    private static JsonObject Ocorrencia(string id, string validacao, string organizacao, string estado = "ABERTA") => new()
    {
        ["id"] = id,
        ["validacao"] = validacao,
        ["versao"] = 1,
        ["severidade"] = "critica",
        ["nivel"] = "vermelho",
        ["estado"] = estado,
        ["role"] = "CLIENT",
        ["organizacao"] = organizacao,
        ["endpoint"] = "/open-banking/accounts/v2/accounts",
        ["httpMethod"] = "GET",
        ["apiVersion"] = "v2",
        ["descricao"] = "P95 acima do SLA",
        ["dia"] = "2026-12-04",
        ["primeiroDia"] = "2026-12-04",
        ["dias"] = new JsonArray(new JsonObject { ["dia"] = "2026-12-04", ["contagem"] = 30 }),
        ["contagem"] = 30,
        ["evidencias"] = new JsonArray("6f1c2d3e-0000-4000-8000-000000000001"),
        ["alertas"] = new JsonArray(),
        ["abertaEm"] = "2026-12-04T11:00:00.000Z",
        ["atualizadaEm"] = "2026-12-04T11:00:00.000Z",
        ["campoQueNaoEstaNoContrato"] = 1,
    };

    [Given("que o Validador PCM tem a ocorrência {string} da {string} com a transmissora {string}")]
    public void DadoAOcorrencia(string id, string validacao, string organizacao) =>
        c.Modulos.RespostasDoPcm["/api/v1/ocorrencias"] = (HttpStatusCode.OK, new JsonObject { ["itens"] = new JsonArray(Ocorrencia(id, validacao, organizacao)) });

    [Given("que o Validador PCM aceita a mudança da ocorrência {string} para {string} na versão {string}")]
    public void DadoAceita(string id, string estado, string versao)
    {
        c.Modulos.RespostasDoPcm[$"/api/v1/ocorrencias/{id}/transicoes"] = (HttpStatusCode.OK, Ocorrencia(id, "VAL-65", "5a17c312-66de-4249-a161-e8939fa6b129", estado));
        c.Modulos.VersaoDoPcm = $"\"{versao}\"";
    }

    [Given("que o Validador PCM recusa a mudança da ocorrência {string} por estar fora da máquina de estados")]
    public void DadoRecusa(string id) =>
        c.Modulos.RespostasDoPcm[$"/api/v1/ocorrencias/{id}/transicoes"] = (HttpStatusCode.Conflict, new JsonObject { ["title"] = "De ACEITA não se vai a RESOLVIDA (RN72)", ["status"] = 409 });

    [When("Igor abre as ocorrências críticas")]
    public Task QuandoAbre()
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.Pedir(HttpMethod.Get, "/v1/pcm/ocorrencias?severidade=critica");
    }

    [When("Igor muda a ocorrência {string} para {string} na versão {string} com o motivo {string}")]
    public Task QuandoMuda(string id, string estado, string versao, string motivo)
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        _motivo = motivo;
        return c.Pedir(HttpMethod.Post, $"/v1/pcm/ocorrencias/{id}/transicoes", new JsonObject { ["para"] = estado, ["motivo"] = motivo },
            new Dictionary<string, string> { ["If-Match"] = $"\"{versao}\"" });
    }

    [Then("ele deve ver a ocorrência {string} do {string}")]
    public void EntaoVe(string id, string nome)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var item = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal(id, item["ocorrenciaId"]!.GetValue<string>());
        Assert.Equal(nome, item["organizacaoNome"]!.GetValue<string>());
        Assert.Equal(30, item["contagem"]!.GetValue<int>());
        Assert.Null(item["campoQueNaoEstaNoContrato"]);
    }

    [Then("o Validador PCM deve receber a mudança com o If-Match {string} e o motivo")]
    public void EntaoOPcmRecebeAMudanca(string versao)
    {
        var (cabecalhos, corpo) = c.Modulos.UltimaEscritaNoPcm!.Value;
        Assert.Equal($"\"{versao}\"", cabecalhos["If-Match"]);
        Assert.Equal(_motivo, Uri.UnescapeDataString(cabecalhos["X-Motivo"]));
        Assert.Equal("EM_TRATAMENTO", JsonNode.Parse(corpo!)!["para"]!.GetValue<string>());
    }

    [Then("ele deve receber a versão {string}")]
    public void EntaoVersao(string versao)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal($"\"{versao}\"", c.Resposta.Headers.ETag!.Tag);
        Assert.Equal("EM_TRATAMENTO", c.Corpo!["estado"]!.GetValue<string>());
    }

    [Then("a auditoria deve registrar a mudança de estado com o tipo {string}")]
    public async Task EntaoAuditado(string tipo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal((tipo, "pcm.ocorrencias.transicoes", "igor.teste", _motivo, "aplicada"),
            (registro["tipo"].AsString, registro["chave"].AsString, registro["usuario"].AsString, registro["motivo"].AsString, registro["resultado"].AsString));
    }

    [Then("nada deve chegar ao Validador PCM")]
    public void EntaoNadaNoPcm() => Assert.Null(c.Modulos.UltimaEscritaNoPcm);
}
