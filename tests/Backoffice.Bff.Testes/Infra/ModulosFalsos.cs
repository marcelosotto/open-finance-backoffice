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

    /// <summary>O resumo dos fluxos por transmissora (C-05, C-06); nulo, o Coletor responde 503.</summary>
    public JsonObject? ResumoDosFluxos { get; set; }

    /// <summary>O resumo dos erros (<c>GET /api/v1/erros</c>, spec 013); nulo, o Coletor responde 503.</summary>
    public JsonObject? ErrosDoColetor { get; set; }

    /// <summary>A evolução dos erros por hora (<c>GET /api/v1/erros/evolucao</c>, spec 013); nula, o Coletor responde 503.</summary>
    public JsonObject? EvolucaoDosErros { get; set; }

    /// <summary>A última falha de cada fluxo, por <c>fluxoId</c> (<c>GET /api/v1/fluxos/falha</c>); sem ela, 404.</summary>
    public Dictionary<string, JsonObject> FalhasDosFluxos { get; } = [];

    /// <summary>Os registros guardados da última coleta, por <c>fluxoId</c> (<c>GET /api/v1/fluxos/registros</c>).</summary>
    public Dictionary<string, JsonObject> Registros { get; } = [];

    /// <summary>A base de transações do Coletor está desligada: 503 aos registros.</summary>
    public bool BaseDeTransacoesDesligada { get; set; }

    /// <summary>O Coletor responde 500 aos registros.</summary>
    public bool RegistrosFalham { get; set; }

    /// <summary>O Coletor responde 503 à reativação de fluxos.</summary>
    public bool ReativacaoFora { get; set; }

    // Coletor: configuração (C-07) e transmissoras (C-08), cada item com a versão que vira o ETag.
    public Dictionary<string, (JsonObject Valor, long Versao)> SecoesDoColetor { get; } = [];

    public Dictionary<string, (JsonObject Valor, long Versao)> TransmissorasDoColetor { get; } = [];

    /// <summary>O Coletor recusa toda escrita de configuração com esta mensagem (422 com o campo).</summary>
    public string? RecusaDoColetor { get; set; }

    // Simulador: administração (S-01).
    public bool SimuladorFora { get; set; }

    public List<JsonObject> BancosDoSimulador { get; } = [];

    /// <summary>Respostas fixas da administração do Simulador, por "MÉTODO /caminho" (sem a consulta).</summary>
    public Dictionary<string, (HttpStatusCode Status, JsonNode? Corpo)> RespostasDoSimulador { get; } = [];

    /// <summary>O catálogo de perfis de comportamento do Simulador: nome e comportamento.</summary>
    public List<JsonObject> PerfisDeComportamento { get; } =
    [
        new() { ["nome"] = "estavel", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 0.2 } },
        new() { ["nome"] = "lento", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 0.5, ["pesosPorStatus"] = new JsonObject { ["504"] = 1 }, ["janela"] = null } },
        new() { ["nome"] = "instavel", ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 8, ["pesosPorStatus"] = new JsonObject { ["500"] = 1, ["504"] = 1 } } },
    ];

    /// <summary>O Simulador recusa toda mudança de banco (por exemplo, banco inativo).</summary>
    public bool SimuladorRecusa { get; set; }

    /// <summary>Bancos que têm clientes fictícios: o DELETE só os inativa (spec 008).</summary>
    public HashSet<string> BancosComClientes { get; } = [];

    /// <summary>Os perfis de dados da massa (T41).</summary>
    public List<JsonObject> PerfisDeDados { get; } = [];

    /// <summary>As regras de cenário (T42).</summary>
    public List<JsonObject> RegrasDeCenario { get; } = [];

    /// <summary>As respostas do Validador PCM por "MÉTODO /caminho" ou só pelo caminho, sem a consulta (spec 014); com o status, para o 422.</summary>
    public Dictionary<string, (HttpStatusCode Status, JsonObject Corpo)> RespostasDoPcm { get; } = [];

    /// <summary>Os caminhos com consulta que chegaram ao Validador PCM.</summary>
    public List<string> PedidosAoPcm { get; } = [];

    /// <summary>Os cabeçalhos e o corpo da última escrita no Validador PCM.</summary>
    public (Dictionary<string, string> Cabecalhos, string? Corpo)? UltimaEscritaNoPcm { get; set; }

    /// <summary>O ETag que o Validador PCM devolve nas respostas, quando dado.</summary>
    public string? VersaoDoPcm { get; set; }

    /// <summary>As leituras do Validador MQD por caminho, sem a consulta (spec 009).</summary>
    public Dictionary<string, JsonObject> RespostasDoMqd { get; } = [];

    /// <summary>Os alertas do Validador MQD com a versão, para o reconhecimento com If-Match.</summary>
    public Dictionary<string, (JsonObject Alerta, string Versao)> AlertasDoMqd { get; } = [];

    /// <summary>Os arquivos que chegaram ao Validador MQD: tipo e bytes.</summary>
    public List<(string Tipo, string NomeDoArquivo, byte[] Bytes)> ArquivosDoMqd { get; } = [];

    public HttpMessageHandler Manipulador(string modulo) => new Falso(this, modulo);

    private sealed class Falso(ModulosFalsos modulos, string modulo) : HttpMessageHandler
    {
        /// <summary>Os filtros de igualdade da lista dos fluxos: o nome na consulta e o campo do fluxo.</summary>
        private static readonly (string Filtro, string Campo)[] FiltrosDosFluxos =
        [
            ("estado", "estado"), ("consentId", "consentId"), ("resourceId", "resourceId"), ("fluxo", "fluxo"),
            ("desfecho", "ultimoDesfecho"), ("codigo", "ultimoCodigoDeErro"),
        ];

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

            var consulta = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query);

            if (modulo == "coletor" && ConfiguracaoDoColetor(request, caminho, corpo) is { } daConfiguracao)
            {
                return daConfiguracao;
            }

            if (modulo == "coletor" && caminho == "/api/v1/fluxos/reativacoes")
            {
                return modulos.ReativacaoFora ? Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }) : Reativar(corpo);
            }

            if (modulo == "pcm" && (caminho.StartsWith("/api/v1/desempenho/", StringComparison.Ordinal) || caminho.StartsWith("/api/v1/ocorrencias", StringComparison.Ordinal)
                || (request.Method == HttpMethod.Get && caminho.StartsWith("/api/v1/chamadas/", StringComparison.Ordinal)) || caminho is "/api/v1/indicadores" or "/api/v1/metas"))
            {
                modulos.PedidosAoPcm.Add(request.RequestUri.PathAndQuery);
                if (request.Method != HttpMethod.Get)
                {
                    modulos.UltimaEscritaNoPcm = (request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase), corpo);
                }

                var doPcmResposta = modulos.RespostasDoPcm.TryGetValue($"{request.Method.Method} {caminho}", out var doPcm) || modulos.RespostasDoPcm.TryGetValue(caminho, out doPcm)
                    ? Resposta(doPcm.Status, (JsonObject)doPcm.Corpo.DeepClone())
                    : Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 });
                if (modulos.VersaoDoPcm is { } versao)
                {
                    doPcmResposta.Headers.TryAddWithoutValidation("ETag", versao);
                }

                return doPcmResposta;
            }

            if (modulo == "mqd" && await Mqd(request, caminho) is { } doMqd)
            {
                return doMqd;
            }

            if (modulo == "simulador" && !modulos.SimuladorFora && modulos.RespostasDoSimulador.TryGetValue($"{request.Method.Method} {caminho}", out var fixa))
            {
                return new HttpResponseMessage(fixa.Status)
                {
                    Content = new StringContent(fixa.Corpo?.ToJsonString() ?? string.Empty, Encoding.UTF8, "application/json"),
                };
            }

            if (modulo == "simulador" && !modulos.SimuladorFora && BancoSimulado(request.Method.Method, caminho, corpo) is { } doBanco)
            {
                return doBanco;
            }

            if (modulo == "simulador" && !modulos.SimuladorFora && CadastroDoSimulador(request.Method.Method, caminho, corpo) is { } doCadastro)
            {
                return doCadastro;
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
                // Como o Coletor: sem estado, todos; os outros filtros por igualdade; comFalha, o último desfecho gravado e sem sucesso.
                ("coletor", "/api/v1/fluxos") => Pagina([.. modulos.Fluxos.Where(f =>
                    FiltrosDosFluxos.All(par => consulta[par.Filtro] is not { } valor || f[par.Campo]?.ToString() == valor)
                    && (consulta["comFalha"] != "true" || f["ultimoDesfecho"]?.ToString() is { } desfecho && desfecho != "sucesso"))]),
                ("coletor", "/api/v1/erros") when modulos.ErrosDoColetor is { } erros => Resposta(HttpStatusCode.OK, (JsonObject)erros.DeepClone()),
                ("coletor", "/api/v1/erros") => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("coletor", "/api/v1/erros/evolucao") when modulos.EvolucaoDosErros is { } evolucao => Resposta(HttpStatusCode.OK, (JsonObject)evolucao.DeepClone()),
                ("coletor", "/api/v1/erros/evolucao") => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("coletor", "/api/v1/fluxos/falha") when consulta["id"] is { } id && modulos.FalhasDosFluxos.TryGetValue(id, out var falha) =>
                    Resposta(HttpStatusCode.OK, (JsonObject)falha.DeepClone()),
                ("coletor", "/api/v1/fluxos/registros") => RegistrosDoFluxo(consulta["id"], consulta["limite"]),
                ("coletor", "/api/v1/fluxos/resumo") when modulos.ResumoDosFluxos is { } resumo => Resposta(HttpStatusCode.OK, (JsonObject)resumo.DeepClone()),
                ("coletor", "/api/v1/fluxos/resumo") => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("simulador", _) when modulos.SimuladorFora => Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 }),
                ("simulador", "/admin/instituicoes") => Lista(modulos.BancosDoSimulador),
                ("simulador", "/admin/perfis-de-comportamento") => Lista(modulos.PerfisDeComportamento),
                ("simulador", "/admin/cenarios/pacotes" or "/admin/cenarios/anomalias") => Lista([]),
                ("simulador", "/admin/cenarios/defeitos") => Lista([new() { ["nome"] = "enum-invalido", ["descricao"] = "Troca um enum." }]),
                ("simulador", "/admin/catalogo") => Resposta(HttpStatusCode.OK, new JsonObject
                {
                    ["operacoes"] = new JsonArray(
                        new JsonObject { ["operationId"] = "accountsGetAccounts", ["metodo"] = "GET", ["caminho"] = "/accounts", ["caminhoPublicado"] = "/{banco}/open-banking/accounts/v2/accounts", ["api"] = "accounts", ["implementada"] = true },
                        new JsonObject { ["operationId"] = "naoFeita", ["metodo"] = "GET", ["caminho"] = "/x", ["api"] = "x", ["implementada"] = false }),
                }),
                _ => Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 }),
            };
        }

        /// <summary>O Validador MQD da spec 009: leituras fixas, reconhecimento com If-Match, retorno oficial e reprocessamento.</summary>
        private async Task<HttpResponseMessage?> Mqd(HttpRequestMessage pedido, string caminho)
        {
            var partes = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
            switch (pedido.Method.Method, partes)
            {
                case ("GET", _) when modulos.RespostasDoMqd.TryGetValue(caminho, out var fixa):
                    return Resposta(HttpStatusCode.OK, (JsonObject)fixa.DeepClone());
                case ("GET", ["api", "v1", "respostas", _, "corpo"]):
                    return Resposta(HttpStatusCode.Gone, new JsonObject { ["status"] = 410 });
                case ("GET", ["api", "v1", "erros" or "reprocessamentos", _]):
                    return Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 });
                case ("POST", ["api", "v1", "alertas", var id, "reconhecimento"]):
                    if (!modulos.AlertasDoMqd.TryGetValue(id, out var atual))
                    {
                        return Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 });
                    }

                    var versao = pedido.Headers.IfMatch.ToString();
                    if (versao.Length == 0)
                    {
                        return Resposta(HttpStatusCode.PreconditionRequired, new JsonObject { ["status"] = 428 });
                    }

                    if (versao != atual.Versao)
                    {
                        return Resposta(HttpStatusCode.PreconditionFailed, new JsonObject { ["status"] = 412 });
                    }

                    var reconhecido = (JsonObject)atual.Alerta.DeepClone();
                    reconhecido["estado"] = "reconhecido";
                    reconhecido["versao"] = "\"v9\"";
                    modulos.AlertasDoMqd[id] = (reconhecido, "\"v9\"");
                    return Resposta(HttpStatusCode.OK, (JsonObject)reconhecido.DeepClone());
                case ("POST", ["api", "v1", "retornos-oficiais"]) when pedido.Content is MultipartFormDataContent formulario:
                    string? tipo = null;
                    (string Nome, byte[] Bytes)? arquivo = null;
                    foreach (var parte in formulario)
                    {
                        var nome = parte.Headers.ContentDisposition?.Name?.Trim('"');
                        if (nome == "tipo")
                        {
                            tipo = await parte.ReadAsStringAsync();
                        }
                        else if (nome == "arquivo")
                        {
                            arquivo = (parte.Headers.ContentDisposition!.FileName!.Trim('"'), await parte.ReadAsByteArrayAsync());
                        }
                    }

                    modulos.ArquivosDoMqd.Add((tipo!, arquivo!.Value.Nome, arquivo.Value.Bytes));
                    return Resposta(HttpStatusCode.Created, new JsonObject
                    {
                        ["id"] = "rt-1",
                        ["tipo"] = tipo,
                        ["periodo"] = "2026-11",
                        ["sha256"] = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(arquivo.Value.Bytes)),
                        ["nomeDoArquivo"] = arquivo.Value.Nome,
                        ["tamanho"] = arquivo.Value.Bytes.Length,
                        ["linhas"] = 1,
                        ["registradoPor"] = pedido.Headers.GetValues("X-Usuario").Single(),
                        ["em"] = "2026-11-23T12:00:00.000Z",
                        ["resumo"] = null,
                    });
                case ("POST", ["api", "v1", "reprocessamentos"]):
                    var corpo = JsonNode.Parse(await pedido.Content!.ReadAsStringAsync())!.AsObject();
                    return Resposta(HttpStatusCode.Accepted, new JsonObject
                    {
                        ["id"] = "rp-1",
                        ["estado"] = "pendente",
                        ["de"] = corpo["de"]?.DeepClone(),
                        ["ate"] = corpo["ate"]?.DeepClone(),
                        ["reguaId"] = corpo["reguaId"]?.DeepClone(),
                        ["pedidoEm"] = "2026-11-23T12:00:00.000Z",
                        ["usuario"] = pedido.Headers.GetValues("X-Usuario").Single(),
                        ["lidas"] = 0,
                        ["gravadas"] = 0,
                    });
                default:
                    return null;
            }
        }

        /// <summary>A configuração do Coletor com estado: ler com ETag, trocar com If-Match (412/428) e cadastrar (409).</summary>
        private HttpResponseMessage? ConfiguracaoDoColetor(HttpRequestMessage pedido, string caminho, string corpo)
        {
            var partes = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var metodo = pedido.Method.Method;
            if (partes is ["api", "v1", "transmissoras"])
            {
                if (metodo == "GET")
                {
                    return Pagina([.. modulos.TransmissorasDoColetor.Values.Select(t => t.Valor)]);
                }

                var nova = JsonNode.Parse(corpo)!.AsObject();
                var id = nova["organisationId"]!.GetValue<string>();
                if (modulos.TransmissorasDoColetor.ContainsKey(id))
                {
                    return Resposta(HttpStatusCode.Conflict, new JsonObject { ["status"] = 409, ["detail"] = "a transmissora já está cadastrada." });
                }

                modulos.TransmissorasDoColetor[id] = (nova, 1);
                return ComVersao(HttpStatusCode.Created, nova, 1);
            }

            var colecao = partes switch
            {
                ["api", "v1", "configuracao", var secao] when secao != "historico" => (modulos.SecoesDoColetor, secao),
                ["api", "v1", "transmissoras", var id] => (modulos.TransmissorasDoColetor, id),
                _ => default((Dictionary<string, (JsonObject Valor, long Versao)>, string)?),
            };
            if (colecao is not { } alvo)
            {
                return null;
            }

            var (itens, chave) = alvo;
            if (!itens.TryGetValue(chave, out var atual))
            {
                return Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 });
            }

            if (metodo == "GET")
            {
                return ComVersao(HttpStatusCode.OK, atual.Valor, atual.Versao);
            }

            if (pedido.Headers.IfMatch.Count == 0)
            {
                return Resposta(HttpStatusCode.PreconditionRequired, new JsonObject { ["status"] = 428 });
            }

            if (pedido.Headers.IfMatch.First().Tag != $"\"{atual.Versao}\"")
            {
                return Resposta(HttpStatusCode.PreconditionFailed, new JsonObject { ["status"] = 412, ["detail"] = "a configuração mudou depois da leitura." });
            }

            if (modulos.RecusaDoColetor is { } recusa)
            {
                return Resposta(HttpStatusCode.UnprocessableEntity, new JsonObject
                {
                    ["status"] = 422,
                    ["detail"] = "tetoDaColetaPct: " + recusa,
                    ["errors"] = new JsonArray(new JsonObject { ["campo"] = "tetoDaColetaPct", ["mensagem"] = recusa }),
                });
            }

            // PUT troca a seção inteira; PATCH (transmissora) é merge patch.
            var novo = JsonNode.Parse(corpo)!.AsObject();
            var valor = metodo == "PATCH" ? (JsonObject)atual.Valor.DeepClone() : novo;
            if (metodo == "PATCH")
            {
                Mesclar(valor, novo);
            }

            itens[chave] = (valor, atual.Versao + 1);
            return ComVersao(HttpStatusCode.OK, valor, atual.Versao + 1);
        }

        /// <summary>Como o Coletor: 503 com a base de transações desligada, 404 sem o fluxo e até <c>limite</c> registros.</summary>
        private HttpResponseMessage RegistrosDoFluxo(string? fluxoId, string? limite)
        {
            if (modulos.RegistrosFalham)
            {
                return Resposta(HttpStatusCode.InternalServerError, new JsonObject { ["status"] = 500 });
            }

            if (modulos.BaseDeTransacoesDesligada)
            {
                return Resposta(HttpStatusCode.ServiceUnavailable, new JsonObject { ["status"] = 503 });
            }

            if (fluxoId is null || !modulos.Registros.TryGetValue(fluxoId, out var guardados))
            {
                return Resposta(HttpStatusCode.NotFound, new JsonObject { ["status"] = 404 });
            }

            var resposta = (JsonObject)guardados.DeepClone();
            var quantos = int.Parse(limite ?? "50", System.Globalization.CultureInfo.InvariantCulture);
            resposta["registros"] = new JsonArray([.. resposta["registros"]!.AsArray().Take(quantos).Select(r => r!.DeepClone())]);
            return Resposta(HttpStatusCode.OK, resposta);
        }

        /// <summary>Como o Coletor (C-06): só reativa o que está em quarentena ou bloqueado; o resultado vem por fluxo.</summary>
        private HttpResponseMessage Reativar(string corpo)
        {
            var resultados = new JsonArray();
            foreach (var id in JsonNode.Parse(corpo)!["fluxoIds"]!.AsArray().Select(f => f!.GetValue<string>()))
            {
                var fluxo = modulos.Fluxos.FirstOrDefault(f => f["fluxoId"]!.GetValue<string>() == id);
                var resultado = fluxo is null ? "nao_encontrado" : fluxo["estado"]!.GetValue<string>() == "ativo" ? "nao_reativavel" : "reativado";
                if (resultado == "reativado")
                {
                    fluxo!["estado"] = "ativo";
                }

                resultados.Add(new JsonObject { ["fluxoId"] = id, ["resultado"] = resultado });
            }

            return Resposta(HttpStatusCode.OK, new JsonObject { ["resultados"] = resultados });
        }

        private static HttpResponseMessage ComVersao(HttpStatusCode status, JsonObject corpo, long versao)
        {
            var resposta = Resposta(status, (JsonObject)corpo.DeepClone());
            resposta.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue($"\"{versao}\"");
            return resposta;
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

                if (metodo == "DELETE")
                {
                    // Como o real: sem clientes, apaga; com clientes, só inativa.
                    if (modulos.BancosComClientes.Contains(endereco))
                    {
                        banco["situacao"] = "inativa";
                        return Resposta(HttpStatusCode.OK, new JsonObject { ["resultado"] = "inativada" });
                    }

                    modulos.BancosDoSimulador.Remove(banco);
                    return Resposta(HttpStatusCode.OK, new JsonObject { ["resultado"] = "apagada" });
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
                    alteracao.Remove("comportamento");
                    Mesclar(banco, alteracao);
                }

                return Resposta(HttpStatusCode.OK, (JsonObject)banco.DeepClone());
            }

            if (partes is ["admin", "instituicoes"] && metodo == "POST")
            {
                var pedido = JsonNode.Parse(corpo)!.AsObject();
                var nomeDoBanco = pedido["nome"]!.GetValue<string>();
                var novoEndereco = string.Join('-', nomeDoBanco.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
                if (Banco(novoEndereco) is not null)
                {
                    return Resposta(HttpStatusCode.Conflict, new JsonObject { ["erros"] = new JsonArray("nome já usado por outra instituição") });
                }

                var novo = new JsonObject
                {
                    ["endereco"] = novoEndereco,
                    ["nome"] = nomeDoBanco,
                    ["perfil"] = pedido["perfil"]?.DeepClone() ?? "estavel",
                    ["publico"] = pedido["publico"]?.DeepClone() ?? "ambos",
                    ["produtos"] = pedido["produtos"]?.DeepClone() ?? new JsonArray("contas"),
                    ["situacao"] = "ativa",
                    ["comportamento"] = new JsonObject { ["taxaDeErroPct"] = 0.2 },
                    ["limites"] = new JsonObject { ["qca"] = 0, ["capacidadeTps"] = 300, ["limiteOperacionalLigado"] = true },
                    ["anomaliasLigadas"] = new JsonArray(),
                };
                modulos.BancosDoSimulador.Add(novo);
                return Resposta(HttpStatusCode.Created, (JsonObject)novo.DeepClone());
            }

            if (partes is ["admin", "instituicoes", var aReativar, "reativar"] && metodo == "POST" && Banco(aReativar) is { } inativo)
            {
                inativo["situacao"] = "ativa";
                return Resposta(HttpStatusCode.OK, (JsonObject)inativo.DeepClone());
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

        /// <summary>Os perfis de dados e as regras de cenário com estado, como a administração do Simulador (S-01, spec 008).</summary>
        private HttpResponseMessage? CadastroDoSimulador(string metodo, string caminho, string corpo)
        {
            var partes = caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string[] prontos = ["cliente-comum", "sem-movimento", "alto-volume"];
            JsonObject? Perfil(string nome) => modulos.PerfisDeDados.FirstOrDefault(p => p["nome"]!.GetValue<string>() == nome);
            JsonObject? Regra(string id) => modulos.RegrasDeCenario.FirstOrDefault(r => r["id"]!.GetValue<string>() == id);
            HttpResponseMessage Erro(HttpStatusCode status, string mensagem) => Resposta(status, new JsonObject { ["erros"] = new JsonArray(mensagem) });

            switch (partes)
            {
                case ["admin", "massa", "perfis"] when metodo == "GET":
                    return Lista(modulos.PerfisDeDados);
                case ["admin", "massa", "perfis", var nome] when metodo == "PUT":
                    if (prontos.Contains(nome))
                    {
                        return Erro(HttpStatusCode.UnprocessableEntity, "perfil pronto não pode ser alterado");
                    }

                    var perfil = JsonNode.Parse(corpo)!.AsObject();
                    perfil["nome"] = nome;
                    modulos.PerfisDeDados.RemoveAll(p => p["nome"]!.GetValue<string>() == nome);
                    modulos.PerfisDeDados.Add(perfil);
                    return Resposta(HttpStatusCode.OK, (JsonObject)perfil.DeepClone());
                case ["admin", "massa", "perfis", var nome] when metodo == "DELETE":
                    if (prontos.Contains(nome))
                    {
                        return Erro(HttpStatusCode.Conflict, "perfil pronto não pode ser apagado");
                    }

                    return modulos.PerfisDeDados.Remove(Perfil(nome)!) ? new HttpResponseMessage(HttpStatusCode.NoContent) : Erro(HttpStatusCode.NotFound, "perfil não encontrado");
                case ["admin", "cenarios", "regras"] when metodo == "GET":
                    return Lista(modulos.RegrasDeCenario);
                case ["admin", "cenarios", "regras"] when metodo == "POST":
                    var nova = JsonNode.Parse(corpo)!.AsObject();
                    nova["id"] = $"r-{modulos.RegrasDeCenario.Count + 1:D12}";
                    nova["ligada"] ??= true;
                    modulos.RegrasDeCenario.Add(nova);
                    return Resposta(HttpStatusCode.Created, (JsonObject)nova.DeepClone());
                case ["admin", "cenarios", "regras", var id, var acao] when metodo == "POST" && Regra(id) is { } regra:
                    regra["ligada"] = acao == "ligar";
                    return Resposta(HttpStatusCode.OK, (JsonObject)regra.DeepClone());
                case ["admin", "cenarios", "regras", var id]:
                    if (Regra(id) is not { } atual)
                    {
                        return Erro(HttpStatusCode.NotFound, "regra não encontrada");
                    }

                    if (metodo == "DELETE")
                    {
                        modulos.RegrasDeCenario.Remove(atual);
                        return new HttpResponseMessage(HttpStatusCode.NoContent);
                    }

                    if (metodo == "PUT")
                    {
                        var trocada = JsonNode.Parse(corpo)!.AsObject();
                        trocada["id"] = id;
                        modulos.RegrasDeCenario[modulos.RegrasDeCenario.IndexOf(atual)] = trocada;
                        return Resposta(HttpStatusCode.OK, (JsonObject)trocada.DeepClone());
                    }

                    return Resposta(HttpStatusCode.OK, (JsonObject)atual.DeepClone());
                default:
                    return null;
            }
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
