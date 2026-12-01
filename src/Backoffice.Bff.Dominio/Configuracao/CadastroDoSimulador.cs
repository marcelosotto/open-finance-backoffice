using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Backoffice.Bff.Dominio.Configuracao;

/// <summary>Um membro de uma coleção do Simulador: a coleção (por exemplo, <c>simulador.massa-perfis</c>) e o identificador.</summary>
public sealed record MembroDoSimulador(string Colecao, string Id);

/// <summary>
/// Os cadastros do Simulador (spec 008, T40 a T42): bancos, perfis de dados e regras de cenário. O BFF confere cedo os
/// limites da tela (RN38) e calcula a versão, porque o Simulador não devolve ETag (T-04); quem decide é o Simulador.
/// </summary>
public static partial class CadastroDoSimulador
{
    public const string Bancos = "simulador.instituicoes";
    public const string PerfisDeDados = "simulador.massa-perfis";
    public const string Regras = "simulador.cenarios-regras";
    public const int CapacidadeMinima = 300;

    /// <summary>As coleções que o BFF cria e remove no Simulador.</summary>
    public static IReadOnlyList<string> Colecoes { get; } = [Bancos, PerfisDeDados, Regras];

    /// <summary>Os 12 produtos oficiais, pelo código do Simulador.</summary>
    public static IReadOnlyList<string> Produtos { get; } =
    [
        "contas", "cartoes", "emprestimos", "financiamentos", "adiantamentos", "direitos-creditorios",
        "investimentos", "cambio", "fundos", "renda-variavel", "renda-fixa-credito", "tesouro-direto",
    ];

    /// <summary>O público atendido: pessoa física, jurídica ou os dois.</summary>
    public static IReadOnlyList<string> Publicos { get; } = ["PF", "PJ", "ambos"];

    /// <summary>Os tipos de lançamento da T41, pelo código oficial do <c>transactionType</c> de contas.</summary>
    public static IReadOnlyList<string> Lancamentos { get; } =
    [
        "PIX", "TED", "BOLETO", "CARTAO", "DEPOSITO", "SAQUE", "FOLHA_PAGAMENTO", "TARIFA_SERVICOS_AVULSOS",
        "RENDIMENTO_APLIC_FINANCEIRA", "OUTROS",
    ];

    /// <summary>Os perfis de dados prontos do Simulador: não mudam nem saem; "Copiar" cria um parecido.</summary>
    public static IReadOnlyList<string> PerfisProntos { get; } = ["cliente-comum", "sem-movimento", "alto-volume"];

    /// <summary>Os tipos de efeito da T42: forçar status, janela de indisponibilidade, atraso extra, defeito de dado e falha de transporte.</summary>
    public static IReadOnlyList<string> TiposDeEfeito { get; } = ["status", "indisponibilidade", "latencia", "defeito", "transporte"];

    private static readonly string[] CamposDoPatch = ["nome", "publico", "produtos"];
    private static readonly string[] Filtros = ["instituicao", "endpoint", "cliente", "recurso"];
    private static readonly string[] Indisponibilidades = ["503", "504", "corte"];
    private static readonly string[] Falhas = ["conexao-cortada", "corpo-truncado", "json-invalido"];

    /// <summary>Os campos do pedido de regra que o Simulador aceita (PUT troca a regra inteira).</summary>
    private static readonly string[] CamposDaRegra =
        ["nome", "instituicao", "endpoint", "cliente", "recurso", "efeito", "frequenciaPct", "inicio", "fim", "semente", "ligada", "pacote"];

    /// <summary>O membro na chave <c>{colecao}.{id}</c>, ou nulo se a chave não for de um cadastro do Simulador.</summary>
    public static MembroDoSimulador? Membro(string? chave)
    {
        foreach (var colecao in Colecoes)
        {
            if (chave is not null && chave.StartsWith(colecao + ".", StringComparison.Ordinal) && Identificador().IsMatch(chave[(colecao.Length + 1)..]))
            {
                return new MembroDoSimulador(colecao, chave[(colecao.Length + 1)..]);
            }
        }

        return null;
    }

    /// <summary>Se o perfil de dados é um dos prontos.</summary>
    public static bool EhPronto(string nome) => PerfisProntos.Contains(nome, StringComparer.Ordinal);

