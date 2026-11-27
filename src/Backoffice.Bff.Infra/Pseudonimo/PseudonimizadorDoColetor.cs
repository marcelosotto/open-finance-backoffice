using Backoffice.Bff.Aplicacao.Busca;
using OpenFinance.Coletor.Pseudonimo.Dominio;

namespace Backoffice.Bff.Infra.Pseudonimo;

/// <summary>Uma versão da chave na configuração (<c>Bff:Pseudonimo:Versoes</c>), como no Coletor.</summary>
public sealed class VersaoConfigurada
{
    public string Versao { get; set; } = string.Empty;

    /// <summary><c>ativa</c> ou <c>so-busca</c>.</summary>
    public string Estado { get; set; } = "ativa";

    /// <summary>A chave em Base64. Nunca vai para log.</summary>
    public string Chave { get; set; } = string.Empty;

    public override string ToString() => $"VersaoConfigurada {{ Versao = {Versao}, Estado = {Estado} }}";
}

/// <summary>
/// O HMAC pelo componente de pseudônimo do Coletor (ADR-005, C-02): mesma normalização e mesma função da
/// biblioteca de captura, com todas as versões válidas da chave (RN13).
/// </summary>
public sealed class PseudonimizadorDoColetor : IPseudonimizador
{
    private readonly VersoesDaChave _versoes;
    private readonly IReadOnlyList<Pseudonimizador> _porVersao;

    public PseudonimizadorDoColetor(IEnumerable<VersaoConfigurada> versoes)
    {
        ArgumentNullException.ThrowIfNull(versoes);
        var entradas = versoes.Select(v => (v.Versao, v.Estado, v.Chave)).ToList();
        _versoes = VersoesDaChave.De(entradas);
        // A conta só tem a versão ativa no componente: um pseudonimizador por versão, cada uma como ativa.
        _porVersao = [.. entradas.Select(e => new Pseudonimizador(VersoesDaChave.De([(e.Versao, "ativa", e.Chave)])))];
    }

    public IReadOnlyList<PseudonimoDaBusca> Documento(string documento) =>
        [.. new Pseudonimizador(_versoes).DocumentoEmTodasAsVersoes(documento).Select(p => new PseudonimoDaBusca(p.Hash, p.Versao))];

    public IReadOnlyList<PseudonimoDaBusca> Conta(string compeCode, string agencia, string numero, string digito) =>
        [.. _porVersao
            .Select(p => p.Conta(compeCode, agencia, numero, digito))
            .OfType<OpenFinance.Coletor.Pseudonimo.Dominio.Pseudonimo>()
            .Select(p => new PseudonimoDaBusca(p.Hash, p.Versao))];
}

/// <summary>Sem chave configurada (Q19): a busca por documento e conta não pode ser feita.</summary>
public sealed class PseudonimizadorIndisponivel : IPseudonimizador
{
    public IReadOnlyList<PseudonimoDaBusca> Documento(string documento) => throw Indisponivel();

    public IReadOnlyList<PseudonimoDaBusca> Conta(string compeCode, string agencia, string numero, string digito) => throw Indisponivel();

    private static InvalidOperationException Indisponivel() =>
        new("Sem versões da chave do HMAC em Bff:Pseudonimo:Versoes (Q19): a busca por documento e conta não está disponível.");
}
