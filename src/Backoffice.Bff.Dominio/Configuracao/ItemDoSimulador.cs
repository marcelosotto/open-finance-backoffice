using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Backoffice.Bff.Dominio.Configuracao;

/// <summary>O valor que a tela vê e muda de um banco simulado (T40, T42).</summary>
public sealed record BancoSimulado(string Nome, string Perfil, string Situacao, IReadOnlyList<string> AnomaliasLigadas);

/// <summary>O pedido de mudança: só o que veio no corpo muda (RN32).</summary>
public sealed record MudancaDoBanco(string? Perfil, IReadOnlyList<string>? AnomaliasLigadas);

/// <summary>O que o BFF manda ao Simulador: só o que mudou (spec 004).</summary>
public sealed record PlanoDaMudanca(string? NovoPerfil, IReadOnlyList<string> Ligar, IReadOnlyList<string> Desligar)
{
    public bool Vazio => NovoPerfil is null && Ligar.Count == 0 && Desligar.Count == 0;
}

/// <summary>
/// O item <c>simulador.instituicoes.{endereco}</c> (spec 004): a chave, a versão calculada pelo BFF, já que o
/// Simulador não devolve ETag (T-04), e o plano do que mudar.
/// </summary>
public static partial class ItemDoSimulador
{
    public const string Prefixo = "simulador.instituicoes.";
    public const int MotivoMinimo = 10;
    public const int MotivoMaximo = 1000;

    /// <summary>O endereço do banco na chave, ou nulo se a chave não for de banco simulado ou for inválida.</summary>
    public static string? Endereco(string? chave) =>
        chave is not null && chave.StartsWith(Prefixo, StringComparison.Ordinal) && Endereco().IsMatch(chave[Prefixo.Length..])
            ? chave[Prefixo.Length..]
            : null;

    /// <summary>A versão do valor: o mesmo valor dá sempre a mesma versão; qualquer diferença a muda (RN31).</summary>
    public static string Versao(BancoSimulado banco)
    {
        ArgumentNullException.ThrowIfNull(banco);
        var canonico = string.Join('\n', banco.Nome, banco.Perfil, banco.Situacao, string.Join(',', banco.AnomaliasLigadas.Order(StringComparer.Ordinal)));
        return "\"" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonico)))[..16] + "\"";
    }

    /// <summary>A frase do motivo inválido, ou nula se o motivo serve (RN35, <c>X-Motivo</c> de 10 a 1000).</summary>
    public static string? ConferirMotivo(string? motivo) =>
        motivo?.Trim() is { Length: >= MotivoMinimo and <= MotivoMaximo } ? null : "Escreva o motivo da mudança";

    /// <summary>O que mandar ao Simulador: o perfil se mudou e as anomalias a ligar e a desligar.</summary>
    public static PlanoDaMudanca Planejar(BancoSimulado atual, MudancaDoBanco mudanca)
    {
        ArgumentNullException.ThrowIfNull(atual);
        ArgumentNullException.ThrowIfNull(mudanca);
        var perfil = mudanca.Perfil is { } p && p != atual.Perfil ? p : null;
        var desejadas = mudanca.AnomaliasLigadas ?? atual.AnomaliasLigadas;
        return new PlanoDaMudanca(
            perfil,
            [.. desejadas.Except(atual.AnomaliasLigadas, StringComparer.Ordinal).Distinct(StringComparer.Ordinal)],
            [.. atual.AnomaliasLigadas.Except(desejadas, StringComparer.Ordinal)]);
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,62}$")]
    private static partial Regex Endereco();
}
