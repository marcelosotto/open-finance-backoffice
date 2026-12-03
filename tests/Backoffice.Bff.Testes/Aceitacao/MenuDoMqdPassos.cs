using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de menu-do-mqd.feature (T10 a T16; spec 009).</summary>
[Binding]
public sealed class MenuDoMqdPassos(ContextoDaBusca c)
{
    private static readonly byte[] Arquivo = Encoding.UTF8.GetBytes("mes,family,ic,ir,fc,iqf,ia,iqd\n2026-11,accounts,0.962,1,1,0.962,0.4,0.962\n");

    private string _motivo = "";

    [Given("que o Validador MQD tem a prévia de {string} com IQD {double} e IC de {string} igual a {double}")]
    public void DadoAPrevia(string mes, double iqd, string familia, double ic) =>
        c.Modulos.RespostasDoMqd["/api/v1/indicadores/previa-iqd"] = new JsonObject
        {
            ["mes"] = mes,
            ["iqd"] = iqd,
            ["classificacao"] = "CONFORME",
            ["riscoDeDesconformidade"] = false,
            ["avisos"] = new JsonArray(),
            ["familias"] = new JsonArray(new JsonObject { ["family"] = familia, ["ic"] = ic, ["fcNaoInformado"] = true, ["campoQueNaoEstaNoContrato"] = 1 }),
        };

    [Given("que o Validador MQD tem a transmissora {string} com IC {double} no mês")]
    public void DadoAInstituicao(string organisationId, double ic) =>
        c.Modulos.RespostasDoMqd["/api/v1/instituicoes"] = new JsonObject
        {
            ["itens"] = new JsonArray(new JsonObject
            {
                ["periodo"] = "2026-12-01T00:00:00.000Z",
                ["role"] = "CLIENT",
                ["contraparte"] = organisationId,
                ["ic"] = ic,
                ["semaforo"] = "vermelho",
                ["amostraInsuficiente"] = false,
            }),
        };

    [Given("que a transmissora {string} está cadastrada no Coletor como {string}")]
    public void DadoCadastrada(string organisationId, string nome) =>
        c.Modulos.TransmissorasDoColetor[organisationId] = (new JsonObject { ["organisationId"] = organisationId, ["nome"] = nome, ["ativa"] = true }, 1);

    [Given("que o Validador MQD tem o erro {string} de {string} em {string} com {int} interações às {int}h")]
    public void DadoOErro(string chave, string tipo, string campo, int interacoes, int hora) =>
        c.Modulos.RespostasDoMqd[$"/api/v1/erros/{chave}"] = new JsonObject
        {
            ["chave"] = chave,
            ["role"] = "CLIENT",
            ["contraparte"] = "5a17c312-66de-4249-a161-e8939fa6b129",
            ["campo"] = campo,
            ["tipoOficial"] = tipo,
            ["origemRegra"] = "schema",
            ["valorMascarado"] = "1***5",
            ["interacoesPorHora"] = new JsonArray(new JsonObject
            {
                ["hora"] = $"2026-12-03T{hora:D2}:00:00.000Z",
                ["fapiInteractionIds"] = new JsonArray([.. Enumerable.Range(0, interacoes).Select(_ => (JsonNode)Guid.NewGuid().ToString())]),
            }),
        };

    [Given("que o Validador MQD tem o alerta {string} aberto na versão {string}")]
    public void DadoOAlerta(string alertaId, string versao) =>
        c.Modulos.AlertasDoMqd[alertaId] = (new JsonObject
        {
            ["alertaId"] = alertaId,
            ["gatilho"] = "A4",
            ["nivel"] = "informativo",
            ["estado"] = "aberto",
            ["role"] = "CLIENT",
            ["versao"] = Aspas(versao),
        }, Aspas(versao));

    [When("Igor abre a prévia do IQD de {string}")]
    public Task QuandoAbreAPrevia(string mes) => Igor(HttpMethod.Get, $"/v1/mqd/previa-iqd?mes={mes}");

