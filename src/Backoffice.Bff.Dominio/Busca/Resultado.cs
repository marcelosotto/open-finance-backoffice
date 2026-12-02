using System.Globalization;
using System.Text;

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

/// <summary>Um recurso do consentimento (C-04): o <c>type</c> e o <c>status</c> oficiais e o <c>resourceId</c>.</summary>
public sealed record RecursoDoColetor(string? Tipo, string? Status, string? ResourceId = null);

/// <summary>
/// Um fluxo do consentimento, com o resultado da última coleta (C-04). <see cref="Familia"/> já vem com o nome oficial
/// (<see cref="Produtos.FamiliaDoFluxo"/>); <see cref="UltimoDesfecho"/> e <see cref="UltimoCodigoDeErro"/> são os valores
/// do Coletor (<c>sucesso</c>, <c>timeout</c>, <c>falha_transitoria</c> com <c>503</c>, e assim por diante).
/// </summary>
public sealed record FluxoDoColetor(
    string? Familia,
    string? Estado,
    DateTimeOffset? UltimaColetaEm,
    int AtrasoMinutos,
    string? Fluxo = null,
    string? UltimoDesfecho = null,
    string? UltimoCodigoDeErro = null,
    int FalhasSeguidas = 0,
    DateOnly? DataCoberta = null,
    DateTimeOffset? ProximoVencimento = null,
    string? Motivo = null,
    string? FluxoId = null,
    string? ResourceId = null);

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

/// <summary>
/// O produto no banco, com a situação curta da tabela da T02 e, quando o Coletor busca o produto, o resumo das coletas
/// dele.
/// </summary>
public sealed record ProdutoDoResultado(string Produto, string? Familia, Cor Cor, FraseDoResultado? Motivo, string Situacao, ColetaDoProduto? Coleta = null)
{
    /// <summary>Os recursos do produto no banco, com os fluxos de cada um (T02, detalhe do recurso). Vazio sem fluxo no Coletor.</summary>
    public IReadOnlyList<RecursoDoProduto> Recursos { get; init; } = [];
}

