using System.Globalization;
using System.Text.RegularExpressions;
using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Qualidade;

/// <summary>O pedido de reprocessamento, como a T16 manda.</summary>
public sealed record PedidoDeReprocessamento(string? De, string? Ate, string? ReguaId, string? Motivo);

/// <summary>
/// O que o BFF confere nos pedidos do menu MQD antes de chamar o Validador MQD (spec 009, T10 a T16, RN35, RN47). A regra
/// de negócio é do módulo; aqui ficam só os limites da tela e do cabeçalho.
/// </summary>
public static partial class PedidosDoMqd
{
    /// <summary>O Validador MQD aceita até 500 caracteres em <c>X-Motivo</c> (RN82 dele).</summary>
    public const int MotivoMaximo = 500;

    /// <summary>O limite do arquivo do retorno oficial no Validador MQD.</summary>
    public const long ArquivoMaximoEmBytes = 5 * 1024 * 1024;

    public static readonly IReadOnlySet<string> Roles = new HashSet<string>(StringComparer.Ordinal) { "CLIENT", "SERVER" };

    public static readonly IReadOnlySet<string> EstadosDoErro = new HashSet<string>(StringComparer.Ordinal) { "novo", "ativo", "resolvido", "reaberto" };

    public static readonly IReadOnlySet<string> EstadosDoAlerta = new HashSet<string>(StringComparer.Ordinal) { "aberto", "reconhecido", "encerrado" };

    public static readonly IReadOnlySet<string> NiveisDoAlerta = new HashSet<string>(StringComparer.Ordinal) { "informativo", "amarelo", "vermelho" };

    public static readonly IReadOnlySet<string> Granularidades = new HashSet<string>(StringComparer.Ordinal) { "minuto", "hora", "dia" };

    public static readonly IReadOnlySet<string> Agrupamentos = new HashSet<string>(StringComparer.Ordinal) { "familia", "endpoint" };

    public static readonly IReadOnlySet<string> OrdensDosErros = new HashSet<string>(StringComparer.Ordinal) { "recentes", "impacto" };

    public static readonly IReadOnlySet<string> TiposDeRetorno = new HashSet<string>(StringComparer.Ordinal) { "tickets", "iqd" };

    /// <summary>O motivo de uma ação de operação no MQD: de 10 a 500 caracteres.</summary>
    public static string? ConferirMotivo(string? motivo) =>
        ItemDoSimulador.ConferirMotivo(motivo) ?? (motivo!.Trim().Length > MotivoMaximo ? $"Escreva o motivo em até {MotivoMaximo} caracteres" : null);

    /// <summary>O mês em AAAA-MM, de 01 a 12; vazio vale (o MQD usa o mês corrente).</summary>
    public static bool MesValido(string? mes) =>
        string.IsNullOrEmpty(mes) || (Mes().IsMatch(mes) && int.Parse(mes[5..], CultureInfo.InvariantCulture) is >= 1 and <= 12);

    /// <summary>A maior janela que o Validador MQD aceita nas consultas.</summary>
    public static readonly TimeSpan JanelaMaxima = TimeSpan.FromDays(90);

    /// <summary>
    /// O período das consultas (spec 011, seletor de período): vazio vale (o MQD usa o padrão da rota); senão, <c>de</c> e
    /// <c>ate</c> juntos, em data e hora, com o fim depois do início e até 90 dias.
    /// </summary>
    public static IReadOnlyList<ErroDoValor> ConferirPeriodo(string? de, string? ate)
    {
        if (string.IsNullOrEmpty(de) && string.IsNullOrEmpty(ate))
        {
            return [];
        }

        var erros = new List<ErroDoValor>();
        var inicio = Instante(de);
        if (inicio is null)
        {
            erros.Add(new("de", "Informe o início do período em data e hora."));
        }

        if (Instante(ate) is not { } fim)
        {
            erros.Add(new("ate", "Informe o fim do período em data e hora."));
        }
        else if (inicio is { } comeco)
        {
            if (fim <= comeco)
            {
                erros.Add(new("ate", "O fim do período precisa ser depois do início."));
            }
            else if (fim - comeco > JanelaMaxima)
            {
                erros.Add(new("ate", "Escolha um período de até 90 dias."));
            }
        }

        return erros;
    }

    /// <summary>Um filtro de valores fechados: vazio vale; senão, um dos permitidos.</summary>
    public static bool FiltroValido(string? valor, IReadOnlySet<string> permitidos)
    {
        ArgumentNullException.ThrowIfNull(permitidos);
        return string.IsNullOrEmpty(valor) || permitidos.Contains(valor);
    }

    /// <summary>A carga do retorno oficial: tipo conhecido, arquivo com conteúdo e até 5 MB, e o motivo.</summary>
    public static IReadOnlyList<ErroDoValor> ConferirRetorno(string? tipo, long? tamanhoDoArquivo, string? motivo)
    {
        var erros = new List<ErroDoValor>();
        if (tipo is null || !TiposDeRetorno.Contains(tipo))
        {
            erros.Add(new("tipo", "Escolha tickets ou iqd."));
        }

        if (tamanhoDoArquivo is not { } tamanho || tamanho <= 0)
        {
            erros.Add(new("arquivo", "Escolha o arquivo do retorno oficial."));
        }
        else if (tamanho > ArquivoMaximoEmBytes)
        {
            erros.Add(new("arquivo", "O arquivo passa de 5 MB."));
        }

        if (ConferirMotivo(motivo) is { } frase)
        {
            erros.Add(new("motivo", frase));
        }

        return erros;
    }

    /// <summary>O reprocessamento: período com início antes do fim, a régua e o motivo.</summary>
    public static IReadOnlyList<ErroDoValor> ConferirReprocessamento(PedidoDeReprocessamento pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        var erros = new List<ErroDoValor>();
        var de = Instante(pedido.De);
        var ate = Instante(pedido.Ate);
        if (de is null)
        {
            erros.Add(new("de", "Informe o início do período."));
        }

        if (ate is not { } fim)
        {
            erros.Add(new("ate", "Informe o fim do período."));
        }
        else if (de is { } inicio && fim <= inicio)
        {
            erros.Add(new("ate", "O fim do período precisa ser depois do início."));
        }

        if (string.IsNullOrWhiteSpace(pedido.ReguaId) || pedido.ReguaId.Trim().Length > 64)
        {
            erros.Add(new("reguaId", "Escolha a régua."));
        }

        if (ConferirMotivo(pedido.Motivo) is { } frase)
        {
            erros.Add(new("motivo", frase));
        }

        return erros;
    }

    private static DateTimeOffset? Instante(string? texto) =>
        DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instante) ? instante : null;

    [GeneratedRegex(@"^\d{4}-\d{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex Mes();
}
