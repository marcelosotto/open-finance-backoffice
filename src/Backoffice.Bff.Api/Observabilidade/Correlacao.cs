namespace Backoffice.Bff.Api.Observabilidade;

/// <summary>
/// <c>X-Correlation-Id</c> em todo pedido (RNF07): aceito do portal (até 100 caracteres) ou gerado,
/// devolvido na resposta e posto no escopo do log.
/// </summary>
internal sealed class Correlacao(RequestDelegate proximo, ILogger<Correlacao> log)
{
    public const string Cabecalho = "X-Correlation-Id";
    private const string Chave = "correlacao";

    public async Task InvokeAsync(HttpContext contexto)
    {
        var recebido = contexto.Request.Headers[Cabecalho].ToString();
        var id = recebido.Length is > 0 and <= 100 && recebido.All(c => !char.IsControl(c))
            ? recebido
            : Guid.NewGuid().ToString();
        contexto.Items[Chave] = id;
        // Na hora do envio: o manipulador de erro limpa os cabeçalhos antes de escrever o 500.
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers[Cabecalho] = id;
            return Task.CompletedTask;
        });
        using (log.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await proximo(contexto).ConfigureAwait(false);
        }
    }

    public static string? Ler(HttpContext contexto) => contexto.Items[Chave] as string;
}