    /// <summary>A versão do valor: o mesmo valor dá sempre a mesma versão, qualquer que seja a ordem dos campos (RN31).</summary>
    public static string Versao(JsonNode? valor) =>
        "\"" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Canonico(valor))))[..16] + "\"";

    /// <summary>O JSON com as chaves em ordem e sem nulos, para comparar valores sem depender da ordem dos campos.</summary>
    public static string Canonico(JsonNode? no) => no switch
    {
        JsonObject objeto => "{" + string.Join(",", objeto.Where(p => p.Value is not null).OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => JsonValue.Create(p.Key).ToJsonString() + ":" + Canonico(p.Value))) + "}",
        JsonArray lista => "[" + string.Join(",", lista.Select(Canonico)) + "]",
        null => "null",
        _ => no.ToJsonString(),
    };

    /// <summary>Os limites da T40 para um banco novo ou mudado. Lista vazia: pode mandar ao Simulador.</summary>
    public static IReadOnlyList<ErroDoValor> ConferirBanco(JsonObject valor, bool novo)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var erros = new List<ErroDoValor>();
        if (novo || valor.ContainsKey("nome"))
        {
            Exigir(Texto(valor, "nome") is { Length: > 0 and <= 80 }, "nome", "Escreva o nome do banco, com até 80 letras.", erros);
        }

        Opcao(valor, "perfil", null, "Escolha um perfil de comportamento.", erros);
        Opcao(valor, "publico", Publicos, "Escolha pessoa física, pessoa jurídica ou os dois.", erros);
        if (valor.ContainsKey("produtos"))
        {
            ListaDoCatalogo(valor, "produtos", Produtos, true, "Marque ao menos um dos produtos oficiais.", erros);
        }

        if (valor.ContainsKey("situacao"))
        {
            Exigir(Texto(valor, "situacao") is "ativa", "situacao", "Para inativar, use Inativar.", erros);
        }

        if (valor["limites"] is { } limites)
        {
            if (limites is not JsonObject l)
            {
                erros.Add(new("limites", "Confira os limites."));
            }
            else
            {
                Inteiro(l, "qca", 0, "limites.qca", "O QCA não pode ser negativo.", erros);
                Inteiro(l, "capacidadeTps", CapacidadeMinima, "limites.capacidadeTps", $"A capacidade mínima é {CapacidadeMinima} requisições por segundo.", erros);
                if (l.ContainsKey("limiteOperacionalLigado"))
                {
                    Exigir(l["limiteOperacionalLigado"] is JsonValue v && v.TryGetValue<bool>(out _), "limites.limiteOperacionalLigado", "Ligue ou desligue o limite operacional.", erros);
                }
            }
        }

        return erros;
    }

    /// <summary>
    /// O merge patch (RFC 7386) do que mudou em nome, público, produtos e limites, a partir do detalhe do banco no
    /// Simulador; nulo se nada mudou. O perfil, as anomalias e a situação têm caminho próprio.
    /// </summary>
    public static JsonObject? PatchDoBanco(JsonObject detalhe, JsonObject valor)
    {
        ArgumentNullException.ThrowIfNull(detalhe);
        ArgumentNullException.ThrowIfNull(valor);
        var patch = new JsonObject();
        foreach (var campo in CamposDoPatch)
        {
            if (valor[campo] is { } novo && Canonico(novo) != Canonico(detalhe[campo]))
            {
                patch[campo] = novo.DeepClone();
            }
        }

        if (valor["limites"] is JsonObject limites)
        {
            var atuais = detalhe["limites"] as JsonObject;
            var mudancas = new JsonObject();
            foreach (var (campo, novo) in limites)
            {
                if (novo is not null && Canonico(novo) != Canonico(atuais?[campo]))
                {
                    mudancas[campo] = novo.DeepClone();
                }
            }

            if (mudancas.Count > 0)
            {
                patch["limites"] = mudancas;
            }
        }

        return patch.Count > 0 ? patch : null;
    }

    /// <summary>O máximo de transações por dia de um perfil de dados, o mesmo do Simulador (spec 003, Q9).</summary>
    public const int TetoDeTransacoesPorDia = 100;

    /// <summary>Os limites da T41 para um perfil de dados. O nome só confere na criação: depois, não muda.</summary>
    public static IReadOnlyList<ErroDoValor> ConferirPerfil(JsonObject valor, bool novo)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var erros = new List<ErroDoValor>();
        if (novo)
        {
            Exigir(Texto(valor, "nome") is { } nome && Identificador().IsMatch(nome), "nome", "Use minúsculas, números e hífen no nome.", erros);
        }

        var minimo = Numero(valor, "transacoesMin", "transacoesMin", "Escreva as transações por dia, de 0 para cima.", erros, true);
        var maximo = Numero(valor, "transacoesMax", "transacoesMax", "Escreva as transações por dia, de 0 para cima.", erros, true);
        Exigir(minimo is null || maximo is null || minimo <= maximo, "transacoesMin", "O mínimo de transações não pode passar do máximo.", erros);
        Exigir(maximo is null || maximo <= TetoDeTransacoesPorDia, "transacoesMax", $"Use no máximo {TetoDeTransacoesPorDia} transações por dia.", erros);
        var valorMinimo = Numero(valor, "valorMin", "valorMin", "Escreva o valor mínimo, de 0 para cima.", erros, false);
        var valorMaximo = Numero(valor, "valorMax", "valorMax", "Escreva o valor máximo, de 0 para cima.", erros, false);
        Exigir(valorMinimo is null || valorMaximo is null || valorMinimo <= valorMaximo, "valorMin", "O valor mínimo não pode passar do máximo.", erros);
        Numero(valor, "saldoInicial", "saldoInicial", "Escreva o saldo inicial, de 0 para cima.", erros, false);
        ListaDoCatalogo(valor, "tiposDeLancamento", Lancamentos, maximo is > 0, "Marque ao menos um tipo de lançamento.", erros);
        ListaDoCatalogo(valor, "produtos", Produtos, true, "Marque ao menos um dos produtos oficiais.", erros);
        return erros;
    }

    /// <summary>O corpo do perfil de dados para o Simulador: o valor sem o nome, que vai no caminho.</summary>
    public static JsonObject CorpoDoPerfil(JsonObject valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var corpo = (JsonObject)valor.DeepClone();
        corpo.Remove("nome");
        corpo.Remove("origem");
        return corpo;
    }

    /// <summary>Os limites da T42 para uma regra de cenário, já com o que não mudou (o PUT do Simulador troca a regra inteira).</summary>
    public static IReadOnlyList<ErroDoValor> ConferirRegra(JsonObject regra)
    {
        ArgumentNullException.ThrowIfNull(regra);
        var erros = new List<ErroDoValor>();
        Exigir(Texto(regra, "nome") is { } nome && Identificador().IsMatch(nome), "nome", "Use minúsculas, números e hífen no nome.", erros);
        Exigir(Filtros.Any(f => Texto(regra, f) is { Length: > 0 }), "instituicao",
            "Escolha ao menos um filtro de alcance: banco, endpoint ou cliente fictício.", erros);
        if (regra.ContainsKey("frequenciaPct"))
        {
            Exigir(Decimal(regra["frequenciaPct"]) is >= 0 and <= 100, "frequenciaPct", "A frequência vai de 0 a 100%.", erros);
        }

        var inicio = Instante(regra, "inicio", erros);
        var fim = Instante(regra, "fim", erros);
        Exigir(inicio is not { } de || fim is not { } ate || de < ate, "fim", "O fim precisa vir depois do início.", erros);
        if (regra["efeito"] is not JsonObject efeito || Texto(efeito, "tipo") is not { } tipo || !TiposDeEfeito.Contains(tipo, StringComparer.Ordinal))
        {
            erros.Add(new("efeito.tipo", "Escolha o tipo de efeito."));
            return erros;
        }

        switch (tipo)
        {
            case "status":
                Exigir(Decimal(efeito["status"]) is { } status && status == Math.Floor(status) && (status == 200 || status is >= 400 and <= 599),
                    "efeito.status", "Escolha um status HTTP de erro (400 a 599).", erros);
                break;
            case "indisponibilidade":
                Exigir(Indisponibilidades.Contains(Texto(efeito, "resultado")), "efeito.resultado", "Escolha a forma da indisponibilidade: 503, 504 ou corte.", erros);
                break;
            case "latencia":
                Exigir(Decimal(efeito["latenciaMs"]) is >= 0, "efeito.latenciaMs", "Escreva o atraso em milissegundos, de 0 para cima.", erros);
                break;
            case "defeito":
                Exigir(Texto(efeito, "defeito") is { Length: > 0 }, "efeito.defeito", "Escolha o defeito de dado.", erros);
                break;
            default:
                Exigir(Falhas.Contains(Texto(efeito, "falha")), "efeito.falha", "Escolha a falha de transporte.", erros);
                break;
        }

        return erros;
    }

    /// <summary>
    /// O pedido inteiro de regra: o que a regra tem hoje (só os campos que o Simulador aceita), com o que veio no valor
    /// por cima. Sem regra atual, só o valor. Campo com null sai (por exemplo, para tirar o período).
    /// </summary>
    public static JsonObject PedidoDaRegra(JsonObject? atual, JsonObject valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        var pedido = new JsonObject();
        foreach (var campo in CamposDaRegra)
        {
            var origem = valor.ContainsKey(campo) ? valor[campo] : atual?[campo];
            if (origem is not null)
            {
                pedido[campo] = origem.DeepClone();
            }
        }

        return pedido;
    }

    /// <summary>Se, entre a regra atual e o pedido, só o interruptor "Ligada" mudou: aí basta ligar ou desligar.</summary>
    public static bool SoLigada(JsonObject atual, JsonObject pedido)
    {
        ArgumentNullException.ThrowIfNull(atual);
        ArgumentNullException.ThrowIfNull(pedido);
        var antes = PedidoDaRegra(atual, new JsonObject());
        var depois = (JsonObject)pedido.DeepClone();
        var ligadaAntes = antes["ligada"]?.ToJsonString();
        var ligadaDepois = depois["ligada"]?.ToJsonString();
        antes.Remove("ligada");
        depois.Remove("ligada");
        return ligadaAntes != ligadaDepois && Canonico(antes) == Canonico(depois);
    }

    private static void Exigir(bool condicao, string campo, string mensagem, List<ErroDoValor> erros)
    {
        if (!condicao)
        {
            erros.Add(new(campo, mensagem));
        }
    }

    private static string? Texto(JsonObject objeto, string campo) =>
        objeto[campo] is JsonValue v && v.TryGetValue<string>(out var texto) ? texto.Trim() : null;

    private static decimal? Decimal(JsonNode? no) => no is JsonValue v && v.TryGetValue<decimal>(out var n) ? n : null;

    private static void Opcao(JsonObject valor, string campo, IReadOnlyList<string>? opcoes, string mensagem, List<ErroDoValor> erros)
    {
        if (valor.ContainsKey(campo))
        {
            Exigir(Texto(valor, campo) is { Length: > 0 } escolha && (opcoes is null || opcoes.Contains(escolha, StringComparer.Ordinal)), campo, mensagem, erros);
        }
    }

    private static void ListaDoCatalogo(JsonObject valor, string campo, IReadOnlyList<string> catalogo, bool obrigatoria, string mensagem, List<ErroDoValor> erros)
    {
        var itens = valor[campo] is JsonArray lista && lista.All(i => i is JsonValue v && v.TryGetValue<string>(out _))
            ? lista.Select(i => i!.GetValue<string>()).ToList()
            : null;
        Exigir(itens is not null && (!obrigatoria || itens.Count > 0) && itens.All(i => catalogo.Contains(i, StringComparer.Ordinal))
            && itens.Distinct(StringComparer.Ordinal).Count() == itens.Count, campo, mensagem, erros);
    }

    private static void Inteiro(JsonObject objeto, string campo, int minimo, string caminho, string mensagem, List<ErroDoValor> erros)
    {
        if (objeto.ContainsKey(campo))
        {
            Exigir(Decimal(objeto[campo]) is { } n && n == Math.Floor(n) && n >= minimo, caminho, mensagem, erros);
        }
    }

    private static decimal? Numero(JsonObject valor, string campo, string caminho, string mensagem, List<ErroDoValor> erros, bool inteiro)
    {
        var numero = Decimal(valor[campo]);
        var serve = numero is >= 0 && (!inteiro || numero == Math.Floor(numero.Value));
        Exigir(serve, caminho, mensagem, erros);
        return serve ? numero : null;
    }

    private static DateTimeOffset? Instante(JsonObject regra, string campo, List<ErroDoValor> erros)
    {
        if (regra[campo] is null)
        {
            return null;
        }

        if (Texto(regra, campo) is { } texto
            && DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instante))
        {
            return instante;
        }

        erros.Add(new(campo, "Escreva a data e a hora em UTC."));
        return null;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{0,62}$")]
    private static partial Regex Identificador();
}
