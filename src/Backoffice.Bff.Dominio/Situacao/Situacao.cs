using System.Globalization;
using System.Text;
using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Dominio.Situacao;

/// <summary>Uma transmissora na saúde do Coletor (C-05), com a cor dele.</summary>
public sealed record TransmissoraNaSaude(string? OrganisationId, string Nome, Cor Cor, int AtrasoMinutos, int EmQuarentena, int Bloqueados);

/// <summary>Um alerta aberto do Coletor (C-10), no nível da plataforma.</summary>
public sealed record AlertaAberto(string? Nivel, DateTimeOffset AbertoEm, string? OrganisationId);

/// <summary>A saúde da coleta como o Coletor devolve: o semáforo dele, as transmissoras e os alertas abertos.</summary>
public sealed record SaudeDaColeta(Cor Semaforo, IReadOnlyList<TransmissoraNaSaude> Transmissoras, IReadOnlyList<AlertaAberto> Alertas);

public sealed record FraseDaSituacao(string Codigo, string Texto);

public sealed record BlocoDaSituacao(string Codigo, string Nome, Cor Cor, FraseDaSituacao Frase, string? Desde);

public sealed record BancoDaSituacao(string Banco, Cor Cor, FraseDaSituacao Frase);

/// <summary>A T00: cores e frases sobre a plataforma, sem dado de cliente nem número técnico.</summary>
public sealed record SituacaoDaPlataforma(
    DateTimeOffset AtualizadoEm,
    Cor Cor,
    bool InformacaoFaltando,
    FraseDaSituacao Frase,
    IReadOnlyList<BlocoDaSituacao> Blocos,
    IReadOnlyList<BancoDaSituacao> Bancos,
    FraseDaSituacao OQueDizer,
    string ResumoParaCopiar);

/// <summary>As frases da T00 no catálogo (seção "Situação da plataforma", ADR-008).</summary>
public static class CatalogoDaSituacao
{
    private static readonly Dictionary<string, string> Frases = new(StringComparer.Ordinal)
    {
        ["ST-01"] = "A coleta dos dados de outros bancos está funcionando.",
        ["ST-02"] = "O {banco} está demorando para responder. Os dados dele chegam com até {atraso} de atraso.",
        ["ST-03"] = "O {banco} está com instabilidade. Os dados dele podem demorar para chegar.",
        ["ST-04"] = "Paramos de buscar alguns dados do {banco}. A nossa equipe técnica vai olhar.",
        ["ST-05"] = "A coleta está com problema. A nossa equipe técnica vai olhar.",
        ["ST-06"] = "Os bancos simulados estão respondendo.",
        ["ST-07"] = "Os bancos simulados não estão respondendo.",
        ["ST-08"] = "Ainda sem informação.",
        ["ST-09"] = "Não conseguimos saber agora como está esta parte. Tente de novo em alguns minutos.",
        ["ST-10"] = "Tudo certo.",
        ["ST-11"] = "Os dados chegam com atraso.",
        ["ST-12"] = "O banco está com instabilidade.",
        ["ST-13"] = "Paramos de buscar alguns dados deste banco.",
        ["ST-20"] = "Tudo está funcionando.",
        ["ST-21"] = "Tudo o que conseguimos ver está funcionando, mas falta informação de uma parte.",
        ["ST-22"] = "Parte dos dados de outros bancos está chegando com atraso.",
        ["ST-23"] = "Uma parte da plataforma não está funcionando. A nossa equipe técnica vai olhar.",
        ["ST-24"] = "Não conseguimos saber agora como está a plataforma.",
        ["SD-01"] = "A plataforma está funcionando. Se os dados do cliente não aparecem, busque o cliente para ver o caso dele.",
        ["SD-02"] = "Os dados do {banco} podem demorar algumas horas para aparecer. Não é preciso fazer nada.",
        ["SD-03"] = "O {banco} está com instabilidade. Os dados devem aparecer assim que ele voltar ao normal. Não é preciso fazer nada.",
        ["SD-04"] = "Estamos com problema para buscar os dados do {banco}, e a nossa equipe técnica já está olhando. Não é preciso fazer nada por enquanto.",
        ["SD-05"] = "Não conseguimos ver agora a situação da plataforma. Busque o cliente para ver o caso dele ou tente de novo em alguns minutos.",
    };

    public static FraseDaSituacao Frase(string codigo, string banco = "", int atrasoMinutos = 0) =>
        new(codigo, Frases[codigo]
            .Replace("{banco}", banco, StringComparison.Ordinal)
            .Replace("{atraso}", Atraso(atrasoMinutos), StringComparison.Ordinal));

