using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Dominio;

namespace Backoffice.Bff.Aplicacao.Matriz;

/// <summary>
/// Corta da resposta todo campo cuja classe o perfil não vê e todo campo sem classe (RN03, FR-005).
/// Um campo folha liberado vai inteiro.
/// </summary>
public static class CortadorDeCampos
{
    /// <summary>Corta pelo esquema da operação, com as classes liberadas aos perfis (união, RN02).</summary>
    public static JsonNode? Cortar(JsonNode? valor, NoDeEsquema esquema, IEnumerable<Perfil> perfis)
    {
        ArgumentNullException.ThrowIfNull(esquema);
        return Cortar(valor, esquema, ClassesDeCampo.Liberadas(perfis));
    }

    private static JsonNode? Cortar(JsonNode? valor, NoDeEsquema esquema, IReadOnlySet<ClasseDeCampo> liberadas)
    {
        if (valor is null || esquema.EhFolha)
        {
            return valor?.DeepClone();
        }

        if (valor is JsonArray lista)
        {
            var itens = esquema.Itens ?? new NoDeEsquema();
            return new JsonArray([.. lista.Select(item => Cortar(item, itens, liberadas))]);
        }

        if (valor is not JsonObject objeto)
        {
            return valor.DeepClone();
        }

        var cortado = new JsonObject();
        foreach (var (nome, campo) in objeto)
        {
            if (esquema.Propriedades.TryGetValue(nome, out var propriedade)
                && propriedade.Classe is { } classe
                && liberadas.Contains(classe))
            {
                cortado[nome] = Cortar(campo, propriedade, liberadas);
            }
        }

        return cortado;
    }

    /// <summary>As classes de todos os campos presentes num valor, pelo esquema (usado nos testes de corte).</summary>
    public static IReadOnlySet<ClasseDeCampo> ClassesPresentes(JsonNode? valor, NoDeEsquema esquema)
    {
        ArgumentNullException.ThrowIfNull(esquema);
        var classes = new HashSet<ClasseDeCampo>();
        Juntar(valor, esquema, classes);
        return classes;
    }

    private static void Juntar(JsonNode? valor, NoDeEsquema esquema, HashSet<ClasseDeCampo> classes)
    {
        switch (valor)
        {
            case JsonArray lista when esquema.Itens is { } itens:
                foreach (var item in lista)
                {
                    Juntar(item, itens, classes);
                }

                break;
            case JsonObject objeto:
                foreach (var (nome, campo) in objeto)
                {
                    if (esquema.Propriedades.TryGetValue(nome, out var propriedade))
                    {
                        if (propriedade.Classe is { } classe)
                        {
                            classes.Add(classe);
                        }

                        Juntar(campo, propriedade, classes);
                    }
                }

                break;
        }
    }
}
