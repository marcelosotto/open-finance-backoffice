namespace Backoffice.Bff.Dominio.Busca;

/// <summary>Seção do resultado (RN18): trouxe = <c>role</c> CLIENT; levou = <c>role</c> SERVER.</summary>
public enum Direcao
{
    Trouxe,
    Levou,
}

/// <summary>Um consentimento como o Coletor devolve (C-04), com os nomes oficiais nos valores (F01, F02).</summary>
public sealed record ConsentimentoDoColetor(
    string? OrganisationId,
    string? NomeDaTransmissora,
    string? Status,
    string? RejeitadoPor,
    string? Motivo,
    DateTimeOffset AtualizadoEm,
    IReadOnlyList<RecursoDoColetor> Recursos,
    IReadOnlyList<FluxoDoColetor> Fluxos);

public sealed record RecursoDoColetor(string? Tipo, string? Status);

public sealed record FluxoDoColetor(string? Familia, string? Estado, DateTimeOffset? UltimaColetaEm, int AtrasoMinutos);

/// <summary>Uma chamada medida pelo Validador PCM (P-02).</summary>
public sealed record ChamadaMedida(
    string? Role,
    DateTimeOffset Quando,
    string? Familia,
    int? StatusCode,
    string? Outcome,
    string? StatusOrigin,
    string? ClientOrgId,
    string? ServerOrgId,
    string? ConsentId = null);

/// <summary>Uma validação do Validador MQD (M-03).</summary>
public sealed record ValidacaoDoMqd(string? Role, DateTimeOffset Quando, string? Familia, string? ClientOrgId, string? ServerOrgId, string? Resultado);

/// <summary>O que os módulos devolveram, os nomes dos bancos e os módulos sem informação (RN14, RN26).</summary>
public sealed record DadosDosModulos(
    IReadOnlyList<ConsentimentoDoColetor> Consentimentos,
    IReadOnlyList<ChamadaMedida> Chamadas,
    IReadOnlyList<ValidacaoDoMqd> Validacoes,
    IReadOnlyDictionary<string, string> NomesDosBancos,
    IReadOnlyList<string> ModulosSemInformacao);

/// <summary>Limites do semáforo do cliente (RN19, RN20).</summary>
public sealed record LimitesDoSemaforo(TimeSpan Janela, double SucessoMinimo, int TentativasMinimas, int AtrasoMaximoMinutos, TimeSpan JanelaDoMqd)
{
    public static LimitesDoSemaforo Padrao { get; } = new(TimeSpan.FromHours(24), 0.95, 3, 15, TimeSpan.FromDays(7));
}

public sealed record FraseDoResultado(string Codigo, string Texto, DateTimeOffset Quando, Cor? Cor, string Banco, string Produto);

public sealed record ProdutoDoResultado(string Produto, string? Familia, Cor Cor, FraseDoResultado? Motivo);

public sealed record BancoDoResultado(string Banco, string OrganisationId, Cor Cor, IReadOnlyList<ProdutoDoResultado> Produtos);

public sealed record SecaoDoResultado(Direcao Direcao, IReadOnlyList<BancoDoResultado> Bancos);

public sealed record TextoProntoParaOCliente(string Codigo, string Texto);

/// <summary>O resultado do cliente, antes de ganhar o <c>buscaId</c> e o critério (RN18 a RN25).</summary>
public sealed record ResultadoDaBusca(
    Cor CorGeral,
    bool InformacaoFaltando,
    IReadOnlyList<SecaoDoResultado> Secoes,
    IReadOnlyList<FraseDoResultado> LinhaDoTempo,
    bool TemMais,
    TextoProntoParaOCliente OQueDizer);

/// <summary>Monta o resultado a partir dos fatos dos módulos. Não recalcula regra de módulo (PR04).</summary>
public static class MontadorDoResultado
{
    public const int MaximoDeFrases = 50;
    private const string BancoSemNome = "Banco não identificado";

