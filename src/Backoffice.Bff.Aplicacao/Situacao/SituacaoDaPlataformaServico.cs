using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Situacao;

namespace Backoffice.Bff.Aplicacao.Situacao;

/// <summary>A saúde dos módulos para a T00 (C-05, C-10, S-01).</summary>
public interface ISaudeDosModulos
{
    /// <summary>A saúde da coleta; nula com o Coletor fora do ar ou acima do tempo máximo (RN14).</summary>
    Task<SaudeDaColeta?> SaudeDaColeta(QuemPede quem, CancellationToken cancelamento);

    /// <summary>Se a administração do Simulador responde; nulo onde o Simulador não existe (RN40).</summary>
    Task<bool?> SimuladorResponde(QuemPede quem, CancellationToken cancelamento);
}

/// <summary>Monta a T00 consultando os módulos em paralelo (spec 003).</summary>
public sealed class SituacaoDaPlataformaServico(ISaudeDosModulos saude, TimeProvider relogio)
{
    /// <summary>Os módulos que ainda não informam a saúde: ficam cinza (sequência de specs, item 3).</summary>
    public static IReadOnlyList<string> ModulosSemSaude { get; } = ["mqd", "pcm"];

    public async Task<SituacaoDaPlataforma> Obter(QuemPede quem, CancellationToken cancelamento)
    {
        var coleta = saude.SaudeDaColeta(quem, cancelamento);
        var simulador = saude.SimuladorResponde(quem, cancelamento);
        await Task.WhenAll(coleta, simulador).ConfigureAwait(false);
        return MontadorDaSituacao.Montar(coleta.Result, simulador.Result, ModulosSemSaude, relogio.GetUtcNow());
    }
}
