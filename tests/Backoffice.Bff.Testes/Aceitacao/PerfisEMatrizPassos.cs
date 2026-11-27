using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Infra.Contrato;
using Backoffice.Bff.Testes.Infra;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de docs/01-requisitos/gherkin/perfis-e-matriz.feature (UC01, UC11, ADR-009).</summary>
[Binding]
public sealed class PerfisEMatrizPassos : IDisposable
{
    private static readonly ContratoDoBff Contrato = LeitorDoContrato.LerEmbutido();

    private FabricaDoBff? _fabrica;
    private string? _perfisDeTeste;
    private string? _token;
    private readonly List<HttpResponseMessage> _respostas = [];
    private JsonNode? _resultadoDeBusca;
    private JsonNode? _cortado;
    private Exception? _erroDeSubida;

    private FabricaDoBff Fabrica => _fabrica ??= FabricaDoBff.Local();

    private HttpResponseMessage Ultima => _respostas[^1];

    // ---------- Dado

    [Given("um usuário com o perfil {string}")]
    [Given("um usuário só com o perfil {string}")]
    [Given("um usuário com os perfis {string}")]
    public void DadoUmUsuarioComOsPerfis(string perfis) => _perfisDeTeste = perfis;

    [Given("um usuário com os perfis {string} e {string}")]
    public void DadoUmUsuarioComDoisPerfis(string primeiro, string segundo) => _perfisDeTeste = $"{primeiro},{segundo}";

    [Given("o mesmo resultado de busca")]
    public void DadoOMesmoResultadoDeBusca() =>
        _resultadoDeBusca = GeradorDeExemplo.Gerar(EsquemaDoResultado());

    [Given("um token do portal vencido")]
    public void DadoUmTokenVencido()
    {
        _fabrica = FabricaDoBff.Portal();
        _token = Tokens.Vencido();
    }

    [Given("o BFF no modo local")]
    public void DadoOBffNoModoLocal() => _fabrica = FabricaDoBff.Local();

    [Given("o BFF fora do modo local")]
    public void DadoOBffForaDoModoLocal() => _fabrica = FabricaDoBff.Portal();

    [Given("o ambiente marcado como {string}")]
    public void DadoOAmbienteMarcadoComo(string ambiente) =>
        _fabrica = new FabricaDoBff(new Dictionary<string, string?>
        {
            ["Bff:Ambiente"] = ambiente,
            ["Bff:Identidade:ChaveDeAssinatura"] = Tokens.ChaveBase64,
        });

    // ---------- Quando

    [When("o portal chama {string}")]
    [When("ele chama {string}")]
    public async Task QuandoChama(string rota)
    {
        var partes = rota.Split(' ', 2);
        await Chamar(partes[0], partes[1]);
    }

    [When("o portal chama qualquer rota do BFF")]
    public async Task QuandoChamaQualquerRota()
    {
        foreach (var operacao in Contrato.Operacoes.Where(o => !o.Publica))
        {
            await Chamar(operacao.Metodo, operacao.Rota);
        }
    }

    [When("o BFF responde ao perfil {string}")]
    public void QuandoOBffRespondeAoPerfil(string perfil) =>
        _cortado = CortadorDeCampos.Cortar(_resultadoDeBusca, EsquemaDoResultado(), Perfis.LerLista(perfil));

    [When("o BFF responde a um resultado de busca")]
    public void QuandoOBffRespondeAUmResultadoDeBusca()
    {
        _resultadoDeBusca = GeradorDeExemplo.Gerar(EsquemaDoResultado());
        _cortado = CortadorDeCampos.Cortar(_resultadoDeBusca, EsquemaDoResultado(), Perfis.LerLista(_perfisDeTeste));
    }

    [When("alguém chama {string} com {string} e {string}")]
    public Task QuandoAlguemChamaComDoisCabecalhos(string rota, string primeiro, string segundo) =>
        ChamarComCabecalhos(rota, primeiro, segundo);

    [When("alguém chama {string} com {string}")]
    public Task QuandoAlguemChamaComUmCabecalho(string rota, string cabecalho) => ChamarComCabecalhos(rota, cabecalho);

    [When("o BFF sobe com o modo local ligado")]
    public void QuandoOBffSobeComOModoLocalLigado()
    {
        var ambiente = _fabrica!;
        _fabrica = null;
        ambiente.Dispose();
        var configuracao = new Dictionary<string, string?>
        {
            ["Bff:ModoLocal"] = "true",
            ["Bff:Identidade:ChaveDeAssinatura"] = Tokens.ChaveBase64,
            ["Bff:Ambiente"] = "homologacao",
        };
        _fabrica = new FabricaDoBff(configuracao);
        _erroDeSubida = Record.Exception(() => _fabrica.CreateClient());
    }

