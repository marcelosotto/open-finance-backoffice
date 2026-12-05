using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Observabilidade;
using Backoffice.Bff.Aplicacao.Menus;
using Backoffice.Bff.Testes.Infra;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Backoffice.Bff.Testes.Integracao;

// RN01, RN05, RNF11: identidade do portal e modo local.
public sealed class IdentidadeTestes
{
    private static async Task<HttpResponseMessage> EuComToken(FabricaDoBff fabrica, string token)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, "/v1/eu");
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await fabrica.CreateClient().SendAsync(pedido, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Token_valido_traz_usuario_e_perfis()
    {
        await using var fabrica = FabricaDoBff.Portal();
        using var resposta = await EuComToken(fabrica, Tokens.Criar("caio.teste", ["engenharia", "configuracao", "visitante"]));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var eu = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("caio.teste", eu["usuario"]!["id"]!.GetValue<string>());
        Assert.Equal("Nome de caio.teste", eu["usuario"]!["nome"]!.GetValue<string>());
        // "configuracao" deixou de ser perfil (ADR-011): é ignorado como "visitante".
        Assert.Equal("""["engenharia"]""", eu["perfis"]!.ToJsonString());
        Assert.False(eu["modoLocal"]!.GetValue<bool>());
        // Fora do local sem Simulador configurado: sem o menu Simulador (RN40).
        Assert.DoesNotContain("simulador", eu["menus"]!.AsArray().Select(m => m!["codigo"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData("vencido")]
    [InlineData("outra-chave")]
    [InlineData("outro-emissor")]
    [InlineData("lixo")]
    public async Task Token_invalido_responde_401(string caso)
    {
        await using var fabrica = FabricaDoBff.Portal();
        var token = caso switch
        {
            "vencido" => Tokens.Vencido(),
            "outra-chave" => Tokens.Criar("x", ["engenharia"], chave: new byte[32]),
            "outro-emissor" => Tokens.Criar("x", ["engenharia"], emissor: "outro"),
            _ => "nao-e-um-token",
        };
        using var resposta = await EuComToken(fabrica, token);
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Sem_token_responde_401_mesmo_no_local()
    {
        await using var fabrica = FabricaDoBff.Local();
        using var resposta = await fabrica.CreateClient().GetAsync(new Uri("/v1/eu", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task No_local_sem_usuario_de_teste_usa_o_padrao()
    {
        await using var fabrica = FabricaDoBff.Local();
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Perfil-Teste", "atendimento");
        var eu = JsonNode.Parse(await cliente.GetStringAsync(new Uri("/v1/eu", UriKind.Relative), TestContext.Current.CancellationToken))!;
        Assert.Equal("usuario.teste", eu["usuario"]!["id"]!.GetValue<string>());
        Assert.True(eu["modoLocal"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Cabecalho_de_usuario_de_teste_fora_do_local_responde_400()
    {
        await using var fabrica = FabricaDoBff.Portal();
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Teste", "igor.teste");
        using var resposta = await cliente.GetAsync(new Uri("/v1/eu", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public void Fora_do_local_sem_chave_do_token_nao_sobe()
    {
        using var fabrica = new FabricaDoBff(new Dictionary<string, string?> { ["Bff:Ambiente"] = "producao" });
        var erro = Assert.ThrowsAny<Exception>(() => fabrica.CreateClient());
        Assert.Contains("ChaveDeAssinatura", erro.ToString(), StringComparison.Ordinal);
    }
}

// ADR-003, RNF07, FR-011, FR-014: problem+json e X-Correlation-Id.
public sealed class ErrosTestes
{
    private static async Task<JsonNode> Problema(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType!.MediaType);
        var problema = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal((int)status, problema["status"]!.GetValue<int>());
        Assert.StartsWith("urn:backoffice:", problema["type"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(problema["title"]!.GetValue<string>()));
        Assert.Equal(resposta.Headers.GetValues("X-Correlation-Id").Single(), problema["correlationId"]!.GetValue<string>());
        return problema;
    }

    [Fact]
    public async Task Rota_fora_do_contrato_responde_404()
    {
        await using var fabrica = FabricaDoBff.Local();
        using var resposta = await fabrica.CreateClient().GetAsync(new Uri("/v1/nao-existe", UriKind.Relative), TestContext.Current.CancellationToken);
        await Problema(resposta, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Rota_do_contrato_ainda_nao_construida_responde_501_depois_da_matriz()
    {
        await using var fabrica = FabricaDoBff.Local();
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Perfil-Teste", "engenharia");
        using var resposta = await cliente.GetAsync(new Uri("/v1/pcm/contrapartes", UriKind.Relative), TestContext.Current.CancellationToken);
        var problema = await Problema(resposta, HttpStatusCode.NotImplemented);
        Assert.Equal("Esta tela ainda não está disponível.", problema["title"]!.GetValue<string>());
    }

    [Fact]
    public async Task Sem_permissao_traz_a_frase_da_tela()
    {
        await using var fabrica = FabricaDoBff.Local();
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Perfil-Teste", "atendimento");
        using var resposta = await cliente.GetAsync(new Uri("/v1/pcm/ocorrencias", UriKind.Relative), TestContext.Current.CancellationToken);
        var problema = await Problema(resposta, HttpStatusCode.Forbidden);
        Assert.Equal("Seu perfil não tem acesso a esta tela.", problema["title"]!.GetValue<string>());
    }

    [Fact]
    public async Task Erro_inesperado_responde_500_sem_detalhe_interno()
    {
        await using var fabrica = FabricaDoBff.Local(servicos: s =>
            s.AddSingleton<MontadorDeMenus>(_ => throw new InvalidOperationException("falha interna com 123.456.789-09")));
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Perfil-Teste", "atendimento");
        using var resposta = await cliente.GetAsync(new Uri("/v1/eu", UriKind.Relative), TestContext.Current.CancellationToken);
        var problema = await Problema(resposta, HttpStatusCode.InternalServerError);
        Assert.Equal(
            "Algo deu errado do nosso lado. Tente de novo. Se continuar, avise a Engenharia.",
            problema["title"]!.GetValue<string>());
        Assert.DoesNotContain("falha interna", problema.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Correlacao_recebida_volta_e_ausente_e_gerada()
    {
        await using var fabrica = FabricaDoBff.Local();
        var cliente = fabrica.CreateClient();
        using var pedido = new HttpRequestMessage(HttpMethod.Get, "/saude/vivo");
        pedido.Headers.Add("X-Correlation-Id", "abc-123");
        using var comId = await cliente.SendAsync(pedido, TestContext.Current.CancellationToken);
        Assert.Equal("abc-123", comId.Headers.GetValues("X-Correlation-Id").Single());
        using var semId = await cliente.GetAsync(new Uri("/saude/vivo", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.True(Guid.TryParse(semId.Headers.GetValues("X-Correlation-Id").Single(), out _));
    }
}

// PR05, RNF02, FR-013: o log sai redigido.
public sealed class LogRedigidoTestes
{
    private sealed class Escopos : IExternalScopeProvider
    {
        public void ForEachScope<TState>(Action<object?, TState> callback, TState state)
        {
            callback(new Dictionary<string, object> { ["CorrelationId"] = "c-1" }, state);
            callback("busca 12345678909", state);
            callback(null, state);
        }

        public IDisposable Push(object? state) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData(LogLevel.Trace, "trce")]
    [InlineData(LogLevel.Debug, "dbug")]
    [InlineData(LogLevel.Information, "info")]
    [InlineData(LogLevel.Warning, "warn")]
    [InlineData(LogLevel.Error, "fail")]
    [InlineData(LogLevel.Critical, "crit")]
    [InlineData(LogLevel.None, "none")]
    public void Mensagem_escopo_e_excecao_saem_sem_documento_nem_token(LogLevel nivel, string marca)
    {
        using var saida = new StringWriter();
        var entrada = new LogEntry<string>(
            nivel, "Teste", new EventId(7), "cpf 123.456.789-09 e Bearer abc.def",
            new InvalidOperationException("cnpj 12.345.678/0001-95"), (s, _) => s);
        new FormatadorRedigido().Write(entrada, new Escopos(), saida);
        var linha = saida.ToString();
        Assert.StartsWith(marca + ": Teste[7] => CorrelationId:c-1 => busca [redigido]", linha, StringComparison.Ordinal);
        Assert.DoesNotContain("123.456.789-09", linha, StringComparison.Ordinal);
        Assert.DoesNotContain("12345678909", linha, StringComparison.Ordinal);
        Assert.DoesNotContain("12.345.678/0001-95", linha, StringComparison.Ordinal);
        Assert.DoesNotContain("abc.def", linha, StringComparison.Ordinal);
    }

    [Fact]
    public void Sem_escopo_nem_excecao()
    {
        using var saida = new StringWriter();
        new FormatadorRedigido().Write(new LogEntry<string>(LogLevel.Information, "T", default, "ok", null, (s, _) => s), null, saida);
        Assert.Equal("info: T[0] ok", saida.ToString().TrimEnd());
    }
}

// FR-012, FR-015, UC11: Swagger UI e saúde com MongoDB real.
public sealed class SaudeESwaggerTestes(MongoDoTeste mongo) : IClassFixture<MongoDoTeste>
{
    [Fact]
    public async Task Pronto_com_mongo_e_nao_pronto_sem_ele()
    {
        await using (var comMongo = FabricaDoBff.Local(mongo.Conexao))
        {
            using var pronto = await comMongo.CreateClient().GetAsync(new Uri("/saude/pronto", UriKind.Relative), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, pronto.StatusCode);
        }

        await using var semMongo = FabricaDoBff.Local();
        using var naoPronto = await semMongo.CreateClient().GetAsync(new Uri("/saude/pronto", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, naoPronto.StatusCode);
        using var vivo = await semMongo.CreateClient().GetAsync(new Uri("/saude/vivo", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, vivo.StatusCode);
    }

    [Fact]
    public async Task Swagger_serve_o_contrato_e_so_libera_try_it_out_no_local()
    {
        await using var local = FabricaDoBff.Local();
        var cliente = local.CreateClient();
        var contrato = await cliente.GetStringAsync(new Uri("/openapi/bff.yaml", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.StartsWith("openapi: 3.1.0", contrato, StringComparison.Ordinal);
        using var pagina = await cliente.GetAsync(new Uri("/swagger/index.html", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, pagina.StatusCode);
        var configLocal = await cliente.GetStringAsync(new Uri("/swagger/index.js", UriKind.Relative), TestContext.Current.CancellationToken);

        await using var portal = FabricaDoBff.Portal();
        var configPortal = await portal.CreateClient().GetStringAsync(new Uri("/swagger/index.js", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Contains("\"supportedSubmitMethods\":[]", configPortal.Replace(" ", "", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("\"supportedSubmitMethods\":[]", configLocal.Replace(" ", "", StringComparison.Ordinal), StringComparison.Ordinal);
    }
}
