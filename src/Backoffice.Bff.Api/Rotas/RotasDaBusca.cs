using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>Corpo de <c>NovaBusca</c> no contrato. O valor em claro vive só neste pedido (PR05).</summary>
internal sealed record NovaBusca(string? Tipo, string? Valor, ContaDaBusca? Conta, int? PeriodoDias);

internal sealed record ContaDaBusca(string? OrganisationId, string? CompeCode, string? Agencia, string? Numero, string? Digito);

/// <summary>A resposta <c>ResultadoDoCliente</c> do contrato.</summary>
internal sealed record ResultadoDoClienteDto(
    string BuscaId,
    string CriterioMascarado,
    PeriodoDto Periodo,
    string CorGeral,
    bool InformacaoFaltando,
    IReadOnlyList<SecaoDto> Secoes,
    IReadOnlyList<FraseDto> LinhaDoTempo,
    bool TemMais,
    OQueDizerDto OQueDizer,
    string VersaoDoCatalogo,
    IReadOnlyList<AvisoDto> Avisos);

internal sealed record PeriodoDto(string De, string Ate);

internal sealed record SecaoDto(string Direcao, IReadOnlyList<BancoDto> Bancos);

internal sealed record BancoDto(string Banco, string OrganisationId, string Cor, IReadOnlyList<ProdutoDto> Produtos);

internal sealed record ProdutoDto(string Produto, string? Familia, string Cor, FraseDto? Motivo, string Situacao, ColetaDto? Coleta);

internal sealed record ColetaDto(string UltimaColetaEm, string? DadosAte, bool DeuCerto, int FalhasSeguidas, string? ProximaTentativa);

internal sealed record FraseDto(
    string Codigo,
    string Texto,
    string Quando,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Cor,
    string Banco,
    string Produto);

internal sealed record OQueDizerDto(string Codigo, string Texto);

internal sealed record AvisoDto(string Modulo, string Texto);

/// <summary><c>POST /v1/atendimento/buscas</c> e <c>GET /v1/atendimento/buscas/{buscaId}</c> (UC02, UC03).</summary>
internal static class RotasDaBusca
{
    public const string TextoDoAviso = "Parte das informações está indisponível agora.";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<object> Buscar(HttpContext contexto)
    {
        NovaBusca? corpo;
        try
        {
            corpo = await JsonSerializer.DeserializeAsync<NovaBusca>(contexto.Request.Body, Json, contexto.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            // Sem a mensagem do leitor: ela poderia repetir o valor digitado (PR05).
            corpo = null;
        }

        if (corpo is null)
        {
            return Problemas.Invalido(contexto, [new("tipo", "Confira o número digitado")]);
        }

        var conta = corpo.Conta is { } c
            ? new ContaDigitada(c.OrganisationId ?? string.Empty, c.CompeCode ?? string.Empty, c.Agencia ?? string.Empty, c.Numero ?? string.Empty, c.Digito ?? string.Empty)
            : null;
        var busca = contexto.RequestServices.GetRequiredService<BuscaDoCliente>();
        var desfecho = await busca.Buscar(new PedidoDeBusca(corpo.Tipo, corpo.Valor, conta, corpo.PeriodoDias), Quem(contexto), contexto.RequestAborted)
            .ConfigureAwait(false);
        return Responder(contexto, desfecho);
    }

    public static async Task<object> Reabrir(HttpContext contexto)
    {
        var buscaId = contexto.GetRouteValue("buscaId")?.ToString() ?? string.Empty;
        var busca = contexto.RequestServices.GetRequiredService<BuscaDoCliente>();
        return Responder(contexto, await busca.Reabrir(buscaId, Quem(contexto), contexto.RequestAborted).ConfigureAwait(false));
    }

    private static QuemPede Quem(HttpContext contexto)
    {
        var usuario = ServicoDeIdentidade.Atual(contexto)!;
        // X-Perfil é só informativo nos módulos: vai o perfil mais amplo (spec 002, premissas).
        var perfil = usuario.Perfis.Contains(Perfil.Engenharia) ? Perfil.Engenharia : Perfil.Atendimento;
        return new QuemPede(usuario.Id, Perfis.Codigo(perfil), Correlacao.Ler(contexto));
    }

    private static object Responder(HttpContext contexto, DesfechoDaBusca desfecho) => desfecho switch
    {
        DesfechoDaBusca.Pronto pronto => new RespostaDoBff(Dto(pronto.Resultado)),
        DesfechoDaBusca.Invalido invalido => Problemas.Invalido(contexto, invalido.Erros.Select(e => new ErroDoProblema(e.Campo, e.Mensagem))),
        DesfechoDaBusca.MuitasBuscas muitas => Problemas.MuitasBuscas(contexto, muitas.TenteEm),
        _ => Problemas.BuscaVencida(contexto),
    };

    private static ResultadoDoClienteDto Dto(ResultadoDoCliente r) => new(
        r.BuscaId,
        r.CriterioMascarado,
        new PeriodoDto(Data(r.De), Data(r.Ate)),
        CorDto(r.Resultado.CorGeral)!,
        r.Resultado.InformacaoFaltando,
        [.. r.Resultado.Secoes.Select(s => new SecaoDto(
            s.Direcao == Direcao.Trouxe ? "trouxe" : "levou",
            [.. s.Bancos.Select(b => new BancoDto(b.Banco, b.OrganisationId, CorDto(b.Cor)!, [.. b.Produtos.Select(p =>
                new ProdutoDto(p.Produto, p.Familia, CorDto(p.Cor)!, p.Motivo is null ? null : Frase(p.Motivo), p.Situacao, Coleta(p.Coleta)))]))]))],
        [.. r.Resultado.LinhaDoTempo.Select(Frase)],
        r.Resultado.TemMais,
        new OQueDizerDto(r.Resultado.OQueDizer.Codigo, r.Resultado.OQueDizer.Texto),
        CatalogoDeFrases.Versao,
        [.. r.ModulosSemInformacao.Select(m => new AvisoDto(m, TextoDoAviso))]);

    private static ColetaDto? Coleta(ColetaDoProduto? c) => c is null ? null : new(
        Data(c.UltimaColetaEm),
        c.DadosAte?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        c.DeuCerto,
        c.FalhasSeguidas,
        c.ProximaTentativa is { } proxima ? Data(proxima) : null);

    private static FraseDto Frase(FraseDoResultado f) => new(f.Codigo, f.Texto, Data(f.Quando), CorDto(f.Cor), f.Banco, f.Produto);

    private static string? CorDto(Cor? cor) => cor switch
    {
        Cor.Verde => "verde",
        Cor.Amarelo => "amarelo",
        Cor.Vermelho => "vermelho",
        Cor.Cinza => "cinza",
        _ => null,
    };

    private static string Data(DateTimeOffset data) =>
        data.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
}
