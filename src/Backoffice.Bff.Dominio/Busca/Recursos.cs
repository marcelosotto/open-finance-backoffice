namespace Backoffice.Bff.Dominio.Busca;

/// <summary>
/// Um fluxo do recurso, para a tela abrir o payload da última coleta (T02, ADR-013). <see cref="DeuCerto"/> é nulo
/// quando o fluxo nunca coletou; <see cref="TemPayload"/> diz se o Coletor guarda os registros do fluxo.
/// </summary>
public sealed record FluxoDoRecurso(
    string FluxoId,
    string Fluxo,
    string Nome,
    DateTimeOffset? UltimaColetaEm,
    bool? DeuCerto,
    DateOnly? DadosAte,
    bool TemPayload);

/// <summary>Um recurso do produto no banco: o <c>resourceId</c>, o tipo e o status do consentimento e os fluxos dele.</summary>
public sealed record RecursoDoProduto(string ResourceId, string? Tipo, string? Status, IReadOnlyList<FluxoDoRecurso> Fluxos);

/// <summary>Os fluxos do Coletor com nome para a tela e com payload guardado (RN47 do Coletor, ADR-013).</summary>
public static class FluxosDoColetor
{
    // Na ordem em que a tela mostra os fluxos de um recurso.
    private static readonly (string Codigo, string Nome)[] Catalogo =
    [
        ("transacoes", "Transações"),
        ("faturas", "Faturas"),
        ("pagamentos", "Pagamentos"),
        ("eventos", "Eventos"),
        ("saldos", "Saldos"),
        ("limites", "Limites"),
        ("dados", "Dados do produto"),
        ("parcelas", "Parcelas"),
        ("garantias", "Garantias"),
        ("recursos", "Recursos"),
    ];

    // Só os fluxos de lista têm os registros guardados na base de transações do Coletor.
    private static readonly HashSet<string> ComPayload = new(StringComparer.Ordinal) { "transacoes", "faturas", "pagamentos", "eventos" };

    /// <summary>O nome do fluxo para a tela; um código desconhecido fica como veio.</summary>
    public static string Nome(string fluxo) =>
        Array.FindIndex(Catalogo, f => f.Codigo == fluxo) is var i and >= 0 ? Catalogo[i].Nome : fluxo;

    /// <summary>Verdadeiro para os fluxos com registros guardados: transações, faturas, pagamentos e eventos.</summary>
    public static bool TemPayload(string fluxo) => ComPayload.Contains(fluxo);

    /// <summary>A posição do fluxo no catálogo; o desconhecido vai depois de todos.</summary>
    public static int Ordem(string fluxo) =>
        Array.FindIndex(Catalogo, f => f.Codigo == fluxo) is var i and >= 0 ? i : Catalogo.Length;
}

/// <summary>
/// Os recursos de um produto num banco (T02, ADR-013): os <c>resourceId</c> distintos dos fluxos da família do produto
/// nos consentimentos do banco, com o tipo e o status de <c>recursos[]</c> do mesmo consentimento.
/// </summary>
public static class RecursosDoProduto
{
    public static IReadOnlyList<RecursoDoProduto> Montar(string produto, IReadOnlyList<ConsentimentoDoColetor> consentimentos)
    {
        ArgumentNullException.ThrowIfNull(consentimentos);
        return [.. consentimentos
            .SelectMany(c => c.Fluxos
                .Where(f => f.ResourceId is not null && f.FluxoId is not null && f.Fluxo is not null && Produtos.DaFamilia(f.Familia) == produto)
                .Select(f => (Consentimento: c, Fluxo: f)))
            .GroupBy(p => p.Fluxo.ResourceId!, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(Recurso)];
    }

    private static RecursoDoProduto Recurso(IGrouping<string, (ConsentimentoDoColetor Consentimento, FluxoDoColetor Fluxo)> grupo)
    {
        var recurso = grupo
            .SelectMany(p => p.Consentimento.Recursos)
            .FirstOrDefault(r => r.ResourceId == grupo.Key);
        var fluxos = grupo
            .Select(p => p.Fluxo)
            // O mesmo fluxo em dois consentimentos (o antigo e o novo): vale o que coletou por último.
            .GroupBy(f => f.FluxoId!, StringComparer.Ordinal)
            .Select(g => g.MaxBy(f => f.UltimaColetaEm)!)
            .OrderBy(f => FluxosDoColetor.Ordem(f.Fluxo!))
            .ThenBy(f => f.Fluxo, StringComparer.Ordinal)
            .Select(f => new FluxoDoRecurso(
                f.FluxoId!,
                f.Fluxo!,
                FluxosDoColetor.Nome(f.Fluxo!),
                f.UltimaColetaEm,
                f.UltimaColetaEm is null ? null : f.UltimoDesfecho == "sucesso",
                f.DataCoberta,
                FluxosDoColetor.TemPayload(f.Fluxo!)));
        return new RecursoDoProduto(grupo.Key, recurso?.Tipo, recurso?.Status, [.. fluxos]);
    }
}
