namespace Backoffice.Bff.Dominio;

/// <summary>Classe de um campo de resposta, marcada no contrato com <c>x-classe</c> (ADR-003).</summary>
public enum ClasseDeCampo
{
    Agregado,
    Cliente,
    Tecnico,
    Corpo,
    CorpoBruto,
    Configuracao,
}

/// <summary>Códigos das classes e a tabela de quem vê o quê (ADR-004).</summary>
public static class ClassesDeCampo
{
    private static readonly Dictionary<string, ClasseDeCampo> PorCodigo = new(StringComparer.Ordinal)
    {
        ["agregado"] = ClasseDeCampo.Agregado,
        ["cliente"] = ClasseDeCampo.Cliente,
        ["tecnico"] = ClasseDeCampo.Tecnico,
        ["corpo"] = ClasseDeCampo.Corpo,
        ["corpo-bruto"] = ClasseDeCampo.CorpoBruto,
        ["configuracao"] = ClasseDeCampo.Configuracao,
    };

    private static readonly Dictionary<Perfil, ClasseDeCampo[]> PorPerfil = new()
    {
        [Perfil.Atendimento] = [ClasseDeCampo.Cliente],
        [Perfil.Configuracao] = [ClasseDeCampo.Agregado, ClasseDeCampo.Configuracao],
        // corpo-bruto não sai pelo corte comum: só pelo fluxo de justificativa (RN44, spec 004).
        [Perfil.Engenharia] =
        [
            ClasseDeCampo.Agregado, ClasseDeCampo.Cliente, ClasseDeCampo.Tecnico,
            ClasseDeCampo.Corpo, ClasseDeCampo.Configuracao,
        ],
    };

    /// <summary>Todas as classes, na ordem do ADR-004.</summary>
    public static IReadOnlyList<ClasseDeCampo> Todas { get; } = [.. PorCodigo.Values];

    /// <summary>Lê o código exato do contrato. Desconhecido devolve falso.</summary>
    public static bool TentarLer(string? codigo, out ClasseDeCampo classe) =>
        PorCodigo.TryGetValue(codigo ?? string.Empty, out classe);

    /// <summary>O código da classe no contrato.</summary>
    public static string Codigo(ClasseDeCampo classe) => PorCodigo.First(par => par.Value == classe).Key;

    /// <summary>A união das classes que os perfis veem (RN02, RN03).</summary>
    public static IReadOnlySet<ClasseDeCampo> Liberadas(IEnumerable<Perfil> perfis)
    {
        ArgumentNullException.ThrowIfNull(perfis);
        var classes = new HashSet<ClasseDeCampo>();
        foreach (var perfil in perfis)
        {
            classes.UnionWith(PorPerfil[perfil]);
        }

        return classes;
    }
}
