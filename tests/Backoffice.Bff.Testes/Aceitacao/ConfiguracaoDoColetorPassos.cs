using System.Net;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de configuracao-do-coletor.feature (T32, T33; spec 005).</summary>
[Binding]
public sealed class ConfiguracaoDoColetorPassos(ContextoDaBusca c)
{
    private const string Itens = "/v1/configuracao/itens/";
    private const string Alfa = "5a17c312-66de-4249-a161-e8939fa6b129";
    private const string Novo = "0b1c2d3e-4f50-4617-8899-aabbccddeeff";
    private string? _versaoLida;
    private int _escritasAntes;

    [Given("que o Coletor tem a cota com teto de {int}% e parada de {int}%")]
    public void DadoACota(int teto, int parada) =>
        c.Modulos.SecoesDoColetor["cota"] = (new JsonObject { ["tetoDaColetaPct"] = teto, ["paradaPeloTotalPct"] = parada }, 1);

    [Given("que o Coletor tem a transmissora {string} ativa")]
    public void DadoATransmissora(string nome)
    {
        c.Modulos.TransmissorasDoColetor[Alfa] = (new JsonObject { ["organisationId"] = Alfa, ["nome"] = nome, ["ativa"] = true }, 1);
        foreach (var secao in new[] { "filtro-mqd", "fluxos", "semaforo", "coleta", "destinos-de-alerta" })
        {
            c.Modulos.SecoesDoColetor[secao] = (new JsonObject(), 1);
        }
    }

    [Given("que alguém mudou a cota no Coletor depois da leitura")]
    public async Task DadoQueAlguemMudou()
    {
        await Abrir("caio.teste", "configuracao", "coletor.cota");
        _versaoLida = c.Resposta!.Headers.ETag!.Tag;
        var (valor, versao) = c.Modulos.SecoesDoColetor["cota"];
        c.Modulos.SecoesDoColetor["cota"] = (valor, versao + 1);
    }

    [Given("que o Coletor recusa a cota com {string}")]
    public void DadoQueORecusa(string mensagem) => c.Modulos.RecusaDoColetor = mensagem;

