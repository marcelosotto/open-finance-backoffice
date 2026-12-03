using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Aplicacao.Situacao;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Busca;
using Backoffice.Bff.Dominio.Situacao;
using Backoffice.Bff.Infra.Modulos;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// A T00 (<c>GET /v1/situacao</c>) e as leituras da coleta e do Simulador: T30 (com o zoom dos erros), T31, T34 e T40 a T42 (specs 003 e 013).
/// As leituras repassam o JSON do módulo; o corte por campo tira o que o contrato não traz ou o perfil não vê.
/// </summary>
internal static class RotasDaColeta
{
    private static readonly HashSet<string> EstadosDosFluxos = new(StringComparer.Ordinal) { "ativo", "desligado", "em_quarentena", "bloqueado" };

    /// <summary>O que a T31, a T34 e o zoom dos erros da T30 repassam ao Coletor, na ordem em que sai na consulta.</summary>
    private static readonly string[] FiltrosDosFluxos =
        ["estado", "transmissora", "familia", "consentId", "resourceId", "atrasados", "ordem", "cursor", "limite",
         "fluxo", "desfecho", "codigo", "comFalha"];

    /// <summary>O que o zoom dos erros da T30 repassa ao resumo dos erros do Coletor (spec 013).</summary>
    private static readonly string[] FiltrosDosErros = ["transmissora", "horas"];

    /// <summary>O que o zoom dos erros da T30 repassa à evolução dos erros do Coletor (spec 013).</summary>
    private static readonly string[] FiltrosDaEvolucao = ["transmissora", "familia", "fluxo", "endpoint", "desfecho", "codigo", "horas"];

    public static async Task<object> Situacao(HttpContext contexto)
    {
        var servico = contexto.RequestServices.GetRequiredService<SituacaoDaPlataformaServico>();
        var s = await servico.Obter(Quem(contexto), contexto.RequestAborted).ConfigureAwait(false);
        return new RespostaDoBff(new JsonObject
        {
            ["atualizadoEm"] = Data(s.AtualizadoEm),
            ["cor"] = CorDto(s.Cor),
            ["informacaoFaltando"] = s.InformacaoFaltando,
            ["frase"] = Frase(s.Frase),
            ["blocos"] = new JsonArray([.. s.Blocos.Select(b => (JsonNode)new JsonObject
            {
                ["codigo"] = b.Codigo,
                ["nome"] = b.Nome,
                ["cor"] = CorDto(b.Cor),
                ["frase"] = Frase(b.Frase),
                ["desde"] = b.Desde,
            })]),
            ["bancos"] = new JsonArray([.. s.Bancos.Select(b => (JsonNode)new JsonObject
            {
                ["banco"] = b.Banco,
                ["cor"] = CorDto(b.Cor),
                ["frase"] = Frase(b.Frase),
            })]),
            ["oQueDizer"] = Frase(s.OQueDizer),
            ["resumoParaCopiar"] = s.ResumoParaCopiar,
            ["versaoDoCatalogo"] = CatalogoDeFrases.Versao,
        });
    }

