using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Api.Opcoes;
using Backoffice.Bff.Api.Rotas;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Menus;
using Backoffice.Bff.Aplicacao.Situacao;
using Backoffice.Bff.Infra.Contrato;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;
using Backoffice.Bff.Infra.Pseudonimo;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Log só pelo formatador que redige documento e token (FR-013).
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.FormatterName = FormatadorRedigido.Nome)
    .AddConsoleFormatter<FormatadorRedigido, ConsoleFormatterOptions>();

builder.Services.AddOptions<OpcoesDoBff>().Bind(builder.Configuration.GetSection(OpcoesDoBff.Secao));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<OpcoesDoBff>>((jwt, bff) => ServicoDeIdentidade.Configurar(jwt, bff.Value));
builder.Services.AddSingleton(_ => LeitorDoContrato.LerEmbutido());
builder.Services.AddSingleton(s => new MontadorDeMenus(
    s.GetRequiredService<ContratoDoBff>(),
    !string.IsNullOrWhiteSpace(s.GetRequiredService<IOptions<OpcoesDoBff>>().Value.Modulos.Simulador.Url)));
builder.Services.AddSingleton<ServicoDeIdentidade>();
builder.Services.AddSingleton(s => SaudeDoMongo.CriarCliente(s.GetRequiredService<IOptions<OpcoesDoBff>>().Value.Mongo.Conexao));
builder.Services.AddSingleton<SaudeDoMongo>();

// Busca do Atendimento (spec 002).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(s => s.GetRequiredService<IMongoClient>()
    .GetDatabase(s.GetRequiredService<IOptions<OpcoesDoBff>>().Value.Mongo.Banco));
builder.Services.AddSingleton<IRepositorioDaBusca, RepositorioDaBusca>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Bff:Busca").Get<OpcoesDaBusca>() ?? new OpcoesDaBusca());
builder.Services.AddSingleton(builder.Configuration.GetSection("Bff:Modulos").Get<OpcoesDosModulosHttp>() ?? new OpcoesDosModulosHttp());
builder.Services.AddSingleton<IPseudonimizador>(s =>
{
    // Fora do local, a chave depende do time de segurança (Q19); sem ela, a busca por documento e conta não sobe.
    var versoes = s.GetRequiredService<IConfiguration>().GetSection("Bff:Pseudonimo:Versoes").Get<List<VersaoConfigurada>>() ?? [];
    return versoes.Count == 0 ? new PseudonimizadorIndisponivel() : new PseudonimizadorDoColetor(versoes);
});
foreach (var modulo in new[] { ModulosHttp.Coletor, ModulosHttp.Pcm, ModulosHttp.Mqd, ClienteDosModulos.Simulador })
{
    builder.Services.AddHttpClient(modulo, (s, cliente) =>
    {
        var url = s.GetRequiredService<IConfiguration>()[$"Bff:Modulos:{modulo}:Url"];
        if (!string.IsNullOrWhiteSpace(url))
        {
            cliente.BaseAddress = new Uri(url);
        }
    });
}

builder.Services.AddSingleton<IModulosDaBusca, ModulosHttp>();
builder.Services.AddSingleton<BuscaDoCliente>();

// Situação da plataforma e leituras da coleta e do Simulador (spec 003).
builder.Services.AddSingleton<ClienteDosModulos>();
builder.Services.AddSingleton<ISaudeDosModulos, SaudeHttp>();
builder.Services.AddSingleton<SituacaoDaPlataformaServico>();

// Mudança dos bancos do Simulador com auditoria (spec 004).
builder.Services.AddSingleton<RepositorioDeAuditoria>();

var app = builder.Build();

// A configuração completa só existe depois do Build (inclusive a dos testes).
var opcoes = app.Services.GetRequiredService<IOptions<OpcoesDoBff>>().Value;
opcoes.ConferirSubida();

app.UseMiddleware<Correlacao>();
app.UseExceptionHandler(erro => erro.Run(async contexto =>
{
    await Problemas.ErroInesperado(contexto).ExecuteAsync(contexto).ConfigureAwait(false);
}));
app.Use(async (contexto, proximo) =>
{
    if (!opcoes.EhModoLocal && ServicoDeIdentidade.TemCabecalhoDeTeste(contexto))
    {
        await Problemas.CabecalhoDeTesteForaDoLocal(contexto).ExecuteAsync(contexto).ConfigureAwait(false);
        return;
    }

    await proximo(contexto).ConfigureAwait(false);
});

// Contrato e Swagger UI (ADR-003, FR-012): "Try it out" só no modo local.
var textoDoContrato = LeitorDoContrato.TextoEmbutido();
app.MapGet("/openapi/bff.yaml", () => Results.Text(textoDoContrato, "application/yaml; charset=utf-8"));
app.UseSwaggerUI(ui =>
{
    ui.RoutePrefix = "swagger";
    ui.DocumentTitle = "BFF do back-office";
    ui.SwaggerEndpoint("/openapi/bff.yaml", "BFF do back-office");
    if (!opcoes.EhModoLocal)
    {
        ui.SupportedSubmitMethods();
    }
});

app.MapearContrato(app.Services.GetRequiredService<ContratoDoBff>());
app.MapFallback((HttpContext contexto) => Problemas.NaoEncontrado(contexto));

await app.RunAsync().ConfigureAwait(false);

#pragma warning disable CA1515 // Público para os testes com WebApplicationFactory.
public partial class Program;
#pragma warning restore CA1515