    // ---------- Então

    [Then("os menus devem ser {string}")]
    public async Task EntaoOsMenusDevemSer(string menus)
    {
        Assert.Equal(HttpStatusCode.OK, Ultima.StatusCode);
        var eu = JsonNode.Parse(await Ultima.Content.ReadAsStringAsync())!;
        Assert.Equal(menus, string.Join(", ", eu["menus"]!.AsArray().Select(m => m!["nome"]!.GetValue<string>())));
    }

    [Then("a resposta deve ser {int}")]
    public void EntaoARespostaDeveSer(int status)
    {
        Assert.NotEmpty(_respostas);
        Assert.All(_respostas, r =>
        {
            Assert.Equal(status, (int)r.StatusCode);
            Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType);
        });
    }

    [Then("ele deve poder chamar {string}")]
    public async Task EntaoEleDevePoderChamar(string rota)
    {
        var partes = rota.Split(' ', 2);
        await Chamar(partes[0], partes[1]);
        Assert.NotEqual(HttpStatusCode.Unauthorized, Ultima.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, Ultima.StatusCode);
    }

    [Then("a resposta não deve ter nenhum campo da classe {string} nem {string}")]
    [Then("não deve ter os campos da classe {string} nem {string}")]
    public void EntaoNaoDeveTerAsClasses(string primeira, string segunda)
    {
        var presentes = CortadorDeCampos.ClassesPresentes(_cortado, EsquemaDoResultado());
        Assert.True(ClassesDeCampo.TentarLer(primeira, out var a));
        Assert.True(ClassesDeCampo.TentarLer(segunda, out var b));
        Assert.DoesNotContain(a, presentes);
        Assert.DoesNotContain(b, presentes);
        // O resultado completo tinha essas classes: o corte é que as tirou.
        Assert.Contains(ClasseDeCampo.Tecnico, CortadorDeCampos.ClassesPresentes(_resultadoDeBusca, EsquemaDoResultado()));
    }

    [Then("a resposta deve ter os campos da classe {string}")]
    public void EntaoDeveTerOsCamposDaClasse(string classe)
    {
        Assert.True(ClassesDeCampo.TentarLer(classe, out var lida));
        Assert.Contains(lida, CortadorDeCampos.ClassesPresentes(_cortado, EsquemaDoResultado()));
        Assert.Equal(_resultadoDeBusca!["criterioMascarado"]!.ToJsonString(), _cortado!["criterioMascarado"]!.ToJsonString());
    }

    [Then("a resposta deve trazer o usuário {string} com o perfil {string}")]
    public async Task EntaoDeveTrazerOUsuario(string usuario, string perfil)
    {
        Assert.Equal(HttpStatusCode.OK, Ultima.StatusCode);
        var eu = JsonNode.Parse(await Ultima.Content.ReadAsStringAsync())!;
        Assert.Equal(usuario, eu["usuario"]!["id"]!.GetValue<string>());
        Assert.Equal($"[\"{perfil}\"]", eu["perfis"]!.ToJsonString());
    }

    [Then("o BFF deve recusar a subida")]
    public void EntaoOBffDeveRecusarASubida()
    {
        Assert.NotNull(_erroDeSubida);
        Assert.Contains("modo local", _erroDeSubida.ToString(), StringComparison.Ordinal);
    }

    // ---------- Apoio

    private static NoDeEsquema EsquemaDoResultado() => Contrato.PorOperationId["buscarCliente"].Resposta!;

    private async Task Chamar(string metodo, string modelo)
    {
        using var pedido = Rotas.Pedido(metodo, modelo);
        if (_perfisDeTeste is not null)
        {
            pedido.Headers.Add("X-Perfil-Teste", _perfisDeTeste);
        }

        if (_token is not null)
        {
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        _respostas.Add(await Fabrica.CreateClient().SendAsync(pedido));
    }

    private async Task ChamarComCabecalhos(string rota, params string[] cabecalhos)
    {
        var partes = rota.Split(' ', 2);
        using var pedido = Rotas.Pedido(partes[0], partes[1]);
        foreach (var cabecalho in cabecalhos)
        {
            var (nome, valor) = (cabecalho.Split(':', 2)[0].Trim(), cabecalho.Split(':', 2)[1].Trim());
            pedido.Headers.Add(nome, valor);
        }

        _respostas.Add(await Fabrica.CreateClient().SendAsync(pedido));
    }

    public void Dispose()
    {
        foreach (var resposta in _respostas)
        {
            resposta.Dispose();
        }

        _fabrica?.Dispose();
    }
}
