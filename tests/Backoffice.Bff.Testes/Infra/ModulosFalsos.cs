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

    /// <summary>O catálogo de perfis de comportamento do Simulador: nome e comportamento.</summary>
    public List<JsonObject> PerfisDeComportamento { get; } =
    [
        new() { ["nome"] = "estavel", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 0.2 } },
        new() { ["nome"] = "lento", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 0.5, ["pesosPorStatus"] = new JsonObject { ["504"] = 1 }, ["janela"] = null } },
        new() { ["nome"] = "instavel", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 8, ["pesosPorStatus"] = new JsonObject { ["500"] = 1, ["504"] = 1 } } },
    ];

    /// <summary>O Simulador recusa toda mudança de banco (por exemplo, banco inativo).</summary>
    public bool SimuladorRecusa { get; set; }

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

            if (modulo == "simulador" && !modulos.SimuladorFora && BancoSimulado(request.Method.Method, caminho, corpo) is { } doBanco)
            {
                return doBanco;
            }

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
                ("simulador", "/admin/perfis-de-comportamento") => Lista(modulos.PerfisDeComportamento),
                ("simulador", "/admin/massa/perfis" or "/admin/cenarios/regras" or "/admin/cenarios/pacotes" or "/admin/cenarios/anomalias") => Lista([]),
                _ => Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 }),
            };
        }

        private static HttpResponseMessage Pagina(List<JsonObject> itens) =>
            Resposta(HttpStatusCode.OK, new JsonObject { ["itens"] = new JsonArray([.. itens.Select(i => (JsonNode)i.DeepClone())]), ["proximoCursor"] = null });

        // Como no Simulador de verdade: o perfil não se edita; o comportamento, sim.
        private static readonly HashSet<string> CamposEditaveis = ["nome", "marca", "publico", "produtos", "comportamento", "limites"];

        /// <summary>Um banco do Simulador com estado: ler, mudar o perfil e ligar ou desligar anomalia (S-01).</summary>
        private HttpResponseMessage? BancoSimulado(string metodo, string caminho, string corpo)
        {
            var partes = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
            JsonObject? Banco(string endereco) => modulos.BancosDoSimulador.FirstOrDefault(b => b["endereco"]!.GetValue<string>() == endereco);

            if (partes is ["admin", "instituicoes", var endereco])
            {
                if (Banco(endereco) is not { } banco)
                {
                    return Resposta(HttpStatusCode.NotFound, new JsonObject { ["erros"] = new JsonArray("instituição não encontrada") });
                }

                if (metodo == "PATCH")
                {
                    var alteracao = JsonNode.Parse(corpo)!.AsObject();
                    var naoEditaveis = alteracao.Select(c => c.Key).Where(c => !CamposEditaveis.Contains(c)).ToList();
                    if (naoEditaveis.Count > 0 || modulos.SimuladorRecusa)
                    {
                        var erro = modulos.SimuladorRecusa ? "instituição inativa" : $"campos não editáveis: {string.Join(", ", naoEditaveis)}";
                        return Resposta(HttpStatusCode.UnprocessableEntity, new JsonObject { ["erros"] = new JsonArray(erro) });
                    }

                    // Como o real, grava com as chaves em outra ordem: o BFF não pode depender da ordem.
                    var comportamento = banco["comportamento"] as JsonObject ?? [];
                    Mesclar(comportamento, alteracao["comportamento"] as JsonObject ?? []);
                    banco["comportamento"] = Invertido(comportamento);
                }

                return Resposta(HttpStatusCode.OK, (JsonObject)banco.DeepClone());
            }

            if (partes is ["admin", "cenarios", "anomalias", var doBanco, var nome, var acao] && metodo == "POST" && Banco(doBanco) is { } alvo)
            {
                var ligadas = alvo["anomaliasLigadas"]!.AsArray();
                var existe = ligadas.Any(a => a!.GetValue<string>() == nome);
                if (acao == "ligar" && !existe)
                {
                    ligadas.Add(nome);
                }
                else if (acao == "desligar" && existe)
                {
                    ligadas.Remove(ligadas.First(a => a!.GetValue<string>() == nome));
                }

                return Resposta(HttpStatusCode.OK, new JsonObject { ["banco"] = doBanco, ["nome"] = nome, ["ligada"] = acao == "ligar" });
            }

            return null;
        }

        /// <summary>JSON Merge Patch (RFC 7386), como o Simulador: null apaga a chave.</summary>
        private static void Mesclar(JsonObject alvo, JsonObject patch)
        {
            foreach (var (chave, valor) in patch.ToList())
            {
                if (valor is null)
                {
                    alvo.Remove(chave);
                }
                else if (valor is JsonObject filho && alvo[chave] is JsonObject atual)
                {
                    Mesclar(atual, filho);
                }
                else
                {
                    alvo[chave] = valor.DeepClone();
                }
            }
        }

        private static JsonNode? Invertido(JsonNode? no) => no switch
        {
            JsonObject objeto => new JsonObject(objeto.Reverse().Select(p => KeyValuePair.Create(p.Key, Invertido(p.Value)))),
            _ => no?.DeepClone(),
        };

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
