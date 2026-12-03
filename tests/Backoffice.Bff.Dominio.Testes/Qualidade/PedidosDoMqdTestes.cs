using Backoffice.Bff.Dominio.Qualidade;

namespace Backoffice.Bff.Dominio.Testes.Qualidade;

public sealed class PedidosDoMqdTestes
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("2026-12", true)]
    [InlineData("2026-01", true)]
    [InlineData("2026-13", false)]
    [InlineData("2026-00", false)]
    [InlineData("2026-1", false)]
    [InlineData("dezembro", false)]
    public void Mes_em_ano_e_mes(string? mes, bool valido) => Assert.Equal(valido, PedidosDoMqd.MesValido(mes));

    [Theory]
    [InlineData(null, null, "")]
    [InlineData("", "", "")]
    [InlineData("2026-12-03T15:00:00.000Z", "2026-12-03T16:00:00.000Z", "")]
    [InlineData("2026-12-03T15:00:00.000Z", null, "ate")]
    [InlineData(null, "2026-12-03T16:00:00.000Z", "de")]
    [InlineData("ontem", "hoje", "de,ate")]
    [InlineData("2026-12-03T16:00:00.000Z", "2026-12-03T16:00:00.000Z", "ate")]
    [InlineData("2026-01-01T00:00:00.000Z", "2026-12-03T00:00:00.000Z", "ate")]
    public void Periodo_do_seletor(string? de, string? ate, string campos) =>
        Assert.Equal(campos, string.Join(',', PedidosDoMqd.ConferirPeriodo(de, ate).Select(e => e.Campo)));

    [Fact]
    public void Mensagens_do_periodo()
    {
        Assert.Equal("O fim do período precisa ser depois do início.", PedidosDoMqd.ConferirPeriodo("2026-12-03T16:00:00Z", "2026-12-03T15:00:00Z")[0].Mensagem);
        Assert.Equal("Escolha um período de até 90 dias.", PedidosDoMqd.ConferirPeriodo("2026-01-01T00:00:00Z", "2026-12-03T00:00:00Z")[0].Mensagem);
        Assert.True(PedidosDoMqd.FiltroValido("minuto", PedidosDoMqd.Granularidades));
    }

    [Fact]
    public void Filtro_vazio_ou_permitido()
    {
        Assert.True(PedidosDoMqd.FiltroValido(null, PedidosDoMqd.Roles));
        Assert.True(PedidosDoMqd.FiltroValido("SERVER", PedidosDoMqd.Roles));
        Assert.False(PedidosDoMqd.FiltroValido("server", PedidosDoMqd.Roles));
        Assert.Throws<ArgumentNullException>(() => PedidosDoMqd.FiltroValido("x", null!));
        Assert.True(PedidosDoMqd.FiltroValido("reaberto", PedidosDoMqd.EstadosDoErro));
        Assert.True(PedidosDoMqd.FiltroValido("reconhecido", PedidosDoMqd.EstadosDoAlerta));
        Assert.True(PedidosDoMqd.FiltroValido("vermelho", PedidosDoMqd.NiveisDoAlerta));
        Assert.False(PedidosDoMqd.FiltroValido("semana", PedidosDoMqd.Granularidades));
    }

    [Theory]
    [InlineData(null, "Escreva o motivo da mudança")]
    [InlineData("curto", "Escreva o motivo da mudança")]
    [InlineData("motivo de teste", null)]
    public void Motivo_de_10_a_500(string? motivo, string? erro) => Assert.Equal(erro, PedidosDoMqd.ConferirMotivo(motivo));

    [Fact]
    public void Motivo_acima_do_limite_do_mqd() =>
        Assert.Equal("Escreva o motivo em até 500 caracteres", PedidosDoMqd.ConferirMotivo(new string('a', 501)));

    [Fact]
    public void Retorno_confere_tipo_arquivo_e_motivo()
    {
        Assert.Empty(PedidosDoMqd.ConferirRetorno("iqd", 10, "retorno de novembro"));
        Assert.Equal(["tipo", "arquivo", "motivo"], PedidosDoMqd.ConferirRetorno("outro", 0, null).Select(e => e.Campo));
        Assert.Equal(["tipo", "arquivo"], PedidosDoMqd.ConferirRetorno(null, null, "retorno de novembro").Select(e => e.Campo));
        Assert.Equal("O arquivo passa de 5 MB.", Assert.Single(PedidosDoMqd.ConferirRetorno("tickets", PedidosDoMqd.ArquivoMaximoEmBytes + 1, "retorno da semana")).Mensagem);
    }

    [Fact]
    public void Reprocessamento_confere_periodo_regua_e_motivo()
    {
        Assert.Empty(PedidosDoMqd.ConferirReprocessamento(new("2026-12-01T00:00:00Z", "2026-12-02T00:00:00Z", "7f736742", "régua corrigida")));
        Assert.Equal(["de", "ate", "reguaId", "motivo"], PedidosDoMqd.ConferirReprocessamento(new(null, "x", " ", null)).Select(e => e.Campo));
        Assert.Equal("O fim do período precisa ser depois do início.",
            Assert.Single(PedidosDoMqd.ConferirReprocessamento(new("2026-12-02", "2026-12-01", "7f736742", "régua corrigida"))).Mensagem);
        Assert.Equal("reguaId", Assert.Single(PedidosDoMqd.ConferirReprocessamento(new("2026-12-01", "2026-12-02", new string('a', 65), "régua corrigida"))).Campo);
        Assert.Equal("de", Assert.Single(PedidosDoMqd.ConferirReprocessamento(new(null, "2026-12-02", "7f736742", "régua corrigida"))).Campo);
        Assert.Equal("arquivo", Assert.Single(PedidosDoMqd.ConferirRetorno("iqd", -1, "retorno de novembro")).Campo);
        Assert.Throws<ArgumentNullException>(() => PedidosDoMqd.ConferirReprocessamento(null!));
    }
}