    [When("Bruna, do Atendimento, abre a prévia do IQD de {string}")]
    public Task QuandoBrunaAbre(string mes)
    {
        c.Usuario = "bruna.teste";
        c.Perfil = "atendimento";
        return c.Pedir(HttpMethod.Get, $"/v1/mqd/previa-iqd?mes={mes}");
    }

    [When("Igor abre {string} de {string}")]
    public Task QuandoAbreInstituicoes(string tela, string mes)
    {
        Assert.Equal("Outras instituições", tela);
        return Igor(HttpMethod.Get, $"/v1/mqd/instituicoes?mes={mes}");
    }

    [When("Igor abre o erro {string}")]
    public Task QuandoAbreOErro(string chave) => Igor(HttpMethod.Get, $"/v1/mqd/erros/{chave}");

    [When("Igor reconhece o alerta {string} na versão {string} com o motivo {string}")]
    public Task QuandoReconhece(string alertaId, string versao, string motivo) => Reconhecer(alertaId, Aspas(versao), motivo);

    [When("Igor reconhece o alerta {string} sem a versão, com o motivo {string}")]
    public Task QuandoReconheceSemVersao(string alertaId, string motivo) => Reconhecer(alertaId, null, motivo);

    [When("Igor reconhece o alerta {string} na versão {string} com um motivo que não é UTF-8")]
    public Task QuandoReconheceComMotivoInvalido(string alertaId, string versao)
    {
        // "confer" + 0xEA + "ncia do alerta": o acento em Latin-1, fora do UTF-8.
        byte[] corpo = [.. Encoding.ASCII.GetBytes("{\"motivo\":\"confer"), 0xEA, .. Encoding.ASCII.GetBytes("ncia do alerta\"}")];
        var conteudo = new ByteArrayContent(corpo);
        conteudo.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.PedirConteudo(HttpMethod.Post, $"/v1/mqd/alertas/{alertaId}/reconhecimento", conteudo, new Dictionary<string, string> { ["If-Match"] = Aspas(versao) });
    }

    [When("Igor envia o arquivo {string} do tipo {string} com o motivo {string}")]
    public Task QuandoEnvia(string nome, string tipo, string motivo)
    {
        _motivo = motivo;
        var parte = new ByteArrayContent(Arquivo);
        parte.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        var formulario = new MultipartFormDataContent { { new StringContent(tipo), "tipo" }, { new StringContent(motivo), "motivo" }, { parte, "arquivo", nome } };
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.PedirConteudo(HttpMethod.Post, "/v1/mqd/retornos-oficiais", formulario);
    }

    [When("Igor pede o reprocessamento de {string} a {string} com a régua {string} e o motivo {string}")]
    public Task QuandoPedeReprocessamento(string de, string ate, string reguaId, string motivo)
    {
        _motivo = motivo;
        return Igor(HttpMethod.Post, "/v1/mqd/reprocessamentos", new JsonObject
        {
            ["de"] = $"{de}T00:00:00.000Z",
            ["ate"] = $"{ate}T00:00:00.000Z",
            ["reguaId"] = reguaId,
            ["motivo"] = motivo,
        });
    }

