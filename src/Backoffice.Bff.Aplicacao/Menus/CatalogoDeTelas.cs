using Backoffice.Bff.Dominio;

namespace Backoffice.Bff.Aplicacao.Menus;

/// <summary>Uma tela do portal e as operações do contrato que dão cada ação a ela.</summary>
public sealed record Tela(string Codigo, string Nome, string Menu, IReadOnlyDictionary<Acao, string[]> Acoes);

/// <summary>Um menu do portal (RN50).</summary>
public sealed record DefinicaoDeMenu(string Codigo, string Nome);

/// <summary>
/// As telas e menus da <see href="../../../docs/01-requisitos/matriz-de-permissoes.md">matriz</see>.
/// A permissão de cada ação não fica aqui: sai do <c>x-perfis</c> das operações (research R5).
/// </summary>
public static class CatalogoDeTelas
{
    public const string MenuSimulador = "simulador";

    /// <summary>Os seis menus, na ordem de RN50.</summary>
    public static IReadOnlyList<DefinicaoDeMenu> Menus { get; } =
    [
        new("atendimento", "Atendimento"),
        new("mqd", "MQD"),
        new("pcm", "PCM"),
        new("coletor", "Coletor"),
        new(MenuSimulador, "Simulador"),
        new("configuracao", "Configuração"),
    ];

    private const string ObterItem = "obterItemDeConfiguracao";
    private const string AlterarItem = "alterarItemDeConfiguracao";

