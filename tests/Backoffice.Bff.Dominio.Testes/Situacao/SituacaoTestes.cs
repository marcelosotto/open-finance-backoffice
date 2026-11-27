using Backoffice.Bff.Dominio.Busca;
using Backoffice.Bff.Dominio.Situacao;

namespace Backoffice.Bff.Dominio.Testes.Situacao;

// T00, PR04, PR12, RN14, RN19, RN40: situação da plataforma.
public sealed class SituacaoTestes
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 27, 13, 42, 0, TimeSpan.Zero); // 10:42 em Brasília
    private static readonly string[] SemSaude = ["mqd", "pcm"];

    private static TransmissoraNaSaude Banco(string nome, Cor cor, int atraso = 0, string? org = null) =>
        new(org ?? "org-" + nome, nome, cor, atraso, 0, cor == Cor.Vermelho ? 2 : 0);

    private static SituacaoDaPlataforma Montar(SaudeDaColeta? coleta, bool? simulador = true, string[]? semSaude = null) =>
        MontadorDaSituacao.Montar(coleta, simulador, semSaude ?? SemSaude, Agora);

    private static BlocoDaSituacao Bloco(SituacaoDaPlataforma s, string codigo) => s.Blocos.Single(b => b.Codigo == codigo);

    [Fact]
    public void Tudo_verde_com_mqd_e_pcm_sem_informacao()
    {
        var s = Montar(new SaudeDaColeta(Cor.Verde, [Banco("Banco Alfa", Cor.Verde)], []));
        Assert.Equal(Cor.Verde, s.Cor);
        Assert.True(s.InformacaoFaltando);
        Assert.Equal("ST-21", s.Frase.Codigo);
        Assert.Equal(("ST-01", Cor.Verde), (Bloco(s, "coleta").Frase.Codigo, Bloco(s, "coleta").Cor));
        Assert.Equal("ST-06", Bloco(s, "simulador").Frase.Codigo);
        Assert.Equal(["Qualidade (MQD)", "Métricas (PCM)"], s.Blocos.Where(b => b.Cor == Cor.Cinza).Select(b => b.Nome));
        Assert.Equal("Ainda sem informação.", Bloco(s, "mqd").Frase.Texto);
        Assert.Equal("ST-10", s.Bancos.Single().Frase.Codigo);
        Assert.Equal("SD-01", s.OQueDizer.Codigo);
        Assert.Equal(Agora, s.AtualizadoEm);
    }

    [Fact]
    public void Tudo_verde_sem_nada_faltando()
    {
        var s = Montar(new SaudeDaColeta(Cor.Verde, [], []), semSaude: []);
        Assert.Equal("ST-20", s.Frase.Codigo);
        Assert.False(s.InformacaoFaltando);
    }

    [Fact]
    public void Banco_com_atraso()
    {
        var s = Montar(new SaudeDaColeta(Cor.Amarelo,
            [Banco("Banco Alfa", Cor.Verde), Banco("Banco Lento", Cor.Amarelo, 120)],
            [
                new AlertaAberto("amarelo", new DateTimeOffset(2026, 11, 27, 11, 15, 0, TimeSpan.Zero), "org-Banco Lento"),
                new AlertaAberto("amarelo", new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero), "org-Banco Alfa"),
                new AlertaAberto("informativo", new DateTimeOffset(2026, 11, 27, 8, 0, 0, TimeSpan.Zero), "org-Banco Lento"),
            ]));
        var coleta = Bloco(s, "coleta");
        Assert.Equal(Cor.Amarelo, coleta.Cor);
        Assert.Equal("O Banco Lento está demorando para responder. Os dados dele chegam com até 2 horas de atraso.", coleta.Frase.Texto);
        Assert.Equal("desde 08:15", coleta.Desde);
        Assert.Equal(["Banco Lento", "Banco Alfa"], s.Bancos.Select(b => b.Banco));
        Assert.Equal("Os dados chegam com atraso.", s.Bancos[0].Frase.Texto);
        Assert.Equal("ST-22", s.Frase.Codigo);
        Assert.Equal("Os dados do Banco Lento podem demorar algumas horas para aparecer. Não é preciso fazer nada.", s.OQueDizer.Texto);
    }

    [Fact]
    public void Banco_com_instabilidade_e_mais_um_banco()
    {
        var s = Montar(new SaudeDaColeta(Cor.Amarelo, [Banco("Banco Alfa", Cor.Amarelo, 5), Banco("Banco Beta", Cor.Amarelo, 3)], []));
        Assert.Equal("ST-03", Bloco(s, "coleta").Frase.Codigo);
        Assert.Null(Bloco(s, "coleta").Desde);
        Assert.Equal("ST-12", s.Bancos[0].Frase.Codigo);
        Assert.Equal("SD-03", s.OQueDizer.Codigo);
        Assert.EndsWith("Vimos também algo em mais 1 banco.", s.OQueDizer.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Coleta_parada_num_banco_e_mais_bancos()
    {
        var s = Montar(new SaudeDaColeta(Cor.Vermelho,
            [Banco("Banco Beta", Cor.Vermelho), Banco("Banco Lento", Cor.Amarelo, 20), Banco("Banco Gama", Cor.Amarelo, 1)],
            [new AlertaAberto("vermelho", new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero), "org-Banco Beta")]));
        Assert.Equal(Cor.Vermelho, s.Cor);
        Assert.Equal("ST-23", s.Frase.Codigo);
        Assert.Equal("ST-04", Bloco(s, "coleta").Frase.Codigo);
        Assert.Equal("desde 25/11 às 09:00", Bloco(s, "coleta").Desde);
        Assert.Equal("Paramos de buscar alguns dados deste banco.", s.Bancos[0].Frase.Texto);
        Assert.Equal("SD-04", s.OQueDizer.Codigo);
        Assert.EndsWith("Vimos também algo em mais 2 bancos.", s.OQueDizer.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Coleta_com_problema_sem_banco_apontado()
    {
        var s = Montar(new SaudeDaColeta(Cor.Amarelo, [Banco("Banco Alfa", Cor.Verde)],
            [new AlertaAberto("amarelo", new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero), null)]));
        Assert.Equal("ST-05", Bloco(s, "coleta").Frase.Codigo);
        Assert.Equal("desde 09:00", Bloco(s, "coleta").Desde);
        Assert.Equal("SD-01", s.OQueDizer.Codigo);
    }

    [Fact]
    public void Coletor_fora_do_ar_nao_derruba_a_tela()
    {
        var s = Montar(null);
        Assert.Equal(Cor.Cinza, Bloco(s, "coleta").Cor);
        Assert.Equal("Não conseguimos saber agora como está esta parte. Tente de novo em alguns minutos.", Bloco(s, "coleta").Frase.Texto);
        Assert.Equal(Cor.Verde, Bloco(s, "simulador").Cor);
        Assert.Empty(s.Bancos);
        Assert.Equal("SD-05", s.OQueDizer.Codigo);
        Assert.Equal("ST-21", s.Frase.Codigo);
    }

    [Fact]
    public void Tudo_cinza()
    {
        var s = Montar(new SaudeDaColeta(Cor.Cinza, [Banco("Banco Alfa", Cor.Cinza)], []), simulador: null);
        Assert.Equal(Cor.Cinza, s.Cor);
        Assert.Equal("ST-24", s.Frase.Codigo);
        Assert.Equal("ST-09", s.Bancos.Single().Frase.Codigo);
        Assert.DoesNotContain(s.Blocos, b => b.Codigo == "simulador");
    }

    [Fact]
    public void Simulador_que_nao_responde_fica_vermelho()
    {
        var s = Montar(new SaudeDaColeta(Cor.Verde, [], []), simulador: false);
        Assert.Equal(("ST-07", Cor.Vermelho), (Bloco(s, "simulador").Frase.Codigo, Bloco(s, "simulador").Cor));
        Assert.Equal(Cor.Vermelho, s.Cor);
    }

    [Fact]
    public void Resumo_para_copiar()
    {
        var s = Montar(new SaudeDaColeta(Cor.Amarelo, [Banco("Banco Lento", Cor.Amarelo, 45)],
            [new AlertaAberto("vermelho", new DateTimeOffset(2026, 11, 27, 11, 15, 0, TimeSpan.Zero), "org-Banco Lento")]));
        var linhas = s.ResumoParaCopiar.Split('\n');
        Assert.Equal("Situação da plataforma em 27/11 às 10:42 (horário de Brasília)", linhas[0]);
        Assert.Equal("Geral: Atenção. Parte dos dados de outros bancos está chegando com atraso.", linhas[1]);
        Assert.Equal("Coleta: Atenção. O Banco Lento está demorando para responder. Os dados dele chegam com até 45 minutos de atraso. (desde 08:15)", linhas[2]);
        Assert.Equal("Simulador: Tudo certo. Os bancos simulados estão respondendo.", linhas[3]);
        Assert.Equal("Qualidade (MQD): Sem informação. Ainda sem informação.", linhas[4]);
        Assert.Equal("Banco Lento: Atenção. Os dados chegam com atraso.", linhas[^1]);
    }

    [Theory]
    [InlineData(1, "1 minuto")]
    [InlineData(40, "40 minutos")]
    [InlineData(60, "1 hora")]
    [InlineData(61, "2 horas")]
    [InlineData(120, "2 horas")]
    public void Atraso_por_extenso(int minutos, string texto) => Assert.Equal(texto, CatalogoDaSituacao.Atraso(minutos));

    [Fact]
    public void Palavras_do_semaforo()
    {
        Assert.Equal("Tudo certo", CatalogoDaSituacao.Palavra(Cor.Verde));
        Assert.Equal("Problema", CatalogoDaSituacao.Palavra(Cor.Vermelho));
        Assert.Equal("Sem informação", CatalogoDaSituacao.Palavra(Cor.Cinza));
    }

    [Fact]
    public void Recusa_nulo() =>
        Assert.Throws<ArgumentNullException>(() => MontadorDaSituacao.Montar(null, null, null!, Agora));
}
