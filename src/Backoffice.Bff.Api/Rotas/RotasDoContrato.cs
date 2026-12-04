using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Opcoes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Menus;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Infra.Mongo;
using Microsoft.Extensions.Options;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>Resposta de <c>GET /v1/eu</c> (RN04).</summary>
internal sealed record RespostaEu(UsuarioEu Usuario, IReadOnlyList<string> Perfis, bool ModoLocal, IReadOnlyList<MenuLiberado> Menus);

internal sealed record UsuarioEu(string Id, string Nome);

/// <summary>
/// Expõe toda operação do contrato (FR-002, research R3). As que já têm manipulador respondem; as
/// demais, depois da matriz, respondem 501.
/// </summary>
internal static class RotasDoContrato
{
    private static readonly Dictionary<string, Func<HttpContext, Task<object>>> Implementadas = new(StringComparer.Ordinal)
    {
        ["obterEu"] = ObterEu,
        ["buscarCliente"] = RotasDaBusca.Buscar,
        ["obterBusca"] = RotasDaBusca.Reabrir,
        ["obterRegistrosDoFluxo"] = RotasDaBusca.Registros,
        ["obterSituacaoDaPlataforma"] = RotasDaColeta.Situacao,
        ["obterSaudeDoColetor"] = RotasDaColeta.SaudeDoColetor,
        ["listarFluxosComAtencao"] = RotasDaColeta.Fluxos,
        ["obterResumoDosFluxos"] = RotasDaColeta.ResumoDosFluxos,
        ["obterErrosDaColeta"] = RotasDaColeta.ErrosDaColeta,
        ["obterEvolucaoDosErros"] = RotasDaColeta.EvolucaoDosErros,
        ["obterUltimaFalhaDoFluxo"] = RotasDaColeta.UltimaFalhaDoFluxo,
        ["reativarFluxos"] = RotasDaReativacao.Reativar,
        ["listarBancosSimulados"] = RotasDaColeta.BancosSimulados,
        ["listarPerfisDoSimulador"] = RotasDaColeta.PerfisDoSimulador,
        ["listarCenariosDoSimulador"] = RotasDaColeta.CenariosDoSimulador,
        ["obterItemDeConfiguracao"] = RotasDaConfiguracao.Obter,
        ["alterarItemDeConfiguracao"] = RotasDaConfiguracao.Alterar,
        ["listarAuditoria"] = RotasDaConfiguracao.Auditoria,
        ["listarItensDeConfiguracao"] = RotasDaConfiguracao.Listar,
        ["criarItemDeConfiguracao"] = RotasDaConfiguracao.Criar,
        ["removerItemDeConfiguracao"] = RotasDaConfiguracao.Remover,
        ["saudeVivo"] = _ => Task.FromResult<object>(Results.Ok()),
        ["saudePronto"] = SaudePronto,
    };

    /// <summary>A massa, os consentimentos e as receptoras do Simulador (spec 007).</summary>
    private static readonly Dictionary<string, Func<HttpContext, Task<object>>> DoSimulador = new(RotasDoSimulador.Operacoes(), StringComparer.Ordinal);

    /// <summary>O menu MQD (spec 009).</summary>
    private static readonly Dictionary<string, Func<HttpContext, Task<object>>> DoMqd = RotasDoMqd.Operacoes();

    /// <summary>O desempenho das transmissoras do Validador PCM (spec 014, T27).</summary>
    private static readonly Dictionary<string, Func<HttpContext, Task<object>>> DoPcm = RotasDoPcm.Operacoes();

    public static void MapearContrato(this WebApplication app, ContratoDoBff contrato)
    {
        foreach (var operacao in contrato.Operacoes)
        {
            var manipulador = Implementadas.GetValueOrDefault(operacao.OperationId)
                ?? DoSimulador.GetValueOrDefault(operacao.OperationId)
                ?? DoMqd.GetValueOrDefault(operacao.OperationId)
                ?? DoPcm.GetValueOrDefault(operacao.OperationId)
                ?? (contexto => Task.FromResult<object>(Problemas.NaoImplementada(contexto)));
            app.MapMethods(operacao.Rota, [operacao.Metodo], (Delegate)((HttpContext contexto) => manipulador(contexto)))
                .WithMetadata(operacao)
                .WithName(operacao.OperationId)
                .AddEndpointFilter<FiltroDaMatriz>();
        }
    }

    private static Task<object> ObterEu(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        var menus = contexto.RequestServices.GetRequiredService<MontadorDeMenus>().Montar(usuario);
        var modoLocal = contexto.RequestServices.GetRequiredService<IOptions<OpcoesDoBff>>().Value.EhModoLocal;
        var resposta = new RespostaEu(
            new UsuarioEu(usuario.Id, usuario.Nome),
            [.. usuario.Perfis.Select(Perfis.Codigo)],
            modoLocal,
            menus);
        return Task.FromResult<object>(new RespostaDoBff(resposta));
    }

    private static async Task<object> SaudePronto(HttpContext contexto)
    {
        var mongo = contexto.RequestServices.GetRequiredService<SaudeDoMongo>();
        return await mongo.EstaPronto(contexto.RequestAborted).ConfigureAwait(false)
            ? Results.Ok()
            : Problemas.NaoPronto(contexto);
    }
}