    [Then("ele deve ver o IQD {double} classificado como {string}")]
    public void EntaoVeOIqd(double iqd, string classificacao)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal((iqd, classificacao), (c.Corpo!["iqd"]!.GetValue<double>(), c.Corpo["classificacao"]!.GetValue<string>()));
    }

    [Then("ele deve ver a família {string} com IC {double}")]
    public void EntaoVeAFamilia(string familia, double ic)
    {
        var item = Assert.Single(c.Corpo!["familias"]!.AsArray())!;
        Assert.Equal((familia, ic), (item["family"]!.GetValue<string>(), item["ic"]!.GetValue<double>()));
        Assert.Null(item["campoQueNaoEstaNoContrato"]);
    }

    [Then("ele deve ver o {string} com IC {double} no papel {string}")]
    public void EntaoVeAInstituicao(string nome, double ic, string role)
    {
        var item = Assert.Single(c.Corpo!["itens"]!.AsArray())!;
        Assert.Equal((nome, ic, role), (item["contraparteNome"]!.GetValue<string>(), item["ic"]!.GetValue<double>(), item["role"]!.GetValue<string>()));
        Assert.Contains(c.Modulos.Pedidos, p => p.Modulo == "mqd" && p.Url.EndsWith("/api/v1/instituicoes?role=CLIENT&mes=2026-12", StringComparison.Ordinal));
    }

    [Then("ele deve ver o campo {string} e o tipo {string}")]
    public void EntaoVeOErro(string campo, string tipo)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal((campo, tipo), (c.Corpo!["campo"]!.GetValue<string>(), c.Corpo["tipoOficial"]!.GetValue<string>()));
        Assert.Equal("1***5", c.Corpo["valorMascarado"]!.GetValue<string>());
    }

    [Then("ele deve ver {int} interações na hora das {int}h")]
    public void EntaoVeAsInteracoes(int interacoes, int hora)
    {
        var porHora = Assert.Single(c.Corpo!["interacoesPorHora"]!.AsArray())!;
        Assert.StartsWith($"2026-12-03T{hora:D2}", porHora["hora"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(interacoes, porHora["fapiInteractionIds"]!.AsArray().Count);
    }

    [Then("o Validador MQD deve receber o reconhecimento com o If-Match {string} e o motivo")]
    public void EntaoMqdRecebeReconhecimento(string versao)
    {
        var pedido = Assert.Single(EscritasNoMqd());
        Assert.Contains($"If-Match: {Aspas(versao)}", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains($"X-Motivo: {Uri.EscapeDataString(_motivo)}", pedido.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Usuario: igor.teste", pedido.Cabecalhos, StringComparison.Ordinal);
    }

    [Then("ele deve ver o alerta {string} como {string}")]
    public void EntaoVeOAlerta(string alertaId, string estado)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal((alertaId, estado), (c.Corpo!["alertaId"]!.GetValue<string>(), c.Corpo["estado"]!.GetValue<string>()));
    }

    [Then("a auditoria deve registrar o reconhecimento com o tipo {string}")]
    public Task EntaoAuditaReconhecimento(string tipo) => Auditado(tipo, "mqd.alertas.reconhecimento");

    [Then("a auditoria deve registrar a carga com o tipo {string}")]
    public Task EntaoAuditaCarga(string tipo) => Auditado(tipo, "mqd.retornos-oficiais");

    [Then("a auditoria deve registrar o reprocessamento com o tipo {string}")]
    public Task EntaoAuditaReprocessamento(string tipo) => Auditado(tipo, "mqd.reprocessamentos");

    [Then("ele deve receber {int}")]
    [Then("ela deve receber {int}")]
    public void EntaoRecebe(int status) => Assert.Equal(status, (int)c.Resposta!.StatusCode);

    [Then("nada deve chegar ao Validador MQD")]
    public void EntaoNadaNoMqd() => Assert.Empty(EscritasNoMqd());

    [Then("o Validador MQD deve receber o arquivo sem alteração e o motivo")]
    public void EntaoMqdRecebeArquivo()
    {
        var (tipo, nome, bytes) = Assert.Single(c.Modulos.ArquivosDoMqd);
        Assert.Equal(("iqd", "iqd-2026-11.csv"), (tipo, nome));
        Assert.Equal(Arquivo, bytes);
        Assert.Contains($"X-Motivo: {Uri.EscapeDataString(_motivo)}", Assert.Single(EscritasNoMqd()).Cabecalhos, StringComparison.Ordinal);
    }

    [Then("ele deve ver a carga registrada com o SHA-256 do arquivo")]
    public void EntaoVeACarga()
    {
        Assert.Equal(HttpStatusCode.Created, c.Resposta!.StatusCode);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Arquivo)), c.Corpo!["sha256"]!.GetValue<string>());
    }

    [Then("o Validador MQD deve receber o pedido com o motivo")]
    public void EntaoMqdRecebePedido()
    {
        var pedido = Assert.Single(EscritasNoMqd());
        Assert.Contains($"X-Motivo: {Uri.EscapeDataString(_motivo)}", pedido.Cabecalhos, StringComparison.Ordinal);
        var corpo = JsonNode.Parse(pedido.Corpo)!;
        Assert.Equal("7f736742", corpo["reguaId"]!.GetValue<string>());
        Assert.Null(corpo["motivo"]);
    }

    [Then("ele deve ver o reprocessamento {string}")]
    public void EntaoVeOReprocessamento(string estado)
    {
        Assert.Equal(HttpStatusCode.Accepted, c.Resposta!.StatusCode);
        Assert.Equal(estado, c.Corpo!["estado"]!.GetValue<string>());
    }

    private const string Dezembro = "de=2026-12-01T00%3A00%3A00.000Z&ate=2027-01-01T00%3A00%3A00.000Z";

    [Given("que o Validador MQD agrupa a conformidade do banco {string} por endpoint")]
    public void DadoAgrupada(string organisationId) =>
        c.Modulos.RespostasDoMqd["/api/v1/indicadores/conformidade"] = new JsonObject
        {
            ["itens"] = new JsonArray(new JsonObject { ["periodo"] = "2026-12-01T00:00:00.000Z", ["role"] = "CLIENT", ["contraparte"] = organisationId, ["endpoint"] = "/open-banking/accounts/v2/accounts", ["ic"] = 0.61 }),
            ["limiares"] = new JsonObject { ["verde"] = 0.99, ["amarelo"] = 0.95, ["oficial"] = 0.95, ["coberturaMinima"] = 0.8, ["validadasMinimas"] = 30 },
        };

    [Given("que o Validador MQD tem o corpo mascarado da interação {string}")]
    public void DadoOCorpo(string fapi) =>
        c.Modulos.RespostasDoMqd[$"/api/v1/respostas/{fapi}/corpo"] = new JsonObject
        {
            ["fapiInteractionId"] = fapi,
            ["role"] = "CLIENT",
            ["origem"] = "amostra",
            ["mascarado"] = true,
            ["destaques"] = new JsonArray("/data/0/creditDebitType"),
            ["corpo"] = new JsonObject { ["data"] = new JsonArray(new JsonObject { ["creditDebitType"] = "X" }) },
            ["disponivelAte"] = "2026-12-10T00:00:00.000Z",
        };

    [When("Igor abre a conformidade do banco {string} agrupada por {string} em dezembro")]
    public Task QuandoAbreAgrupada(string organisationId, string agrupar) =>
        Igor(HttpMethod.Get, $"/v1/mqd/conformidade?role=CLIENT&contraparte={organisationId}&agrupar={agrupar}&{Dezembro}");

    [When("Igor abre os erros do banco {string} em dezembro por impacto")]
    public Task QuandoAbreOsErrosDoBanco(string organisationId) =>
        Igor(HttpMethod.Get, $"/v1/mqd/erros?role=CLIENT&contraparte={organisationId}&ordem=impacto&{Dezembro}");

    [When("Igor abre as instituições de {string} a {string}")]
    public Task QuandoAbreAsInstituicoesNoPeriodo(string de, string ate) =>
        Igor(HttpMethod.Get, $"/v1/mqd/instituicoes?de={Uri.EscapeDataString(de)}&ate={Uri.EscapeDataString(ate)}");

    [When("Igor abre o erro {string} de {string} a {string}")]
    public Task QuandoAbreOErroNoPeriodo(string chave, string de, string ate) =>
        Igor(HttpMethod.Get, $"/v1/mqd/erros/{chave}?de={Uri.EscapeDataString(de)}&ate={Uri.EscapeDataString(ate)}");

    [When("Igor abre a conformidade por {string}")]
    public Task QuandoAbreAConformidadePor(string granularidade) => Igor(HttpMethod.Get, $"/v1/mqd/conformidade?granularidade={granularidade}");

    [Then("nenhuma consulta deve chegar ao Validador MQD")]
    public void EntaoNenhumaConsulta() => Assert.DoesNotContain(c.Modulos.Pedidos, p => p.Modulo == "mqd");

    [When("Igor abre os alertas abertos do banco {string}")]
    public Task QuandoAbreOsAlertasDoBanco(string organisationId) => Igor(HttpMethod.Get, $"/v1/mqd/alertas?estado=aberto&contraparte={organisationId}");

    [When("Igor abre o corpo da interação {string} no papel {string}")]
    public Task QuandoAbreOCorpo(string fapi, string role) => Igor(HttpMethod.Get, $"/v1/engenharia/chamadas/{fapi}/corpo?role={role}");

    [Then("o Validador MQD deve receber {string} e {string}")]
    public void EntaoMqdRecebeOsFiltros(string a, string b)
    {
        var url = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "mqd").Url;
        Assert.Contains(a, url, StringComparison.Ordinal);
        Assert.Contains(b, url, StringComparison.Ordinal);
    }

    [Then("ele deve ver o limiar oficial {double} e o amarelo {double}")]
    public void EntaoVeOsLimiares(double oficial, double amarelo)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal((oficial, amarelo), (c.Corpo!["limiares"]!["oficial"]!.GetValue<double>(), c.Corpo["limiares"]!["amarelo"]!.GetValue<double>()));
        Assert.Equal("/open-banking/accounts/v2/accounts", c.Corpo["itens"]![0]!["endpoint"]!.GetValue<string>());
    }

    [Then("o Validador MQD deve receber {string}, {string} e o período de dezembro")]
    public void EntaoMqdRecebeOsErros(string ordem, string contraparte)
    {
        var url = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "mqd").Url;
        Assert.Contains(ordem, url, StringComparison.Ordinal);
        Assert.Contains(contraparte, url, StringComparison.Ordinal);
        Assert.Contains("de=2026-12-01T00%3A00%3A00.000Z", url, StringComparison.Ordinal);
        Assert.Contains("ate=2027-01-01T00%3A00%3A00.000Z", url, StringComparison.Ordinal);
    }

    [Then("o Validador MQD deve receber {string} nos alertas")]
    public void EntaoMqdRecebeAContraparte(string contraparte) =>
        Assert.Contains(contraparte, Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "mqd").Url, StringComparison.Ordinal);

    [Then("ele deve ver o corpo mascarado com o caminho em destaque {string}")]
    public void EntaoVeOCorpo(string caminho)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(caminho, c.Corpo!["destaques"]![0]!.GetValue<string>());
        Assert.Equal("X", c.Corpo["corpo"]!["data"]![0]!["creditDebitType"]!.GetValue<string>());
        Assert.Equal("no-store", c.Resposta.Headers.CacheControl!.ToString());
        Assert.Contains("role=CLIENT", Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "mqd").Url, StringComparison.Ordinal);
    }

    private Task Reconhecer(string alertaId, string? versao, string motivo)
    {
        _motivo = motivo;
        var cabecalhos = versao is null ? null : new Dictionary<string, string> { ["If-Match"] = versao };
        return Igor(HttpMethod.Post, $"/v1/mqd/alertas/{alertaId}/reconhecimento", new JsonObject { ["motivo"] = motivo }, cabecalhos);
    }

    private Task Igor(HttpMethod metodo, string caminho, JsonObject? corpo = null, Dictionary<string, string>? cabecalhos = null)
    {
        c.Usuario = "igor.teste";
        c.Perfil = "engenharia";
        return c.Pedir(metodo, caminho, corpo, cabecalhos);
    }

    private async Task Auditado(string tipo, string chave)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal((tipo, chave, "igor.teste", _motivo, "aplicada"),
            (registro["tipo"].AsString, registro["chave"].AsString, registro["usuario"].AsString, registro["motivo"].AsString, registro["resultado"].AsString));
    }

    private List<Infra.PedidoAoModulo> EscritasNoMqd() => [.. c.Modulos.Pedidos.Where(p => p.Modulo == "mqd" && p.Metodo == "POST")];

    private static string Aspas(string versao) => $"\"{versao}\"";
}