    /// <summary>"40 minutos", "1 hora", "2 horas" (arredonda as horas para cima).</summary>
    public static string Atraso(int minutos)
    {
        if (minutos < 60)
        {
            return minutos == 1 ? "1 minuto" : string.Create(CultureInfo.InvariantCulture, $"{minutos} minutos");
        }

        var horas = (minutos + 59) / 60;
        return horas == 1 ? "1 hora" : string.Create(CultureInfo.InvariantCulture, $"{horas} horas");
    }

    /// <summary>A palavra do semáforo (estados comuns): nunca só a cor.</summary>
    public static string Palavra(Cor cor) => cor switch
    {
        Cor.Verde => "Tudo certo",
        Cor.Amarelo => "Atenção",
        Cor.Vermelho => "Problema",
        _ => "Sem informação",
    };
}

/// <summary>
/// Monta a T00 a partir da saúde dos módulos, sem recalcular a cor de nenhum deles (PR04). Módulo sem informação
/// vira cinza e não derruba a tela (PR12, RN14); cinza não piora a cor geral, mas impede o "tudo certo" (RN19).
/// </summary>
public static class MontadorDaSituacao
{
    /// <summary>A partir de 15 minutos, o amarelo do banco é "atraso" (RN19); abaixo, "instabilidade".</summary>
    public const int AtrasoMinimo = 15;

    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    private static readonly Dictionary<string, string> NomesSemSaude = new(StringComparer.Ordinal)
    {
        ["mqd"] = "Qualidade (MQD)",
        ["pcm"] = "Métricas (PCM)",
    };

    /// <param name="coleta">A saúde do Coletor; nula com o Coletor fora do ar ou lento.</param>
    /// <param name="simuladorResponde">Nulo onde o Simulador não existe (RN40).</param>
    /// <param name="semSaude">Os módulos que ainda não informam a saúde (<c>mqd</c>, <c>pcm</c>): cinza.</param>
    public static SituacaoDaPlataforma Montar(SaudeDaColeta? coleta, bool? simuladorResponde, IEnumerable<string> semSaude, DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(semSaude);
        var bancos = (coleta?.Transmissoras ?? [])
            .OrderByDescending(t => t.Cor)
            .ThenByDescending(t => t.AtrasoMinutos)
            .ThenBy(t => t.Nome, StringComparer.Ordinal)
            .ToList();
        var pior = bancos.FirstOrDefault(t => t.Cor >= Cor.Amarelo);

        var blocos = new List<BlocoDaSituacao> { BlocoDaColeta(coleta, pior, agora) };
        if (simuladorResponde is { } responde)
        {
            blocos.Add(responde
                ? new("simulador", "Simulador", Cor.Verde, CatalogoDaSituacao.Frase("ST-06"), null)
                : new("simulador", "Simulador", Cor.Vermelho, CatalogoDaSituacao.Frase("ST-07"), null));
        }

        blocos.AddRange(semSaude.Select(m => new BlocoDaSituacao(m, NomesSemSaude[m], Cor.Cinza, CatalogoDaSituacao.Frase("ST-08"), null)));

        var cor = blocos.Max(b => b.Cor);
        var faltando = blocos.Any(b => b.Cor == Cor.Cinza);
        var frase = CatalogoDaSituacao.Frase(cor switch
        {
            Cor.Vermelho => "ST-23",
            Cor.Amarelo => "ST-22",
            Cor.Verde => faltando ? "ST-21" : "ST-20",
            _ => "ST-24",
        });
        var linhas = bancos.Select(t => new BancoDaSituacao(t.Nome, t.Cor, FraseDoBanco(t))).ToList();
        var oQueDizer = OQueDizer(coleta, pior, bancos);
        return new SituacaoDaPlataforma(agora, cor, faltando, frase, blocos, linhas, oQueDizer, Resumo(agora, cor, frase, blocos, linhas));
    }