/// <summary>
/// O resumo das coletas de um produto, juntando os fluxos dele: a coleta mais recente, a menor data coberta
/// (até onde todos os dados chegam), se todas deram certo, a maior sequência de falhas e a próxima tentativa mais cedo.
/// </summary>
public sealed record ColetaDoProduto(DateTimeOffset UltimaColetaEm, DateOnly? DadosAte, bool DeuCerto, int FalhasSeguidas, DateTimeOffset? ProximaTentativa);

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
        string? Quem = null,
        bool DaColeta = false,
        string? Fluxo = null,
        DateOnly? DataCoberta = null,
        string? Complemento = null,
        bool NaLinhaDoTempo = true,
        int FalhasSeguidas = 0,
        DateTimeOffset? ProximaTentativa = null)
    {
        public Cor? CorDaFrase => CatalogoDeFrases.Frase(Codigo).Cor;

        public string Texto(string? quando, string banco, int quantidade) =>
            CatalogoDeFrases.Preencher(Codigo, quando, banco, Produto, quantidade, Quem, Fluxo, DataCoberta) + Complemento;
    }

    public static ResultadoDaBusca Montar(DadosDosModulos dados, bool soConta, DateTimeOffset agora, LimitesDoSemaforo limites)
    {
        ArgumentNullException.ThrowIfNull(dados);
        ArgumentNullException.ThrowIfNull(limites);
        var nomes = Nomes(dados);
        var fatos = SemRepetirOPcm([.. Traduzir(dados, agora, limites).Where(f => !soConta || f.Produto == Produtos.Conta)]);
        var faltaModulo = dados.ModulosSemInformacao.Count > 0;

        var secoes = fatos
            .GroupBy(f => f.Direcao)
            .OrderBy(g => g.Key)
            .Select(direcao => new SecaoDoResultado(direcao.Key, [.. direcao
                .GroupBy(f => f.OrganisationId)
                .Select(banco => MontarBanco(banco.Key, nomes(banco.Key), [.. banco], agora, limites, faltaModulo,
                    direcao.Key == Direcao.Trouxe ? [.. dados.Consentimentos.Where(c => c.OrganisationId == banco.Key)] : []))
                .OrderByDescending(b => b.Cor)
                .ThenBy(b => b.Banco, StringComparer.Ordinal)]))
            .ToList();

        var produtos = secoes.SelectMany(s => s.Bancos.SelectMany(b => b.Produtos.Select(p => (Secao: s, Banco: b, Produto: p)))).ToList();
        var corGeral = produtos.Select(p => p.Produto.Cor).DefaultIfEmpty(Cor.Cinza).Max();
        var informacaoFaltando = faltaModulo || produtos.Any(p => p.Produto.Cor == Cor.Cinza);
        var linha = LinhaDoTempo([.. fatos.Where(f => f.NaLinhaDoTempo)], nomes, agora);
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

    private static IEnumerable<Fato> Traduzir(DadosDosModulos dados, DateTimeOffset agora, LimitesDoSemaforo limites)
    {
        foreach (var consentimento in dados.Consentimentos.Where(c => c.OrganisationId is not null))
        {
            foreach (var fato in DoConsentimento(consentimento, dados.Consentimentos, agora, limites))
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

    private static IEnumerable<Fato> DoConsentimento(ConsentimentoDoColetor c, IReadOnlyList<ConsentimentoDoColetor> todos, DateTimeOffset agora, LimitesDoSemaforo limites)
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
            if (Produtos.DaFamilia(fluxo.Familia) is not { } produto)
            {
                continue;
            }

            var codigo = fluxo.Estado switch
            {
                "em_quarentena" => "FR-24",
                // O bloqueio por recurso indisponível não é a autorização: é o produto que acabou no banco.
                "bloqueado" => fluxo.Motivo == "recurso_indisponivel" ? "FR-08" : "FR-25",
                _ when fluxo.AtrasoMinutos > limites.AtrasoMaximoMinutos => "FR-27",
                _ => null,
            };
            if (codigo is not null)
            {
                yield return Estado(produto, fluxo.Familia, codigo, fluxo.UltimaColetaEm ?? c.AtualizadoEm);
            }

            if (ResultadoDaColeta(banco, produto, fluxo, agora) is { } resultado)
            {
                yield return resultado;
            }
        }
    }

    /// <summary>
    /// O resultado da última coleta do fluxo, enquanto o PCM não está ligado (ADR-012). Vale como fato de estado: é a
    /// situação de agora, por mais antiga que seja a coleta. O fluxo bloqueado já diz o motivo (FR-25, FR-08), o
    /// desligado não é mais buscado e o de recursos não é um produto.
    /// </summary>
    private static Fato? ResultadoDaColeta(string banco, string produto, FluxoDoColetor fluxo, DateTimeOffset agora)
    {
        if (fluxo.UltimoDesfecho is not { } desfecho || fluxo.UltimaColetaEm is not { } quando
            || fluxo.Estado is "bloqueado" or "desligado" || fluxo.Familia == "resources")
        {
            return null;
        }

        var sucesso = desfecho == "sucesso";
        var codigo = sucesso ? (fluxo.DataCoberta is null ? "FR-29" : "FR-28") : CodigoDaColeta(desfecho, fluxo.UltimoCodigoDeErro);
        return new Fato(Direcao.Trouxe, banco, produto, fluxo.Familia, codigo, quando, DeEstado: true, AfetaCor: true,
            Tentativa: false, Sucesso: false, DoMqd: false, DaColeta: true, Fluxo: fluxo.Fluxo, DataCoberta: fluxo.DataCoberta,
            Complemento: sucesso ? null : Complemento(fluxo, codigo, agora),
            FalhasSeguidas: sucesso ? 0 : fluxo.FalhasSeguidas,
            ProximaTentativa: !sucesso && fluxo.Estado == "ativo" && fluxo.ProximoVencimento > agora ? fluxo.ProximoVencimento : null);
    }

    // Os desfechos e os códigos de erro do Coletor (DesfechoDaColeta e ExecucaoDaColeta, no repositório dele).
    private static string CodigoDaColeta(string desfecho, string? erro) => desfecho switch
    {
        "aguardando_retry" => "FR-12",
        "sem_cota" or "limite_mensal" => "FR-14",
        "timeout" => "FR-15",
        "recurso_indisponivel_temporario" => erro == "STATUS_RESOURCE_PENDING_AUTHORISATION" ? "FR-10" : "FR-09",
        "recurso_indisponivel" => "FR-08",
        "nao_autorizado" => "FR-19",
        "paginacao_recusada" or "parametro_invalido" => "FR-21",
        "falha_transitoria" => erro switch
        {
            "rede" => "FR-18",
            "token_do_proxy_recusado" => "FR-17",
            _ when int.TryParse(erro, NumberStyles.None, CultureInfo.InvariantCulture, out var status) => CodigoDoStatus(true, status),
            _ => "FR-99",
        },
        // falha_no_envio, operacao_fora_do_catalogo e qualquer desfecho novo.
        _ => "FR-99",
    };

    /// <summary>" Já são 3 falhas seguidas. A próxima tentativa é hoje às 10:15." Sem nada a dizer, nulo.</summary>
    private static string? Complemento(FluxoDoColetor fluxo, string codigo, DateTimeOffset agora)
    {
        var texto = new StringBuilder();
        if (fluxo.FalhasSeguidas >= 2)
        {
            texto.Append(CultureInfo.InvariantCulture, $" Já são {fluxo.FalhasSeguidas} falhas seguidas.");
        }

        // No limite do mês, a frase já diz que volta no mês que vem.
        if (fluxo.Estado == "ativo" && codigo != "FR-14" && fluxo.ProximoVencimento is { } proxima && proxima > agora)
        {
            var quando = Busca.Quando.ComHora(proxima, agora);
            texto.Append(CultureInfo.InvariantCulture, $" A próxima tentativa é {char.ToLowerInvariant(quando[0])}{quando[1..]}.");
        }

        return texto.Length == 0 ? null : texto.ToString();
    }

    /// <summary>
    /// A falha da coleta que o PCM também mediu no mesmo dia, com a mesma frase, sai da linha do tempo para não aparecer
    /// duas vezes; continua valendo para a cor e para o motivo do produto (ADR-012).
    /// </summary>
    private static List<Fato> SemRepetirOPcm(List<Fato> fatos)
    {
        var doPcm = fatos
            .Where(f => !f.DeEstado && !f.DoMqd)
            .Select(f => (f.Direcao, f.OrganisationId, f.Produto, f.Codigo, Dia: Busca.Quando.Dia(f.Quando)))
            .ToHashSet();
        return [.. fatos.Select(f => f.DaColeta && doPcm.Contains((f.Direcao, f.OrganisationId, f.Produto, f.Codigo, Busca.Quando.Dia(f.Quando)))
            ? f with { NaLinhaDoTempo = false }
            : f)];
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

        return CodigoDoStatus(trouxe, status);
    }

    // O status de uma falha, para o PCM e para o código de erro do Coletor (FR-12 a FR-21, FR-41 a FR-43).
    private static string CodigoDoStatus(bool trouxe, int status) =>
        (trouxe, status) switch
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

    private static readonly HashSet<string> AmarelosDiretos = new(StringComparer.Ordinal) { "FR-12", "FR-13", "FR-14", "FR-42", "FR-43" };

    private static BancoDoResultado MontarBanco(string organisationId, string nome, List<Fato> fatos, DateTimeOffset agora, LimitesDoSemaforo limites,
        bool faltaModulo, List<ConsentimentoDoColetor> consentimentos)
    {
        var produtos = fatos
            .GroupBy(f => f.Produto)
            .Select(p => MontarProduto(p.Key, nome, [.. p], agora, limites, faltaModulo) with { Recursos = RecursosDoProduto.Montar(p.Key, consentimentos) })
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
        // Evidência de verde: uma chamada que deu certo, a autorização (FR-02) ou a última coleta com sucesso (FR-28, FR-29).
        var evidencia = sucessos > 0 || relevantes.Any(f => f.DeEstado && f.CorDaFrase == Cor.Verde);
        var cor = vermelho ? Cor.Vermelho : amarelo ? Cor.Amarelo : evidencia ? Cor.Verde : Cor.Cinza;
        if (cor == Cor.Verde && faltaModulo)
        {
            // Nunca verde por falta de informação (RN14, PR12).
            cor = Cor.Cinza;
        }

        var familia = fatos[0].Familia;
        var coleta = Coleta(fatos);
        if (cor == Cor.Cinza)
        {
            return new ProdutoDoResultado(produto, familia, cor, null, Situacao(cor, null, coleta), coleta);
        }

        // O motivo é a frase do fato mais recente da cor do produto; na falta, a da falha mais recente.
        var motivo = relevantes.Where(f => f.CorDaFrase == cor).MaxBy(f => f.Quando)
            ?? relevantes.Where(f => f.Tentativa && !f.Sucesso).MaxBy(f => f.Quando)!;
        var quantidade = motivo.Sucesso ? sucessos : 1;
        return new ProdutoDoResultado(produto, familia, cor, new FraseDoResultado(
            motivo.Codigo,
            motivo.Texto(null, banco, quantidade),
            motivo.Quando,
            motivo.CorDaFrase,
            banco,
            produto), Situacao(cor, motivo.Codigo, coleta), coleta);
    }

    private static ColetaDoProduto? Coleta(List<Fato> fatos)
    {
        var coletas = fatos.Where(f => f.DaColeta).ToList();
        if (coletas.Count == 0)
        {
            return null;
        }

        var cobertas = coletas.Where(f => f.DataCoberta is not null).Select(f => f.DataCoberta!.Value).ToList();
        var proximas = coletas.Where(f => f.ProximaTentativa is not null).Select(f => f.ProximaTentativa!.Value).ToList();
        return new ColetaDoProduto(
            coletas.Max(f => f.Quando),
            cobertas.Count == 0 ? null : cobertas.Min(),
            coletas.All(f => f.Codigo is "FR-28" or "FR-29"),
            coletas.Max(f => f.FalhasSeguidas),
            proximas.Count == 0 ? null : proximas.Min());
    }

    /// <summary>A situação curta da tabela da T02 (catálogo de frases, "Situação curta").</summary>
    private static string Situacao(Cor cor, string? motivo, ColetaDoProduto? coleta) => (cor, coleta) switch
    {
        (Cor.Cinza, _) => "Sem informação",
        (_, { DeuCerto: false, FalhasSeguidas: >= 2 }) => string.Create(CultureInfo.InvariantCulture, $"Falhou {coleta.FalhasSeguidas} vezes seguidas"),
        (Cor.Verde, { DeuCerto: false }) => "Última coleta falhou",
        (Cor.Verde, null) when motivo == "FR-02" => "Sem coleta",
        (Cor.Verde, _) => "Em dia",
        (Cor.Amarelo, _) => "Atenção",
        _ => "Com problema",
    };

    private static List<FraseDoResultado> LinhaDoTempo(List<Fato> fatos, Func<string, string> nomes, DateTimeOffset agora) =>
        [.. fatos
            .GroupBy(f => (Dia: Quando.Dia(f.Quando), f.Direcao, f.OrganisationId, f.Produto, f.Codigo, f.Fluxo))
            .Select(grupo =>
            {
                var ultimo = grupo.MaxBy(f => f.Quando)!;
                var banco = nomes(ultimo.OrganisationId);
                var agrupado = ultimo.Codigo is "FR-11" or "FR-40";
                var quando = agrupado ? Busca.Quando.DoDia(ultimo.Quando, agora) : Busca.Quando.ComHora(ultimo.Quando, agora);
                var texto = ultimo.Texto(quando, banco, grupo.Count());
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
