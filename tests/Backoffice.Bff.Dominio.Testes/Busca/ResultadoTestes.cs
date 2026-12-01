using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Dominio.Testes.Busca;

// RN18 a RN25, RN14: semáforo, linha do tempo e o que dizer.
public sealed class ResultadoTestes
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero); // 09:00 em Brasília
    private const string Alfa = "org-alfa";
    private const string Beta = "org-beta";
    private const string Gama = "org-gama";

    private static readonly Dictionary<string, string> Nomes = new() { [Alfa] = "Banco Alfa", [Beta] = "Banco Beta", [Gama] = "Banco Gama" };

    private static ChamadaMedida Chamada(string familia, int? status, string banco = Alfa, string role = "CLIENT",
        string outcome = "response", double horasAtras = 1, string origem = "counterparty") =>
        new(role, Agora.AddHours(-horasAtras), familia, status, outcome, origem,
            role == "CLIENT" ? "org-inst" : banco, role == "CLIENT" ? banco : "org-inst");

    private static ConsentimentoDoColetor Consentimento(string status, string? banco = Alfa, string? motivo = null, string? por = null,
        RecursoDoColetor[]? recursos = null, FluxoDoColetor[]? fluxos = null, string? nome = null, double horasAtras = 30) =>
        new(banco, nome, status, por, motivo, Agora.AddHours(-horasAtras), recursos ?? [], fluxos ?? []);

    private static RecursoDoColetor Recurso(string tipo, string status = "AVAILABLE") => new(tipo, status);

    // Um fluxo do Coletor com o resultado da última coleta (C-04). Agora é 09:00 em Brasília; 2 horas atrás, 07:00.
    private static FluxoDoColetor Coleta(string familia, string? desfecho, string? erro = null, string estado = "ativo",
        double horasAtras = 2, string? fluxo = "transacoes", int falhas = 0, DateOnly? coberta = null, double? proximaEmHoras = null,
        string? motivo = null, bool semData = false) =>
        new(familia, estado, semData ? null : Agora.AddHours(-horasAtras), 0, fluxo, desfecho, erro, falhas, coberta,
            proximaEmHoras is { } h ? Agora.AddHours(h) : null, motivo);

    private static ResultadoDaBusca DaColeta(params FluxoDoColetor[] fluxos) =>
        Montar(consentimentos: [Consentimento("AUTHORISED", Alfa, fluxos: fluxos)]);

    private static ResultadoDaBusca Montar(
        IEnumerable<ConsentimentoDoColetor>? consentimentos = null,
        IEnumerable<ChamadaMedida>? chamadas = null,
        IEnumerable<ValidacaoDoMqd>? validacoes = null,
        IEnumerable<string>? semInformacao = null,
        bool soConta = false,
        IReadOnlyDictionary<string, string>? nomes = null) =>
        MontadorDoResultado.Montar(
            new DadosDosModulos([.. consentimentos ?? []], [.. chamadas ?? []], [.. validacoes ?? []], nomes ?? Nomes, [.. semInformacao ?? []]),
            soConta, Agora, LimitesDoSemaforo.Padrao);

    private static ProdutoDoResultado Produto(ResultadoDaBusca r, string banco, string produto, Direcao direcao = Direcao.Trouxe) =>
        r.Secoes.Single(s => s.Direcao == direcao).Bancos.Single(b => b.Banco == banco).Produtos.Single(p => p.Produto == produto);

    [Fact]
    public void Nada_encontrado()
    {
        var r = Montar();
        Assert.Empty(r.Secoes);
        Assert.Equal(Cor.Cinza, r.CorGeral);
        Assert.False(r.InformacaoFaltando);
        Assert.Equal("OD-10", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Banco_pediu_para_esperar()
    {
        var r = Montar(chamadas: [Chamada("credit-cards-accounts", 429, horasAtras: 22.75)]);
        var cartao = Produto(r, "Banco Alfa", "Cartão de crédito");
        Assert.Equal(Cor.Amarelo, cartao.Cor);
        Assert.Equal("credit-cards-accounts", cartao.Familia);
        Assert.Equal("O Banco Alfa pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo.", cartao.Motivo!.Texto);
        Assert.Equal(
            "Ontem às 10:15, o Banco Alfa pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo.",
            r.LinhaDoTempo.Single().Texto);
        Assert.Equal("OD-02", r.OQueDizer.Codigo);
        Assert.Contains("Banco Alfa", r.OQueDizer.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Autorizacao_cancelada_deixa_todos_os_produtos_do_banco_vermelhos()
    {
        var r = Montar(consentimentos:
        [
            Consentimento("REJECTED", Beta, "CUSTOMER_MANUALLY_REVOKED", "USER",
                [Recurso("ACCOUNT"), Recurso("CREDIT_CARD_ACCOUNT"), Recurso("OUTRO_TIPO")]),
        ]);
        var beta = r.Secoes.Single().Bancos.Single();
        Assert.Equal(Cor.Vermelho, beta.Cor);
        Assert.All(beta.Produtos, p => Assert.Equal(Cor.Vermelho, p.Cor));
        Assert.Equal(2, beta.Produtos.Count);
        // A mesma frase para os dois produtos vira uma só na linha do tempo.
        Assert.Contains(r.LinhaDoTempo, f => f.Texto.Contains("o cliente cancelou a autorização de compartilhamento", StringComparison.Ordinal));
        Assert.Single(r.LinhaDoTempo);
        Assert.Equal("OD-05", r.OQueDizer.Codigo);
    }

    [Theory]
    [InlineData("CUSTOMER_MANUALLY_REJECTED", "USER", "FR-04", "o cliente")]
    [InlineData("CONSENT_EXPIRED", null, "FR-05", null)]
    [InlineData("CONSENT_MAX_DATE_REACHED", null, "FR-06", null)]
    [InlineData("CONSENT_TECHNICAL_ISSUE", "ASPSP", "FR-07", "o banco onde estão os dados")]
    [InlineData("INTERNAL_SECURITY_REASON", "TPP", "FR-07", "o banco que recebe os dados")]
    public void Motivos_da_recusa(string motivo, string? por, string codigo, string? quem)
    {
        var r = Montar(consentimentos: [Consentimento("REJECTED", Beta, motivo, por)]);
        var frase = r.LinhaDoTempo.Single();
        Assert.Equal(codigo, frase.Codigo);
        Assert.Equal(Produtos.Autorizacao, frase.Produto);
        if (quem is not null)
        {
            Assert.Contains(quem, frase.Texto, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Recusa_com_outra_autorizacao_no_lugar_nao_pesa()
    {
        var r = Montar(consentimentos:
        [
            Consentimento("REJECTED", Alfa, "CUSTOMER_MANUALLY_REVOKED", "USER", [Recurso("ACCOUNT")], horasAtras: 50),
            Consentimento("AUTHORISED", Alfa, recursos: [Recurso("ACCOUNT")], horasAtras: 40),
        ]);
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Verde, conta.Cor);
        Assert.Equal("FR-02", conta.Motivo!.Codigo);
        Assert.Equal(2, r.LinhaDoTempo.Count);
        Assert.Equal("OD-01", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Estados_do_consentimento_e_dos_recursos()
    {
        var r = Montar(consentimentos:
        [
            Consentimento("AWAITING_AUTHORISATION", Alfa, recursos: [Recurso("LOAN", "PENDING_AUTHORISATION")]),
            Consentimento("AUTHORISED", Beta, recursos: [Recurso("ACCOUNT", "UNAVAILABLE"), Recurso("FUND", "TEMPORARILY_UNAVAILABLE"), Recurso("OUTRO", "UNAVAILABLE")]),
            Consentimento("DESCONHECIDO", Gama),
            Consentimento("AUTHORISED", banco: null),
        ]);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Alfa", "Empréstimo").Cor);
        Assert.Equal(Cor.Vermelho, Produto(r, "Banco Beta", "Conta").Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Beta", "Investimentos").Cor);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Gama", Produtos.Autorizacao).Cor);
        Assert.Null(Produto(r, "Banco Gama", Produtos.Autorizacao).Motivo);
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-10");
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-99");
        Assert.True(r.InformacaoFaltando);
        Assert.Equal("OD-05", CatalogoDeFrases.SituacaoDe("FR-25"));
        Assert.Equal("OD-07", r.OQueDizer.Codigo);
        Assert.EndsWith("Vimos também algo em mais 1 banco.", r.OQueDizer.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Fluxos_da_coleta()
    {
        var r = Montar(consentimentos:
        [
            Consentimento("AUTHORISED", Alfa, fluxos:
            [
                new FluxoDoColetor("accounts", "em_quarentena", Agora.AddHours(-2), 0),
                new FluxoDoColetor("loans", "bloqueado", null, 0),
                new FluxoDoColetor("financings", "ativo", Agora.AddHours(-1), 40),
                new FluxoDoColetor("credit-cards-accounts", "ativo", Agora.AddHours(-1), 5),
                new FluxoDoColetor("token", "bloqueado", null, 0),
            ]),
        ]);
        Assert.Equal(Cor.Vermelho, Produto(r, "Banco Alfa", "Conta").Cor);
        Assert.Equal(Cor.Vermelho, Produto(r, "Banco Alfa", "Empréstimo").Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Alfa", "Financiamento").Cor);
        Assert.Equal(Cor.Verde, Produto(r, "Banco Alfa", "Cartão de crédito").Cor);
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-27");
        Assert.Equal("OD-08", r.OQueDizer.Codigo);
    }

    // ---------- Resultado da coleta pelo Coletor (ADR-012)

    [Fact]
    public void Sucesso_da_coleta_diz_ate_quando_os_dados_estao_atualizados()
    {
        var r = DaColeta(
            Coleta("accounts", "sucesso", coberta: new DateOnly(2026, 11, 23)),
            Coleta("credit-cards-accounts", "sucesso", fluxo: "faturas", horasAtras: 20),
            Coleta("loans", "sucesso", fluxo: "pagamentos", coberta: new DateOnly(2026, 11, 20)),
            Coleta("financings", "sucesso", fluxo: null));
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Verde, conta.Cor);
        Assert.Equal("FR-28", conta.Motivo!.Codigo);
        Assert.Equal("Buscamos as transações de Conta no Banco Alfa e deu tudo certo. Os dados estão atualizados até 23/11/2026.", conta.Motivo.Texto);
        Assert.Contains(r.LinhaDoTempo, f => f.Texto ==
            "Hoje às 07:00, buscamos as transações de Conta no Banco Alfa e deu tudo certo. Os dados estão atualizados até 23/11/2026.");
        // Sem dataCoberta, a frase não fala da data; a coleta de ontem continua valendo, porque é a última.
        var cartao = Produto(r, "Banco Alfa", "Cartão de crédito");
        Assert.Equal(("FR-29", Cor.Verde), (cartao.Motivo!.Codigo, cartao.Cor));
        Assert.Equal("Buscamos as faturas de Cartão de crédito no Banco Alfa e deu tudo certo.", cartao.Motivo.Texto);
        Assert.Contains(r.LinhaDoTempo, f => f.Texto.StartsWith("Ontem às 13:00, buscamos as faturas", StringComparison.Ordinal));
        Assert.StartsWith("Buscamos os pagamentos de Empréstimo", Produto(r, "Banco Alfa", "Empréstimo").Motivo!.Texto, StringComparison.Ordinal);
        Assert.StartsWith("Buscamos os dados de Financiamento", Produto(r, "Banco Alfa", "Financiamento").Motivo!.Texto, StringComparison.Ordinal);
        Assert.Equal("OD-01", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Sucesso_da_coleta_sem_autorizacao_tambem_e_evidencia()
    {
        var r = Montar(consentimentos: [Consentimento("DESCONHECIDO", Alfa, fluxos: [Coleta("accounts", "sucesso")])]);
        Assert.Equal(Cor.Verde, Produto(r, "Banco Alfa", "Conta").Cor);
    }

    [Theory]
    [InlineData("aguardando_retry", null, "FR-12")]
    [InlineData("sem_cota", "sem_cota", "FR-14")]
    [InlineData("limite_mensal", "limite_mensal", "FR-14")]
    [InlineData("timeout", "timeout", "FR-15")]
    [InlineData("recurso_indisponivel_temporario", "STATUS_RESOURCE_TEMPORARILY_UNAVAILABLE", "FR-09")]
    [InlineData("recurso_indisponivel_temporario", "STATUS_RESOURCE_PENDING_AUTHORISATION", "FR-10")]
    [InlineData("recurso_indisponivel", "STATUS_RESOURCE_UNAVAILABLE", "FR-08")]
    [InlineData("nao_autorizado", "401", "FR-19")]
    [InlineData("paginacao_recusada", "PAGINATION_KEY", "FR-21")]
    [InlineData("parametro_invalido", "PARAMETRO_INVALIDO", "FR-21")]
    [InlineData("falha_transitoria", "503", "FR-16")]
    [InlineData("falha_transitoria", "500", "FR-16")]
    [InlineData("falha_transitoria", "529", "FR-13")]
    [InlineData("falha_transitoria", "429", "FR-12")]
    [InlineData("falha_transitoria", "403", "FR-19")]
    [InlineData("falha_transitoria", "404", "FR-20")]
    [InlineData("falha_transitoria", "400", "FR-21")]
    [InlineData("falha_transitoria", "418", "FR-99")]
    [InlineData("falha_transitoria", "rede", "FR-18")]
    [InlineData("falha_transitoria", "token_do_proxy_recusado", "FR-17")]
    [InlineData("falha_transitoria", "operacao_fora_do_catalogo", "FR-99")]
    [InlineData("falha_transitoria", null, "FR-99")]
    [InlineData("falha_no_envio", "falha_no_envio", "FR-99")]
    [InlineData("desfecho_novo", null, "FR-99")]
    public void Falha_da_coleta_usa_a_frase_do_erro(string desfecho, string? erro, string codigo)
    {
        var r = DaColeta(Coleta("accounts", desfecho, erro));
        var frase = Assert.Single(r.LinhaDoTempo, f => f.Codigo != "FR-02");
        Assert.Equal(codigo, frase.Codigo);
        Assert.StartsWith("Hoje às 07:00, ", frase.Texto, StringComparison.Ordinal);
        var cor = CatalogoDeFrases.Frase(codigo).Cor;
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(cor is Cor.Amarelo or Cor.Vermelho ? cor : Cor.Verde, conta.Cor);
    }

    [Fact]
    public void Falhas_seguidas_e_proxima_tentativa_na_frase()
    {
        var r = DaColeta(Coleta("accounts", "falha_transitoria", "503", falhas: 3, proximaEmHoras: 1));
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Amarelo, conta.Cor);
        Assert.Equal(
            "O Banco Alfa estava com problema e não entregou os dados de Conta. Já são 3 falhas seguidas. A próxima tentativa é hoje às 10:00.",
            conta.Motivo!.Texto);
        Assert.Equal("OD-04", r.OQueDizer.Codigo);
    }

    [Theory]
    [InlineData(1, 20.0, "timeout", " A próxima tentativa é amanhã às 05:00.")]
    [InlineData(1, 72.0, "timeout", " A próxima tentativa é 26/11 às 09:00.")]
    [InlineData(4, -1.0, "timeout", " Já são 4 falhas seguidas.")]
    [InlineData(1, null, "timeout", "")]
    [InlineData(2, 300.0, "limite_mensal", " Já são 2 falhas seguidas.")]
    public void Complemento_da_falha(int falhas, double? proximaEmHoras, string desfecho, string complemento)
    {
        var r = DaColeta(Coleta("accounts", desfecho, falhas: falhas, proximaEmHoras: proximaEmHoras));
        var frase = Assert.Single(r.LinhaDoTempo, f => f.Codigo != "FR-02");
        Assert.EndsWith("." + complemento, frase.Texto, StringComparison.Ordinal);
        Assert.DoesNotContain(".  ", frase.Texto, StringComparison.Ordinal);
        if (complemento.Length == 0)
        {
            Assert.EndsWith("não terminou.", frase.Texto, StringComparison.Ordinal);
        }
    }

    // ---------- Resumo da coleta e situação curta da tabela da T02

    [Fact]
    public void Resumo_da_coleta_junta_os_fluxos_do_produto()
    {
        var r = DaColeta(
            Coleta("credit-cards-accounts", "sucesso", fluxo: "faturas", horasAtras: 3, coberta: new DateOnly(2026, 11, 23)),
            Coleta("credit-cards-accounts", "sucesso", horasAtras: 1, coberta: new DateOnly(2026, 11, 20)),
            Coleta("loans", "sucesso", fluxo: "pagamentos"));
        var cartao = Produto(r, "Banco Alfa", "Cartão de crédito");
        Assert.Equal("Em dia", cartao.Situacao);
        // A coleta mais recente e a menor data coberta: os dados todos chegam até ela.
        Assert.Equal(new ColetaDoProduto(Agora.AddHours(-1), new DateOnly(2026, 11, 20), true, 0, null), cartao.Coleta);
        Assert.Equal(new ColetaDoProduto(Agora.AddHours(-2), null, true, 0, null), Produto(r, "Banco Alfa", "Empréstimo").Coleta);
    }

    [Fact]
    public void Resumo_da_falha_tem_as_falhas_seguidas_e_a_proxima_tentativa()
    {
        var r = DaColeta(
            Coleta("credit-cards-accounts", "falha_transitoria", "503", fluxo: "faturas", falhas: 3, proximaEmHoras: 2, coberta: new DateOnly(2026, 11, 20)),
            Coleta("credit-cards-accounts", "timeout", "timeout", falhas: 1, proximaEmHoras: 1),
            Coleta("accounts", "aguardando_retry", "429", falhas: 1, proximaEmHoras: -1),
            Coleta("loans", "falha_transitoria", "503", "em_quarentena", falhas: 5, proximaEmHoras: 1));
        var cartao = Produto(r, "Banco Alfa", "Cartão de crédito");
        Assert.Equal("Falhou 3 vezes seguidas", cartao.Situacao);
        Assert.Equal(new ColetaDoProduto(Agora.AddHours(-2), new DateOnly(2026, 11, 20), false, 3, Agora.AddHours(1)), cartao.Coleta);
        // A próxima tentativa que já passou não aparece; com uma falha só, a situação é a da cor.
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(("Atenção", null), (conta.Situacao, conta.Coleta!.ProximaTentativa));
        // Na quarentena, não há próxima tentativa.
        var emprestimo = Produto(r, "Banco Alfa", "Empréstimo");
        Assert.Equal(("Falhou 5 vezes seguidas", null), (emprestimo.Situacao, emprestimo.Coleta!.ProximaTentativa));
    }

    [Fact]
    public void Situacao_curta_pela_cor_e_pela_coleta()
    {
        var r = Montar(
            consentimentos:
            [
                Consentimento("AUTHORISED", Alfa, recursos: [Recurso("ACCOUNT")], fluxos: [Coleta("loans", "falha_no_envio")]),
                Consentimento("REJECTED", Beta, "CUSTOMER_MANUALLY_REVOKED", "USER", [Recurso("ACCOUNT")]),
            ],
            chamadas: [Chamada("credit-cards-accounts", 200)]);
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(("Sem coleta", null), (conta.Situacao, conta.Coleta));
        Assert.Equal(("Em dia", null), (Produto(r, "Banco Alfa", "Cartão de crédito").Situacao, Produto(r, "Banco Alfa", "Cartão de crédito").Coleta));
        // A falha sem frase própria (FR-99) não tira o verde da autorização, mas a tabela diz que a coleta falhou.
        var emprestimo = Produto(r, "Banco Alfa", "Empréstimo");
        Assert.Equal((Cor.Verde, "Última coleta falhou", false), (emprestimo.Cor, emprestimo.Situacao, emprestimo.Coleta!.DeuCerto));
        Assert.Equal("Com problema", Produto(r, "Banco Beta", "Conta").Situacao);

        var semPcm = Montar(consentimentos: [Consentimento("AUTHORISED", Alfa, fluxos: [Coleta("accounts", "sucesso")])], semInformacao: ["pcm"]);
        var cinza = Produto(semPcm, "Banco Alfa", "Conta");
        Assert.Equal((Cor.Cinza, "Sem informação", true), (cinza.Cor, cinza.Situacao, cinza.Coleta!.DeuCerto));
    }

    [Fact]
    public void Quarentena_mostra_a_parada_e_o_ultimo_erro()
    {
        var r = DaColeta(Coleta("accounts", "falha_transitoria", "503", "em_quarentena", falhas: 5, proximaEmHoras: 1));
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Vermelho, conta.Cor);
        Assert.Equal("FR-24", conta.Motivo!.Codigo);
        // Na quarentena, não há próxima tentativa.
        Assert.Contains(r.LinhaDoTempo, f => f.Texto ==
            "Hoje às 07:00, o Banco Alfa estava com problema e não entregou os dados de Conta. Já são 5 falhas seguidas.");
        Assert.Equal("OD-08", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Fluxo_bloqueado_desligado_ou_de_recursos_nao_repete_o_resultado()
    {
        var r = DaColeta(
            Coleta("loans", "nao_autorizado", "401", "bloqueado", motivo: "nao_autorizado"),
            Coleta("credit-cards-accounts", "recurso_indisponivel", "STATUS_RESOURCE_UNAVAILABLE", "bloqueado", motivo: "recurso_indisponivel"),
            Coleta("financings", "sucesso", estado: "desligado", coberta: new DateOnly(2026, 11, 20)),
            Coleta("resources", "sucesso", fluxo: "recursos"),
            Coleta("accounts", "sucesso", semData: true));
        Assert.Equal("FR-25", Produto(r, "Banco Alfa", "Empréstimo").Motivo!.Codigo);
        Assert.Equal("FR-08", Produto(r, "Banco Alfa", "Cartão de crédito").Motivo!.Codigo);
        Assert.Equal("FR-02", Produto(r, "Banco Alfa", "Financiamento").Motivo!.Codigo);
        Assert.Equal("FR-02", Produto(r, "Banco Alfa", Produtos.Autorizacao).Motivo!.Codigo);
        Assert.Equal("FR-02", Produto(r, "Banco Alfa", "Conta").Motivo!.Codigo);
        Assert.DoesNotContain(r.LinhaDoTempo, f => f.Codigo is "FR-19" or "FR-28" or "FR-29");
    }

    [Fact]
    public void Falha_que_o_pcm_tambem_mediu_aparece_uma_vez()
    {
        var r = Montar(
            consentimentos: [Consentimento("AUTHORISED", Alfa, fluxos:
            [
                Coleta("accounts", "falha_transitoria", "503", falhas: 2, proximaEmHoras: 1),
                Coleta("loans", "timeout", "timeout", horasAtras: 26),
                Coleta("credit-cards-accounts", "sucesso", coberta: new DateOnly(2026, 11, 23)),
            ])],
            chamadas:
            [
                Chamada("accounts", 503, horasAtras: 1),
                Chamada("loans", null, outcome: "timeout", horasAtras: 1),
                Chamada("credit-cards-accounts", 200, horasAtras: 1),
                Chamada("accounts", 503, Beta, horasAtras: 1),
            ]);
        // A mesma falha no mesmo dia: só a do PCM na linha do tempo; a cor continua amarela.
        Assert.Single(r.LinhaDoTempo, f => f.Codigo == "FR-16" && f.Banco == "Banco Alfa");
        Assert.Contains(r.LinhaDoTempo, f => f.Texto == "Hoje às 08:00, o Banco Alfa estava com problema e não entregou os dados de Conta.");
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Alfa", "Conta").Cor);
        // Em outro dia, as duas ficam.
        Assert.Equal(2, r.LinhaDoTempo.Count(f => f.Codigo == "FR-15"));
        // O sucesso do Coletor diz a data coberta, que o PCM não tem: fica ao lado da contagem.
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-11" && f.Produto == "Cartão de crédito");
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-28" && f.Produto == "Cartão de crédito");
        Assert.Equal(Cor.Verde, Produto(r, "Banco Alfa", "Cartão de crédito").Cor);
    }

    [Fact]
    public void Tudo_certo_vira_uma_frase_com_a_contagem()
    {
        var chamadas = Enumerable.Range(1, 5).Select(h => Chamada("accounts", 200, horasAtras: h)).ToList();
        var r = Montar(consentimentos: [Consentimento("AUTHORISED", Alfa, recursos: [Recurso("ACCOUNT")])], chamadas: chamadas);
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Verde, conta.Cor);
        Assert.Equal("Buscamos os dados de Conta no Banco Alfa 5 vezes e deu tudo certo.", conta.Motivo!.Texto);
        var contagem = Assert.Single(r.LinhaDoTempo, f => f.Codigo == "FR-11");
        Assert.Equal("Hoje, buscamos os dados de Conta no Banco Alfa 5 vezes e deu tudo certo.", contagem.Texto);
        Assert.Equal(Cor.Verde, r.CorGeral);
        Assert.False(r.InformacaoFaltando);
        Assert.Equal("OD-01", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Dados_que_o_cliente_levou()
    {
        var r = Montar(chamadas:
        [
            Chamada("accounts", 200, Gama, "SERVER"),
            Chamada("accounts", 200, Gama, "SERVER", horasAtras: 30),
            Chamada("loans", 500, Gama, "SERVER"),
            Chamada("loans", null, Gama, "SERVER", "timeout"),
            Chamada("loans", 503, Gama, "SERVER", horasAtras: 2),
            Chamada("financings", 429, Gama, "SERVER"),
            Chamada("financings", 529, Gama, "SERVER"),
            Chamada("invoice-financings", 423, Gama, "SERVER"),
            Chamada("customers", 404, Gama, "SERVER"),
            Chamada("customers", null, Gama, "SERVER", "connection-failure"),
        ]);
        var secao = Assert.Single(r.Secoes);
        Assert.Equal(Direcao.Levou, secao.Direcao);
        Assert.Equal("Banco Gama", secao.Bancos.Single().Banco);
        Assert.Equal(Cor.Verde, Produto(r, "Banco Gama", "Conta", Direcao.Levou).Cor);
        Assert.Equal(Cor.Vermelho, Produto(r, "Banco Gama", "Empréstimo", Direcao.Levou).Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Gama", "Financiamento", Direcao.Levou).Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Gama", "Antecipação de recebíveis", Direcao.Levou).Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Gama", "Dados cadastrais", Direcao.Levou).Cor);
        foreach (var codigo in new[] { "FR-40", "FR-41", "FR-42", "FR-43", "FR-99" })
        {
            Assert.Contains(r.LinhaDoTempo, f => f.Codigo == codigo);
        }
    }

    [Theory]
    [InlineData(529, "response", "counterparty", "FR-13")]
    [InlineData(423, "response", "counterparty", "FR-14")]
    [InlineData(null, "timeout", "counterparty", "FR-15")]
    [InlineData(503, "response", "counterparty", "FR-16")]
    [InlineData(502, "response", "intermediary", "FR-17")]
    [InlineData(null, "connection-failure", "counterparty", "FR-18")]
    [InlineData(401, "response", "counterparty", "FR-19")]
    [InlineData(403, "response", "counterparty", "FR-19")]
    [InlineData(404, "response", "counterparty", "FR-20")]
    [InlineData(400, "response", "counterparty", "FR-21")]
    [InlineData(422, "response", "counterparty", "FR-21")]
    [InlineData(null, "cancelled-before-send", "counterparty", "FR-22")]
    [InlineData(302, "response", "counterparty", "FR-99")]
    [InlineData(null, "response", "counterparty", "FR-99")]
    public void Codigo_de_cada_chamada_trazida(int? status, string outcome, string origem, string codigo)
    {
        var r = Montar(chamadas: [Chamada("accounts", status, outcome: outcome, origem: origem)]);
        Assert.Equal(codigo, r.LinhaDoTempo.Single().Codigo);
    }

    [Fact]
    public void Cancelada_nao_muda_a_cor_e_sem_frase_de_cor()
    {
        var r = Montar(chamadas: [Chamada("accounts", null, outcome: "cancelled-before-send")]);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Alfa", "Conta").Cor);
        Assert.Null(r.LinhaDoTempo.Single().Cor);
        Assert.Equal("OD-09", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Tres_tentativas_sem_sucesso_e_vermelho()
    {
        var r = Montar(
            consentimentos: [Consentimento("AUTHORISED", Alfa, recursos: [Recurso("ACCOUNT")])],
            chamadas: [.. Enumerable.Range(1, 3).Select(h => Chamada("accounts", null, outcome: "timeout", horasAtras: h))]);
        var conta = Produto(r, "Banco Alfa", "Conta");
        Assert.Equal(Cor.Vermelho, conta.Cor);
        Assert.Equal("FR-15", conta.Motivo!.Codigo);
        Assert.Equal("OD-04", r.OQueDizer.Codigo);
    }

    [Fact]
    public void Sucesso_abaixo_de_95_por_cento_e_amarelo()
    {
        var chamadas = Enumerable.Range(1, 9).Select(h => Chamada("accounts", 200, horasAtras: h)).Append(Chamada("accounts", 503, horasAtras: 0.5));
        var conta = Produto(Montar(chamadas: chamadas), "Banco Alfa", "Conta");
        Assert.Equal(Cor.Amarelo, conta.Cor);
        Assert.Equal("FR-16", conta.Motivo!.Codigo);
    }

    [Fact]
    public void Um_401_isolado_e_amarelo_pela_taxa()
    {
        var conta = Produto(Montar(chamadas: [Chamada("accounts", 401)]), "Banco Alfa", "Conta");
        Assert.Equal(Cor.Amarelo, conta.Cor);
        Assert.Equal("FR-19", conta.Motivo!.Codigo);
    }

    [Fact]
    public void Chamada_fora_da_janela_so_vai_para_a_linha_do_tempo()
    {
        var r = Montar(chamadas: [Chamada("accounts", 429, horasAtras: 30)]);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Alfa", "Conta").Cor);
        Assert.Single(r.LinhaDoTempo);
    }

    [Fact]
    public void Chamadas_sem_banco_ou_sem_produto_ficam_fora()
    {
        var r = Montar(chamadas:
        [
            new ChamadaMedida("CLIENT", Agora, "accounts", 200, "response", null, "org-inst", null),
            new ChamadaMedida("SERVER", Agora, "accounts", 200, "response", null, null, "org-inst"),
            Chamada("dcr", 200),
        ]);
        Assert.Empty(r.Secoes);
    }

    [Fact]
    public void Validacao_invalida_do_mqd_e_amarelo()
    {
        var r = Montar(
            chamadas: [Chamada("accounts", 200), Chamada("accounts", 200, Gama, "SERVER")],
            validacoes:
            [
                new ValidacaoDoMqd("CLIENT", Agora.AddDays(-3), "accounts", "org-inst", Alfa, "invalid"),
                new ValidacaoDoMqd("SERVER", Agora.AddDays(-1), "accounts", Gama, "org-inst", "invalid"),
                new ValidacaoDoMqd("CLIENT", Agora, "accounts", "org-inst", Alfa, "valid"),
                new ValidacaoDoMqd("CLIENT", Agora, "accounts", "org-inst", null, "invalid"),
                new ValidacaoDoMqd("CLIENT", Agora, "token", "org-inst", Alfa, "invalid"),
                new ValidacaoDoMqd("CLIENT", Agora.AddDays(-10), "loans", "org-inst", Alfa, "invalid"),
            ]);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Alfa", "Conta").Cor);
        Assert.Equal("FR-23", Produto(r, "Banco Alfa", "Conta").Motivo!.Codigo);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Gama", "Conta", Direcao.Levou).Cor);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Alfa", "Empréstimo").Cor);
        Assert.Contains(r.LinhaDoTempo, f => f.Codigo == "FR-44");
    }

    [Fact]
    public void Modulo_sem_informacao_nunca_deixa_verde()
    {
        var r = Montar(chamadas: [Chamada("accounts", 200), Chamada("loans", 429)], semInformacao: ["mqd"]);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Alfa", "Conta").Cor);
        Assert.Equal(Cor.Amarelo, Produto(r, "Banco Alfa", "Empréstimo").Cor);
        Assert.True(r.InformacaoFaltando);
    }

    [Fact]
    public void Busca_por_conta_mostra_so_o_produto_conta()
    {
        var r = Montar(chamadas: [Chamada("accounts", 200), Chamada("credit-cards-accounts", 200)], soConta: true);
        Assert.Equal(["Conta"], r.Secoes.Single().Bancos.Single().Produtos.Select(p => p.Produto));
    }

    [Fact]
    public void Nome_do_banco_vem_do_cadastro_da_transmissora_ou_fica_generico()
    {
        var r = Montar(
            consentimentos:
            [
                Consentimento("AUTHORISED", "org-delta", nome: "Banco Delta"),
                Consentimento("AUTHORISED", "org-delta", nome: " "),
                Consentimento("AUTHORISED", "org-sem-nome"),
            ],
            nomes: new Dictionary<string, string>());
        var bancos = r.Secoes.Single().Bancos.Select(b => b.Banco).ToList();
        Assert.Contains("Banco Delta", bancos);
        Assert.Contains("Banco não identificado", bancos);
    }

    [Fact]
    public void Pior_banco_primeiro_e_mais_bancos_no_texto()
    {
        var r = Montar(chamadas:
        [
            Chamada("accounts", 200, Alfa),
            Chamada("accounts", 429, Beta),
            Chamada("accounts", 423, Gama, horasAtras: 2),
            Chamada("loans", 503, Gama),
        ]);
        var bancos = r.Secoes.Single().Bancos.Select(b => b.Banco).ToList();
        Assert.Equal("Banco Alfa", bancos[^1]);
        Assert.Equal(Cor.Amarelo, r.CorGeral);
        Assert.EndsWith("Vimos também algo em mais 1 banco.", r.OQueDizer.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Linha_do_tempo_tem_no_maximo_50_frases()
    {
        var chamadas = Enumerable.Range(1, 60).Select(d => Chamada("accounts", 200, horasAtras: (d * 24) + 1));
        var r = Montar(chamadas: chamadas);
        Assert.Equal(50, r.LinhaDoTempo.Count);
        Assert.True(r.TemMais);
        Assert.True(r.LinhaDoTempo[0].Quando > r.LinhaDoTempo[1].Quando);
        Assert.Equal(Cor.Cinza, Produto(r, "Banco Alfa", "Conta").Cor);
    }

    [Fact]
    public void Recusa_nulos()
    {
        Assert.Throws<ArgumentNullException>(() => MontadorDoResultado.Montar(null!, false, Agora, LimitesDoSemaforo.Padrao));
        Assert.Throws<ArgumentNullException>(() =>
            MontadorDoResultado.Montar(new DadosDosModulos([], [], [], Nomes, []), false, Agora, null!));
    }
}