    private static BlocoDaSituacao BlocoDaColeta(SaudeDaColeta? coleta, TransmissoraNaSaude? pior, DateTimeOffset agora)
    {
        if (coleta is null || coleta.Semaforo == Cor.Cinza)
        {
            return new("coleta", "Coleta", Cor.Cinza, CatalogoDaSituacao.Frase("ST-09"), null);
        }

        if (coleta.Semaforo == Cor.Verde)
        {
            return new("coleta", "Coleta", Cor.Verde, CatalogoDaSituacao.Frase("ST-01"), null);
        }

        var frase = pior switch
        {
            null => CatalogoDaSituacao.Frase("ST-05"),
            { Cor: Cor.Vermelho } => CatalogoDaSituacao.Frase("ST-04", pior.Nome),
            { AtrasoMinutos: >= AtrasoMinimo } => CatalogoDaSituacao.Frase("ST-02", pior.Nome, pior.AtrasoMinutos),
            _ => CatalogoDaSituacao.Frase("ST-03", pior.Nome),
        };

        // "desde": o alerta aberto mais antigo, amarelo ou vermelho, do pior banco (ou de qualquer um, sem banco).
        var desde = coleta.Alertas
            .Where(a => a.Nivel is "amarelo" or "vermelho" && (pior is null || a.OrganisationId == pior.OrganisationId))
            .Select(a => (DateTimeOffset?)a.AbertoEm)
            .Min();
        return new("coleta", "Coleta", coleta.Semaforo, frase, desde is { } inicio ? Desde(inicio, agora) : null);
    }

    private static FraseDaSituacao FraseDoBanco(TransmissoraNaSaude t) => t.Cor switch
    {
        Cor.Verde => CatalogoDaSituacao.Frase("ST-10"),
        Cor.Vermelho => CatalogoDaSituacao.Frase("ST-13"),
        Cor.Amarelo when t.AtrasoMinutos >= AtrasoMinimo => CatalogoDaSituacao.Frase("ST-11"),
        Cor.Amarelo => CatalogoDaSituacao.Frase("ST-12"),
        _ => CatalogoDaSituacao.Frase("ST-09"),
    };

    private static FraseDaSituacao OQueDizer(SaudeDaColeta? coleta, TransmissoraNaSaude? pior, List<TransmissoraNaSaude> bancos)
    {
        if (coleta is null)
        {
            return CatalogoDaSituacao.Frase("SD-05");
        }

        if (pior is null)
        {
            return CatalogoDaSituacao.Frase("SD-01");
        }

        var frase = pior switch
        {
            { Cor: Cor.Vermelho } => CatalogoDaSituacao.Frase("SD-04", pior.Nome),
            { AtrasoMinutos: >= AtrasoMinimo } => CatalogoDaSituacao.Frase("SD-02", pior.Nome),
            _ => CatalogoDaSituacao.Frase("SD-03", pior.Nome),
        };
        var outros = bancos.Count(t => t.Cor >= Cor.Amarelo) - 1;
        return outros switch
        {
            0 => frase,
            1 => frase with { Texto = frase.Texto + " Vimos também algo em mais 1 banco." },
            _ => frase with { Texto = frase.Texto + string.Create(CultureInfo.InvariantCulture, $" Vimos também algo em mais {outros} bancos.") },
        };
    }

    private static string Desde(DateTimeOffset inicio, DateTimeOffset agora)
    {
        var local = inicio.ToOffset(Brasilia);
        var hora = local.ToString("HH:mm", CultureInfo.InvariantCulture);
        return Quando.Dia(inicio) == Quando.Dia(agora)
            ? "desde " + hora
            : $"desde {local.ToString("dd/MM", CultureInfo.InvariantCulture)} às {hora}";
    }

    private static string Resumo(DateTimeOffset agora, Cor cor, FraseDaSituacao frase, List<BlocoDaSituacao> blocos, List<BancoDaSituacao> bancos)
    {
        var local = agora.ToOffset(Brasilia);
        var texto = new StringBuilder()
            .Append(CultureInfo.InvariantCulture, $"Situação da plataforma em {local:dd/MM} às {local:HH:mm} (horário de Brasília)").AppendLine()
            .Append(CultureInfo.InvariantCulture, $"Geral: {CatalogoDaSituacao.Palavra(cor)}. {frase.Texto}").AppendLine();
        foreach (var bloco in blocos)
        {
            var desde = bloco.Desde is null ? string.Empty : $" ({bloco.Desde})";
            texto.Append(CultureInfo.InvariantCulture, $"{bloco.Nome}: {CatalogoDaSituacao.Palavra(bloco.Cor)}. {bloco.Frase.Texto}{desde}").AppendLine();
        }

        foreach (var banco in bancos)
        {
            texto.Append(CultureInfo.InvariantCulture, $"{banco.Banco}: {CatalogoDaSituacao.Palavra(banco.Cor)}. {banco.Frase.Texto}").AppendLine();
        }

        return texto.ToString().TrimEnd();
    }
}
