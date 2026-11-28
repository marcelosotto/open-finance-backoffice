using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Configuracao;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// Itens de configuração do Simulador, <c>simulador.instituicoes.{endereco}</c> (spec 004): ler, mudar na hora com
/// <c>If-Match</c> e <c>X-Motivo</c>, e a auditoria (RN31, RN35, RN36). Os demais itens seguem com 501.
/// </summary>
internal static class RotasDaConfiguracao
{
    private const string Recusa = "O Simulador recusou a mudança.";

    public static async Task<object> Obter(HttpContext contexto)
    {
        var chave = Chave(contexto);
        if (RotasDaConfiguracaoDoColetor.Atende(chave))
        {
            return await RotasDaConfiguracaoDoColetor.Obter(contexto, chave!).ConfigureAwait(false);
        }

        if (ItemDoSimulador.Endereco(chave) is not { } endereco)
        {
            return Problemas.NaoImplementada(contexto);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = Quem(contexto);
        var catalogo = await Catalogo(envio, quem, contexto.RequestAborted).ConfigureAwait(false);
        var (status, banco) = await Ler(envio, endereco, catalogo, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (banco is null)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var versao = ItemDoSimulador.Versao(banco);
        contexto.Response.Headers.ETag = versao;
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = chave,
            ["modulo"] = "simulador",
            ["nome"] = banco.Nome,
            ["somenteLeitura"] = false,
            ["versao"] = versao,
            ["valor"] = Valor(banco),
            ["ultimaMudanca"] = null,
        });
    }

