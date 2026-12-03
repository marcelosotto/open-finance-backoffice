using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Configuracao;
using Backoffice.Bff.Dominio.Qualidade;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// O menu MQD (spec 009, T10 a T16): as leituras repassam o JSON do Validador MQD, com o nome da contraparte tirado do
/// cadastro de transmissoras do Coletor; as ações de operação (reconhecer alerta, carregar o retorno oficial e reprocessar)
/// levam o motivo em <c>X-Motivo</c> e ficam na auditoria do BFF com o tipo "operacao" (RN47).
/// </summary>
internal static class RotasDoMqd
{
    public const string ChaveDoReconhecimento = "mqd.alertas.reconhecimento";
    public const string ChaveDoRetorno = "mqd.retornos-oficiais";
    public const string ChaveDoReprocessamento = "mqd.reprocessamentos";

    public static Dictionary<string, Func<HttpContext, Task<object>>> Operacoes() => new(StringComparer.Ordinal)
    {
        ["obterPreviaIqd"] = PreviaIqd,
        ["obterSaudeDoMqd"] = Saude,
        ["obterConformidade"] = Conformidade,
        ["listarQualidadeDasInstituicoes"] = Instituicoes,
        ["listarErrosMqd"] = Erros,
        ["obterErroMqd"] = Erro,
        ["listarAlertasMqd"] = Alertas,
        ["reconhecerAlertaMqd"] = ReconhecerAlerta,
        ["listarRetornosOficiais"] = RetornosOficiais,
        ["registrarRetornoOficial"] = RegistrarRetornoOficial,
        ["pedirReprocessamentoMqd"] = PedirReprocessamento,
        ["obterReprocessamentoMqd"] = Reprocessamento,
        ["obterCorpoMascarado"] = CorpoMascarado,
    };

    /// <summary>O corpo mascarado pelo MQD (M-05), a evidência do zoom da instituição; 410 depois da retenção.</summary>
    private static async Task<object> CorpoMascarado(HttpContext contexto)
    {
        var role = contexto.Request.Query["role"].ToString();
        if (!PedidosDoMqd.FiltroValido(role, PedidosDoMqd.Roles))
        {
            return Problemas.Invalido(contexto, "Confira o papel.", [new ErroDoProblema("role", "Use CLIENT ou SERVER.")]);
        }

        contexto.Response.Headers.CacheControl = "no-store";
        var caminho = $"/api/v1/respostas/{Uri.EscapeDataString(Rota(contexto, "fapiInteractionId"))}/corpo{(role.Length > 0 ? $"?role={role}" : "")}";
        var (status, json) = await Cliente(contexto).Enviar(ModulosHttp.Mqd, HttpMethod.Get, caminho, null, Quem(contexto), contexto.RequestAborted).ConfigureAwait(false);
        return status switch
        {
            HttpStatusCode.OK when json is JsonObject corpo => new RespostaDoBff(corpo),
            HttpStatusCode.NotFound => Problemas.NaoEncontrado(contexto),
            HttpStatusCode.Conflict => Problemas.Conflito(contexto, "A resposta existe nos dois papéis.", "Escolha o papel (CLIENT ou SERVER)."),
            HttpStatusCode.Gone => Problemas.CorpoIndisponivel(contexto),
            _ => Problemas.ModuloIndisponivel(contexto),
        };
    }

    private static Task<object> PreviaIqd(HttpContext contexto) =>
        Conferido(contexto, Mes(contexto)) ?? Ler(contexto, $"/api/v1/indicadores/previa-iqd{Consulta(contexto, ("mes", "mes"))}", nomes: false);

    private static Task<object> Saude(HttpContext contexto) => Ler(contexto, "/api/v1/indicadores/saude", nomes: false);

