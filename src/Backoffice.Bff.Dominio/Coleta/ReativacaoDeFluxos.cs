using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Coleta;

/// <summary>
/// A reativação de fluxos do Coletor (spec 006, T31, C-06, RN47): o pedido que a tela manda e o resultado por fluxo, nos
/// termos do contrato do BFF.
/// </summary>
public static class ReativacaoDeFluxos
{
    public const int MaximoDeFluxos = 500;

    /// <summary>O que pode estar errado no pedido, antes de chamar o Coletor. Lista vazia: pode mandar.</summary>
    public static IReadOnlyList<ErroDoValor> Conferir(IReadOnlyList<string?>? fluxoIds, string? motivo)
    {
        var erros = new List<ErroDoValor>();
        if (fluxoIds is not { Count: > 0 and <= MaximoDeFluxos } || fluxoIds.Any(string.IsNullOrWhiteSpace))
        {
            erros.Add(new("fluxoIds", $"Escolha de 1 a {MaximoDeFluxos} fluxos."));
        }

        if (ItemDoSimulador.ConferirMotivo(motivo) is { } frase)
        {
            erros.Add(new("motivo", frase));
        }

        return erros;
    }

    /// <summary>
    /// O resultado do Coletor nos termos da tela: "não estava parado" quando o fluxo não está em quarentena nem bloqueado;
    /// "autorização sem validade" quando o consentimento foi revogado ou não está autorizado.
    /// </summary>
    public static string Traduzir(string? resultadoDoColetor) => resultadoDoColetor switch
    {
        "reativado" => "reativado",
        "nao_reativavel" => "nao_estava_parado",
        "consentimento_revogado" or "consentimento_nao_autorizado" => "consentimento_sem_validade",
        "sem_resposta" => "sem_resposta",
        _ => "nao_encontrado",
    };
}