    /// <summary>Todas as telas. T05 a T09 ficam no menu Atendimento (clarificação da spec 001).</summary>
    public static IReadOnlyList<Tela> Telas { get; } =
    [
        T("T01", "Busca do cliente", "atendimento", fazer: ["buscarCliente"]),
        T("T02", "Resultado do cliente", "atendimento", ver: ["obterBusca", "obterRegistrosDoFluxo"]),
        T("T03", "Escalar para Engenharia", "atendimento", fazer: ["escalarParaEngenharia"]),
        T("T05", "Caso", "atendimento", ver: ["obterCaso"]),
        T("T06", "Chamadas da busca", "atendimento", ver: ["listarChamadasDaBusca"]),
        T("T07", "Detalhe da chamada", "atendimento", ver: ["obterDetalheDaChamada"]),
        T("T08", "Corpo mascarado", "atendimento", ver: ["obterCorpoMascarado"]),
        T("T09", "Corpo bruto", "atendimento", fazer: ["registrarAcessoAoCorpoBruto", "obterCorpoBruto"]),

        T("T10", "Prévia do IQD", "mqd", ver: ["obterPreviaIqd", "obterSaudeDoMqd"]),
        T("T11", "Conformidade por endpoint", "mqd", ver: ["obterConformidade"]),
        T("T12", "Outras instituições", "mqd", ver: ["listarQualidadeDasInstituicoes"]),
        T("T13", "Erros", "mqd", ver: ["listarErrosMqd", "obterErroMqd"]),
        T("T14", "Alertas", "mqd", ver: ["listarAlertasMqd"], fazer: ["reconhecerAlertaMqd"]),
        T("T15", "Retorno oficial", "mqd", fazer: ["registrarRetornoOficial"]),
        T("T16", "Reprocessar", "mqd", fazer: ["pedirReprocessamentoMqd", "obterReprocessamentoMqd"]),
        T("T17", "Configuração do MQD", "mqd", ver: [ObterItem], alterar: [AlterarItem]),

        T("T20", "Visão geral", "pcm", ver: ["listarIndicadoresPcm"]),
        T("T21", "Prazo de hoje", "pcm", ver: ["obterPrazoDeHoje"]),
        T("T22", "Ocorrências", "pcm", ver: ["listarOcorrencias", "obterOcorrencia"], fazer: ["mudarEstadoDaOcorrencia"]),
        T("T23", "Investigar chamada", "pcm", ver: ["obterDetalheDaChamada"]),
        T("T24", "Contrapartes", "pcm", ver: ["listarContrapartes"]),
        T("T25", "Regras e metas do PCM", "pcm", ver: [ObterItem], alterar: [AlterarItem]),
        T("T27", "Desempenho das transmissoras", "pcm",
            ver:
            [
                "listarDesempenhoDasTransmissoras", "listarDesempenhoDosEndpoints", "listarDesempenhoDosDias",
                "listarDesempenhoDasHoras", "listarErrosDoDesempenho", "listarEvidenciasDoDesempenho",
            ]),
        T("T26", "Reprocessar", "pcm", fazer: ["listarReprocessamentosPcm", "pedirReprocessamentoPcm", "obterReprocessamentoPcm"]),

        // O zoom dos erros fica dentro da T30 (spec 013, decisão do usuário em 03/12/2026): os níveis 1 e 2 são
        // obterErrosDaColeta e obterEvolucaoDosErros; os níveis 3 e 4 (listarFluxosComAtencao e obterUltimaFalhaDoFluxo)
        // seguem só para quem vê a T34, hoje a Engenharia.
        T("T30", "Saúde", "coletor", ver: ["obterSaudeDoColetor", "obterResumoDosFluxos", "obterErrosDaColeta", "obterEvolucaoDosErros"]),
        T("T31", "Fluxos com atenção", "coletor", ver: ["listarFluxosComAtencao"], fazer: ["reativarFluxos"]),
        // A T34 também lê o resumo (obterResumoDosFluxos), mas a tela vale pela lista, que é da Engenharia, como na T31.
        T("T34", "Agenda da coleta", "coletor", ver: ["listarFluxosComAtencao"]),
        T("T32", "Configuração do Coletor", "coletor", ver: ["listarItensDeConfiguracao", ObterItem], alterar: [AlterarItem]),
        T("T33", "Instituições e endpoints", "coletor", ver: ["listarItensDeConfiguracao", ObterItem], alterar: ["criarItemDeConfiguracao", AlterarItem]),

        T("T40", "Bancos simulados", MenuSimulador, ver: ["listarBancosSimulados"],
            alterar: ["criarItemDeConfiguracao", AlterarItem, "removerItemDeConfiguracao"]),
        T("T43", "Massa de dados", MenuSimulador,
            ver: ["obterMassaDoSimulador", "consultarClientesDoSimulador", "listarLotesDoSimulador", "obterHistoricoDaMassa"],
            alterar:
            [
                "criarClienteDoSimulador", "adicionarProdutoAoClienteDoSimulador", "criarLoteDoSimulador",
                "cancelarLoteDoSimulador", "ajustarMassaDoSimulador", "limparMassaDoSimulador",
                "definirMundoVirtualDoSimulador", "salvarDistribuicaoDoSimulador", "apagarDistribuicaoDoSimulador",
            ]),
        T("T42", "Cenários e anomalias", MenuSimulador, ver: ["listarCenariosDoSimulador"], alterar: [AlterarItem]),
        T("T41", "Perfis", MenuSimulador, ver: ["listarPerfisDoSimulador"], alterar: [AlterarItem]),
        T("T44", "Consentimentos do Simulador", MenuSimulador,
            ver: ["obterOpcoesDeConsentimento", "obterConsentimentoDoSimulador"],
            alterar:
            [
                "criarConsentimentoDoSimulador", "aprovarAlcadaNoSimulador", "recusarAlcadaNoSimulador",
                "revogarConsentimentoDoSimulador", "mudarEstadoDoRecursoNoSimulador",
            ]),
        T("T45", "Receptoras do Simulador", MenuSimulador,
            ver: ["listarReceptorasDoSimulador", "obterReceptoraDoSimulador"], alterar: ["criarReceptoraDoSimulador"]),

        T("T50", "Destinos de alerta", "configuracao", ver: [ObterItem], alterar: [AlterarItem]),
        T("T51", "Semáforo do cliente", "configuracao", ver: [ObterItem], alterar: [AlterarItem]),
        T("T53", "Auditoria", "configuracao", ver: ["listarAuditoria"]),
    ];

    private static Tela T(string codigo, string nome, string menu, string[]? ver = null, string[]? fazer = null, string[]? alterar = null)
    {
        var acoes = new Dictionary<Acao, string[]>();
        if (ver is not null)
        {
            acoes[Acao.Ver] = ver;
        }

        if (fazer is not null)
        {
            acoes[Acao.Fazer] = fazer;
        }

        if (alterar is not null)
        {
            acoes[Acao.Alterar] = alterar;
        }

        return new Tela(codigo, nome, menu, acoes);
    }
}