    private sealed record Fato(
        Direcao Direcao,
        string OrganisationId,
        string Produto,
        string? Familia,
        string Codigo,
        DateTimeOffset Quando,
        bool DeEstado,
        bool AfetaCor,
        bool Tentativa,
        bool Sucesso,
        bool DoMqd,
        string? Quem = null)
    {
        public Cor? CorDaFrase => CatalogoDeFrases.Frase(Codigo).Cor;
    }

    public static ResultadoDaBusca Montar(DadosDosModulos dados, bool soConta, DateTimeOffset agora, LimitesDoSemaforo limites)
    {
        ArgumentNullException.ThrowIfNull(dados);
        ArgumentNullException.ThrowIfNull(limites);
        var nomes = Nomes(dados);
        var fatos = Traduzir(dados, limites).Where(f => !soConta || f.Produto == Produtos.Conta).ToList();
        var faltaModulo = dados.ModulosSemInformacao.Count > 0;

        var secoes = fatos
            .GroupBy(f => f.Direcao)
            .OrderBy(g => g.Key)
            .Select(direcao => new SecaoDoResultado(direcao.Key, [.. direcao
                .GroupBy(f => f.OrganisationId)
                .Select(banco => MontarBanco(banco.Key, nomes(banco.Key), [.. banco], agora, limites, faltaModulo))
                .OrderByDescending(b => b.Cor)
                .ThenBy(b => b.Banco, StringComparer.Ordinal)]))
            .ToList();

        var produtos = secoes.SelectMany(s => s.Bancos.SelectMany(b => b.Produtos.Select(p => (Secao: s, Banco: b, Produto: p)))).ToList();
        var corGeral = produtos.Select(p => p.Produto.Cor).DefaultIfEmpty(Cor.Cinza).Max();
        var informacaoFaltando = faltaModulo || produtos.Any(p => p.Produto.Cor == Cor.Cinza);
        var linha = LinhaDoTempo(fatos, nomes, agora);
        return new ResultadoDaBusca(
            corGeral,
            informacaoFaltando,
            secoes,
            [.. linha.Take(MaximoDeFrases)],
            linha.Count > MaximoDeFrases,
            OQueDizer(produtos));
    }

    private static Func<string, string> Nomes(DadosDosModulos dados)
    {
        var daTransmissora = dados.Consentimentos
            .Where(c => c.OrganisationId is not null && !string.IsNullOrWhiteSpace(c.NomeDaTransmissora))
            .GroupBy(c => c.OrganisationId!)
            .ToDictionary(g => g.Key, g => g.First().NomeDaTransmissora!, StringComparer.Ordinal);
        return organisationId =>
            dados.NomesDosBancos.TryGetValue(organisationId, out var nome) ? nome
            : daTransmissora.TryGetValue(organisationId, out var transmissora) ? transmissora
            : BancoSemNome;
    }

    private static IEnumerable<Fato> Traduzir(DadosDosModulos dados, LimitesDoSemaforo limites)
    {
        foreach (var consentimento in dados.Consentimentos.Where(c => c.OrganisationId is not null))
        {
            foreach (var fato in DoConsentimento(consentimento, dados.Consentimentos, limites))
            {
                yield return fato;
            }
        }

        foreach (var chamada in dados.Chamadas)
        {
            var direcao = chamada.Role == "SERVER" ? Direcao.Levou : Direcao.Trouxe;
            var banco = direcao == Direcao.Trouxe ? chamada.ServerOrgId : chamada.ClientOrgId;
            if (banco is not null && Produtos.DaFamilia(chamada.Familia) is { } produto)
            {
                var tentativa = chamada.Outcome != "cancelled-before-send";
                var sucesso = chamada.Outcome == "response" && chamada.StatusCode is >= 200 and < 300;
                yield return new Fato(direcao, banco, produto, chamada.Familia, CodigoDaChamada(chamada, direcao), chamada.Quando,
                    DeEstado: false, AfetaCor: true, tentativa, sucesso, DoMqd: false);
            }
        }

        foreach (var validacao in dados.Validacoes.Where(v => v.Resultado == "invalid"))
        {
            var direcao = validacao.Role == "SERVER" ? Direcao.Levou : Direcao.Trouxe;
            var banco = direcao == Direcao.Trouxe ? validacao.ServerOrgId : validacao.ClientOrgId;
            if (banco is not null && Produtos.DaFamilia(validacao.Familia) is { } produto)
            {
                yield return new Fato(direcao, banco, produto, validacao.Familia, direcao == Direcao.Trouxe ? "FR-23" : "FR-44",
                    validacao.Quando, DeEstado: false, AfetaCor: true, Tentativa: false, Sucesso: false, DoMqd: true);
            }
        }
    }

