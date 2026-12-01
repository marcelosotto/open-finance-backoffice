using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;
using Backoffice.Bff.Infra.Contrato;

// Dublê de um módulo (research R7, contracts/dubles.md): responde cada operação do contrato com a resposta
// montada em arquivo (Dubles:Respostas, spec 002), com o exemplo dela ou com um exemplo montado do esquema.
// Não guarda estado nem valida corpo.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var caminho = app.Configuration["Dubles:Contrato"]
    ?? throw new InvalidOperationException("Informe Dubles:Contrato com o caminho do contrato OpenAPI do módulo.");
var contrato = LeitorDoContrato.LerArquivo(caminho);
var respostas = app.Configuration["Dubles:Respostas"] is { Length: > 0 } arquivo && File.Exists(arquivo)
    ? File.ReadAllText(arquivo)
    : null;
var relogio = app.Services.GetService<TimeProvider>() ?? TimeProvider.System;

foreach (var operacao in contrato.Operacoes)
{
    app.MapMethods(operacao.Rota, [operacao.Metodo], () => Dubles.Responder(operacao, respostas, relogio.GetUtcNow()));
}

if (!contrato.Operacoes.Any(o => o.Rota == "/saude/vivo"))
{
    app.MapGet("/saude/vivo", () => Results.Ok());
}

if (!contrato.Operacoes.Any(o => o.Rota == "/saude/pronto"))
{
    app.MapGet("/saude/pronto", () => Results.Ok());
}

app.MapFallback(() => Results.Json(
    new { type = "urn:dubles:rota-ausente", title = "Rota fora do contrato do módulo.", status = 404 },
    contentType: "application/problem+json",
    statusCode: 404));

await app.RunAsync().ConfigureAwait(false);

internal static partial class Dubles
{
    /// <summary>
    /// A resposta da operação. No arquivo de respostas, a chave é "MÉTODO /rota" e o valor é
    /// <c>{ "status": 200, "corpo": { ... } }</c>; <c>{{agora-26h}}</c>, <c>{{agora-3d}}</c>, <c>{{agora+30m}}</c> e <c>{{agora}}</c>
    /// viram datas relativas à hora do pedido, para o caso continuar recente.
    /// </summary>
    public static IResult Responder(Operacao operacao, string? respostas, DateTimeOffset agora)
    {
        if (respostas is not null
            && JsonNode.Parse(Relativas().Replace(respostas, m => Data(m, agora)))?[$"{operacao.Metodo} {operacao.Rota}"] is JsonObject montada)
        {
            var status = montada["status"]?.GetValue<int>() ?? operacao.StatusDeSucesso;
            return Results.Json(montada["corpo"], contentType: status >= 400 ? "application/problem+json" : null, statusCode: status);
        }

        JsonNode? corpo = operacao.ExemploDaResposta?.DeepClone()
            ?? (operacao.Resposta is { } esquema ? GeradorDeExemplo.Gerar(esquema) : null);
        return corpo is null
            ? Results.StatusCode(operacao.StatusDeSucesso)
            : Results.Json(corpo, statusCode: operacao.StatusDeSucesso);
    }

    private static string Data(Match marca, DateTimeOffset agora)
    {
        var quantidade = marca.Groups["n"].Success ? int.Parse(marca.Groups["n"].Value, CultureInfo.InvariantCulture) : 0;
        var deslocamento = marca.Groups["u"].Value switch
        {
            "m" => TimeSpan.FromMinutes(quantidade),
            "h" => TimeSpan.FromHours(quantidade),
            _ => TimeSpan.FromDays(quantidade),
        };
        var instante = marca.Groups["s"].Value == "+" ? agora.Add(deslocamento) : agora.Subtract(deslocamento);
        return instante.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"\{\{agora(?:(?<s>[-+])(?<n>\d+)(?<u>[mhd]))?\}\}")]
    private static partial Regex Relativas();
}

#pragma warning disable CA1515 // Público para os testes com WebApplicationFactory.
public partial class Program;
#pragma warning restore CA1515
