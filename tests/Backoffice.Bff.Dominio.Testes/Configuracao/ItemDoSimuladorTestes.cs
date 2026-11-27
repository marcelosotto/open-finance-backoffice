using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Testes.Configuracao;

// RN31, RN35, RN40: item do banco simulado.
public sealed class ItemDoSimuladorTestes
{
    private static readonly BancoSimulado Lento = new("Banco Lento", "lento", "ativa", ["b", "a"]);

    [Theory]
    [InlineData("simulador.instituicoes.banco-lento", "banco-lento")]
    [InlineData("simulador.instituicoes.Banco", null)]
    [InlineData("simulador.instituicoes.", null)]
    [InlineData("coletor.cota", null)]
    [InlineData(null, null)]
    public void Endereco_da_chave(string? chave, string? endereco) => Assert.Equal(endereco, ItemDoSimulador.Endereco(chave));

    [Fact]
    public void Versao_muda_com_o_valor_e_nao_com_a_ordem_das_anomalias()
    {
        var versao = ItemDoSimulador.Versao(Lento);
        Assert.Matches("^\"[0-9a-f]{16}\"$", versao);
        Assert.Equal(versao, ItemDoSimulador.Versao(Lento with { AnomaliasLigadas = ["a", "b"] }));
        Assert.NotEqual(versao, ItemDoSimulador.Versao(Lento with { Perfil = "instavel" }));
        Assert.Throws<ArgumentNullException>(() => ItemDoSimulador.Versao(null!));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("curto", false)]
    [InlineData("   espaços   ", false)]
    [InlineData("teste de instabilidade", true)]
    public void Motivo(string? motivo, bool serve) =>
        Assert.Equal(serve, ItemDoSimulador.ConferirMotivo(motivo) is null);

    [Fact]
    public void Motivo_longo_demais() =>
        Assert.Equal("Escreva o motivo da mudança", ItemDoSimulador.ConferirMotivo(new string('m', 1001)));

    [Fact]
    public void Planeja_so_o_que_mudou()
    {
        var plano = ItemDoSimulador.Planejar(Lento, new MudancaDoBanco("instavel", ["a", "c", "c"]));
        Assert.Equal("instavel", plano.NovoPerfil);
        Assert.Equal(["c"], plano.Ligar);
        Assert.Equal(["b"], plano.Desligar);
        Assert.False(plano.Vazio);
    }

    [Fact]
    public void Sem_mudanca_o_plano_e_vazio()
    {
        Assert.True(ItemDoSimulador.Planejar(Lento, new MudancaDoBanco("lento", null)).Vazio);
        Assert.True(ItemDoSimulador.Planejar(Lento, new MudancaDoBanco(null, ["a", "b"])).Vazio);
        Assert.False(ItemDoSimulador.Planejar(Lento, new MudancaDoBanco(null, ["a", "b", "c"])).Vazio);
        Assert.False(ItemDoSimulador.Planejar(Lento, new MudancaDoBanco(null, ["a"])).Vazio);
        Assert.Throws<ArgumentNullException>(() => ItemDoSimulador.Planejar(null!, new MudancaDoBanco(null, null)));
        Assert.Throws<ArgumentNullException>(() => ItemDoSimulador.Planejar(Lento, null!));
    }
}