    public static async Task<object> Alterar(HttpContext contexto)
    {
        var chave = Chave(contexto);
        if (RotasDaConfiguracaoDoColetor.Atende(chave))
        {
            return await RotasDaConfiguracaoDoColetor.Alterar(contexto, chave!).ConfigureAwait(false);
        }

        if (ItemDoSimulador.Endereco(chave) is not { } endereco)
        {
            return Problemas.NaoImplementada(contexto);
        }

        // Com acento, o motivo chega codificado por percentual (UTF-8, RFC 3986), como o contrato diz.
        var motivo = Uri.UnescapeDataString(contexto.Request.Headers["X-Motivo"].ToString());
        if (ItemDoSimulador.ConferirMotivo(motivo) is { } semMotivo)
        {
            return Problemas.Invalido(contexto, semMotivo, [new ErroDoProblema("X-Motivo", semMotivo)]);
        }

        var ifMatch = contexto.Request.Headers.IfMatch.ToString();
        if (ifMatch.Length == 0)
        {
            return Problemas.SemVersao(contexto);
        }

        if (await LerMudanca(contexto).ConfigureAwait(false) is not { } mudanca)
        {
            return Problemas.Invalido(contexto, "Confira o valor.", [new ErroDoProblema("valor", "Informe o perfil (texto) e as anomalias ligadas (lista de textos).")]);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = Quem(contexto);
        var catalogo = await Catalogo(envio, quem, contexto.RequestAborted).ConfigureAwait(false);
        var (status, atual) = await Ler(envio, endereco, catalogo, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (atual is null)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var versaoAnterior = ItemDoSimulador.Versao(atual);
        if (!string.Equals(ifMatch.Trim(), versaoAnterior, StringComparison.Ordinal))
        {
            return Problemas.VersaoMudou(contexto);
        }

        var plano = ItemDoSimulador.Planejar(atual, mudanca);
        if (plano.NovoPerfil is { } novo && !catalogo.ContainsKey(novo))
        {
            return Problemas.Invalido(contexto, "Escolha um perfil de comportamento do Simulador.",
                [new ErroDoProblema("valor.perfil", $"O Simulador não tem o perfil {novo}.")]);
        }

        var extras = new Dictionary<string, string>(StringComparer.Ordinal) { ["x-sim-autor"] = quem.Usuario, ["X-Motivo"] = Uri.EscapeDataString(motivo.Trim()) };
        var recusa = await Aplicar(envio, endereco, plano, catalogo, quem, extras, contexto.RequestAborted).ConfigureAwait(false);
        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if (recusa is { Recusado: true })
        {
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, "simulador", chave!, "alterar", Valor(atual),
                Pedido(mudanca), motivo.Trim(), "recusada_pelo_modulo", versaoAnterior, null, quem.CorrelationId, recusa.Value.Detalhe),
                contexto.RequestAborted).ConfigureAwait(false);
            return Problemas.RecusadaPeloModulo(contexto, Recusa, recusa.Value.Detalhe);
        }

        if (recusa is not null)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var (_, depois) = await Ler(envio, endereco, catalogo, quem, contexto.RequestAborted).ConfigureAwait(false);
        var final = depois ?? atual;
        var versaoNova = ItemDoSimulador.Versao(final);
        var id = await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, "simulador", chave!, "alterar", Valor(atual),
            Valor(final), motivo.Trim(), "aplicada", versaoAnterior, versaoNova, quem.CorrelationId), contexto.RequestAborted).ConfigureAwait(false);
        contexto.Response.Headers.ETag = versaoNova;
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = chave,
            ["versao"] = versaoNova,
            ["resultado"] = Valor(final),
            ["auditoriaId"] = id,
        });
    }

    /// <summary>O catálogo dos itens (RN32); nesta spec, os do Coletor.</summary>
    public static async Task<object> Listar(HttpContext contexto)
    {
        var modulo = contexto.Request.Query["modulo"].ToString();
        return modulo is "" or ModulosHttp.Coletor
            ? await RotasDaConfiguracaoDoColetor.Listar(contexto).ConfigureAwait(false)
            : Problemas.NaoImplementada(contexto);
    }

    /// <summary>Cria um item numa coleção; nesta spec, uma transmissora do Coletor.</summary>
    public static async Task<object> Criar(HttpContext contexto) =>
        contexto.GetRouteValue("colecao")?.ToString() == ItemDoColetor.Colecao
            ? await RotasDaConfiguracaoDoColetor.Criar(contexto).ConfigureAwait(false)
            : Problemas.NaoImplementada(contexto);

    /// <summary>Remove um item; uma transmissora do Coletor não é removida (422).</summary>
    public static Task<object> Remover(HttpContext contexto) =>
        Task.FromResult(ItemDoColetor.Transmissora(Chave(contexto)) is not null
            ? RotasDaConfiguracaoDoColetor.Remover(contexto)
            : Problemas.NaoImplementada(contexto));

    public static async Task<object> Auditoria(HttpContext contexto)
    {
        var chave = contexto.Request.Query["chave"].ToString();
        var limite = int.TryParse(contexto.Request.Query["limite"], out var n) ? n : 100;
        var itens = await contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>()
            .Listar(chave.Length == 0 ? null : chave, limite, contexto.RequestAborted).ConfigureAwait(false);
        return new RespostaDoBff(new JsonObject { ["itens"] = itens, ["proximoCursor"] = null });
    }

    /// <summary>Manda ao Simulador só o que mudou. Nulo se tudo deu certo; senão, se foi recusa (4xx) e a mensagem.</summary>
    private static async Task<(bool Recusado, string? Detalhe)?> Aplicar(
        ClienteDosModulos envio, string endereco, PlanoDaMudanca plano, Dictionary<string, JsonNode> catalogo, QuemPede quem,
        Dictionary<string, string> extras, CancellationToken cancelamento)
    {
        var pedidos = new List<(HttpMethod Metodo, string Caminho, JsonNode? Corpo)>();
        if (plano.NovoPerfil is { } perfil)
        {
            // O Simulador não muda o perfil do banco; muda o comportamento, que vem do catálogo do perfil escolhido.
            // O Simulador aplica JSON Merge Patch (RFC 7386): o patch leva o que muda e null no que sai.
            var (_, atual) = await envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, $"/admin/instituicoes/{endereco}", null, quem, cancelamento)
                .ConfigureAwait(false);
            pedidos.Add((HttpMethod.Patch, $"/admin/instituicoes/{endereco}",
                new JsonObject { ["comportamento"] = MergePatch(atual?["comportamento"], catalogo[perfil]) }));
        }

        pedidos.AddRange(plano.Ligar.Select(a => (HttpMethod.Post, $"/admin/cenarios/anomalias/{endereco}/{Uri.EscapeDataString(a)}/ligar", (JsonNode?)null)));
        pedidos.AddRange(plano.Desligar.Select(a => (HttpMethod.Post, $"/admin/cenarios/anomalias/{endereco}/{Uri.EscapeDataString(a)}/desligar", (JsonNode?)null)));
        foreach (var (metodo, caminho, corpo) in pedidos)
        {
            var (status, json) = await envio.Enviar(ClienteDosModulos.Simulador, metodo, caminho, corpo, quem, cancelamento, extras).ConfigureAwait(false);
            if (status is null || (int)status >= 500)
            {
                return (false, null);
            }

            if ((int)status >= 400)
            {
                return (true, Mensagem(json));
            }
        }

        return null;
    }

    /// <summary>O catálogo de perfis do Simulador: nome e comportamento (S-01). Vazio se ele não responder.</summary>
    internal static async Task<Dictionary<string, JsonNode>> Catalogo(ClienteDosModulos envio, QuemPede quem, CancellationToken cancelamento)
    {
        var (status, json) = await envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, "/admin/perfis-de-comportamento", null, quem, cancelamento)
            .ConfigureAwait(false);
        return status == HttpStatusCode.OK && json is JsonArray perfis
            ? perfis.OfType<JsonObject>()
                .Where(p => p["nome"] is JsonValue && p["comportamento"] is not null)
                .GroupBy(p => p["nome"]!.ToString(), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First()["comportamento"]!, StringComparer.Ordinal)
            : [];
    }

    /// <summary>
    /// O banco como a tela vê. O perfil é fixo no Simulador e o que muda é o comportamento; o perfil efetivo é o do
    /// catálogo com o mesmo comportamento, ou "personalizado".
    /// </summary>
    private static async Task<(HttpStatusCode? Status, BancoSimulado? Banco)> Ler(
        ClienteDosModulos envio, string endereco, Dictionary<string, JsonNode> catalogo, QuemPede quem, CancellationToken cancelamento)
    {
        var (status, json) = await envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, $"/admin/instituicoes/{endereco}", null, quem, cancelamento)
            .ConfigureAwait(false);
        if (status != HttpStatusCode.OK || json is not JsonObject banco)
        {
            return (status, null);
        }

        var anomalias = (banco["anomaliasLigadas"] as JsonArray ?? [])
            .Select(a => a is JsonValue v && v.TryGetValue<string>(out var s) ? s : a?["nome"]?.ToString())
            .OfType<string>()
            .ToList();
        return (status, new BancoSimulado(
            banco["nome"]?.ToString() ?? endereco,
            PerfilEfetivo(banco, catalogo),
            banco["situacao"]?.ToString() ?? string.Empty,
            anomalias));
    }

    /// <summary>O perfil do catálogo com o mesmo comportamento do banco; sem catálogo, o gravado; sem par, "personalizado".</summary>
    internal static string PerfilEfetivo(JsonObject banco, Dictionary<string, JsonNode> catalogo) =>
        catalogo.FirstOrDefault(p => Canonico(p.Value) == Canonico(banco["comportamento"])).Key
            ?? (catalogo.Count == 0 ? banco["perfil"]?.ToString() ?? string.Empty : "personalizado");

    /// <summary>O patch (RFC 7386) que leva <paramref name="atual"/> a <paramref name="alvo"/>: o que falta no alvo vira null.</summary>
    private static JsonNode? MergePatch(JsonNode? atual, JsonNode? alvo)
    {
        if (atual is not JsonObject de || alvo is not JsonObject para)
        {
            return alvo?.DeepClone();
        }

        var patch = new JsonObject();
        foreach (var (chave, valor) in para)
        {
            if (Canonico(valor) != Canonico(de[chave]))
            {
                patch[chave] = valor is null ? null : MergePatch(de[chave], valor);
            }
        }

        foreach (var (chave, valor) in de)
        {
            if (valor is not null && !para.ContainsKey(chave))
            {
                patch[chave] = null;
            }
        }

        return patch;
    }

    /// <summary>O JSON com as chaves em ordem, para comparar valores sem depender da ordem dos campos.</summary>
    private static string Canonico(JsonNode? no) => no switch
    {
        JsonObject objeto => "{" + string.Join(",", objeto.Where(p => p.Value is not null).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => JsonValue.Create(p.Key).ToJsonString() + ":" + Canonico(p.Value))) + "}",
        JsonArray lista => "[" + string.Join(",", lista.Select(Canonico)) + "]",
        null => "null",
        _ => no.ToJsonString(),
    };

    private static async Task<MudancaDoBanco?> LerMudanca(HttpContext contexto)
    {
        try
        {
            if (await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) is not JsonObject corpo
                || corpo["valor"] is not JsonObject valor)
            {
                return null;
            }

            var perfil = valor["perfil"] switch
            {
                null => null,
                JsonValue v when v.TryGetValue<string>(out var s) && s.Length is > 0 and <= 64 => s,
                _ => throw new FormatException(),
            };
            List<string>? anomalias = valor["anomaliasLigadas"] switch
            {
                null => null,
                JsonArray lista when lista.All(a => a is JsonValue v && v.TryGetValue<string>(out _)) => [.. lista.Select(a => a!.GetValue<string>())],
                _ => throw new FormatException(),
            };
            return new MudancaDoBanco(perfil, anomalias);
        }
        catch (Exception erro) when (erro is JsonException or FormatException)
        {
            return null;
        }
    }

    private static string? Mensagem(JsonNode? json)
    {
        if (json?["erros"] is JsonArray erros && erros.Count > 0)
        {
            return string.Join(" ", erros.Select(e => e is JsonValue v && v.TryGetValue<string>(out var s) ? s : e?["mensagem"]?.ToString() ?? e?.ToJsonString()));
        }

        return json?["title"]?.ToString() ?? json?["detail"]?.ToString();
    }

    private static JsonObject Valor(BancoSimulado banco) => new()
    {
        ["nome"] = banco.Nome,
        ["perfil"] = banco.Perfil,
        ["situacao"] = banco.Situacao,
        ["anomaliasLigadas"] = new JsonArray([.. banco.AnomaliasLigadas.Select(a => (JsonNode)a)]),
    };

    private static JsonObject Pedido(MudancaDoBanco mudanca) => new()
    {
        ["perfil"] = mudanca.Perfil,
        ["anomaliasLigadas"] = mudanca.AnomaliasLigadas is null ? null : new JsonArray([.. mudanca.AnomaliasLigadas.Select(a => (JsonNode)a)]),
    };

    private static string? Chave(HttpContext contexto) => contexto.GetRouteValue("chave")?.ToString();

    internal static QuemPede Quem(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        var perfil = usuario.Perfis.Contains(Perfil.Configuracao) ? Perfil.Configuracao
            : usuario.Perfis.Contains(Perfil.Engenharia) ? Perfil.Engenharia
            : Perfil.Atendimento;
        return new QuemPede(usuario.Id, Perfis.Codigo(perfil), Correlacao.Ler(contexto));
    }
}
