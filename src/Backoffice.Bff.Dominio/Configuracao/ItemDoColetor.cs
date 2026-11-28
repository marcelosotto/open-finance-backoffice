using System.Text.Json.Nodes;

namespace Backoffice.Bff.Dominio.Configuracao;

/// <summary>Um campo do valor que fere uma regra (RN38): o caminho do campo e a frase.</summary>
public sealed record ErroDoValor(string Campo, string Mensagem);

/// <summary>
/// Os itens do Coletor (spec 005, T32 e T33): as seções da configuração, <c>coletor.{secao}</c>, e as transmissoras,
/// <c>coletor.transmissoras.{organisationId}</c>. O BFF confere cedo os limites da tela (RN38); quem decide é o
/// Coletor, que devolve 422 com a regra dele.
/// </summary>
public static class ItemDoColetor
{
    public const string Prefixo = "coletor.";
    public const string Colecao = "coletor.transmissoras";
    public const string PrefixoDaTransmissora = Colecao + ".";

    /// <summary>As seções da configuração do Coletor (C-07), com o nome que a tela mostra, na ordem da T32.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Secoes { get; } =
    [
        new("cota", "Cota da coleta"),
        new("filtro-mqd", "Filtro do MQD na biblioteca"),
        new("fluxos", "Fluxos da coleta"),
        new("semaforo", "Semáforo do Coletor"),
        new("coleta", "Coleta"),
        new("destinos-de-alerta", "Destinos de alerta"),
    ];

    /// <summary>A seção na chave <c>coletor.{secao}</c>, ou nula se a chave não for de seção do Coletor.</summary>
    public static string? Secao(string? chave) =>
        chave is not null && chave.StartsWith(Prefixo, StringComparison.Ordinal)
            && Secoes.Any(s => s.Key == chave[Prefixo.Length..])
            ? chave[Prefixo.Length..]
            : null;

    /// <summary>O nome da seção na tela.</summary>
    public static string NomeDaSecao(string secao) => Secoes.First(s => s.Key == secao).Value;

    /// <summary>O <c>organisationId</c> na chave <c>coletor.transmissoras.{organisationId}</c>, ou nulo.</summary>
    public static string? Transmissora(string? chave) =>
        chave is not null && chave.StartsWith(PrefixoDaTransmissora, StringComparison.Ordinal)
            && Guid.TryParseExact(chave[PrefixoDaTransmissora.Length..], "D", out _)
            ? chave[PrefixoDaTransmissora.Length..].ToLowerInvariant()
            : null;

    /// <summary>Os limites da tela para o valor novo de uma seção (T32). Lista vazia: pode mandar ao Coletor.</summary>
    public static IReadOnlyList<ErroDoValor> Conferir(string secao, JsonObject valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var erros = new List<ErroDoValor>();
        switch (secao)
        {
            case "cota":
                var teto = Faixa(valor, "tetoDaColetaPct", 1, 100, erros);
                var parada = Faixa(valor, "paradaPeloTotalPct", 1, 100, erros);
                if (teto is not null && parada is not null && teto >= parada)
                {
                    erros.Add(new("tetoDaColetaPct", "O teto da coleta precisa ser menor que a parada pelo total."));
                }

                break;
            case "semaforo":
                var amarelo = Faixa(valor, "amareloAtrasoMinutos", 1, 1440, erros);
                var vermelho = Faixa(valor, "vermelhoAtrasoMinutos", 1, 1440, erros);
                Faixa(valor, "amareloTaxaDeErroPct", 0, 100, erros);
                if (amarelo is not null && vermelho is not null && amarelo >= vermelho)
                {
                    erros.Add(new("amareloAtrasoMinutos", "O atraso do amarelo precisa ser menor que o do vermelho."));
                }

                break;
            case "coleta":
                Faixa(valor, "timeoutSegundos", 1, 15, erros);
                Faixa(valor, "leaseSegundos", 1, 3600, erros);
                Faixa(valor, "tetoPorClaim", 1, 10_000, erros);
                if (Faixa(valor, "fracaoDoTpm", 0, 1, erros) is 0.0)
                {
                    erros.Add(new("fracaoDoTpm", "A fração do TPM precisa ser maior que zero."));
                }

                break;
            case "filtro-mqd":
                var de = Faixa(valor, "statusDe", 100, 599, erros);
                var ate = Faixa(valor, "statusAte", 100, 599, erros);
                if (de is not null && ate is not null && de > ate)
                {
                    erros.Add(new("statusDe", "O status inicial não pode passar do final."));
                }

                if (valor["metodos"] is not JsonArray { Count: > 0 })
                {
                    erros.Add(new("metodos", "Marque ao menos um método."));
                }

                break;
            case "fluxos":
                if (valor["ligados"] is not JsonArray { Count: > 0 })
                {
                    erros.Add(new("ligados", "Marque ao menos um fluxo da coleta."));
                }

                break;
        }

        return erros;
    }

    /// <summary>Os campos de uma transmissora (T33): o <c>organisationId</c> só na criação e o nome.</summary>
    public static IReadOnlyList<ErroDoValor> ConferirTransmissora(JsonObject valor, bool nova)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var erros = new List<ErroDoValor>();
        if (nova && !(Texto(valor, "organisationId") is { } id && Guid.TryParseExact(id, "D", out _)))
        {
            erros.Add(new("organisationId", "Informe o organisationId do Diretório, com 36 caracteres."));
        }

        if ((nova || valor.ContainsKey("nome")) && Texto(valor, "nome")?.Trim() is not { Length: > 0 and <= 120 })
        {
            erros.Add(new("nome", "Informe o nome da instituição, com até 120 caracteres."));
        }

        if (valor.ContainsKey("ativa") && !(valor["ativa"] is JsonValue ativa && ativa.TryGetValue<bool>(out _)))
        {
            erros.Add(new("ativa", "A situação é ativa ou inativa."));
        }

        return erros;
    }

    private static string? Texto(JsonObject valor, string campo) =>
        valor[campo] is JsonValue v && v.TryGetValue<string>(out var texto) ? texto : null;

    /// <summary>O número do campo, se veio; fora da faixa ou sem ser número, anota o erro e devolve nulo.</summary>
    private static double? Faixa(JsonObject valor, string campo, double minimo, double maximo, List<ErroDoValor> erros)
    {
        if (!valor.ContainsKey(campo))
        {
            return null;
        }

        if (valor[campo] is JsonValue v && v.TryGetValue<double>(out var numero) && numero >= minimo && numero <= maximo)
        {
            return numero;
        }

        erros.Add(new(campo, $"Use um número de {minimo:0.##} a {maximo:0.##}."));
        return null;
    }
}
