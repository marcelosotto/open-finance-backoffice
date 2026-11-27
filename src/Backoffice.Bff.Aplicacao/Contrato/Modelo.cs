using System.Text.Json.Nodes;
using Backoffice.Bff.Dominio;

namespace Backoffice.Bff.Aplicacao.Contrato;

/// <summary>
/// Esquema de um valor da resposta, já com os <c>$ref</c> resolvidos. A classe do lado do <c>$ref</c>
/// vale para o campo (research R1).
/// </summary>
public sealed class NoDeEsquema
{
    private static readonly Dictionary<string, NoDeEsquema> SemPropriedades = [];

    /// <summary>O valor cru de <c>x-classe</c>, para o teste de contrato.</summary>
    public string? CodigoDaClasse { get; init; }

    /// <summary>A classe lida, ou nula se ausente ou inválida.</summary>
    public ClasseDeCampo? Classe =>
        ClassesDeCampo.TentarLer(CodigoDaClasse, out var classe) ? classe : null;

    public IReadOnlyDictionary<string, NoDeEsquema> Propriedades { get; init; } = SemPropriedades;

    public NoDeEsquema? Itens { get; init; }

    /// <summary>O primeiro tipo diferente de <c>null</c>.</summary>
    public string? Tipo { get; init; }

    public string? Formato { get; init; }

    /// <summary>O primeiro valor de <c>enum</c>, <c>const</c> ou <c>examples</c>, se houver.</summary>
    public JsonNode? ValorSugerido { get; init; }

    /// <summary>Verdadeiro quando o esquema não descreve partes: o valor vai inteiro com a classe do campo.</summary>
    public bool EhFolha => Propriedades.Count == 0 && Itens is null;
}

/// <summary>Uma operação do contrato, com a matriz dela (ADR-003, ADR-004).</summary>
public sealed record Operacao
{
    public required string Metodo { get; init; }

    public required string Rota { get; init; }

    public required string OperationId { get; init; }

    /// <summary>Os valores crus de <c>x-perfis</c>; nulo quando a extensão falta.</summary>
    public IReadOnlyList<string>? CodigosDePerfil { get; init; }

    /// <summary>Os perfis reconhecidos de <c>x-perfis</c>.</summary>
    public IReadOnlySet<Perfil> Perfis => Dominio.Perfis.Ler(CodigosDePerfil ?? []);

    /// <summary><c>x-perfis: []</c>: rota da infraestrutura, sem identidade.</summary>
    public bool Publica => CodigosDePerfil is { Count: 0 };

    /// <summary><c>x-sem-corte: true</c>.</summary>
    public bool SemCorte { get; init; }

    /// <summary>O primeiro status 2xx declarado.</summary>
    public int StatusDeSucesso { get; init; } = 200;

    /// <summary>O esquema JSON da resposta de sucesso, se houver.</summary>
    public NoDeEsquema? Resposta { get; init; }

    /// <summary>O <c>example</c> da resposta de sucesso, se o contrato trouxer.</summary>
    public JsonNode? ExemploDaResposta { get; init; }
}

/// <summary>O contrato lido.</summary>
public sealed class ContratoDoBff
{
    public ContratoDoBff(IReadOnlyList<Operacao> operacoes)
    {
        ArgumentNullException.ThrowIfNull(operacoes);
        Operacoes = operacoes;
        PorOperationId = operacoes.ToDictionary(o => o.OperationId, StringComparer.Ordinal);
    }

    public IReadOnlyList<Operacao> Operacoes { get; }

    public IReadOnlyDictionary<string, Operacao> PorOperationId { get; }
}
