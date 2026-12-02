using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Dominio.Testes.Busca;

// T02, ADR-013: os recursos do produto e os fluxos de cada um, para abrir o payload da última coleta.
public sealed class RecursosTestes
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);
    private const string Alfa = "org-alfa";
    private const string Cartao = "credit-cards-accounts";

    private static readonly Dictionary<string, string> Nomes = new() { [Alfa] = "Banco Alfa", ["org-gama"] = "Banco Gama" };

    private static FluxoDoColetor Fluxo(string? resourceId, string? fluxo, string familia = Cartao, double? horasAtras = 2,
        string? desfecho = "sucesso", string? fluxoId = "auto", DateOnly? coberta = null) =>
        new(familia, "ativo", horasAtras is { } h ? Agora.AddHours(-h) : null, 0, fluxo, desfecho, null, 0, coberta, null, null,
            fluxoId == "auto" ? $"{Alfa}:{familia}:{resourceId}:{fluxo}" : fluxoId, resourceId);

    private static ConsentimentoDoColetor Consentimento(RecursoDoColetor[] recursos, FluxoDoColetor[] fluxos, string status = "AUTHORISED") =>
        new(Alfa, "Banco Alfa", status, null, null, Agora.AddDays(-5), recursos, fluxos);

    private static ResultadoDaBusca Montar(IEnumerable<ConsentimentoDoColetor> consentimentos, IEnumerable<ChamadaMedida>? chamadas = null) =>
        MontadorDoResultado.Montar(
            new DadosDosModulos([.. consentimentos], [.. chamadas ?? []], [], Nomes, []),
            soConta: false, Agora, LimitesDoSemaforo.Padrao);

    private static ProdutoDoResultado Produto(ResultadoDaBusca r, string produto, string banco = "Banco Alfa", Direcao direcao = Direcao.Trouxe) =>
        r.Secoes.Single(s => s.Direcao == direcao).Bancos.Single(b => b.Banco == banco).Produtos.Single(p => p.Produto == produto);

    [Fact]
    public void Recursos_do_produto_com_os_fluxos_na_ordem_do_catalogo()
    {
        var r = Montar(
        [
            Consentimento(
                [new RecursoDoColetor("CREDIT_CARD_ACCOUNT", "AVAILABLE", "r-1"), new RecursoDoColetor("ACCOUNT", "AVAILABLE", "c-1")],
                [
                    Fluxo("r-1", "faturas", coberta: new DateOnly(2026, 11, 20)),
                    Fluxo("r-1", "zeta"),
                    Fluxo("r-1", "alfa", desfecho: "timeout"),
                    Fluxo("r-1", "transacoes", horasAtras: null, desfecho: null),
                    // Sem resourceId, sem fluxoId ou sem código de fluxo, o fluxo não abre payload.
                    Fluxo(null, "pagamentos"),
                    Fluxo("r-1", "pagamentos", fluxoId: null),
                    Fluxo("r-1", null),
                    // O recurso da conta fica no produto Conta.
                    Fluxo("c-1", "transacoes", familia: "accounts"),
                    // Um recurso que não está em recursos[] do consentimento: sem tipo nem status.
                    Fluxo("r-0", "transacoes"),
                ]),
            // O mesmo fluxo num consentimento antigo, coletado antes: vale o mais recente.
            Consentimento([], [Fluxo("r-1", "faturas", horasAtras: 30, desfecho: "timeout")], "REJECTED"),
        ]);

        var cartao = Produto(r, "Cartão de crédito");
        Assert.Equal(["r-0", "r-1"], cartao.Recursos.Select(x => x.ResourceId));

        var semTipo = cartao.Recursos[0];
        Assert.Null(semTipo.Tipo);
        Assert.Null(semTipo.Status);

        var recurso = cartao.Recursos[1];
        Assert.Equal("CREDIT_CARD_ACCOUNT", recurso.Tipo);
        Assert.Equal("AVAILABLE", recurso.Status);
        Assert.Equal(["transacoes", "faturas", "alfa", "zeta"], recurso.Fluxos.Select(f => f.Fluxo));
        Assert.Equal(["Transações", "Faturas", "alfa", "zeta"], recurso.Fluxos.Select(f => f.Nome));

        var transacoes = recurso.Fluxos[0];
        Assert.Equal($"{Alfa}:{Cartao}:r-1:transacoes", transacoes.FluxoId);
        Assert.Null(transacoes.UltimaColetaEm);
        Assert.Null(transacoes.DeuCerto);
        Assert.True(transacoes.TemPayload);

        var faturas = recurso.Fluxos[1];
        Assert.Equal(Agora.AddHours(-2), faturas.UltimaColetaEm);
        Assert.True(faturas.DeuCerto);
        Assert.Equal(new DateOnly(2026, 11, 20), faturas.DadosAte);
        Assert.True(faturas.TemPayload);

        Assert.False(recurso.Fluxos[2].DeuCerto);
        Assert.False(recurso.Fluxos[2].TemPayload);

        var conta = Assert.Single(Produto(r, "Conta").Recursos);
        Assert.Equal("c-1", conta.ResourceId);
        Assert.Equal("ACCOUNT", conta.Tipo);
    }

    [Fact]
    public void Produto_so_autorizado_e_secao_levou_vem_sem_recursos()
    {
        var r = Montar(
            [Consentimento([new RecursoDoColetor("ACCOUNT", "AVAILABLE", "c-1")], [])],
            [new ChamadaMedida("SERVER", Agora.AddHours(-1), "accounts", 200, "response", "counterparty", "org-gama", "org-inst")]);
        Assert.Empty(Produto(r, "Conta").Recursos);
        Assert.Empty(Produto(r, "Conta", "Banco Gama", Direcao.Levou).Recursos);
    }

    [Theory]
    [InlineData("transacoes", "Transações", true)]
    [InlineData("faturas", "Faturas", true)]
    [InlineData("pagamentos", "Pagamentos", true)]
    [InlineData("eventos", "Eventos", true)]
    [InlineData("saldos", "Saldos", false)]
    [InlineData("limites", "Limites", false)]
    [InlineData("dados", "Dados do produto", false)]
    [InlineData("parcelas", "Parcelas", false)]
    [InlineData("garantias", "Garantias", false)]
    [InlineData("recursos", "Recursos", false)]
    [InlineData("outro", "outro", false)]
    public void Nome_e_payload_de_cada_fluxo(string fluxo, string nome, bool temPayload)
    {
        Assert.Equal(nome, FluxosDoColetor.Nome(fluxo));
        Assert.Equal(temPayload, FluxosDoColetor.TemPayload(fluxo));
    }

    [Fact]
    public void Fluxo_desconhecido_vai_depois_do_catalogo()
    {
        Assert.Equal(0, FluxosDoColetor.Ordem("transacoes"));
        Assert.Equal(9, FluxosDoColetor.Ordem("recursos"));
        Assert.Equal(10, FluxosDoColetor.Ordem("outro"));
        Assert.Throws<ArgumentNullException>(() => RecursosDoProduto.Montar("Conta", null!));
    }
}
