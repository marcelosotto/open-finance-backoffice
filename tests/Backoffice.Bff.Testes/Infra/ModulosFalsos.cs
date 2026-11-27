using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;

namespace Backoffice.Bff.Testes.Infra;

/// <summary>Um pedido que o BFF fez a um módulo, como saiu (para conferir que só leva pseudônimo).</summary>
public sealed record PedidoAoModulo(string Modulo, string Metodo, string Url, string Cabecalhos, string Corpo);

/// <summary>
/// O Coletor, o Validador PCM e o Validador MQD falsos, no nível HTTP (research R5 da spec 002): o teste vê
/// o corpo que sai do BFF, e o adaptador real é exercitado.
/// </summary>
public sealed class ModulosFalsos
{
    public List<JsonObject> Consentimentos { get; } = [];

    public List<JsonObject> Chamadas { get; } = [];

    public List<JsonObject> Validacoes { get; } = [];

    public List<JsonObject> Participantes { get; } = [];

    /// <summary>Gravação de pseudônimos desligada no MQD: 422 <c>criterio-indisponivel</c> (M-01).</summary>
    public bool MqdSemPseudonimo { get; set; }

    /// <summary>O MQD demora para responder (além do tempo máximo do BFF).</summary>
    public TimeSpan? AtrasoDoMqd { get; set; }

    public ConcurrentQueue<PedidoAoModulo> Pedidos { get; } = new();

    // Coletor: saúde (C-05), alertas (C-10) e fluxos (C-06).
    public JsonObject? SaudeDoColetor { get; set; }

    public TimeSpan? AtrasoDoColetor { get; set; }

    public List<JsonObject> Alertas { get; } = [];

    public List<JsonObject> Fluxos { get; } = [];

    // Simulador: administração (S-01).
    public bool SimuladorFora { get; set; }

    public List<JsonObject> BancosDoSimulador { get; } = [];

    public HttpMessageHandler Manipulador(string modulo) => new Falso(this, modulo);

    private sealed class Falso(ModulosFalsos modulos, string modulo) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var corpo = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var cabecalhos = string.Join("\n", request.Headers.Select(h => $"{h.Key}: {string.Join(",", h.Value)}"));
            var caminho = request.RequestUri!.AbsolutePath;
            modulos.Pedidos.Enqueue(new PedidoAoModulo(modulo, request.Method.Method, request.RequestUri.ToString(), cabecalhos, corpo));

            if (modulo == "mqd" && modulos.AtrasoDoMqd is { } atraso)
            {
                await Task.Delay(atraso, cancellationToken);
            }

            if (modulo == "coletor" && modulos.AtrasoDoColetor is { } atrasoDoColetor)
            {
                await Task.Delay(atrasoDoColetor, cancellationToken);
            }

            var estado = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["estado"];

            return (modulo, caminho) switch
            {
                ("coletor", "/api/v1/consentimentos/consultas") => Pagina(modulos.Consentimentos),
                ("pcm", "/api/v1/chamadas/consultas") => Pagina(modulos.Chamadas),
                ("pcm", "/api/v1/participantes") => Pagina(modulos.Participantes),
                ("mqd", "/api/v1/validacoes/consultas") when modulos.MqdSemPseudonimo => Resposta(HttpStatusCode.UnprocessableEntity,
                    new JsonObject { ["type"] = "urn:validador-mqd:criterio-indisponivel", ["title"] = "Critério indisponível", ["status"] = 422 }),
                ("mqd", "/api/v1/validacoes/consultas") => Pagina(modulos.Validacoes),
                ("coletor", "/api/v1/saude") when modulos.SaudeDoColetor is { } saude => Resposta(HttpStatusCode.OK, (JsonObject)saude.DeepClone()),
                ("coletor", "/api/v1/saude") => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("coletor", "/api/v1/alertas") => Pagina(modulos.Alertas),
                ("coletor", "/api/v1/fluxos") => Pagina([.. modulos.Fluxos.Where(f => f["estado"]!.GetValue<string>() == estado)]),
                ("simulador", _) when modulos.SimuladorFora => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("simulador", "/admin/instituicoes") => Lista(modulos.BancosDoSimulador),
                ("simulador", "/admin/perfis-de-comportamento" or "/admin/massa/perfis" or "/admin/cenarios/regras" or "/admin/cenarios/pacotes") => Lista([]),
                _ => Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 }),
            };
        }

        private static HttpResponseMessage Pagina(List<JsonObject> itens) =>
            Resposta(HttpStatusCode.OK, new JsonObject { ["itens"] = new JsonArray([.. itens.Select(i => (JsonNode)i.DeepClone())]), ["proximoCursor"] = null });

        private static HttpResponseMessage Lista(List<JsonObject> itens) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(new JsonArray([.. itens.Select(i => (JsonNode)i.DeepClone())]).ToJsonString(), Encoding.UTF8, "application/json"),
        };

        private static HttpResponseMessage Resposta(HttpStatusCode status, JsonObject corpo) => new(status)
        {
            Content = new StringContent(corpo.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }
}

/// <summary>Guarda tudo o que o BFF escreve no log, para a varredura de privacidade (RNF02).</summary>
public sealed class CapturaDeLog : ILoggerProvider
{
    public ConcurrentQueue<string> Linhas { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Registrador(this, categoryName);

    public void Dispose()
    {
    }

    private sealed class Registrador(CapturaDeLog captura, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            captura.Linhas.Enqueue($"{categoria} escopo {state}");
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            captura.Linhas.Enqueue($"{logLevel} {categoria} {formatter(state, exception)} {exception}");
    }
}
