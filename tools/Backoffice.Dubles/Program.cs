using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;
using Backoffice.Bff.Infra.Contrato;

// Dublê de um módulo (research R7, contracts/dubles.md): responde cada operação do contrato com o
// exemplo dela, ou com um exemplo montado do esquema. Não guarda estado nem valida corpo.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var caminho = app.Configuration["Dubles:Contrato"]
    ?? throw new InvalidOperationException("Informe Dubles:Contrato com o caminho do contrato OpenAPI do módulo.");
var contrato = LeitorDoContrato.LerArquivo(caminho);

foreach (var operacao in contrato.Operacoes)
{
    app.MapMethods(operacao.Rota, [operacao.Metodo], () => Dubles.Responder(operacao));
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

internal static class Dubles
{
    public static IResult Responder(Operacao operacao)
    {
        JsonNode? corpo = operacao.ExemploDaResposta?.DeepClone()
            ?? (operacao.Resposta is { } esquema ? GeradorDeExemplo.Gerar(esquema) : null);
        return corpo is null
            ? Results.StatusCode(operacao.StatusDeSucesso)
            : Results.Json(corpo, statusCode: operacao.StatusDeSucesso);
    }
}

#pragma warning disable CA1515 // Público para os testes com WebApplicationFactory.
public partial class Program;
#pragma warning restore CA1515