    private static IEnumerable<Fato> DoConsentimento(ConsentimentoDoColetor c, IReadOnlyList<ConsentimentoDoColetor> todos, LimitesDoSemaforo limites)
    {
        var banco = c.OrganisationId!;
        var produtos = c.Recursos.Select(r => Produtos.FamiliaDoRecurso(r.Tipo))
            .Concat(c.Fluxos.Select(f => f.Familia))
            .Select(f => (Familia: f, Produto: Produtos.DaFamilia(f)))
            .Where(p => p.Produto is not null)
            .DistinctBy(p => p.Produto)
            .ToList();
        if (produtos.Count == 0)
        {
            produtos.Add(("consents", Produtos.Autorizacao));
        }

        Fato Estado(string produto, string? familia, string codigo, DateTimeOffset quando, bool afetaCor = true, string? quem = null) =>
            new(Direcao.Trouxe, banco, produto, familia, codigo, quando, DeEstado: true, afetaCor, Tentativa: false, Sucesso: false, DoMqd: false, quem);

        // REJECTED só pesa no semáforo sem outro AUTHORISED do mesmo banco no lugar (RN19).
        var outroAutorizado = todos.Any(o => o != c && o.OrganisationId == banco && o.Status == "AUTHORISED");
        foreach (var (familia, produto) in produtos)
        {
            yield return c.Status switch
            {
                "AWAITING_AUTHORISATION" => Estado(produto!, familia, "FR-01", c.AtualizadoEm),
                "AUTHORISED" => Estado(produto!, familia, "FR-02", c.AtualizadoEm),
                "REJECTED" => Estado(produto!, familia, CodigoDaRecusa(c.Motivo), c.AtualizadoEm, !outroAutorizado, Quem(c.RejeitadoPor)),
                _ => Estado(produto!, familia, "FR-99", c.AtualizadoEm),
            };
        }

        foreach (var recurso in c.Recursos)
        {
            var familia = Produtos.FamiliaDoRecurso(recurso.Tipo);
            var codigo = recurso.Status switch
            {
                "UNAVAILABLE" => "FR-08",
                "TEMPORARILY_UNAVAILABLE" => "FR-09",
                "PENDING_AUTHORISATION" => "FR-10",
                _ => null,
            };
            if (codigo is not null && Produtos.DaFamilia(familia) is { } produto)
            {
                yield return Estado(produto, familia, codigo, c.AtualizadoEm);
            }
        }

        foreach (var fluxo in c.Fluxos)
        {
            var codigo = fluxo.Estado switch
            {
                "em_quarentena" => "FR-24",
                "bloqueado" => "FR-25",
                _ when fluxo.AtrasoMinutos > limites.AtrasoMaximoMinutos => "FR-27",
                _ => null,
            };
            if (codigo is not null && Produtos.DaFamilia(fluxo.Familia) is { } produto)
            {
                yield return Estado(produto, fluxo.Familia, codigo, fluxo.UltimaColetaEm ?? c.AtualizadoEm);
            }
        }
    }

