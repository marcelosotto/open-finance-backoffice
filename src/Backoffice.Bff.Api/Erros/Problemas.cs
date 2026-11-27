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
    [property: JsonPropertyName("detail")] string? Detail = null);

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

    private static IResult Criar(HttpContext contexto, int status, string tipo, string titulo) =>
        Results.Json(
            new Problema(tipo, titulo, status, Correlacao.Ler(contexto)),
            Json,
            TipoDeConteudo,
            status);
}