    [When("{string} com o perfil {string} abre o item {string}")]
    public Task Abrir(string usuario, string perfil, string chave)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, Itens + chave);
    }

    [When("{string} com o perfil {string} muda o teto da cota para {int}% com o motivo {string}")]
    public Task QuandoMudaOTeto(string usuario, string perfil, int teto, string motivo) =>
        Mudar(usuario, perfil, "coletor.cota", Cota(teto), motivo);

    [When("{string} com o perfil {string} muda o teto da cota para {int}% sem motivo")]
    public Task QuandoMudaSemMotivo(string usuario, string perfil, int teto) =>
        Mudar(usuario, perfil, "coletor.cota", Cota(teto), null);

    [When("{string} salva o teto de {int}% com a versão lida e o motivo {string}")]
    public Task QuandoSalva(string usuario, int teto, string motivo) =>
        Enviar(usuario, "configuracao", HttpMethod.Put, Itens + "coletor.cota", Cota(teto), motivo, _versaoLida);

    [When("{string} com o perfil {string} inativa a transmissora {string} com o motivo {string}")]
    public Task QuandoInativa(string usuario, string perfil, string nome, string motivo)
    {
        Assert.Equal("Banco Alfa", nome);
        return Mudar(usuario, perfil, "coletor.transmissoras." + Alfa, new JsonObject { ["ativa"] = false }, motivo);
    }

    [When("{string} com o perfil {string} cadastra a transmissora {string} com o motivo {string}")]
    public Task QuandoCadastra(string usuario, string perfil, string nome, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Post, "/v1/configuracao/colecoes/coletor.transmissoras",
            new JsonObject { ["organisationId"] = Novo, ["nome"] = nome }, motivo, null);

    [When("{string} com o perfil {string} cadastra de novo a transmissora {string} com o motivo {string}")]
    public Task QuandoCadastraDeNovo(string usuario, string perfil, string nome, string motivo) =>
        Enviar(usuario, perfil, HttpMethod.Post, "/v1/configuracao/colecoes/coletor.transmissoras",
            new JsonObject { ["organisationId"] = Alfa, ["nome"] = nome }, motivo, null);

    [When("{string} com o perfil {string} apaga a transmissora {string} com o motivo {string}")]
    public Task QuandoApaga(string usuario, string perfil, string nome, string motivo)
    {
        Assert.Equal("Banco Alfa", nome);
        return Enviar(usuario, perfil, HttpMethod.Delete, Itens + "coletor.transmissoras." + Alfa, null, motivo, null);
    }

    [When("{string} com o perfil {string} lista os itens do Coletor")]
    public Task QuandoLista(string usuario, string perfil)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Pedir(HttpMethod.Get, "/v1/configuracao/itens?modulo=coletor");
    }

    private static JsonObject Cota(int teto) => new() { ["tetoDaColetaPct"] = teto, ["paradaPeloTotalPct"] = 70 };

    private async Task Mudar(string usuario, string perfil, string chave, JsonObject valor, string? motivo)
    {
        // Como a tela: lê o item (com a versão do Coletor) e manda a mudança com If-Match (RN31).
        await Abrir(usuario, "configuracao", chave);
        _versaoLida = c.Resposta!.Headers.ETag!.Tag;
        await Enviar(usuario, perfil, HttpMethod.Put, Itens + chave, valor, motivo, _versaoLida);
    }

    private Task Enviar(string usuario, string perfil, HttpMethod metodo, string caminho, JsonObject? valor, string? motivo, string? versao)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        _escritasAntes = Escritas();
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

    private int Escritas() => c.Modulos.Pedidos.Count(p => p.Modulo == "coletor" && p.Metodo != "GET");

    [Then("ele deve ver o teto de {int}% com a versão do Coletor")]
    public void EntaoVeOTeto(int teto)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(teto, c.Corpo!["valor"]!["tetoDaColetaPct"]!.GetValue<int>());
        Assert.Equal("\"1\"", c.Corpo["versao"]!.GetValue<string>());
        Assert.Equal("Cota da coleta", c.Corpo["nome"]!.GetValue<string>());
        Assert.Equal("\"1\"", c.Resposta.Headers.ETag!.Tag);
    }

    [Then("o Coletor deve receber a mudança com a versão lida, {string} e o motivo")]
    public void EntaoOColetorRecebeu(string usuario)
    {
        var put = Assert.Single(c.Modulos.Pedidos, p => p.Modulo == "coletor" && p.Metodo == "PUT");
        Assert.Contains("If-Match: \"1\"", put.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains($"X-Usuario: {usuario}", put.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Perfil: configuracao", put.Cabecalhos, StringComparison.Ordinal);
        Assert.Contains("X-Motivo: mais%20folga%20para%20a%20coleta", put.Cabecalhos, StringComparison.Ordinal);
        Assert.Equal(25, c.Modulos.SecoesDoColetor["cota"].Valor["tetoDaColetaPct"]!.GetValue<int>());
    }

    [Then("a auditoria deve registrar a mudança de {string} com o motivo {string}")]
    public async Task EntaoAuditoria(string chave, string motivo)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(chave, registro["chave"].AsString);
        Assert.Equal("coletor", registro["modulo"].AsString);
        Assert.Equal(motivo, registro["motivo"].AsString);
        Assert.Equal("aplicada", registro["resultado"].AsString);
        Assert.Equal(20, registro["antes"]["tetoDaColetaPct"].ToInt32());
        Assert.Equal(25, registro["depois"]["tetoDaColetaPct"].ToInt32());
        Assert.Equal("\"1\"", registro["versaoAnterior"].AsString);
        Assert.Equal("\"2\"", registro["versaoNova"].AsString);
    }

    [Then("o item {string} deve mostrar a última mudança de {string}")]
    public async Task EntaoUltimaMudanca(string chave, string usuario)
    {
        await Abrir(usuario, "configuracao", chave);
        Assert.Equal(usuario, c.Corpo!["ultimaMudanca"]!["usuario"]!.GetValue<string>());
        Assert.Equal("\"2\"", c.Corpo["versao"]!.GetValue<string>());

        // O catálogo (a lista da T32) mostra a mesma última mudança.
        await QuandoLista(usuario, "configuracao");
        var item = c.Corpo!["itens"]!.AsArray().Single(i => i!["chave"]!.GetValue<string>() == chave)!;
        Assert.Equal(usuario, item["ultimaMudanca"]!["usuario"]!.GetValue<string>());
    }

    [Then("nada deve ser enviado ao Coletor")]
    public void EntaoNadaEnviado() => Assert.Equal(_escritasAntes, Escritas());

    [Then("a resposta deve trazer a mensagem do Coletor")]
    public void EntaoMensagemDoColetor()
    {
        Assert.Contains("parada pelo total", c.Corpo!["detail"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal("valor.tetoDaColetaPct", c.Corpo["errors"]![0]!["campo"]!.GetValue<string>());
    }

    [Then("a auditoria deve registrar a tentativa em {string} como {string}")]
    public async Task EntaoTentativa(string chave, string resultado)
    {
        var registro = Assert.Single(await c.Banco.GetCollection<BsonDocument>("auditoria").Find(FilterDefinition<BsonDocument>.Empty).ToListAsync());
        Assert.Equal(chave, registro["chave"].AsString);
        Assert.Equal(resultado, registro["resultado"].AsString);
    }

    [Then("a transmissora deve ser criada")]
    public void EntaoCriada()
    {
        Assert.Equal(HttpStatusCode.Created, c.Resposta!.StatusCode);
        Assert.Equal("coletor.transmissoras." + Novo, c.Corpo!["chave"]!.GetValue<string>());
    }

    [Then("o Coletor deve ter a transmissora {string} ativa")]
    public void EntaoAtiva(string nome) => Assert.True(Transmissora(nome)["ativa"]!.GetValue<bool>());

    [Then("o Coletor deve ter a transmissora {string} inativa")]
    public void EntaoInativa(string nome) => Assert.False(Transmissora(nome)["ativa"]!.GetValue<bool>());

    private JsonObject Transmissora(string nome) =>
        c.Modulos.TransmissorasDoColetor.Values.Select(t => t.Valor).Single(t => t["nome"]!.GetValue<string>() == nome);

    [Then("ele deve ver as seis seções e a transmissora {string}")]
    public void EntaoVeOsItens(string nome)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var chaves = c.Corpo!["itens"]!.AsArray().Select(i => i!["chave"]!.GetValue<string>()).ToList();
        Assert.Equal(7, chaves.Count);
        Assert.Equal("coletor.cota", chaves[0]);
        Assert.Equal(nome, c.Corpo["itens"]![6]!["nome"]!.GetValue<string>());
    }
}
