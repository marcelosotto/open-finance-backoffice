using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Dominio.Testes.Busca;

// RN10, RN13: conferência e máscara do critério.
public sealed class CriteriosTestes
{
    private const string Org = "4f1c2a9e-0b7d-4e55-9a1f-3c2b1d0e9f87";

    [Fact]
    public void Codigos_dos_tipos_vao_e_voltam()
    {
        foreach (var tipo in Enum.GetValues<TipoDeCriterio>())
        {
            Assert.True(Criterios.TentarLerTipo(Criterios.Codigo(tipo), out var lido));
            Assert.Equal(tipo, lido);
        }

        Assert.False(Criterios.TentarLerTipo("email", out _));
        Assert.False(Criterios.TentarLerTipo(null, out _));
    }

    [Theory]
    [InlineData("123.456.789-09", true)]
    [InlineData("12345678909", true)]
    [InlineData("123.456.789-00", false)]
    [InlineData("123.456.789-01", false)]
    [InlineData("123.456.789-19", false)]
    [InlineData("111.111.111-11", false)]
    [InlineData("1234567890", false)]
    [InlineData(null, false)]
    public void Cpf(string? valor, bool valido) => Assert.Equal(valido, Criterios.CpfValido(valor));

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("00.000.000/0031-07", true)]
    [InlineData("12.ABC.345/01DE-35", true)]
    [InlineData("12.abc.345/01de-35", true)]
    [InlineData("11.222.333/0001-00", false)]
    [InlineData("11.222.333/0001-80", false)]
    [InlineData("12.ABC.345/01DE-3A", false)]
    [InlineData("12.ABC.345/01DE-A5", false)]
    [InlineData("11.111.111/1111-11", false)]
    [InlineData("1122233300018", false)]
    [InlineData(null, false)]
    public void Cnpj_numerico_e_alfanumerico(string? valor, bool valido) => Assert.Equal(valido, Criterios.CnpjValido(valor));

    [Theory]
    [InlineData("urn:bancoalfa:C1DD33123", true)]
    [InlineData("urn:simulador:7b1c-90", true)]
    [InlineData("bancoalfa:C1DD33123", false)]
    [InlineData("urn:bancoalfa:", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Consentimento(string? valor, bool valido) => Assert.Equal(valido, Criterios.ConsentIdValido(valor));

    [Fact]
    public void Consentimento_longo_demais() =>
        Assert.False(Criterios.ConsentIdValido("urn:bancoalfa:" + new string('a', 250)));

    [Theory]
    [InlineData("8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34", true)]
    [InlineData("nao-e-um-uuid", false)]
    [InlineData("8f2b6d1e4c3a4b8e9f5d2a1c7e9b0d34", false)]
    [InlineData("8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d3x", false)]
    [InlineData(null, false)]
    public void Protocolo(string? valor, bool valido) => Assert.Equal(valido, Criterios.ProtocoloValido(valor));

    [Theory]
    [InlineData(Org, "101", "1234", "56789", "0", true)]
    [InlineData(Org, "101", "1234", "56789", "x", true)]
    [InlineData("nao-uuid", "101", "1234", "56789", "0", false)]
    [InlineData(Org, "10", "1234", "56789", "0", false)]
    [InlineData(Org, "10a", "1234", "56789", "0", false)]
    [InlineData(Org, "101", "123", "56789", "0", false)]
    [InlineData(Org, "101", "12a4", "56789", "0", false)]
    [InlineData(Org, "101", "1234", "123456789012345678901", "0", false)]
    [InlineData(Org, "101", "1234", "5678a", "0", false)]
    [InlineData(Org, "101", "1234", "56789", "01", false)]
    [InlineData(Org, "101", "1234", "56789", "-", false)]
    public void Conta(string org, string compe, string agencia, string numero, string digito, bool valida) =>
        Assert.Equal(valida, Criterios.ContaValida(new ContaDigitada(org, compe, agencia, numero, digito)));

    [Fact]
    public void Conta_nula() => Assert.False(Criterios.ContaValida(null));

    [Fact]
    public void Mascaras_nunca_mostram_o_valor_inteiro()
    {
        Assert.Equal("***.456.789-**", Criterios.Mascarar(TipoDeCriterio.Cpf, "123.456.789-09", null));
        Assert.Equal("**.345.678/0001-**", Criterios.Mascarar(TipoDeCriterio.Cnpj, "12.345.678/0001-95", null));
        Assert.Equal("**.ABC.345/01DE-**", Criterios.Mascarar(TipoDeCriterio.Cnpj, "12abc34501de35", null));
        Assert.Equal("agência 1234, conta ****89-0",
            Criterios.Mascarar(TipoDeCriterio.Conta, null, new ContaDigitada(Org, "101", "1234", "56789", "0")));
        Assert.Equal("agência 1234, conta ****7-X",
            Criterios.Mascarar(TipoDeCriterio.Conta, null, new ContaDigitada(Org, "101", "1234", "7", "x")));
        Assert.Equal("autorização urn:bancoalfa:C1", Criterios.Mascarar(TipoDeCriterio.Consentimento, "urn:bancoalfa:C1", null));
        Assert.Equal("protocolo 8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34",
            Criterios.Mascarar(TipoDeCriterio.Protocolo, "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34", null));
    }
}

// RN22, RN24, RN25: catálogo, produtos e horário de Brasília.
public sealed class FrasesTestes
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Quando_no_horario_de_brasilia()
    {
        Assert.Equal("Hoje às 08:30", Quando.ComHora(new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.Zero), Agora));
        Assert.Equal("Ontem às 10:15", Quando.ComHora(new DateTimeOffset(2026, 11, 22, 13, 15, 0, TimeSpan.Zero), Agora));
        // 01:00 UTC do dia 23 ainda é dia 22 em Brasília.
        Assert.Equal("Ontem às 22:00", Quando.ComHora(new DateTimeOffset(2026, 11, 23, 1, 0, 0, TimeSpan.Zero), Agora));
        Assert.Equal("20/11 às 14:02", Quando.ComHora(new DateTimeOffset(2026, 11, 20, 17, 2, 0, TimeSpan.Zero), Agora));
        Assert.Equal("Hoje", Quando.DoDia(Agora, Agora));
        Assert.Equal("Ontem", Quando.DoDia(Agora.AddDays(-1), Agora));
        Assert.Equal("Em 21/11", Quando.DoDia(Agora.AddDays(-2), Agora));
    }

    [Fact]
    public void Amanha_para_a_proxima_tentativa() =>
        Assert.Equal("Amanhã às 06:05", Quando.ComHora(new DateTimeOffset(2026, 11, 24, 9, 5, 0, TimeSpan.Zero), Agora));

    [Theory]
    [InlineData("contas", "accounts")]
    [InlineData("cartao", "credit-cards-accounts")]
    [InlineData("emprestimo", "loans")]
    [InlineData("financiamento", "financings")]
    [InlineData("adiantamento_a_depositantes", "unarranged-accounts-overdraft")]
    [InlineData("direitos_creditorios", "invoice-financings")]
    [InlineData("cambio", "exchanges")]
    [InlineData("renda_fixa_bancaria", "bank-fixed-incomes")]
    [InlineData("renda_fixa_credito", "credit-fixed-incomes")]
    [InlineData("renda_variavel", "variable-incomes")]
    [InlineData("tesouro_direto", "treasure-titles")]
    [InlineData("fundos", "funds")]
    [InlineData("recursos", "recursos")]
    [InlineData("accounts", "accounts")]
    [InlineData(null, null)]
    public void Familia_do_fluxo_do_coletor_vira_o_nome_oficial(string? doColetor, string? oficial) =>
        Assert.Equal(oficial, Produtos.FamiliaDoFluxo(doColetor));

    [Theory]
    [InlineData("transacoes", "as transações")]
    [InlineData("faturas", "as faturas")]
    [InlineData("pagamentos", "os pagamentos")]
    [InlineData("eventos", "os eventos")]
    [InlineData("recursos", "os dados")]
    [InlineData(null, "os dados")]
    public void Dados_de_cada_fluxo(string? fluxo, string dados) =>
        Assert.Equal(dados, CatalogoDeFrases.DadosDoFluxo(fluxo));

    [Fact]
    public void Produtos_pela_familia_e_pelo_recurso()
    {
        Assert.Equal("Cartão de crédito", Produtos.DaFamilia("credit-cards-accounts"));
        Assert.Equal("Investimentos", Produtos.DaFamilia("funds"));
        Assert.Null(Produtos.DaFamilia("dcr"));
        Assert.Null(Produtos.DaFamilia(null));
        Assert.Equal("accounts", Produtos.FamiliaDoRecurso("ACCOUNT"));
        Assert.Null(Produtos.FamiliaDoRecurso("OUTRO"));
        Assert.Null(Produtos.FamiliaDoRecurso(null));
    }

    [Fact]
    public void Preencher_com_e_sem_quando()
    {
        Assert.Equal(
            "Ontem às 10:15, o Banco Alfa pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo.",
            CatalogoDeFrases.Preencher("FR-12", "Ontem às 10:15", "Banco Alfa", "Cartão de crédito"));
        Assert.Equal(
            "Buscamos os dados de Conta no Banco Alfa 12 vezes e deu tudo certo.",
            CatalogoDeFrases.Preencher("FR-11", null, "Banco Alfa", "Conta", 12));
        Assert.Equal(
            "Hoje, o Banco Gama buscou aqui os dados de Conta do cliente 1 vez, e entregamos tudo certo.",
            CatalogoDeFrases.Preencher("FR-40", "Hoje", "Banco Gama", "Conta", 1));
        Assert.Equal(
            "Hoje às 09:00, a autorização com o Banco Beta foi encerrada por o cliente, por um motivo técnico ou de segurança.",
            CatalogoDeFrases.Preencher("FR-07", "Hoje às 09:00", "Banco Beta", "Conta", quem: "o cliente"));
        Assert.Contains("encerrada por o banco,", CatalogoDeFrases.Preencher("FR-07", "Hoje", "Banco Beta", "Conta"), StringComparison.Ordinal);
        Assert.Equal(Cor.Amarelo, CatalogoDeFrases.Frase("FR-12").Cor);
        Assert.Null(CatalogoDeFrases.Frase("FR-22").Cor);
        Assert.Equal("2026.12-rascunho", CatalogoDeFrases.Versao);
    }

    [Fact]
    public void O_que_dizer_pela_situacao()
    {
        Assert.Equal("OD-02", CatalogoDeFrases.SituacaoDe("FR-12"));
        Assert.Equal("OD-09", CatalogoDeFrases.SituacaoDe("FR-99"));
        Assert.Equal(
            "O Banco Alfa está recebendo muitos pedidos e pediu um tempo. Os dados de Cartão de crédito devem aparecer nas próximas horas, sem o cliente precisar fazer nada.",
            CatalogoDeFrases.PreencherOQueDizer("OD-02", "Banco Alfa", "Cartão de crédito", 0));
        Assert.EndsWith(" Vimos também algo em mais 1 banco.", CatalogoDeFrases.PreencherOQueDizer("OD-04", "Banco Alfa", "Conta", 1), StringComparison.Ordinal);
        Assert.EndsWith(" Vimos também algo em mais 3 bancos.", CatalogoDeFrases.PreencherOQueDizer("OD-04", "Banco Alfa", "Conta", 3), StringComparison.Ordinal);
    }
}
