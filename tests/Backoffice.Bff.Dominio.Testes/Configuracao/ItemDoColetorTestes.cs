using System.Text.Json.Nodes;
using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Testes.Configuracao;

// RN31, RN38, T32, T33: itens do Coletor.
public sealed class ItemDoColetorTestes
{
    private static JsonObject Valor(string json) => JsonNode.Parse(json)!.AsObject();

    private static string[] Campos(IReadOnlyList<ErroDoValor> erros) => [.. erros.Select(e => e.Campo)];

    [Theory]
    [InlineData("coletor.cota", "cota")]
    [InlineData("coletor.destinos-de-alerta", "destinos-de-alerta")]
    [InlineData("coletor.retencao", null)]
    [InlineData("coletor.transmissoras", null)]
    [InlineData("simulador.instituicoes.banco-lento", null)]
    [InlineData(null, null)]
    public void Secao_da_chave(string? chave, string? secao) => Assert.Equal(secao, ItemDoColetor.Secao(chave));

    [Fact]
    public void Nome_da_secao()
    {
        Assert.Equal("Cota da coleta", ItemDoColetor.NomeDaSecao("cota"));
        Assert.Equal(6, ItemDoColetor.Secoes.Count);
    }

    [Theory]
    [InlineData("coletor.transmissoras.5A17C312-66DE-4249-A161-E8939FA6B129", "5a17c312-66de-4249-a161-e8939fa6b129")]
    [InlineData("coletor.transmissoras.nao-e-uuid", null)]
    [InlineData("coletor.cota", null)]
    [InlineData(null, null)]
    public void Transmissora_da_chave(string? chave, string? organisationId) =>
        Assert.Equal(organisationId, ItemDoColetor.Transmissora(chave));

    [Theory]
    [InlineData("cota", """{"tetoDaColetaPct":20,"paradaPeloTotalPct":70}""", new string[0])]
    [InlineData("cota", """{"tetoDaColetaPct":80,"paradaPeloTotalPct":70}""", new[] { "tetoDaColetaPct" })]
    [InlineData("cota", """{"tetoDaColetaPct":0,"paradaPeloTotalPct":"setenta"}""", new[] { "tetoDaColetaPct", "paradaPeloTotalPct" })]
    [InlineData("cota", """{"tetoDaColetaPct":20}""", new string[0])]
    [InlineData("semaforo", """{"vermelhoAtrasoMinutos":60,"amareloAtrasoMinutos":15,"amareloTaxaDeErroPct":5}""", new string[0])]
    [InlineData("semaforo", """{"vermelhoAtrasoMinutos":10,"amareloAtrasoMinutos":15,"amareloTaxaDeErroPct":101}""", new[] { "amareloTaxaDeErroPct", "amareloAtrasoMinutos" })]
    [InlineData("semaforo", """{"amareloAtrasoMinutos":15}""", new string[0])]
    [InlineData("coleta", """{"timeoutSegundos":15,"leaseSegundos":120,"tetoPorClaim":50,"fracaoDoTpm":0.9}""", new string[0])]
    [InlineData("coleta", """{"timeoutSegundos":16,"fracaoDoTpm":0}""", new[] { "timeoutSegundos", "fracaoDoTpm" })]
    [InlineData("filtro-mqd", """{"metodos":["GET"],"statusDe":200,"statusAte":299}""", new string[0])]
    [InlineData("filtro-mqd", """{"metodos":[],"statusDe":300,"statusAte":299}""", new[] { "statusDe", "metodos" })]
    [InlineData("filtro-mqd", """{"statusDe":300}""", new[] { "metodos" })]
    [InlineData("filtro-mqd", """{"metodos":["GET"]}""", new string[0])]
    [InlineData("semaforo", """{"amareloTaxaDeErroPct":5}""", new string[0])]
    [InlineData("coleta", """{}""", new string[0])]
    [InlineData("fluxos", """{"ligados":[{"familia":"contas","fluxo":"transacoes","periodicidade":"P1D"}]}""", new string[0])]
    [InlineData("fluxos", """{"ligados":[]}""", new[] { "ligados" })]
    [InlineData("fluxos", """{}""", new[] { "ligados" })]
    [InlineData("destinos-de-alerta", """{"vermelho":[]}""", new string[0])]
    public void Limites_da_secao(string secao, string json, string[] campos) =>
        Assert.Equal(campos, Campos(ItemDoColetor.Conferir(secao, Valor(json))));

    [Theory]
    [InlineData("""{"organisationId":"5a17c312-66de-4249-a161-e8939fa6b129","nome":"Banco Alfa","ativa":true}""", true, new string[0])]
    [InlineData("""{"organisationId":"curto","nome":"  ","ativa":"sim"}""", true, new[] { "organisationId", "nome", "ativa" })]
    [InlineData("""{"nome":"Banco Alfa"}""", true, new[] { "organisationId" })]
    [InlineData("""{"ativa":false}""", false, new string[0])]
    [InlineData("""{"nome":3}""", false, new[] { "nome" })]
    [InlineData("""{}""", false, new string[0])]
    [InlineData("""{"ativa":null}""", false, new[] { "ativa" })]
    public void Campos_da_transmissora(string json, bool nova, string[] campos) =>
        Assert.Equal(campos, Campos(ItemDoColetor.ConferirTransmissora(Valor(json), nova)));

    [Fact]
    public void Nome_longo_demais() =>
        Assert.Equal(["nome"], Campos(ItemDoColetor.ConferirTransmissora(new JsonObject { ["nome"] = new string('n', 121) }, nova: false)));

    [Fact]
    public void Sem_valor()
    {
        Assert.Throws<ArgumentNullException>(() => ItemDoColetor.Conferir("cota", null!));
        Assert.Throws<ArgumentNullException>(() => ItemDoColetor.ConferirTransmissora(null!, nova: true));
    }
}
