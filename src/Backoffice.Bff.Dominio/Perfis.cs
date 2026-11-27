namespace Backoffice.Bff.Dominio;

/// <summary>Os três perfis do back-office (RN02).</summary>
public enum Perfil
{
    Atendimento,
    Configuracao,
    Engenharia,
}

/// <summary>Leitura e código dos perfis (RN02).</summary>
public static class Perfis
{
    private static readonly Dictionary<string, Perfil> PorCodigo = new(StringComparer.OrdinalIgnoreCase)
    {
        ["atendimento"] = Perfil.Atendimento,
        ["configuracao"] = Perfil.Configuracao,
        ["engenharia"] = Perfil.Engenharia,
    };

    /// <summary>Todos os perfis, na ordem da matriz.</summary>
    public static IReadOnlyList<Perfil> Todos { get; } = [Perfil.Atendimento, Perfil.Configuracao, Perfil.Engenharia];

    /// <summary>O código do perfil no contrato e no token.</summary>
    public static string Codigo(Perfil perfil) => perfil switch
    {
        Perfil.Atendimento => "atendimento",
        Perfil.Configuracao => "configuracao",
        _ => "engenharia",
    };

    /// <summary>Lê um código, sem diferença de maiúscula e sem espaços. Desconhecido devolve falso.</summary>
    public static bool TentarLer(string? codigo, out Perfil perfil) =>
        PorCodigo.TryGetValue(codigo?.Trim() ?? string.Empty, out perfil);

    /// <summary>Lê vários códigos; os desconhecidos são ignorados (RN02).</summary>
    public static IReadOnlySet<Perfil> Ler(IEnumerable<string?> codigos)
    {
        ArgumentNullException.ThrowIfNull(codigos);
        var perfis = new SortedSet<Perfil>();
        foreach (var codigo in codigos)
        {
            if (TentarLer(codigo, out var perfil))
            {
                perfis.Add(perfil);
            }
        }

        return perfis;
    }

    /// <summary>Lê uma lista separada por vírgula, como em <c>X-Perfil-Teste</c>.</summary>
    public static IReadOnlySet<Perfil> LerLista(string? lista) =>
        Ler((lista ?? string.Empty).Split(','));
}
