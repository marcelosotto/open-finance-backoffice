using System.Text.RegularExpressions;

namespace Backoffice.Bff.Dominio.Privacidade;

/// <summary>
/// Troca por uma marca o que parece documento ou token num texto de log (PR05, RNF02): CPF com ou sem
/// pontuação, CNPJ numérico com ou sem pontuação, CNPJ alfanumérico formatado e <c>Bearer &lt;token&gt;</c>.
/// </summary>
public static partial class RedatorDeTexto
{
    /// <summary>A marca que entra no lugar do valor.</summary>
    public const string Marca = "[redigido]";

    /// <summary>Devolve o texto sem documento nem token. Nulo vira vazio.</summary>
    public static string Redigir(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return string.Empty;
        }

        var redigido = Token().Replace(texto, "Bearer " + Marca);
        redigido = CnpjFormatado().Replace(redigido, Marca);
        redigido = CpfFormatado().Replace(redigido, Marca);
        return SoDigitos().Replace(redigido, Marca);
    }

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase)]
    private static partial Regex Token();

    // CNPJ formatado, numérico ou alfanumérico: AA.AAA.AAA/AAAA-DD.
    [GeneratedRegex(@"(?<![0-9A-Za-z])[0-9A-Z]{2}\.[0-9A-Z]{3}\.[0-9A-Z]{3}/[0-9A-Z]{4}-[0-9]{2}(?![0-9A-Za-z])")]
    private static partial Regex CnpjFormatado();

    // CPF formatado: 000.000.000-00.
    [GeneratedRegex(@"(?<![0-9])[0-9]{3}\.[0-9]{3}\.[0-9]{3}-[0-9]{2}(?![0-9])")]
    private static partial Regex CpfFormatado();

    // CPF (11) ou CNPJ (14) só com dígitos.
    [GeneratedRegex(@"(?<![0-9])(?:[0-9]{14}|[0-9]{11})(?![0-9])")]
    private static partial Regex SoDigitos();
}
