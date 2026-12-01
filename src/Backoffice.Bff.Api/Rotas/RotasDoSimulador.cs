using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Configuracao;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// A massa, os consentimentos e as receptoras do Simulador (spec 007, T43 a T45, S-01). Cada operação do contrato vira
/// uma chamada à administração do Simulador; o BFF não interpreta a massa, que é fictícia (RN40a). Toda escrita pede
/// motivo, leva o autor em <c>x-sim-autor</c> e fica na auditoria (RN35, RN36, RN40). As credenciais de teste das
/// receptoras só saem na resposta da criação e nunca entram na auditoria (S-08).
/// </summary>
internal static class RotasDoSimulador
{
    /// <summary>Uma passagem: o método, o caminho no Simulador (a partir da rota e do corpo), o corpo a mandar e o recurso auditado.</summary>
    private sealed record Passagem(
        HttpMethod Metodo,
        Func<HttpContext, JsonObject?, string?> Caminho,
        bool Escrita,
        string Recurso,
        Func<JsonObject?, JsonNode?>? Corpo = null,
        Func<JsonNode?, JsonNode?>? Saida = null,
        Func<HttpContext, string?>? Id = null);

    private static readonly Dictionary<string, Passagem> Passagens = new(StringComparer.Ordinal)
    {
        // Leituras.
        ["consultarClientesDoSimulador"] = new(HttpMethod.Get, (_, c) => Texto(c, "documento") is { } documento
            ? "/admin/massa/clientes/" + Uri.EscapeDataString(documento)
            : $"/admin/massa/clientes?banco={Uri.EscapeDataString(Texto(c, "banco") ?? string.Empty)}{(Texto(c, "lote") is { Length: > 0 } lote ? "&lote=" + Uri.EscapeDataString(lote) : string.Empty)}&inicio={Numero(c, "inicio") ?? 0}&quantidade={Numero(c, "quantidade") ?? 50}",
            false, "massa.clientes", Corpo: _ => null),
        ["listarLotesDoSimulador"] = new(HttpMethod.Get, (_, _) => "/admin/massa/lotes", false, "massa.lotes"),
        ["obterHistoricoDaMassa"] = new(HttpMethod.Get, (_, _) => "/admin/massa/historico", false, "massa.historico"),
        ["obterOpcoesDeConsentimento"] = new(HttpMethod.Get,
            (_, c) => $"/admin/consentimentos/opcoes?cliente={Uri.EscapeDataString(Texto(c, "cliente") ?? string.Empty)}&banco={Uri.EscapeDataString(Texto(c, "banco") ?? string.Empty)}",
            false, "consentimentos.opcoes", Corpo: _ => null),
        ["obterConsentimentoDoSimulador"] = new(HttpMethod.Get, (x, _) => "/admin/consentimentos/" + Rota(x, "consentId"), false, "consentimentos"),
        ["listarReceptorasDoSimulador"] = new(HttpMethod.Get, (_, _) => "/admin/receptoras", false, "receptoras", Saida: PassagemDoSimulador.SemCredenciais),
        ["obterReceptoraDoSimulador"] = new(HttpMethod.Get, (x, _) => "/admin/receptoras/" + Rota(x, "organisationId"), false, "receptoras",
            Saida: PassagemDoSimulador.SemCredenciais),

        // Escritas, com motivo e auditoria.
        ["criarClienteDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/massa/clientes", true, "massa.clientes"),
        ["adicionarProdutoAoClienteDoSimulador"] = new(HttpMethod.Post,
            (_, c) => Texto(c, "documento") is { } documento ? $"/admin/clientes/{Uri.EscapeDataString(documento)}/produtos" : null,
            true, "massa.clientes.produtos", Corpo: c => SemCampo(c, "documento")),
        ["criarLoteDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/massa/lotes", true, "massa.lotes"),
        ["cancelarLoteDoSimulador"] = new(HttpMethod.Post, (x, _) => $"/admin/massa/lotes/{Rota(x, "loteId")}/cancelar", true, "massa.lotes",
            Corpo: _ => null, Id: x => Rota(x, "loteId")),
        ["salvarDistribuicaoDoSimulador"] = new(HttpMethod.Put, (x, _) => "/admin/massa/distribuicoes/" + Rota(x, "nome"), true, "massa.distribuicoes",
            Id: x => Rota(x, "nome")),
        ["apagarDistribuicaoDoSimulador"] = new(HttpMethod.Delete, (x, _) => "/admin/massa/distribuicoes/" + Rota(x, "nome"), true, "massa.distribuicoes",
            Corpo: _ => null, Id: x => Rota(x, "nome")),
        ["definirMundoVirtualDoSimulador"] = new(HttpMethod.Put, (_, _) => "/admin/massa/mundo-virtual", true, "massa.mundo-virtual"),
        ["ajustarMassaDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/massa/ajustes", true, "massa.ajustes"),
        ["limparMassaDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/massa/limpezas", true, "massa.limpezas"),
        ["criarConsentimentoDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/consentimentos", true, "consentimentos"),
        ["aprovarAlcadaNoSimulador"] = new(HttpMethod.Post, (x, _) => $"/admin/consentimentos/{Rota(x, "consentId")}/aprovar", true, "consentimentos",
            Corpo: _ => null, Id: x => Rota(x, "consentId")),
        ["recusarAlcadaNoSimulador"] = new(HttpMethod.Post, (x, _) => $"/admin/consentimentos/{Rota(x, "consentId")}/recusar", true, "consentimentos",
            Corpo: _ => null, Id: x => Rota(x, "consentId")),
        ["revogarConsentimentoDoSimulador"] = new(HttpMethod.Post, (x, _) => $"/admin/consentimentos/{Rota(x, "consentId")}/revogar", true, "consentimentos",
            Id: x => Rota(x, "consentId")),
        ["mudarEstadoDoRecursoNoSimulador"] = new(HttpMethod.Put, (x, _) => $"/admin/recursos/{Rota(x, "resourceId")}/estado", true, "recursos",
            Id: x => Rota(x, "resourceId")),
        ["criarReceptoraDoSimulador"] = new(HttpMethod.Post, (_, _) => "/admin/receptoras", true, "receptoras"),
    };