    private static string CodigoDaRecusa(string? motivo) => motivo switch
    {
        "CUSTOMER_MANUALLY_REVOKED" => "FR-03",
        "CUSTOMER_MANUALLY_REJECTED" => "FR-04",
        "CONSENT_EXPIRED" => "FR-05",
        "CONSENT_MAX_DATE_REACHED" => "FR-06",
        _ => "FR-07",
    };

    private static string Quem(string? rejeitadoPor) => rejeitadoPor switch
    {
        "USER" => "o cliente",
        "TPP" => "o banco que recebe os dados",
        _ => "o banco onde estão os dados",
    };

    private static string CodigoDaChamada(ChamadaMedida c, Direcao direcao)
    {
        var trouxe = direcao == Direcao.Trouxe;
        switch (c.Outcome)
        {
            case "cancelled-before-send":
                return "FR-22";
            case "timeout":
                return trouxe ? "FR-15" : "FR-41";
            case "connection-failure":
                return trouxe ? "FR-18" : "FR-99";
        }

        var status = c.StatusCode ?? 0;
        if (status is >= 200 and < 300)
        {
            return trouxe ? "FR-11" : "FR-40";
        }

        if (trouxe && c.StatusOrigin == "intermediary")
        {
            return "FR-17";
        }

        return (trouxe, status) switch
        {
            (true, 429) => "FR-12",
            (true, 529) => "FR-13",
            (true, 423) => "FR-14",
            (true, 401 or 403) => "FR-19",
            (true, 404) => "FR-20",
            (true, 400 or 422) => "FR-21",
            (true, >= 500) => "FR-16",
            (false, 429 or 529) => "FR-42",
            (false, 423) => "FR-43",
            (false, >= 500) => "FR-41",
            _ => "FR-99",
        };
    }

    private static readonly HashSet<string> AmarelosDiretos = new(StringComparer.Ordinal) { "FR-12", "FR-13", "FR-14", "FR-42", "FR-43" };

    private static BancoDoResultado MontarBanco(string organisationId, string nome, List<Fato> fatos, DateTimeOffset agora, LimitesDoSemaforo limites, bool faltaModulo)
    {
        var produtos = fatos
            .GroupBy(f => f.Produto)
            .Select(p => MontarProduto(p.Key, nome, [.. p], agora, limites, faltaModulo))
            .OrderBy(p => p.Produto, StringComparer.Ordinal)
            .ToList();
        return new BancoDoResultado(nome, organisationId, produtos.Max(p => p.Cor), produtos);
    }

    private static ProdutoDoResultado MontarProduto(string produto, string banco, List<Fato> fatos, DateTimeOffset agora, LimitesDoSemaforo limites, bool faltaModulo)
    {
        // Fatos de estado valem sempre; chamadas só na janela; o MQD nos últimos 7 dias (RN19).
        var relevantes = fatos.Where(f =>
            (f.DeEstado && f.AfetaCor)
            || (!f.DeEstado && f.Quando >= agora - (f.DoMqd ? limites.JanelaDoMqd : limites.Janela))).ToList();
        var tentativas = relevantes.Count(f => f.Tentativa);
        var sucessos = relevantes.Count(f => f.Sucesso);

        var vermelho = relevantes.Any(f => f.DeEstado && f.CorDaFrase == Cor.Vermelho)
            || (tentativas >= limites.TentativasMinimas && sucessos == 0);
        var amarelo = relevantes.Any(f => (f.DeEstado && f.CorDaFrase == Cor.Amarelo) || AmarelosDiretos.Contains(f.Codigo) || f.DoMqd)
            || (tentativas > 0 && (double)sucessos / tentativas < limites.SucessoMinimo);
        var evidencia = sucessos > 0 || relevantes.Any(f => f.Codigo == "FR-02");
        var cor = vermelho ? Cor.Vermelho : amarelo ? Cor.Amarelo : evidencia ? Cor.Verde : Cor.Cinza;
        if (cor == Cor.Verde && faltaModulo)
        {
            // Nunca verde por falta de informação (RN14, PR12).
            cor = Cor.Cinza;
        }

        var familia = fatos[0].Familia;
        if (cor == Cor.Cinza)
        {
            return new ProdutoDoResultado(produto, familia, cor, null);
        }

        // O motivo é a frase do fato mais recente da cor do produto; na falta, a da falha mais recente.
        var motivo = relevantes.Where(f => f.CorDaFrase == cor).MaxBy(f => f.Quando)
            ?? relevantes.Where(f => f.Tentativa && !f.Sucesso).MaxBy(f => f.Quando)!;
        var quantidade = motivo.Sucesso ? sucessos : 1;
        return new ProdutoDoResultado(produto, familia, cor, new FraseDoResultado(
            motivo.Codigo,
            CatalogoDeFrases.Preencher(motivo.Codigo, null, banco, produto, quantidade, motivo.Quem),
            motivo.Quando,
            motivo.CorDaFrase,
            banco,
            produto));
    }

