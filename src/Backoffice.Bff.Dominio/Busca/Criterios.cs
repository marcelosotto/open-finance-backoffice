using System.Text.RegularExpressions;

namespace Backoffice.Bff.Dominio.Busca;

/// <summary>Critério da busca do Atendimento (RN10).</summary>
public enum TipoDeCriterio
{
    Cpf,
    Cnpj,
    Consentimento,
    Protocolo,
    Conta,
}

/// <summary>A conta digitada: banco (COMPE), agência, número e dígito (RN12, C-01).</summary>
public sealed record ContaDigitada(string OrganisationId, string CompeCode, string Agencia, string Numero, string Digito);

/// <summary>Conferência de formato e dígito e a máscara para a tela (RN10, RN13).</summary>
public static partial class Criterios
{
    /// <summary>Códigos dos tipos, como no contrato.</summary>
    public static string Codigo(TipoDeCriterio tipo) => tipo switch
    {
        TipoDeCriterio.Cpf => "cpf",
        TipoDeCriterio.Cnpj => "cnpj",
        TipoDeCriterio.Consentimento => "consentimento",
        TipoDeCriterio.Protocolo => "protocolo",
        _ => "conta",
    };

    public static bool TentarLerTipo(string? codigo, out TipoDeCriterio tipo)
    {
        foreach (var candidato in Enum.GetValues<TipoDeCriterio>())
        {
            if (Codigo(candidato) == codigo)
            {
                tipo = candidato;
                return true;
            }
        }

        tipo = default;
        return false;
    }

    /// <summary>CPF com 11 dígitos e os dois verificadores conferidos.</summary>
    public static bool CpfValido(string? valor)
    {
        var digitos = Limpar(valor, alfanumerico: false);
        if (digitos.Length != 11 || digitos.Distinct().Count() == 1)
        {
            return false;
        }

        return Verificador(digitos[..9], 10) == digitos[9] - '0'
            && Verificador(digitos[..10], 11) == digitos[10] - '0';

        static int Verificador(string parte, int pesoInicial)
        {
            var total = 0;
            for (var i = 0; i < parte.Length; i++)
            {
                total += (parte[i] - '0') * (pesoInicial - i);
            }

            var resto = total % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
    }

    /// <summary>
    /// CNPJ com 14 posições, inclusive o alfanumérico: 12 letras ou dígitos e 2 verificadores. O valor de cada
    /// posição é o código ASCII menos 48, com pesos de 2 a 9 da direita para a esquerda.
    /// </summary>
    public static bool CnpjValido(string? valor)
    {
        var texto = Limpar(valor, alfanumerico: true);
        if (texto.Length != 14 || !char.IsAsciiDigit(texto[12]) || !char.IsAsciiDigit(texto[13]) || texto.Distinct().Count() == 1)
        {
            return false;
        }

        return Verificador(texto[..12]) == texto[12] - '0' && Verificador(texto[..13]) == texto[13] - '0';

        static int Verificador(string parte)
        {
            var total = 0;
            var peso = 2;
            for (var i = parte.Length - 1; i >= 0; i--)
            {
                total += (parte[i] - '0') * peso;
                peso = peso == 9 ? 2 : peso + 1;
            }

            var resto = total % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
    }

    /// <summary>O <c>consentId</c> no formato da API de consentimentos (F01): URN com até 256 caracteres.</summary>
    public static bool ConsentIdValido(string? valor) =>
        valor is { Length: > 0 and <= 256 } && ConsentId().IsMatch(valor);

    /// <summary>O protocolo é o <c>fapiInteractionId</c>, um UUID (F08).</summary>
    public static bool ProtocoloValido(string? valor) =>
        valor is { Length: 36 } && Guid.TryParseExact(valor, "D", out _);

    /// <summary>Conta: COMPE com 3 dígitos, agência com 4, número só com dígitos (até 20) e dígito alfanumérico.</summary>
    public static bool ContaValida(ContaDigitada? conta) =>
        conta is not null
        && Guid.TryParse(conta.OrganisationId, out _)
        && conta.CompeCode.Length == 3 && Digitos().IsMatch(conta.CompeCode)
        && conta.Agencia.Length == 4 && Digitos().IsMatch(conta.Agencia)
        && conta.Numero.Length <= 20 && Digitos().IsMatch(conta.Numero)
        && conta.Digito.Length == 1 && char.IsAsciiLetterOrDigit(conta.Digito[0]);

    /// <summary>Só os dígitos (ou letras e dígitos, em maiúscula, para o CNPJ).</summary>
    private static string Limpar(string? valor, bool alfanumerico) =>
        new([.. (valor ?? string.Empty)
            .Where(c => alfanumerico ? char.IsAsciiLetterOrDigit(c) : char.IsAsciiDigit(c))
            .Select(char.ToUpperInvariant)]);

    /// <summary>A máscara que volta para a tela: o valor em claro nunca volta (RN13).</summary>
    public static string Mascarar(TipoDeCriterio tipo, string? valor, ContaDigitada? conta) => tipo switch
    {
        TipoDeCriterio.Cpf => MascaraDoCpf(Limpar(valor, alfanumerico: false)),
        TipoDeCriterio.Cnpj => MascaraDoCnpj(Limpar(valor, alfanumerico: true)),
        TipoDeCriterio.Conta => $"agência {conta!.Agencia}, conta ****{conta.Numero[^Math.Min(2, conta.Numero.Length)..]}-{conta.Digito.ToUpperInvariant()}",
        TipoDeCriterio.Consentimento => "autorização " + valor,
        _ => "protocolo " + valor,
    };

    private static string MascaraDoCpf(string d) => $"***.{d[3..6]}.{d[6..9]}-**";

    private static string MascaraDoCnpj(string d) => $"**.{d[2..5]}.{d[5..8]}/{d[8..12]}-**";

    [GeneratedRegex(@"^urn:[a-zA-Z0-9][a-zA-Z0-9\-]{0,31}:[a-zA-Z0-9()+,\-.:=@;$_!*'%/?#]+$")]
    private static partial Regex ConsentId();

    [GeneratedRegex(@"^[0-9]+$")]
    private static partial Regex Digitos();
}