    /// <summary>T30: a saúde do Coletor com os alertas abertos (C-05, C-10); o banco do alerta pelo nome.</summary>
    public static async Task<object> SaudeDoColetor(HttpContext contexto)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = Quem(contexto);
        var saude = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/saude", null, quem, contexto.RequestAborted);
        var alertas = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/alertas?estado=aberto&limite=500", null, quem, contexto.RequestAborted);
        await Task.WhenAll(saude, alertas).ConfigureAwait(false);
        if (saude.Result.Status != HttpStatusCode.OK || saude.Result.Json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var nomes = (corpo["transmissoras"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(t => t["organisationId"] is JsonValue && t["nome"] is JsonValue)
            .GroupBy(t => t["organisationId"]!.ToString())
            .ToDictionary(g => g.Key, g => g.First()["nome"]!.ToString(), StringComparer.OrdinalIgnoreCase);
        corpo["alertasAbertos"] = new JsonArray([.. (alertas.Result.Json?["itens"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(a => (JsonNode)new JsonObject
            {
                ["nivel"] = a["nivel"]?.DeepClone(),
                ["tipo"] = a["tipo"]?.DeepClone(),
                ["abertoEm"] = a["abertoEm"]?.DeepClone(),
                ["banco"] = a["transmissora"] is JsonValue org && nomes.TryGetValue(org.ToString(), out var nome) ? nome : null,
                ["detalhe"] = a["detalhe"]?.DeepClone(),
            })]);
        return new RespostaDoBff(corpo);
    }

    /// <summary>
    /// T31 e T34: os fluxos do Coletor (C-06), num estado ou em todos. Repassa os filtros da agenda (atrasados, consentId,
    /// resourceId) e a ordem pela próxima coleta. Só leitura.
    /// </summary>
    public static async Task<object> Fluxos(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var estado = consulta["estado"].ToString();
        if (estado.Length > 0 && !EstadosDosFluxos.Contains(estado))
        {
            return Problemas.Invalido(contexto, "Escolha a situação dos fluxos.",
                [new ErroDoProblema("estado", "Use ativo, desligado, em_quarentena ou bloqueado.")]);
        }

        var atrasados = consulta["atrasados"].ToString();
        if (atrasados.Length > 0 && atrasados is not ("true" or "false"))
        {
            return Problemas.Invalido(contexto, "Escolha se quer só os atrasados.",
                [new ErroDoProblema("atrasados", "Use true ou false.")]);
        }

        var comFalha = consulta["comFalha"].ToString();
        if (comFalha.Length > 0 && comFalha is not ("true" or "false"))
        {
            return Problemas.Invalido(contexto, "Escolha se quer só os fluxos com falha.",
                [new ErroDoProblema("comFalha", "Use true ou false.")]);
        }

        var ordem = consulta["ordem"].ToString();
        if (ordem.Length > 0 && ordem is not ("proximaColeta" or "ultimaFalha"))
        {
            return Problemas.Invalido(contexto, "Escolha a ordem da lista.",
                [new ErroDoProblema("ordem", "Use proximaColeta ou ultimaFalha.")]);
        }

        var caminho = ComFiltros("/api/v1/fluxos", consulta, FiltrosDosFluxos);

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = Quem(contexto);
        var fluxos = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, caminho, null, quem, contexto.RequestAborted);
        var cadastro = Cadastro(envio, quem, contexto.RequestAborted);
        await Task.WhenAll(fluxos, cadastro).ConfigureAwait(false);
        var (status, json) = fluxos.Result;
        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        // O Coletor manda o organisationId; a tela mostra o nome cadastrado (C-08) e guarda o id para filtrar.
        // Sem cadastro, o nome fica o que veio.
        var nomes = await cadastro.ConfigureAwait(false);
        foreach (var fluxo in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (fluxo["transmissora"]?.ToString() is { } id)
            {
                fluxo["organisationId"] = id;
                if (nomes.TryGetValue(id, out var nome))
                {
                    fluxo["transmissora"] = nome;
                }
            }
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>T30 e T34: os números dos fluxos por transmissora e por família (C-05, C-06); o nome cadastrado e o id.</summary>
    public static async Task<object> ResumoDosFluxos(HttpContext contexto)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = Quem(contexto);
        var resumo = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/fluxos/resumo", null, quem, contexto.RequestAborted);
        var cadastro = Cadastro(envio, quem, contexto.RequestAborted);
        await Task.WhenAll(resumo, cadastro).ConfigureAwait(false);
        var (status, json) = resumo.Result;
        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var nomes = await cadastro.ConfigureAwait(false);
        foreach (var item in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (item["organisationId"]?.ToString() is { } id && nomes.TryGetValue(id, out var nome))
            {
                item["nome"] = nome;
            }
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>
    /// T30, zoom dos erros: as coletas sem sucesso por transmissora, endpoint, desfecho e código (spec 013). Em cada item, o
    /// <c>transmissora</c> do Coletor vira o <c>organisationId</c>, e a transmissora passa a ser o nome cadastrado.
    /// </summary>
    public static async Task<object> ErrosDaColeta(HttpContext contexto)
    {
        if (HorasInvalidas(contexto) is { } invalido)
        {
            return invalido;
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = Quem(contexto);
        var erros = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, ComFiltros("/api/v1/erros", contexto.Request.Query, FiltrosDosErros),
            null, quem, contexto.RequestAborted);
        var cadastro = Cadastro(envio, quem, contexto.RequestAborted);
        await Task.WhenAll(erros, cadastro).ConfigureAwait(false);
        var (status, json) = erros.Result;
        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return RecusaOuIndisponivel(contexto, status, json);
        }

        var nomes = await cadastro.ConfigureAwait(false);
        foreach (var item in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (item["transmissora"]?.ToString() is { } id)
            {
                item["organisationId"] = id;
                item["transmissora"] = nomes.TryGetValue(id, out var nome) ? nome : item["nome"]?.ToString() ?? id;
            }
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>T30, zoom dos erros: as coletas e as ocorrências de um erro por hora (spec 013). Os filtros vão como vieram.</summary>
    public static async Task<object> EvolucaoDosErros(HttpContext contexto)
    {
        if (HorasInvalidas(contexto) is { } invalido)
        {
            return invalido;
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var (status, json) = await envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get,
            ComFiltros("/api/v1/erros/evolucao", contexto.Request.Query, FiltrosDaEvolucao), null, Quem(contexto), contexto.RequestAborted)
            .ConfigureAwait(false);
        return status == HttpStatusCode.OK && json is JsonObject corpo ? new RespostaDoBff(corpo) : RecusaOuIndisponivel(contexto, status, json);
    }

    /// <summary>T30, nível 4 do zoom dos erros (só para quem vê a T34): a última falha guardada no fluxo, com a chamada (spec 013); o nome cadastrado e o id.</summary>
    public static async Task<object> UltimaFalhaDoFluxo(HttpContext contexto)
    {
        var fluxoId = contexto.Request.Query["fluxoId"].ToString();
        if (fluxoId.Length == 0)
        {
            return Problemas.PedidoIncompleto(contexto, "Escolha o fluxo.",
                [new ErroDoProblema("fluxoId", "Informe o fluxoId, como na lista dos fluxos.")]);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var quem = Quem(contexto);
        var falha = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, $"/api/v1/fluxos/falha?id={Uri.EscapeDataString(fluxoId)}",
            null, quem, contexto.RequestAborted);
        var cadastro = Cadastro(envio, quem, contexto.RequestAborted);
        await Task.WhenAll(falha, cadastro).ConfigureAwait(false);
        var (status, json) = falha.Result;
        if (status == HttpStatusCode.NotFound)
        {
            return Problemas.NaoEncontrado(contexto);
        }

        if (status == HttpStatusCode.ServiceUnavailable)
        {
            return Problemas.SemErrosDaColeta(contexto);
        }

        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var nomes = await cadastro.ConfigureAwait(false);
        if (corpo["transmissora"]?.ToString() is { } id)
        {
            corpo["organisationId"] = id;
            if (nomes.TryGetValue(id, out var nome))
            {
                corpo["transmissora"] = nome;
            }
        }

        return new RespostaDoBff(corpo);
    }

    /// <summary>A janela dos erros, de 1 a 48 horas, como o Coletor aceita; sem ela, vale o padrão do Coletor.</summary>
    private static IResult? HorasInvalidas(HttpContext contexto)
    {
        var horas = contexto.Request.Query["horas"].ToString();
        return horas.Length == 0
            || (int.TryParse(horas, NumberStyles.None, CultureInfo.InvariantCulture, out var valor) && valor is >= 1 and <= 48)
            ? null
            : Problemas.Invalido(contexto, "Escolha a janela dos erros.", [new ErroDoProblema("horas", "Use de 1 a 48 horas.")]);
    }

    /// <summary>O caminho no Coletor com os filtros preenchidos, na ordem da lista.</summary>
    private static string ComFiltros(string caminho, IQueryCollection consulta, string[] nomes)
    {
        var filtros = nomes
            .Where(nome => consulta[nome].ToString().Length > 0)
            .Select(nome => $"{nome}={Uri.EscapeDataString(consulta[nome].ToString())}")
            .ToList();
        return filtros.Count == 0 ? caminho : $"{caminho}?{string.Join('&', filtros)}";
    }

    /// <summary>O 422 do Coletor vira 422 com os campos dele; o resto, módulo indisponível.</summary>
    /// <summary>
    /// O 422 do Coletor vira 422 com os campos; o 503 dele é a base de transações desligada (ADR-012 do Coletor), e o
    /// resto, o Coletor fora do ar.
    /// </summary>
    private static IResult RecusaOuIndisponivel(HttpContext contexto, HttpStatusCode? status, JsonNode? json) => status switch
    {
        HttpStatusCode.UnprocessableEntity => Problemas.Invalido(contexto, "Confira os filtros dos erros.", [.. (json?["errors"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(e => new ErroDoProblema(e["campo"]?.ToString() ?? string.Empty, e["mensagem"]?.ToString() ?? string.Empty))]),
        HttpStatusCode.ServiceUnavailable => Problemas.SemErrosDaColeta(contexto),
        _ => Problemas.ModuloIndisponivel(contexto),
    };

    /// <summary>O nome cadastrado de cada transmissora, pelo organisationId (C-08). Sem resposta, vazio.</summary>
    private static async Task<Dictionary<string, string>> Cadastro(ClienteDosModulos envio, QuemPede quem, CancellationToken cancelamento)
    {
        var (_, json) = await envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, cancelamento)
            .ConfigureAwait(false);
        return (json?["itens"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(t => t["organisationId"] is not null && t["nome"] is not null)
            .GroupBy(t => t["organisationId"]!.ToString(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First()["nome"]!.ToString(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>T40: bancos do Simulador (S-01).</summary>
    public static Task<object> BancosSimulados(HttpContext contexto) =>
        DoSimulador(contexto, async (ler) =>
        {
            var bancos = ler("/admin/instituicoes");
            var catalogo = RotasDaConfiguracao.Catalogo(contexto.RequestServices.GetRequiredService<ClienteDosModulos>(), Quem(contexto), contexto.RequestAborted);
            await Task.WhenAll(bancos, catalogo).ConfigureAwait(false);
            if (bancos.Result is not JsonArray lista)
            {
                return null;
            }

            // O perfil que vale é o do comportamento atual (spec 004), não o gravado na criação do banco. A lista do
            // Simulador não traz o comportamento: ele vem do detalhe de cada banco, lido em paralelo.
            var itens = lista.OfType<JsonObject>().ToList();
            var detalhes = await Task.WhenAll(itens.Select(b => ler($"/admin/instituicoes/{Uri.EscapeDataString(b["endereco"]?.ToString() ?? string.Empty)}"))).ConfigureAwait(false);
            for (var i = 0; i < itens.Count; i++)
            {
                if (detalhes[i] is JsonObject detalhe)
                {
                    itens[i]["perfil"] = RotasDaConfiguracao.PerfilEfetivo(detalhe, catalogo.Result);
                    itens[i]["publico"] = detalhe["publico"]?.DeepClone();
                    itens[i]["produtos"] = detalhe["produtos"]?.DeepClone();
                }
            }

            return new JsonObject { ["itens"] = lista };
        });

    /// <summary>T41: perfis de comportamento (leitura) e perfis de massa (S-01).</summary>
    public static Task<object> PerfisDoSimulador(HttpContext contexto) =>
        DoSimulador(contexto, async (ler) =>
        {
            var comportamento = ler("/admin/perfis-de-comportamento");
            var massa = ler("/admin/massa/perfis");
            await Task.WhenAll(comportamento, massa).ConfigureAwait(false);
            // A origem (pronto ou criado) diz as ações da T41: Ver e Copiar nos prontos; Editar, Copiar e Apagar nos criados.
            return comportamento.Result is JsonArray c && massa.Result is JsonArray m
                ? new JsonObject
                {
                    ["comportamento"] = c,
                    ["massa"] = new JsonArray([.. m.OfType<JsonObject>().Select(p => (JsonNode)RotasDosCadastrosDoSimulador.ComOrigem(p))]),
                }
                : null;
        });

    /// <summary>T42: regras de cenário, pacotes e as anomalias ligadas por banco (S-01).</summary>
    public static Task<object> CenariosDoSimulador(HttpContext contexto) =>
        DoSimulador(contexto, async (ler) =>
        {
            var regras = ler("/admin/cenarios/regras");
            var pacotes = ler("/admin/cenarios/pacotes");
            var bancos = ler("/admin/instituicoes");
            var catalogo = ler("/admin/cenarios/anomalias");
            var defeitos = ler("/admin/cenarios/defeitos");
            var operacoes = ler("/admin/catalogo");
            await Task.WhenAll(regras, pacotes, bancos, catalogo, defeitos, operacoes).ConfigureAwait(false);
            if (regras.Result is not JsonArray r || pacotes.Result is not JsonArray p || bancos.Result is not JsonArray b)
            {
                return null;
            }

            var anomalias = b.OfType<JsonObject>().Select(i => (JsonNode)new JsonObject
            {
                ["banco"] = i["endereco"]?.DeepClone(),
                ["nome"] = i["nome"]?.DeepClone(),
                ["anomaliasLigadas"] = i["anomaliasLigadas"]?.DeepClone() ?? new JsonArray(),
            });
            return new JsonObject
            {
                ["regras"] = r,
                ["pacotes"] = p,
                ["anomalias"] = new JsonArray([.. anomalias]),
                ["catalogoDeAnomalias"] = catalogo.Result as JsonArray ?? [],
                ["catalogoDeDefeitos"] = defeitos.Result as JsonArray ?? [],
                ["endpoints"] = new JsonArray([.. (operacoes.Result?["operacoes"] as JsonArray ?? []).OfType<JsonObject>()
                    .Where(o => o["implementada"] is not JsonValue v || !v.TryGetValue<bool>(out var sim) || sim)
                    .Select(o => (JsonNode)new JsonObject
                    {
                        ["operationId"] = o["operationId"]?.DeepClone(),
                        ["metodo"] = o["metodo"]?.DeepClone(),
                        ["caminho"] = o["caminhoPublicado"]?.DeepClone() ?? o["caminho"]?.DeepClone(),
                        ["api"] = o["api"]?.DeepClone(),
                    })]),
            };
        });

    private static async Task<object> DoSimulador(HttpContext contexto, Func<Func<string, Task<JsonNode?>>, Task<JsonObject?>> montar)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = Quem(contexto);
        async Task<JsonNode?> Ler(string caminho)
        {
            var (status, json) = await envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, caminho, null, quem, contexto.RequestAborted)
                .ConfigureAwait(false);
            return status == HttpStatusCode.OK ? json : null;
        }

        return await montar(Ler).ConfigureAwait(false) is { } corpo ? new RespostaDoBff(corpo) : Problemas.ModuloIndisponivel(contexto);
    }

    private static QuemPede Quem(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        var perfil = usuario.Perfis.Contains(Perfil.Engenharia) ? Perfil.Engenharia : Perfil.Atendimento;
        return new QuemPede(usuario.Id, Perfis.Codigo(perfil), Correlacao.Ler(contexto));
    }

    private static JsonObject Frase(FraseDaSituacao frase) => new() { ["codigo"] = frase.Codigo, ["texto"] = frase.Texto };

    private static string CorDto(Cor cor) => cor switch
    {
        Cor.Verde => "verde",
        Cor.Amarelo => "amarelo",
        Cor.Vermelho => "vermelho",
        _ => "cinza",
    };

    private static string Data(DateTimeOffset data) =>
        data.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
}