    /// <summary>T11: sem <c>role</c>, o <c>SERVER</c>; <c>familia</c> vai ao MQD como <c>family</c>.</summary>
    private static Task<object> Conformidade(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var erros = new List<ErroDoProblema>();
        Filtro(erros, "role", consulta["role"], PedidosDoMqd.Roles, "Use CLIENT ou SERVER.");
        Filtro(erros, "granularidade", consulta["granularidade"], PedidosDoMqd.Granularidades, "Use minuto, hora ou dia.");
        Periodo(erros, contexto);
        Filtro(erros, "agrupar", consulta["agrupar"], PedidosDoMqd.Agrupamentos, "Use familia ou endpoint.");
        if (erros.Count > 0)
        {
            return Task.FromResult<object>(Problemas.Invalido(contexto, "Confira os filtros da conformidade.", erros));
        }

        var role = consulta["role"].ToString() is { Length: > 0 } r ? r : "SERVER";
        var agrupar = consulta["agrupar"].ToString() switch { "familia" => "&agrupar=family", "endpoint" => "&agrupar=endpoint", _ => "" };
        var resto = Consulta(contexto, ("contraparte", "contraparte"), ("familia", "family"), ("endpoint", "endpoint"), ("de", "de"), ("ate", "ate"), ("granularidade", "granularidade")) + agrupar;
        return Ler(contexto, $"/api/v1/indicadores/conformidade?role={role}{(resto.Length > 0 ? "&" + resto.TrimStart('?', '&') : "")}", nomes: true);
    }

    /// <summary>T12: o mês, ou o período do seletor (<c>de</c> e <c>ate</c>), que tem prioridade.</summary>
    private static Task<object> Instituicoes(HttpContext contexto)
    {
        var erros = new List<ErroDoProblema>();
        Periodo(erros, contexto);
        return erros.Count > 0
            ? Task.FromResult<object>(Problemas.Invalido(contexto, erros[0].Mensagem, erros))
            : Conferido(contexto, Mes(contexto)) ?? Ler(contexto, $"/api/v1/instituicoes?role=CLIENT{Consulta(contexto, ("mes", "mes"), ("de", "de"), ("ate", "ate")).Replace('?', '&')}", nomes: true);
    }

    private static Task<object> Erros(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var erros = new List<ErroDoProblema>();
        Filtro(erros, "estado", consulta["estado"], PedidosDoMqd.EstadosDoErro, "Use novo, ativo, resolvido ou reaberto.");
        Filtro(erros, "role", consulta["role"], PedidosDoMqd.Roles, "Use CLIENT ou SERVER.");
        Filtro(erros, "ordem", consulta["ordem"], PedidosDoMqd.OrdensDosErros, "Use recentes ou impacto.");
        Periodo(erros, contexto);
        return erros.Count > 0
            ? Task.FromResult<object>(Problemas.Invalido(contexto, "Confira os filtros dos erros.", erros))
            : Ler(contexto, $"/api/v1/erros{Consulta(contexto, ("estado", "estado"), ("role", "role"), ("contraparte", "contraparte"), ("endpoint", "endpoint"), ("de", "de"), ("ate", "ate"), ("ordem", "ordem"), ("cursor", "cursor"), ("limite", "limite"))}", nomes: true);
    }

    /// <summary>T13: com o período do seletor, o erro contado só nele.</summary>
    private static Task<object> Erro(HttpContext contexto)
    {
        var erros = new List<ErroDoProblema>();
        Periodo(erros, contexto);
        return erros.Count > 0
            ? Task.FromResult<object>(Problemas.Invalido(contexto, erros[0].Mensagem, erros))
            : Ler(contexto, $"/api/v1/erros/{Uri.EscapeDataString(Rota(contexto, "chave"))}{Consulta(contexto, ("de", "de"), ("ate", "ate"))}", nomes: true);
    }

    private static Task<object> Alertas(HttpContext contexto)
    {
        var consulta = contexto.Request.Query;
        var erros = new List<ErroDoProblema>();
        Filtro(erros, "estado", consulta["estado"], PedidosDoMqd.EstadosDoAlerta, "Use aberto, reconhecido ou encerrado.");
        Filtro(erros, "nivel", consulta["nivel"], PedidosDoMqd.NiveisDoAlerta, "Use informativo, amarelo ou vermelho.");
        return erros.Count > 0
            ? Task.FromResult<object>(Problemas.Invalido(contexto, "Confira os filtros dos alertas.", erros))
            : Ler(contexto, $"/api/v1/alertas{Consulta(contexto, ("estado", "estado"), ("nivel", "nivel"), ("contraparte", "contraparte"), ("cursor", "cursor"), ("limite", "limite"))}", nomes: true);
    }

