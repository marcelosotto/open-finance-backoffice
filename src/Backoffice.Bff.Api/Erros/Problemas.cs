using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Backoffice.Bff.Api.Observabilidade;

namespace Backoffice.Bff.Api.Erros;

/// <summary>Corpo <c>application/problem+json</c> (RFC 9457, ADR-003), com a frase da tela em <c>title</c>.</summary>
internal sealed record Problema(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("correlationId")] string? CorrelationId,
    [property: JsonPropertyName("detail")] string? Detail = null,
    [property: JsonPropertyName("errors")] IReadOnlyList<ErroDoProblema>? Errors = null);

internal sealed record ErroDoProblema(
    [property: JsonPropertyName("campo")] string Campo,
    [property: JsonPropertyName("mensagem")] string Mensagem);

/// <summary>Os problemas do BFF, com as frases dos estados comuns (docs/08-telas/estados-comuns.md).</summary>
internal static class Problemas
{
    public const string TipoDeConteudo = "application/problem+json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public static IResult CabecalhoDeTesteForaDoLocal(HttpContext contexto) => Criar(contexto, 400,
        "urn:backoffice:cabecalho-de-teste-fora-do-local",
        "Este pedido usa cabeçalhos de teste fora do ambiente local.");

    public static IResult NaoAutenticado(HttpContext contexto) => Criar(contexto, 401,
        "urn:backoffice:nao-autenticado", "Sua sessão terminou. Entre de novo no portal.");

    public static IResult SemPermissao(HttpContext contexto) => Criar(contexto, 403,
        "urn:backoffice:sem-permissao", "Seu perfil não tem acesso a esta tela.");

    public static IResult NaoEncontrado(HttpContext contexto) => Criar(contexto, 404,
        "urn:backoffice:nao-encontrado", "Não encontramos o que você pediu.");

    public static IResult ErroInesperado(HttpContext contexto) => Criar(contexto, 500,
        "urn:backoffice:erro-inesperado",
        "Algo deu errado do nosso lado. Tente de novo. Se continuar, avise a Engenharia.");

    public static IResult NaoImplementada(HttpContext contexto) => Criar(contexto, 501,
        "urn:backoffice:nao-implementada", "Esta tela ainda não está disponível.");

    public static IResult NaoPronto(HttpContext contexto) => Criar(contexto, 503,
        "urn:backoffice:nao-pronto", "Não conseguimos carregar esta tela agora. Tente de novo em alguns minutos.");

    /// <summary>422 da busca (RN10): a frase geral em <c>title</c> e a do campo em <c>errors</c> (T01).</summary>
    public static IResult Invalido(HttpContext contexto, IEnumerable<ErroDoProblema> erros) => Criar(contexto, 422,
        "urn:backoffice:invalido", "Confira o número digitado", [.. erros]);

    public static IResult MuitasBuscas(HttpContext contexto, TimeSpan tenteEm)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        contexto.Response.Headers.RetryAfter = ((int)Math.Ceiling(tenteEm.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Criar(contexto, 429, "urn:backoffice:muitas-buscas", "Muitas buscas seguidas. Aguarde alguns minutos.");
    }

    /// <summary>400 de um parâmetro obrigatório que faltou, com a frase da tela em <c>title</c> e o campo em <c>errors</c>.</summary>
    public static IResult PedidoIncompleto(HttpContext contexto, string titulo, IEnumerable<ErroDoProblema> erros) => Criar(contexto, 400,
        "urn:backoffice:pedido-incompleto", titulo, [.. erros]);

    /// <summary>422 de outra tela, com a frase dela em <c>title</c>.</summary>
    public static IResult Invalido(HttpContext contexto, string titulo, IEnumerable<ErroDoProblema> erros) => Criar(contexto, 422,
        "urn:backoffice:invalido", titulo, [.. erros]);

    /// <summary>503 do estado comum "Módulo indisponível (total)".</summary>
    public static IResult ModuloIndisponivel(HttpContext contexto) => Criar(contexto, 503,
        "urn:backoffice:modulo-indisponivel", "Não conseguimos carregar esta tela agora. Tente de novo em alguns minutos.");

    /// <summary>503 do payload da última coleta onde a base de transações do Coletor está desligada (ADR-013).</summary>
    public static IResult SemDadoBruto(HttpContext contexto) => Criar(contexto, 503,
        "urn:backoffice:sem-dado-bruto", "O dado bruto não está disponível neste ambiente.");

    /// <summary>
    /// 503 do zoom dos erros da coleta onde a base de transações do Coletor está desligada: os erros e as chamadas ficam
    /// na tabela de execuções dela (ADR-012 do Coletor).
    /// </summary>
    public static IResult SemErrosDaColeta(HttpContext contexto) => Criar(contexto, 503,
        "urn:backoffice:sem-erros-da-coleta", "Os erros da coleta não estão disponíveis neste ambiente.");

    /// <summary>404 das rotas do Simulador onde ele não existe (RN40).</summary>
    public static IResult SimuladorAusente(HttpContext contexto) => Criar(contexto, 404,
        "urn:backoffice:simulador-ausente", "O Simulador não existe neste ambiente.");

    public static IResult VersaoMudou(HttpContext contexto) => Criar(contexto, 412,
        "urn:backoffice:versao-mudou", "Alguém mudou este item antes de você. Recarregue para ver o valor atual.");

    public static IResult CorpoIndisponivel(HttpContext contexto) => Criar(contexto, 410,
        "urn:backoffice:corpo-indisponivel", "O corpo desta resposta não está mais disponível.");

    public static IResult SemVersao(HttpContext contexto) => Criar(contexto, 428,
        "urn:backoffice:sem-versao", "Recarregue o item para ver o valor atual antes de mudar.");

    /// <summary>422 quando o módulo dono recusa; a mensagem dele vai em <c>detail</c> (RN35).</summary>
    public static IResult RecusadaPeloModulo(HttpContext contexto, string titulo, string? detalhe) => Criar(contexto, 422,
        "urn:backoffice:recusada-pelo-modulo", titulo, detalhe: detalhe);

    /// <summary>422 do módulo dono, com os campos que ele apontou (RN38): a mesma forma dos erros do BFF.</summary>
    public static IResult RecusadaPeloModulo(HttpContext contexto, string titulo, string? detalhe, IReadOnlyList<ErroDoProblema>? erros) =>
        Criar(contexto, 422, "urn:backoffice:recusada-pelo-modulo", titulo, erros, detalhe);

    /// <summary>409 quando o estado do módulo não deixa (por exemplo, o item já existe); a mensagem dele vai em <c>detail</c>.</summary>
    public static IResult Conflito(HttpContext contexto, string titulo, string? detalhe) => Criar(contexto, 409,
        "urn:backoffice:conflito", titulo, detalhe: detalhe);

    public static IResult BuscaVencida(HttpContext contexto) => Criar(contexto, 404,
        "urn:backoffice:busca-vencida", "Esta busca venceu. Faça a busca de novo.");

    private static IResult Criar(HttpContext contexto, int status, string tipo, string titulo, IReadOnlyList<ErroDoProblema>? erros = null, string? detalhe = null) =>
        Results.Json(
            new Problema(tipo, titulo, status, Correlacao.Ler(contexto), detalhe, erros),
            Json,
            TipoDeConteudo,
            status);
}
