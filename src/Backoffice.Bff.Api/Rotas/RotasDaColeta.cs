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
/// A T00 (<c>GET /v1/situacao</c>) e as leituras da coleta e do Simulador: T30, T31 e T40 a T42 (spec 003).
/// As leituras repassam o JSON do módulo; o corte por campo tira o que o contrato não traz ou o perfil não vê.
/// </summary>
internal static class RotasDaColeta
{
    private static readonly HashSet<string> EstadosDosFluxos = new(StringComparer.Ordinal) { "em_quarentena", "bloqueado" };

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

    /// <summary>T31: fluxos em quarentena ou bloqueados (C-06). Só leitura nesta spec.</summary>
    public static async Task<object> Fluxos(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var estado = consulta["estado"].ToString();
        if (!EstadosDosFluxos.Contains(estado))
        {
            return Problemas.Invalido(contexto, "Escolha os fluxos em quarentena ou os bloqueados.",
                [new ErroDoProblema("estado", "Use em_quarentena ou bloqueado.")]);
        }

        var caminho = $"/api/v1/fluxos?estado={Uri.EscapeDataString(estado)}";
        foreach (var nome in new[] { "transmissora", "familia", "cursor", "limite" })
        {
            if (consulta[nome].ToString() is { Length: > 0 } valor)
            {
                caminho += $"&{nome}={Uri.EscapeDataString(valor)}";
            }
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        var fluxos = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, caminho, null, Quem(contexto), contexto.RequestAborted);
        var cadastro = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, Quem(contexto), contexto.RequestAborted);
        await Task.WhenAll(fluxos, cadastro).ConfigureAwait(false);
        var (status, json) = fluxos.Result;
        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        // O Coletor manda o organisationId; a tela mostra o nome cadastrado (C-08). Sem cadastro, fica o que veio.
        var nomes = (cadastro.Result.Json?["itens"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(t => t["organisationId"] is not null && t["nome"] is not null)
            .GroupBy(t => t["organisationId"]!.ToString(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First()["nome"]!.ToString(), StringComparer.OrdinalIgnoreCase);
        foreach (var fluxo in (corpo["itens"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (fluxo["transmissora"]?.ToString() is { } id && nomes.TryGetValue(id, out var nome))
            {
                fluxo["transmissora"] = nome;
            }
        }

        return new RespostaDoBff(corpo);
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
        var perfil = usuario.Perfis.Contains(Perfil.Engenharia) ? Perfil.Engenharia
            : usuario.Perfis.Contains(Perfil.Configuracao) ? Perfil.Configuracao
            : Perfil.Atendimento;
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