    private static List<FraseDoResultado> LinhaDoTempo(List<Fato> fatos, Func<string, string> nomes, DateTimeOffset agora) =>
        [.. fatos
            .GroupBy(f => (Dia: Quando.Dia(f.Quando), f.Direcao, f.OrganisationId, f.Produto, f.Codigo))
            .Select(grupo =>
            {
                var ultimo = grupo.MaxBy(f => f.Quando)!;
                var banco = nomes(ultimo.OrganisationId);
                var agrupado = ultimo.Codigo is "FR-11" or "FR-40";
                var quando = agrupado ? Busca.Quando.DoDia(ultimo.Quando, agora) : Busca.Quando.ComHora(ultimo.Quando, agora);
                var texto = CatalogoDeFrases.Preencher(ultimo.Codigo, quando, banco, ultimo.Produto, grupo.Count(), ultimo.Quem);
                return new FraseDoResultado(ultimo.Codigo, texto, ultimo.Quando, ultimo.CorDaFrase, banco, ultimo.Produto);
            })
            .OrderByDescending(f => f.Quando)
            .DistinctBy(f => f.Texto)];

    private static TextoProntoParaOCliente OQueDizer(List<(SecaoDoResultado Secao, BancoDoResultado Banco, ProdutoDoResultado Produto)> produtos)
    {
        var problemas = produtos
            .Where(p => p.Produto.Cor >= Cor.Amarelo)
            .OrderByDescending(p => p.Produto.Cor)
            .ThenByDescending(p => p.Produto.Motivo!.Quando)
            .ToList();
        if (problemas.Count > 0)
        {
            var pior = problemas[0];
            var codigo = CatalogoDeFrases.SituacaoDe(pior.Produto.Motivo!.Codigo);
            var outros = problemas
                .Select(p => (p.Secao.Direcao, p.Banco.OrganisationId))
                .Distinct()
                .Count(b => b != (pior.Secao.Direcao, pior.Banco.OrganisationId));
            return Texto(codigo, pior.Banco.Banco, pior.Produto.Produto, outros);
        }

        var verde = produtos.FirstOrDefault(p => p.Produto.Cor == Cor.Verde);
        if (verde.Produto is not null)
        {
            return Texto("OD-01", verde.Banco.Banco, verde.Produto.Produto, 0);
        }

        return produtos.Count > 0
            ? Texto("OD-09", produtos[0].Banco.Banco, produtos[0].Produto.Produto, 0)
            : Texto("OD-10", string.Empty, string.Empty, 0);
    }

    private static TextoProntoParaOCliente Texto(string codigo, string banco, string produto, int outros) =>
        new(codigo, CatalogoDeFrases.PreencherOQueDizer(codigo, banco, produto, outros));
}
