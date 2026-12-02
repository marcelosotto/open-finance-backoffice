using System.Globalization;

namespace Backoffice.Bff.Dominio.Busca;

/// <summary>Cor do semáforo do cliente, da melhor para a pior; cinza é "sem informação" (RN19).</summary>
public enum Cor
{
    Cinza,
    Verde,
    Amarelo,
    Vermelho,
}

/// <summary>Os nomes de produto da tela (tabela de produtos das regras de negócio).</summary>
public static class Produtos
{
    public const string Autorizacao = "Autorização de compartilhamento";
    public const string Conta = "Conta";

    private static readonly Dictionary<string, string> PorFamilia = new(StringComparer.Ordinal)
    {
        ["accounts"] = Conta,
        ["credit-cards-accounts"] = "Cartão de crédito",
        ["loans"] = "Empréstimo",
        ["financings"] = "Financiamento",
        ["invoice-financings"] = "Antecipação de recebíveis",
        ["unarranged-accounts-overdraft"] = "Cheque especial",
        ["bank-fixed-incomes"] = "Investimentos",
        ["credit-fixed-incomes"] = "Investimentos",
        ["variable-incomes"] = "Investimentos",
        ["treasure-titles"] = "Investimentos",
        ["funds"] = "Investimentos",
        ["exchanges"] = "Câmbio",
        ["customers"] = "Dados cadastrais",
        ["consents"] = Autorizacao,
        ["resources"] = Autorizacao,
    };

    // Tipo do recurso na API de recursos (F02) para a família.
    private static readonly Dictionary<string, string> FamiliaPorTipoDeRecurso = new(StringComparer.Ordinal)
    {
        ["ACCOUNT"] = "accounts",
        ["CREDIT_CARD_ACCOUNT"] = "credit-cards-accounts",
        ["LOAN"] = "loans",
        ["FINANCING"] = "financings",
        ["INVOICE_FINANCING"] = "invoice-financings",
        ["UNARRANGED_ACCOUNT_OVERDRAFT"] = "unarranged-accounts-overdraft",
        ["BANK_FIXED_INCOME"] = "bank-fixed-incomes",
        ["CREDIT_FIXED_INCOME"] = "credit-fixed-incomes",
        ["VARIABLE_INCOME"] = "variable-incomes",
        ["TREASURE_TITLE"] = "treasure-titles",
        ["FUND"] = "funds",
        ["EXCHANGE"] = "exchanges",
    };

    /// <summary>O nome do produto, ou nulo para família que não aparece ao Atendimento (token, DCR, desconhecida).</summary>
    public static string? DaFamilia(string? familia) =>
        familia is not null && PorFamilia.TryGetValue(familia, out var nome) ? nome : null;

    // As famílias com o nome da API de operação do Coletor (Familias, no repositório dele) para o nome oficial. O fluxo
    // "recursos" fica de fora: ele lê a API de Recursos e não é um produto da tela.
    private static readonly Dictionary<string, string> FamiliaOficialDoFluxo = new(StringComparer.Ordinal)
    {
        ["contas"] = "accounts",
        ["cartao"] = "credit-cards-accounts",
        ["emprestimo"] = "loans",
        ["financiamento"] = "financings",
        ["adiantamento_a_depositantes"] = "unarranged-accounts-overdraft",
        ["direitos_creditorios"] = "invoice-financings",
        ["cambio"] = "exchanges",
        ["renda_fixa_bancaria"] = "bank-fixed-incomes",
        ["renda_fixa_credito"] = "credit-fixed-incomes",
        ["renda_variavel"] = "variable-incomes",
        ["tesouro_direto"] = "treasure-titles",
        ["fundos"] = "funds",
    };

    /// <summary>O nome oficial da família de um fluxo do Coletor; um nome que já é oficial, ou desconhecido, fica como veio.</summary>
    public static string? FamiliaDoFluxo(string? familia) =>
        familia is not null && FamiliaOficialDoFluxo.TryGetValue(familia, out var oficial) ? oficial : familia;

    /// <summary>A família de um tipo de recurso, ou nula.</summary>
    public static string? FamiliaDoRecurso(string? tipo) =>
        tipo is not null && FamiliaPorTipoDeRecurso.TryGetValue(tipo, out var familia) ? familia : null;
}