    private static Task<object> RetornosOficiais(HttpContext contexto) =>
        Ler(contexto, $"/api/v1/retornos-oficiais{Consulta(contexto, ("cursor", "cursor"), ("limite", "limite"))}", nomes: false);

    private static Task<object> Reprocessamento(HttpContext contexto) =>
        Ler(contexto, $"/api/v1/reprocessamentos/{Uri.EscapeDataString(Rota(contexto, "reprocessamentoId"))}", nomes: false);

    /// <summary>T14: o <c>If-Match</c> é a <c>versao</c> do alerta; sem ele, 428 e nada vai ao MQD (RN31).</summary>
    private static async Task<object> ReconhecerAlerta(HttpContext contexto)
    {
        var motivo = Texto(await Corpo(contexto).ConfigureAwait(false), "motivo");
        if (PedidosDoMqd.ConferirMotivo(motivo) is { } frase)
        {
            return Problemas.Invalido(contexto, frase, [new ErroDoProblema("motivo", frase)]);
        }

        if (contexto.Request.Headers.IfMatch.ToString() is not { Length: > 0 } versao)
        {
            return Problemas.SemVersao(contexto);
        }

        var alertaId = Rota(contexto, "alertaId");
        var extras = Motivo(motivo!);
        extras["If-Match"] = versao.Trim();
        var (status, json, _) = await Cliente(contexto).EnviarComVersao(ModulosHttp.Mqd, HttpMethod.Post,
            $"/api/v1/alertas/{Uri.EscapeDataString(alertaId)}/reconhecimento", null, Quem(contexto), contexto.RequestAborted, extras).ConfigureAwait(false);
        var antes = new JsonObject { ["alertaId"] = alertaId, ["versao"] = versao.Trim() };
        return await Concluir(contexto, status, json, ChaveDoReconhecimento, "reconhecer", antes, motivo!, "O Validador MQD recusou o reconhecimento.").ConfigureAwait(false);
    }

