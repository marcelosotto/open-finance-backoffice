using System.Text.Json.Nodes;
using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Aplicacao.Busca;

/// <summary>Um pseudônimo e a versão da chave usada (RN13).</summary>
public sealed record PseudonimoDaBusca(string Hash, string Versao);

/// <summary>O que vai aos módulos: um critério só, sem valor em claro (PR05).</summary>
public sealed record CriterioParaOsModulos(
    IReadOnlyList<PseudonimoDaBusca> DocumentHashes,
    IReadOnlyList<PseudonimoDaBusca> AccountHashes,
    string? ConsentId,
    string? FapiInteractionId);

/// <summary>Quem pede aos módulos, para <c>X-Usuario</c>, <c>X-Perfil</c> e <c>X-Correlation-Id</c> (T-03).</summary>
public sealed record QuemPede(string Usuario, string Perfil, string? CorrelationId);

/// <summary>Resposta de um módulo: os itens, ou nulo quando o módulo ficou sem informação (RN14).</summary>
public sealed record RespostaDoModulo<T>(IReadOnlyList<T>? Itens)
{
    public bool TemInformacao => Itens is not null;
}

/// <summary>Atalho para a resposta de um módulo sem informação.</summary>
public static class RespostaDoModulo
{
    public static RespostaDoModulo<T> SemInformacao<T>() => new((IReadOnlyList<T>?)null);
}

/// <summary>HMAC pelo componente de pseudônimo do Coletor (ADR-005).</summary>
public interface IPseudonimizador
{
    IReadOnlyList<PseudonimoDaBusca> Documento(string documento);

    IReadOnlyList<PseudonimoDaBusca> Conta(string compeCode, string agencia, string numero, string digito);
}

/// <summary>As APIs dos módulos usadas pela busca (C-04, P-02, P-08, M-03).</summary>
public interface IModulosDaBusca
{
    Task<RespostaDoModulo<ConsentimentoDoColetor>> Consentimentos(CriterioParaOsModulos criterio, QuemPede quem, CancellationToken cancelamento);

    Task<RespostaDoModulo<ChamadaMedida>> Chamadas(CriterioParaOsModulos criterio, DateTimeOffset de, DateTimeOffset ate, QuemPede quem, CancellationToken cancelamento);

    Task<RespostaDoModulo<ValidacaoDoMqd>> Validacoes(CriterioParaOsModulos criterio, DateTimeOffset de, DateTimeOffset ate, QuemPede quem, CancellationToken cancelamento);

    /// <summary>Os nomes do cadastro de participantes (RN26); vazio se o PCM não responder.</summary>
    Task<IReadOnlyDictionary<string, string>> NomesDosBancos(QuemPede quem, CancellationToken cancelamento);

    /// <summary>Os registros guardados da última coleta de um fluxo (<c>GET /api/v1/fluxos/registros</c> do Coletor, ADR-013).</summary>
    Task<RespostaDosRegistros> Registros(string fluxoId, int limite, QuemPede quem, CancellationToken cancelamento);
}

/// <summary>Um registro guardado, como veio do banco, com a página da coleta em que veio.</summary>
public sealed record RegistroGuardado(int Pagina, JsonNode? Registro);

/// <summary>Os registros da última coleta de um fluxo, como o Coletor devolve.</summary>
public sealed record RegistrosDoColetor(
    string? ResourceId,
    string? Fluxo,
    DateTimeOffset? ColetadoEm,
    int Total,
    IReadOnlyList<RegistroGuardado> Registros);

/// <summary>O que o Coletor respondeu ao pedido dos registros de um fluxo.</summary>
public abstract record RespostaDosRegistros
{
    public sealed record Prontos(RegistrosDoColetor Registros) : RespostaDosRegistros;

    /// <summary>404: o fluxo não existe no Coletor.</summary>
    public sealed record FluxoInexistente : RespostaDosRegistros;

    /// <summary>503: a base de transações está desligada neste ambiente (RN47 do Coletor).</summary>
    public sealed record BaseDesligada : RespostaDosRegistros;

    /// <summary>Fora do ar, demorou, corpo inválido ou outro erro.</summary>
    public sealed record Indisponivel : RespostaDosRegistros;
}

/// <summary>A busca registrada por 24 horas (RN15).</summary>
public sealed record BuscaRegistrada(
    string BuscaId,
    string Usuario,
    TipoDeCriterio Tipo,
    string CriterioMascarado,
    IReadOnlyList<PseudonimoDaBusca> DocumentHashes,
    IReadOnlyList<PseudonimoDaBusca> AccountHashes,
    string? ConsentId,
    string? FapiInteractionId,
    int PeriodoDias,
    DateTimeOffset CriadaEm,
    DateTimeOffset ExpiraEm);

/// <summary>
/// Registro de acesso só de inserção (RN16). <see cref="Acesso"/> diz o que foi visto: <c>busca</c>, o resultado, ou
/// <c>registros</c>, o payload da última coleta de um fluxo (ADR-013), com o <see cref="FluxoId"/>.
/// </summary>
public sealed record RegistroDeAcesso(
    string Usuario,
    string Perfil,
    TipoDeCriterio Tipo,
    IReadOnlyList<PseudonimoDaBusca> Pseudonimos,
    string BuscaId,
    int Resultados,
    DateTimeOffset Em,
    string Acesso = RegistroDeAcesso.DaBusca,
    string? FluxoId = null)
{
    public const string DaBusca = "busca";
    public const string DosRegistros = "registros";
}

public interface IRepositorioDaBusca
{
    Task Guardar(BuscaRegistrada busca, CancellationToken cancelamento);

    Task<BuscaRegistrada?> Ler(string buscaId, CancellationToken cancelamento);

    Task RegistrarAcesso(RegistroDeAcesso acesso, CancellationToken cancelamento);

    /// <summary>Quantas buscas o usuário fez desde <paramref name="desde"/> e quando a mais antiga delas foi feita.</summary>
    Task<(int Quantidade, DateTimeOffset? MaisAntiga)> BuscasDesde(string usuario, DateTimeOffset desde, CancellationToken cancelamento);

    Task ContarBusca(string usuario, DateTimeOffset em, DateTimeOffset expiraEm, CancellationToken cancelamento);
}

/// <summary>Opções da busca (RN11, RN14, RN17, RN20).</summary>
public sealed class OpcoesDaBusca
{
    public int LimiteDeBuscas { get; set; } = 30;

    public int JanelaDoLimiteMinutos { get; set; } = 10;

    public int DuracaoDaBuscaHoras { get; set; } = 24;

    public LimitesDoSemaforo Semaforo { get; set; } = LimitesDoSemaforo.Padrao;
}