/// <summary>O <c>{quando}</c> das frases, no horário de Brasília (RN24).</summary>
public static class Quando
{
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    /// <summary>O dia de Brasília de um instante.</summary>
    public static DateOnly Dia(DateTimeOffset instante) => DateOnly.FromDateTime(instante.ToOffset(Brasilia).DateTime);

    /// <summary>"Hoje às 10:15", "Ontem às 10:15", "Amanhã às 06:05" ou "20/11 às 14:02".</summary>
    public static string ComHora(DateTimeOffset instante, DateTimeOffset agora) =>
        $"{NomeDoDia(instante, agora, "{0:dd/MM}")} às {instante.ToOffset(Brasilia).ToString("HH:mm", CultureInfo.InvariantCulture)}";

    /// <summary>"Hoje", "Ontem" ou "Em 20/11", para os fatos agrupados no dia.</summary>
    public static string DoDia(DateTimeOffset instante, DateTimeOffset agora) =>
        NomeDoDia(instante, agora, "Em {0:dd/MM}");

    private static string NomeDoDia(DateTimeOffset instante, DateTimeOffset agora, string formato)
    {
        var dia = Dia(instante);
        var hoje = Dia(agora);
        if (dia == hoje)
        {
            return "Hoje";
        }

        if (dia == hoje.AddDays(-1))
        {
            return "Ontem";
        }

        // Só a próxima tentativa da coleta cai no futuro.
        return dia == hoje.AddDays(1)
            ? "Amanhã"
            : string.Format(CultureInfo.InvariantCulture, formato, dia.ToDateTime(TimeOnly.MinValue));
    }
}

/// <summary>Uma frase do catálogo (ADR-008).</summary>
public sealed record ModeloDeFrase(string Codigo, Cor? Cor, string Texto);

/// <summary>O catálogo de frases, versão <c>2026.12-rascunho</c> (docs/08-telas/catalogo-de-frases.md).</summary>
public static class CatalogoDeFrases
{
    public const string Versao = "2026.12-rascunho";

