using System.Text.Json.Nodes;

namespace Backoffice.Bff.Dominio.Configuracao;

/// <summary>
/// O que o BFF faz com o que passa da administração do Simulador para a tela (spec 007, T43 a T45): a massa é fictícia
/// (RN40a), mas as credenciais de teste das receptoras não saem da resposta de criação (S-08).
/// </summary>
public static class PassagemDoSimulador
{
    private static readonly HashSet<string> Credenciais = new(StringComparer.OrdinalIgnoreCase) { "usuario", "senha", "clientSecret", "client_secret" };

    /// <summary>Uma cópia sem as credenciais de teste, em qualquer nível do JSON (lista, detalhe e auditoria).</summary>
    public static JsonNode? SemCredenciais(JsonNode? json) => json switch
    {
        JsonObject objeto => new JsonObject(objeto
            .Where(p => !Credenciais.Contains(p.Key))
            .Select(p => KeyValuePair.Create(p.Key, SemCredenciais(p.Value)))),
        JsonArray lista => new JsonArray([.. lista.Select(SemCredenciais)]),
        _ => json?.DeepClone(),
    };

    /// <summary>A lista do Simulador no formato do BFF: <c>{ "itens": [...] }</c>; um objeto passa como veio.</summary>
    public static JsonObject ComoObjeto(JsonNode? json) => json switch
    {
        JsonArray lista => new JsonObject { ["itens"] = lista.DeepClone() },
        JsonObject objeto => (JsonObject)objeto.DeepClone(),
        _ => [],
    };

    /// <summary>A mensagem que o Simulador deu na recusa (<c>{"erros": [...]}</c>), ou nula.</summary>
    public static string? Mensagem(JsonNode? json) =>
        json?["erros"] is JsonArray { Count: > 0 } erros
            ? string.Join(" ", erros.Select(e => e is JsonValue v && v.TryGetValue<string>(out var texto) ? texto : e?.ToJsonString()))
            : null;
}