    /// <summary>As operações desta spec, para o registro das rotas.</summary>
    public static IEnumerable<KeyValuePair<string, Func<HttpContext, Task<object>>>> Operacoes() =>
        Passagens.Keys
            .Select(op => KeyValuePair.Create(op, (Func<HttpContext, Task<object>>)(contexto => Passar(contexto, op))))
            .Append(KeyValuePair.Create("obterMassaDoSimulador", (Func<HttpContext, Task<object>>)Massa));

    /// <summary>T43: o resumo, os perfis de massa, as distribuições e o mundo virtual numa leitura só.</summary>
    private static async Task<object> Massa(HttpContext contexto)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = RotasDaConfiguracao.Quem(contexto);
        var partes = new[] { ("resumo", "/admin/massa/resumo"), ("perfis", "/admin/massa/perfis"), ("distribuicoes", "/admin/massa/distribuicoes"), ("mundoVirtual", "/admin/massa/mundo-virtual") };
        var leituras = await Task.WhenAll(partes.Select(p => envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, p.Item2, null, quem, contexto.RequestAborted))).ConfigureAwait(false);
        if (leituras.Take(3).Any(l => l.Status != HttpStatusCode.OK))
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var corpo = new JsonObject();
        for (var i = 0; i < partes.Length; i++)
        {
            // Sem mundo virtual definido, o Simulador responde 404: a tela mostra "ainda não definido".
            corpo[partes[i].Item1] = leituras[i].Status == HttpStatusCode.OK ? leituras[i].Json?.DeepClone() : null;
        }

        return new RespostaDoBff(corpo);
    }

    private static async Task<object> Passar(HttpContext contexto, string operacao)
    {
        var passagem = Passagens[operacao];
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var pedido = contexto.Request.ContentLength is > 0 || contexto.Request.Headers.ContentType.Count > 0 ? await Corpo(contexto).ConfigureAwait(false) : null;
        if (passagem.Caminho(contexto, pedido) is not { } caminho)
        {
            return Problemas.Invalido(contexto, "Confira os campos.", [new ErroDoProblema("documento", "Informe o documento fictício do cliente.")]);
        }

        // A prévia da limpeza (sem "confirmar") não muda nada: não pede motivo nem vai para a auditoria.
        var escrita = passagem.Escrita && (operacao != "limparMassaDoSimulador" || Confirmado(pedido));
        var motivo = Uri.UnescapeDataString(contexto.Request.Headers["X-Motivo"].ToString()).Trim();
        if (escrita && ItemDoSimulador.ConferirMotivo(motivo) is { } frase)
        {
            return Problemas.Invalido(contexto, frase, [new ErroDoProblema("X-Motivo", frase)]);
        }

        var quem = RotasDaConfiguracao.Quem(contexto);
        var extras = new Dictionary<string, string>(StringComparer.Ordinal) { ["x-sim-autor"] = quem.Usuario };
        if (escrita)
        {
            extras["X-Motivo"] = Uri.EscapeDataString(motivo);
        }

        var corpo = passagem.Corpo is { } montar ? montar(pedido) : pedido;
        var (status, json) = await envio.Enviar(ClienteDosModulos.Simulador, passagem.Metodo, caminho, corpo, quem, contexto.RequestAborted, extras)
            .ConfigureAwait(false);
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var sucesso = (int)status is >= 200 and < 300;
        if (escrita)
        {
            var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
            var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
            var chave = $"simulador.{passagem.Recurso}" + (passagem.Id?.Invoke(contexto) is { } id ? "." + Uri.UnescapeDataString(id) : string.Empty);
            var depois = new JsonObject
            {
                ["pedido"] = PassagemDoSimulador.SemCredenciais(corpo),
                ["resultado"] = sucesso ? PassagemDoSimulador.SemCredenciais(json) : null,
            };
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, ClienteDosModulos.Simulador, chave, operacao, null, depois, motivo,
                sucesso ? "aplicada" : "recusada_pelo_modulo", null, null, quem.CorrelationId, sucesso ? null : PassagemDoSimulador.Mensagem(json)),
                contexto.RequestAborted).ConfigureAwait(false);
        }

        if (!sucesso)
        {
            return status switch
            {
                HttpStatusCode.NotFound => Problemas.NaoEncontrado(contexto),
                HttpStatusCode.Conflict => Problemas.Conflito(contexto, "O Simulador não deixou: o item já existe ou o estado não permite.", PassagemDoSimulador.Mensagem(json)),
                _ => Problemas.RecusadaPeloModulo(contexto, "O Simulador recusou o pedido.", PassagemDoSimulador.Mensagem(json)),
            };
        }

        if (operacao == "criarReceptoraDoSimulador")
        {
            // As credenciais de teste aparecem uma vez só: nada de cache no caminho (S-08).
            contexto.Response.Headers.CacheControl = "no-store";
        }

        return new RespostaDoBff(PassagemDoSimulador.ComoObjeto(passagem.Saida is { } saida ? saida(json) : json));
    }

    private static bool Confirmado(JsonObject? pedido) => pedido?["confirmar"] is JsonValue v && v.TryGetValue<bool>(out var sim) && sim;

    private static string Rota(HttpContext contexto, string nome) => Uri.EscapeDataString(contexto.GetRouteValue(nome)?.ToString() ?? string.Empty);

    private static string? Texto(JsonObject? corpo, string campo) =>
        corpo?[campo] is JsonValue v && v.TryGetValue<string>(out var texto) && !string.IsNullOrWhiteSpace(texto) ? texto.Trim() : null;

    private static int? Numero(JsonObject? corpo, string campo) => corpo?[campo] is JsonValue v && v.TryGetValue<int>(out var n) ? n : null;

    private static JsonObject? SemCampo(JsonObject? corpo, string campo)
    {
        if (corpo?.DeepClone() is not JsonObject copia)
        {
            return null;
        }

        copia.Remove(campo);
        return copia;
    }

    private static async Task<JsonObject?> Corpo(HttpContext contexto)
    {
        try
        {
            return await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