    private static readonly Dictionary<string, ModeloDeFrase> Frases = new ModeloDeFrase[]
    {
        new("FR-01", Cor.Amarelo, "{quando}, o pedido de compartilhamento com o {banco} foi criado e ainda espera a confirmação do cliente no {banco}."),
        new("FR-02", Cor.Verde, "{quando}, o cliente autorizou o compartilhamento dos dados de {produto} do {banco}."),
        new("FR-03", Cor.Vermelho, "{quando}, o cliente cancelou a autorização de compartilhamento dos dados com o {banco}."),
        new("FR-04", Cor.Vermelho, "{quando}, o cliente não confirmou o compartilhamento no {banco}."),
        new("FR-05", Cor.Vermelho, "{quando}, o pedido de compartilhamento com o {banco} venceu antes de ser confirmado."),
        new("FR-06", Cor.Vermelho, "{quando}, a autorização de compartilhamento com o {banco} chegou ao fim do prazo escolhido pelo cliente."),
        new("FR-07", Cor.Vermelho, "{quando}, a autorização com o {banco} foi encerrada por {quem}, por um motivo técnico ou de segurança."),
        new("FR-08", Cor.Vermelho, "{quando}, o {banco} informou que este {produto} não está mais disponível (por exemplo, foi encerrado)."),
        new("FR-09", Cor.Amarelo, "{quando}, o {banco} informou que este {produto} está indisponível por um tempo."),
        new("FR-10", Cor.Amarelo, "{quando}, o {banco} informou que falta a confirmação de outra pessoa para compartilhar este {produto}."),
        new("FR-11", Cor.Verde, "{quando}, buscamos os dados de {produto} no {banco} {quantidade} vezes e deu tudo certo."),
        new("FR-12", Cor.Amarelo, "{quando}, o {banco} pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo."),
        new("FR-13", Cor.Amarelo, "{quando}, o {banco} estava sobrecarregado e pediu para tentarmos mais tarde."),
        new("FR-14", Cor.Amarelo, "{quando}, o limite de atualizações do mês para os dados de {produto} no {banco} foi atingido. Os dados voltam a ser atualizados no mês que vem."),
        new("FR-15", Cor.Amarelo, "{quando}, o {banco} demorou demais para responder, e a busca dos dados de {produto} não terminou."),
        new("FR-16", Cor.Amarelo, "{quando}, o {banco} estava com problema e não entregou os dados de {produto}."),
        new("FR-17", Cor.Amarelo, "{quando}, houve uma falha no caminho entre nós e o {banco}, e os dados de {produto} não chegaram."),
        new("FR-18", Cor.Amarelo, "{quando}, não conseguimos falar com o {banco} para buscar os dados de {produto}."),
        new("FR-19", Cor.Vermelho, "{quando}, o {banco} informou que a autorização de compartilhamento não vale mais para os dados de {produto}."),
        new("FR-20", Cor.Amarelo, "{quando}, o {banco} não encontrou os dados de {produto} que pedimos."),
        new("FR-21", Cor.Amarelo, "{quando}, o {banco} recusou o nosso pedido dos dados de {produto}. Isso é com a nossa equipe técnica."),
        new("FR-22", null, "{quando}, um pedido dos dados de {produto} ao {banco} foi cancelado antes de sair."),
        new("FR-23", Cor.Amarelo, "{quando}, o {banco} enviou parte dos dados de {produto} incompleta ou num formato errado."),
        new("FR-24", Cor.Vermelho, "{quando}, paramos de buscar os dados de {produto} no {banco} depois de várias falhas seguidas. A nossa equipe técnica vai olhar."),
        new("FR-25", Cor.Vermelho, "{quando}, paramos de buscar os dados de {produto} no {banco}, porque a autorização não estava valendo."),
        new("FR-27", Cor.Amarelo, "{quando}, a atualização dos dados de {produto} do {banco} está atrasada."),
        new("FR-28", Cor.Verde, "{quando}, buscamos {dados} de {produto} no {banco} e deu tudo certo. Os dados estão atualizados até {dataCoberta}."),
        new("FR-29", Cor.Verde, "{quando}, buscamos {dados} de {produto} no {banco} e deu tudo certo."),
        new("FR-40", Cor.Verde, "{quando}, o {banco} buscou aqui os dados de {produto} do cliente {quantidade} vezes, e entregamos tudo certo."),
        new("FR-41", Cor.Amarelo, "{quando}, o nosso sistema teve um problema ao entregar os dados de {produto} ao {banco}."),
        new("FR-42", Cor.Amarelo, "{quando}, pedimos ao {banco} que esperasse um pouco, porque recebemos pedidos demais ao mesmo tempo."),
        new("FR-43", Cor.Amarelo, "{quando}, o {banco} chegou ao limite de atualizações do mês para os dados de {produto} do cliente."),
        new("FR-44", Cor.Amarelo, "{quando}, entregamos ao {banco} parte dos dados de {produto} num formato errado. A nossa equipe técnica já foi avisada."),
        new("FR-99", Cor.Cinza, "{quando}, aconteceu algo com os dados de {produto} no {banco} que a nossa equipe técnica precisa olhar."),
    }.ToDictionary(f => f.Codigo, StringComparer.Ordinal);

    private static readonly Dictionary<string, string> OQueDizer = new(StringComparer.Ordinal)
    {
        ["OD-01"] = "Está tudo funcionando com o {banco}. Se os dados ainda não aparecem, peça para atualizar o app ou entrar de novo.",
        ["OD-02"] = "O {banco} está recebendo muitos pedidos e pediu um tempo. Os dados de {produto} devem aparecer nas próximas horas, sem o cliente precisar fazer nada.",
        ["OD-03"] = "Os dados de {produto} do {banco} já foram atualizados o máximo de vezes permitido neste mês. Eles voltam a ser atualizados no mês que vem.",
        ["OD-04"] = "O {banco} está com instabilidade. Estamos tentando de novo e os dados devem aparecer assim que o {banco} voltar ao normal.",
        ["OD-05"] = "A autorização para trazer os dados do {banco} não está mais valendo. Para voltar a ver esses dados, o cliente precisa fazer um novo compartilhamento pelo app.",
        ["OD-06"] = "O compartilhamento com o {banco} ainda espera uma confirmação no próprio {banco}. Peça para o cliente conferir o app do {banco}.",
        ["OD-07"] = "O {banco} informou que este {produto} não está disponível para compartilhamento agora. Se o cliente achar estranho, ele pode procurar o {banco}.",
        ["OD-08"] = "Encontramos um problema na forma como esses dados chegam, e a nossa equipe técnica já está olhando. Os dados devem voltar ao normal sem o cliente precisar fazer nada.",
        ["OD-09"] = "Não encontramos registro recente com o {banco}. Confirme com o cliente se o compartilhamento foi feito e, se foi, escale para a Engenharia.",
        ["OD-10"] = "Não encontramos compartilhamento de dados para este cliente nos últimos 30 dias. Confirme o número ou busque por outro dado.",
    };

