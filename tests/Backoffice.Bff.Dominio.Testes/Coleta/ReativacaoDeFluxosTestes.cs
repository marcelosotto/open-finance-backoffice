using Backoffice.Bff.Dominio.Coleta;

namespace Backoffice.Bff.Dominio.Testes.Coleta;

// RN47, C-06, T31: reativação de fluxos.
public sealed class ReativacaoDeFluxosTestes
{
    [Theory]
    [InlineData("reativado", "reativado")]
    [InlineData("nao_reativavel", "nao_estava_parado")]
    [InlineData("consentimento_revogado", "consentimento_sem_validade")]
    [InlineData("consentimento_nao_autorizado", "consentimento_sem_validade")]
    [InlineData("sem_resposta", "sem_resposta")]
    [InlineData("nao_encontrado", "nao_encontrado")]
    [InlineData(null, "nao_encontrado")]
    public void Traduz_o_resultado_do_Coletor(string? doColetor, string naTela) =>
        Assert.Equal(naTela, ReativacaoDeFluxos.Traduzir(doColetor));

    [Fact]
    public void Pedido_valido() => Assert.Empty(ReativacaoDeFluxos.Conferir(["f1", "f2"], "banco confirmou a correção"));

    [Fact]
    public void Pedido_sem_fluxo_e_sem_motivo()
    {
        Assert.Equal(["fluxoIds", "motivo"], ReativacaoDeFluxos.Conferir(null, null).Select(e => e.Campo));
        Assert.Equal(["fluxoIds"], ReativacaoDeFluxos.Conferir([], "banco confirmou a correção").Select(e => e.Campo));
        Assert.Equal(["fluxoIds"], ReativacaoDeFluxos.Conferir(["f1", " "], "banco confirmou a correção").Select(e => e.Campo));
        Assert.Equal(["fluxoIds"], ReativacaoDeFluxos.Conferir([.. Enumerable.Range(0, 501).Select(i => $"f{i}")], "banco confirmou a correção").Select(e => e.Campo));
        Assert.Equal("Escreva o motivo da mudança", ReativacaoDeFluxos.Conferir(["f1"], "curto").Single().Mensagem);
    }
}
