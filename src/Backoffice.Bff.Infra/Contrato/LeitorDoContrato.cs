using System.Globalization;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Backoffice.Bff.Infra.Contrato;

/// <summary>
/// Lê um contrato OpenAPI 3.1 em YAML e monta as operações com <c>x-perfis</c>, <c>x-sem-corte</c> e
/// o esquema da resposta de sucesso, com a classe do lado do <c>$ref</c> (research R1).
/// </summary>
public static class LeitorDoContrato
{
    private static readonly string[] Metodos = ["get", "put", "post", "delete", "patch"];

    /// <summary>O contrato do BFF, embutido no assembly.</summary>
    public static ContratoDoBff LerEmbutido() => Ler(TextoEmbutido());

    /// <summary>O texto de <c>openapi/bff.yaml</c> embutido, para o Swagger UI.</summary>
    public static string TextoEmbutido()
    {
        using var fluxo = typeof(LeitorDoContrato).Assembly.GetManifestResourceStream("bff.yaml")
            ?? throw new InvalidOperationException("O contrato bff.yaml não está embutido.");
        using var leitor = new StreamReader(fluxo);
        return leitor.ReadToEnd();
    }

    public static ContratoDoBff LerArquivo(string caminho) => Ler(File.ReadAllText(caminho));

    public static ContratoDoBff Ler(string yaml)
    {
        var raiz = ParaJson(yaml) as JsonObject
            ?? throw new InvalidOperationException("O contrato não é um objeto YAML.");
        var operacoes = new List<Operacao>();
        foreach (var (rota, item) in raiz["paths"] as JsonObject ?? [])
        {
            if (item is not JsonObject caminho)
            {
                continue;
            }

            foreach (var metodo in Metodos)
            {
                if (caminho[metodo] is JsonObject operacao)
                {
                    operacoes.Add(LerOperacao(raiz, rota, metodo, operacao));
                }
            }
        }

        return new ContratoDoBff(operacoes);
    }

    private static Operacao LerOperacao(JsonObject raiz, string rota, string metodo, JsonObject operacao)
    {
        var (status, conteudo) = RespostaDeSucesso(raiz, operacao);
        var esquema = conteudo?["schema"];
        return new Operacao
        {
            Metodo = metodo.ToUpperInvariant(),
            Rota = rota,
            OperationId = operacao["operationId"]?.GetValue<string>() ?? $"{metodo} {rota}",
            CodigosDePerfil = operacao["x-perfis"] is JsonArray perfis
                ? [.. perfis.Select(p => p?.ToString() ?? string.Empty)]
                : null,
            SemCorte = operacao["x-sem-corte"] is JsonValue semCorte && semCorte.TryGetValue<bool>(out var sim) && sim,
            StatusDeSucesso = status,
            Resposta = esquema is null ? null : new Resolvedor(raiz).Construir(esquema),
            ExemploDaResposta = Exemplo(conteudo),
        };
    }

    private static (int Status, JsonObject? Conteudo) RespostaDeSucesso(JsonObject raiz, JsonObject operacao)
    {
        var respostas = operacao["responses"] as JsonObject ?? [];
        foreach (var (codigo, resposta) in respostas.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            if (!codigo.StartsWith('2') || !int.TryParse(codigo, NumberStyles.None, CultureInfo.InvariantCulture, out var status))
            {
                continue;
            }

            var resolvida = Resolvedor.Seguir(raiz, resposta) as JsonObject;
            var conteudo = resolvida?["content"]?["application/json"] as JsonObject;
            return (status, conteudo);
        }

        return (200, null);
    }

    private static JsonNode? Exemplo(JsonObject? conteudo)
    {
        if (conteudo?["example"] is { } exemplo)
        {
            return exemplo.DeepClone();
        }

        return conteudo?["examples"] is JsonObject exemplos
            ? exemplos.Select(e => e.Value?["value"]).FirstOrDefault(v => v is not null)?.DeepClone()
            : null;
    }

    /// <summary>Converte o YAML em JSON, com os escalares simples lidos como booleano, número ou nulo.</summary>
    public static JsonNode? ParaJson(string yaml)
    {
        var fluxo = new YamlStream();
        fluxo.Load(new StringReader(yaml));
        return fluxo.Documents.Count == 0 ? null : Converter(fluxo.Documents[0].RootNode);
    }

