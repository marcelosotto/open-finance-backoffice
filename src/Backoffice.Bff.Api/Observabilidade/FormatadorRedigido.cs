using System.Text;
using Backoffice.Bff.Dominio.Privacidade;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace Backoffice.Bff.Api.Observabilidade;

/// <summary>
/// Formatador do console que passa mensagem, escopos e exceção pelo <see cref="RedatorDeTexto"/>
/// antes de escrever (PR05, RNF02, FR-013).
/// </summary>
internal sealed class FormatadorRedigido() : ConsoleFormatter(Nome)
{
    public const string Nome = "redigido";

    public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider? scopeProvider, TextWriter textWriter)
    {
        var linha = new StringBuilder()
            .Append(Nivel(logEntry.LogLevel)).Append(": ")
            .Append(logEntry.Category).Append('[').Append(logEntry.EventId.Id).Append(']');
        scopeProvider?.ForEachScope((escopo, texto) => texto.Append(" => ").Append(Escopo(escopo)), linha);
        linha.Append(' ').Append(logEntry.Formatter(logEntry.State, logEntry.Exception));
        if (logEntry.Exception is not null)
        {
            linha.Append(' ').Append(logEntry.Exception);
        }

        textWriter.WriteLine(RedatorDeTexto.Redigir(linha.ToString()));
    }

    private static string Escopo(object? escopo) => escopo switch
    {
        IEnumerable<KeyValuePair<string, object>> pares => string.Join(", ", pares.Select(p => $"{p.Key}:{p.Value}")),
        _ => escopo?.ToString() ?? string.Empty,
    };

    private static string Nivel(LogLevel nivel) => nivel switch
    {
        LogLevel.Trace => "trce",
        LogLevel.Debug => "dbug",
        LogLevel.Information => "info",
        LogLevel.Warning => "warn",
        LogLevel.Error => "fail",
        LogLevel.Critical => "crit",
        _ => "none",
    };
}