    /// <summary>T15: o arquivo vai ao MQD como veio, em multipart, com o SHA-256 conferido na auditoria.</summary>
    private static async Task<object> RegistrarRetornoOficial(HttpContext contexto)
    {
        IFormCollection? formulario = null;
        if (contexto.Request.HasFormContentType)
        {
            try
            {
                formulario = await contexto.Request.ReadFormAsync(contexto.RequestAborted).ConfigureAwait(false);
            }
            catch (InvalidDataException)
            {
                formulario = null;
            }
        }

        var tipo = formulario?["tipo"].ToString();
        var motivo = formulario?["motivo"].ToString();
        var arquivo = formulario?.Files.GetFile("arquivo");
        var erros = PedidosDoMqd.ConferirRetorno(tipo, arquivo?.Length, motivo);
        if (erros.Count > 0)
        {
            return Problemas.Invalido(contexto, erros[0].Mensagem, [.. erros.Select(e => new ErroDoProblema(e.Campo, e.Mensagem))]);
        }

        byte[] bytes;
        await using (var origem = arquivo!.OpenReadStream())
        using (var memoria = new MemoryStream())
        {
            await origem.CopyToAsync(memoria, contexto.RequestAborted).ConfigureAwait(false);
            bytes = memoria.ToArray();
        }

        using var conteudo = new MultipartFormDataContent { { new StringContent(tipo!), "tipo" } };
        var parteDoArquivo = new ByteArrayContent(bytes);
        parteDoArquivo.Headers.ContentType = MediaTypeHeaderValue.TryParse(arquivo.ContentType, out var tipoDoArquivo) ? tipoDoArquivo : new MediaTypeHeaderValue("text/csv");
        conteudo.Add(parteDoArquivo, "arquivo", arquivo.FileName);
        var (status, json, _) = await Cliente(contexto).EnviarConteudo(ModulosHttp.Mqd, HttpMethod.Post, "/api/v1/retornos-oficiais", conteudo,
            Quem(contexto), contexto.RequestAborted, Motivo(motivo!)).ConfigureAwait(false);
        var antes = new JsonObject
        {
            ["tipo"] = tipo,
            ["nomeDoArquivo"] = arquivo.FileName,
            ["tamanho"] = bytes.Length,
            ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes)),
        };
        return await Concluir(contexto, status, json, ChaveDoRetorno, "registrar", antes, motivo!, "O Validador MQD recusou o arquivo.").ConfigureAwait(false);
    }

    /// <summary>T16: período e régua no corpo, o motivo em <c>X-Motivo</c>.</summary>
    private static async Task<object> PedirReprocessamento(HttpContext contexto)
    {
        var corpo = await Corpo(contexto).ConfigureAwait(false);
        var pedido = new PedidoDeReprocessamento(Texto(corpo, "de"), Texto(corpo, "ate"), Texto(corpo, "reguaId"), Texto(corpo, "motivo"));
        var erros = PedidosDoMqd.ConferirReprocessamento(pedido);
        if (erros.Count > 0)
        {
            return Problemas.Invalido(contexto, erros[0].Mensagem, [.. erros.Select(e => new ErroDoProblema(e.Campo, e.Mensagem))]);
        }

        var paraOMqd = new JsonObject { ["de"] = pedido.De, ["ate"] = pedido.Ate, ["reguaId"] = pedido.ReguaId!.Trim() };
        var (status, json, _) = await Cliente(contexto).EnviarComVersao(ModulosHttp.Mqd, HttpMethod.Post, "/api/v1/reprocessamentos", paraOMqd,
            Quem(contexto), contexto.RequestAborted, Motivo(pedido.Motivo!)).ConfigureAwait(false);
        return await Concluir(contexto, status, json, ChaveDoReprocessamento, "reprocessar", paraOMqd.DeepClone(), pedido.Motivo!, "O Validador MQD recusou o reprocessamento.").ConfigureAwait(false);
    }

    /// <summary>A resposta de uma ação: sucesso e recusa ficam na auditoria; módulo fora do ar não chega a ela.</summary>
    private static async Task<object> Concluir(HttpContext contexto, HttpStatusCode? status, JsonNode? json, string chave, string acao, JsonNode antes, string motivo, string titulo)
    {
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var quem = Quem(contexto);
        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var sucesso = (int)status is >= 200 and < 300;
        var detalhe = sucesso ? null : json?["detail"]?.ToString() ?? json?["title"]?.ToString();
        await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, ModulosHttp.Mqd, chave, acao, antes,
            sucesso ? json?.DeepClone() : null, motivo.Trim(), sucesso ? "aplicada" : "recusada_pelo_modulo", null, null, quem.CorrelationId, detalhe, "operacao"),
            contexto.RequestAborted).ConfigureAwait(false);
        return status switch
        {
            _ when sucesso => new RespostaDoBff(json ?? new JsonObject()),
            HttpStatusCode.NotFound => Problemas.NaoEncontrado(contexto),
            HttpStatusCode.PreconditionFailed => Problemas.VersaoMudou(contexto),
            HttpStatusCode.PreconditionRequired => Problemas.SemVersao(contexto),
            HttpStatusCode.Conflict => Problemas.Conflito(contexto, titulo, detalhe),
            _ => Problemas.RecusadaPeloModulo(contexto, titulo, detalhe),
        };
    }

    /// <summary>Uma leitura: 404 do MQD vira 404; outro erro, 503; com <paramref name="nomes"/>, a contraparte ganha o nome.</summary>
    private static async Task<object> Ler(HttpContext contexto, string caminho, bool nomes)
    {
        var quem = Quem(contexto);
        var cliente = Cliente(contexto);
        var leitura = cliente.Enviar(ModulosHttp.Mqd, HttpMethod.Get, caminho, null, quem, contexto.RequestAborted);
        var cadastro = nomes
            ? cliente.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/transmissoras?limite=500", null, quem, contexto.RequestAborted)
            : Task.FromResult<(HttpStatusCode?, JsonNode?)>((null, null));
        await Task.WhenAll(leitura, cadastro).ConfigureAwait(false);
        var (status, json) = leitura.Result;
        if (status == HttpStatusCode.NotFound)
        {
            return Problemas.NaoEncontrado(contexto);
        }

        if (status != HttpStatusCode.OK || json is not JsonObject corpo)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        if (nomes)
        {
            Nomear(corpo, NomesDasTransmissoras(cadastro.Result.Item2));
        }

        return new RespostaDoBff(corpo);
    }

    private static Dictionary<string, string> NomesDasTransmissoras(JsonNode? cadastro) =>
        (cadastro?["itens"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Where(t => t["organisationId"] is JsonValue && t["nome"] is JsonValue)
            .GroupBy(t => t["organisationId"]!.ToString(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First()["nome"]!.ToString(), StringComparer.OrdinalIgnoreCase);

    /// <summary>Põe <c>contraparteNome</c> no objeto e em cada item; sem cadastro, nulo.</summary>
    private static void Nomear(JsonObject corpo, Dictionary<string, string> nomes)
    {
        IEnumerable<JsonObject> alvos = corpo["itens"] is JsonArray itens ? itens.OfType<JsonObject>() : [corpo];
        foreach (var alvo in alvos)
        {
            alvo["contraparteNome"] = alvo["contraparte"] is JsonValue org && nomes.TryGetValue(org.ToString(), out var nome) ? nome : null;
        }
    }

    private static Task<object>? Conferido(HttpContext contexto, string? mes) =>
        PedidosDoMqd.MesValido(mes)
            ? null
            : Task.FromResult<object>(Problemas.Invalido(contexto, "Escolha o mês.", [new ErroDoProblema("mes", "Use AAAA-MM.")]));

    private static string? Mes(HttpContext contexto) => contexto.Request.Query["mes"].ToString();

    private static void Periodo(List<ErroDoProblema> erros, HttpContext contexto) =>
        erros.AddRange(PedidosDoMqd.ConferirPeriodo(contexto.Request.Query["de"].ToString(), contexto.Request.Query["ate"].ToString()).Select(e => new ErroDoProblema(e.Campo, e.Mensagem)));

    private static void Filtro(List<ErroDoProblema> erros, string nome, string? valor, IReadOnlySet<string> permitidos, string mensagem)
    {
        if (!PedidosDoMqd.FiltroValido(valor, permitidos))
        {
            erros.Add(new ErroDoProblema(nome, mensagem));
        }
    }

    /// <summary>A consulta ao MQD com os filtros presentes, na ordem dada, com o nome do MQD (<c>familia</c> vira <c>family</c>).</summary>
    private static string Consulta(HttpContext contexto, params (string DoBff, string DoMqd)[] filtros)
    {
        var consulta = contexto.Request.Query;
        var partes = filtros
            .Where(f => consulta[f.DoBff].ToString().Length > 0)
            .Select(f => $"{f.DoMqd}={Uri.EscapeDataString(consulta[f.DoBff].ToString())}")
            .ToList();
        return partes.Count == 0 ? "" : "?" + string.Join('&', partes);
    }

    private static string Rota(HttpContext contexto, string nome) => contexto.Request.RouteValues[nome]?.ToString() ?? "";

    private static Dictionary<string, string> Motivo(string motivo) =>
        new(StringComparer.Ordinal) { ["X-Motivo"] = Uri.EscapeDataString(motivo.Trim()) };

    /// <summary>Um texto do corpo; um texto que não é UTF-8 válido vira nulo, e o pedido, 422 (não 500).</summary>
    private static string? Texto(JsonNode? corpo, string nome)
    {
        try
        {
            return corpo?[nome] is JsonValue v && v.TryGetValue<string>(out var texto) ? texto : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static async Task<JsonNode?> Corpo(HttpContext contexto)
    {
        try
        {
            return await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false);
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static ClienteDosModulos Cliente(HttpContext contexto) => contexto.RequestServices.GetRequiredService<ClienteDosModulos>();

    private static QuemPede Quem(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        return new QuemPede(usuario.Id, Perfis.Codigo(Perfil.Engenharia), Correlacao.Ler(contexto));
    }
}