    private static JsonNode? Converter(YamlNode no) => no switch
    {
        YamlMappingNode mapa => new JsonObject(mapa.Children.Select(par =>
            KeyValuePair.Create(((YamlScalarNode)par.Key).Value ?? string.Empty, Converter(par.Value)))),
        YamlSequenceNode lista => new JsonArray([.. lista.Children.Select(Converter)]),
        YamlScalarNode escalar => Escalar(escalar),
        _ => null,
    };

    private static JsonNode? Escalar(YamlScalarNode escalar)
    {
        var valor = escalar.Value ?? string.Empty;
        if (escalar.Style != ScalarStyle.Plain)
        {
            return valor;
        }

        if (valor is "" or "~" or "null")
        {
            return null;
        }

        if (valor is "true" or "false")
        {
            return valor == "true";
        }

        if (long.TryParse(valor, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var inteiro))
        {
            return inteiro;
        }

        return double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out var real)
            ? real
            : valor;
    }

    private sealed class Resolvedor(JsonObject raiz)
    {
        /// <summary>Segue um <c>$ref</c> local (<c>#/components/...</c>), se houver.</summary>
        public static JsonNode? Seguir(JsonObject raiz, JsonNode? no)
        {
            var atual = no;
            for (var passos = 0; passos < 10 && atual?["$ref"] is JsonValue referencia; passos++)
            {
                atual = Apontar(raiz, referencia.ToString());
            }

            return atual;
        }

        private static JsonNode? Apontar(JsonObject raiz, string referencia)
        {
            JsonNode? atual = raiz;
            foreach (var parte in referencia.TrimStart('#').Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                atual = atual?[parte.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)];
            }

            return atual;
        }

        public NoDeEsquema Construir(JsonNode? esquema) => Construir(esquema, []);

        private NoDeEsquema Construir(JsonNode? esquema, HashSet<string> caminho)
        {
            if (esquema is not JsonObject objeto)
            {
                return new NoDeEsquema();
            }

            var classeLocal = objeto["x-classe"]?.ToString();
            if (objeto["$ref"] is JsonValue referencia)
            {
                var alvo = referencia.ToString();
                if (!caminho.Add(alvo))
                {
                    return new NoDeEsquema { CodigoDaClasse = classeLocal };
                }

                var resolvido = Construir(Apontar(raiz, alvo), caminho);
                caminho.Remove(alvo);
                return new NoDeEsquema
                {
                    CodigoDaClasse = classeLocal ?? resolvido.CodigoDaClasse,
                    Propriedades = resolvido.Propriedades,
                    Itens = resolvido.Itens,
                    Tipo = resolvido.Tipo,
                    Formato = resolvido.Formato,
                    ValorSugerido = resolvido.ValorSugerido,
                };
            }

            var propriedades = new Dictionary<string, NoDeEsquema>(StringComparer.Ordinal);
            foreach (var (nome, propriedade) in objeto["properties"] as JsonObject ?? [])
            {
                propriedades[nome] = Construir(propriedade, caminho);
            }

            foreach (var combinacao in new[] { "allOf", "oneOf", "anyOf" })
            {
                foreach (var variante in objeto[combinacao] as JsonArray ?? [])
                {
                    foreach (var (nome, propriedade) in Construir(variante, caminho).Propriedades)
                    {
                        propriedades.TryAdd(nome, propriedade);
                    }
                }
            }

            return new NoDeEsquema
            {
                CodigoDaClasse = classeLocal,
                Propriedades = propriedades,
                Itens = objeto["items"] is JsonObject itens ? Construir(itens, caminho) : null,
                Tipo = Tipo(objeto["type"]),
                Formato = objeto["format"]?.ToString(),
                ValorSugerido = Sugerido(objeto),
            };
        }

        private static string? Tipo(JsonNode? tipo) => tipo switch
        {
            JsonArray tipos => tipos.Select(t => t?.ToString()).FirstOrDefault(t => t is not null and not "null"),
            JsonValue unico => unico.ToString(),
            _ => null,
        };

        private static JsonNode? Sugerido(JsonObject objeto)
        {
            if (objeto["enum"] is JsonArray { Count: > 0 } valores)
            {
                return valores[0]?.DeepClone();
            }

            if (objeto["const"] is { } constante)
            {
                return constante.DeepClone();
            }

            if (objeto["examples"] is JsonArray { Count: > 0 } exemplos)
            {
                return exemplos[0]?.DeepClone();
            }

            return objeto["example"]?.DeepClone();
        }
    }
}
