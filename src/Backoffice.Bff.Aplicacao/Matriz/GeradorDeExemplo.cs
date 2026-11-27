using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;

namespace Backoffice.Bff.Aplicacao.Matriz;

/// <summary>
/// Monta um exemplo completo de um esquema: todo campo preenchido, um item por lista. Serve ao teste
/// de corte gerado (FR-018) e aos dublês dos módulos (research R7).
/// </summary>
public static class GeradorDeExemplo
{
    public const string UuidDeExemplo = "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34";

    public static JsonNode? Gerar(NoDeEsquema esquema)
    {
        ArgumentNullException.ThrowIfNull(esquema);
        return Gerar(esquema, 0);
    }

    private static JsonNode? Gerar(NoDeEsquema esquema, int profundidade)
    {
        if (profundidade > 12)
        {
            return null;
        }

        if (esquema.Propriedades.Count > 0)
        {
            var objeto = new JsonObject();
            foreach (var (nome, propriedade) in esquema.Propriedades)
            {
                objeto[nome] = Gerar(propriedade, profundidade + 1);
            }

            return objeto;
        }

        if (esquema.Itens is { } itens)
        {
            return new JsonArray(Gerar(itens, profundidade + 1));
        }

        if (esquema.ValorSugerido is { } sugerido)
        {
            return sugerido.DeepClone();
        }

        return (esquema.Tipo, esquema.Formato) switch
        {
            (_, "uuid") => UuidDeExemplo,
            (_, "date-time") => "2026-11-27T12:00:00Z",
            (_, "date") => "2026-11-27",
            ("integer", _) => 1,
            ("number", _) => 1.5,
            ("boolean", _) => true,
            ("object", _) => new JsonObject(),
            ("array", _) => new JsonArray(),
            _ => "exemplo",
        };
    }
}