    // A situação de cada frase para o "o que dizer" (tabela "O que dizer ao cliente").
    private static readonly Dictionary<string, string> SituacaoDaFrase = new(StringComparer.Ordinal)
    {
        ["FR-12"] = "OD-02",
        ["FR-13"] = "OD-02",
        ["FR-42"] = "OD-02",
        ["FR-14"] = "OD-03",
        ["FR-43"] = "OD-03",
        ["FR-15"] = "OD-04",
        ["FR-16"] = "OD-04",
        ["FR-17"] = "OD-04",
        ["FR-18"] = "OD-04",
        ["FR-20"] = "OD-04",
        ["FR-27"] = "OD-04",
        ["FR-03"] = "OD-05",
        ["FR-04"] = "OD-05",
        ["FR-05"] = "OD-05",
        ["FR-06"] = "OD-05",
        ["FR-07"] = "OD-05",
        ["FR-19"] = "OD-05",
        ["FR-25"] = "OD-05",
        ["FR-01"] = "OD-06",
        ["FR-10"] = "OD-06",
        ["FR-08"] = "OD-07",
        ["FR-09"] = "OD-07",
        ["FR-21"] = "OD-08",
        ["FR-23"] = "OD-08",
        ["FR-24"] = "OD-08",
        ["FR-41"] = "OD-08",
        ["FR-44"] = "OD-08",
    };

    public static ModeloDeFrase Frase(string codigo) => Frases[codigo];

    /// <summary>O <c>{dados}</c> das frases da coleta: o que o fluxo do Coletor busca.</summary>
    public static string DadosDoFluxo(string? fluxo) => fluxo switch
    {
        "transacoes" => "as transações",
        "faturas" => "as faturas",
        "pagamentos" => "os pagamentos",
        "eventos" => "os eventos",
        _ => "os dados",
    };

    /// <summary>O OD de uma frase amarela ou vermelha; sem situação própria, OD-09.</summary>
    public static string SituacaoDe(string codigoDaFrase) =>
        SituacaoDaFrase.TryGetValue(codigoDaFrase, out var od) ? od : "OD-09";

    /// <summary>Preenche os marcadores. <paramref name="quando"/> nulo tira o "{quando}, " (motivo do produto, T02).</summary>
    public static string Preencher(string codigo, string? quando, string banco, string produto, int quantidade = 1, string? quem = null,
        string? fluxo = null, DateOnly? dataCoberta = null)
    {
        var texto = Frases[codigo].Texto
            .Replace("{dados}", DadosDoFluxo(fluxo), StringComparison.Ordinal)
            .Replace("{dataCoberta}", dataCoberta?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{banco}", banco, StringComparison.Ordinal)
            .Replace("{produto}", produto, StringComparison.Ordinal)
            // "1 vez", não "1 vezes" (linguagem simples, RNF10).
            .Replace("{quantidade} vezes", quantidade == 1 ? "1 vez" : quantidade.ToString(CultureInfo.InvariantCulture) + " vezes", StringComparison.Ordinal)
            .Replace("{quem}", quem ?? "o banco", StringComparison.Ordinal);
        if (quando is not null)
        {
            return texto.Replace("{quando}", quando, StringComparison.Ordinal);
        }

        texto = texto.Replace("{quando}, ", string.Empty, StringComparison.Ordinal);
        return char.ToUpperInvariant(texto[0]) + texto[1..];
    }

    /// <summary>O texto "o que dizer", com "Vimos também algo em mais N banco(s)." quando há outros (RN25).</summary>
    public static string PreencherOQueDizer(string codigo, string banco, string produto, int outrosBancos) =>
        OQueDizer[codigo].Replace("{banco}", banco, StringComparison.Ordinal).Replace("{produto}", produto, StringComparison.Ordinal)
        + outrosBancos switch
        {
            0 => string.Empty,
            1 => " Vimos também algo em mais 1 banco.",
            _ => string.Create(CultureInfo.InvariantCulture, $" Vimos também algo em mais {outrosBancos} bancos."),
        };
}
