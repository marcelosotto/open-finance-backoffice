extern alias dubles;

using System.Net;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Infra.Contrato;
using Backoffice.Bff.Testes.Infra;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Backoffice.Bff.Testes.Contrato;

// ADR-003, FR-017: toda operação com x-perfis e todo campo de resposta com x-classe.
public sealed class ExtensoesDoContratoTestes
{
    private static readonly ContratoDoBff Contrato = LeitorDoContrato.LerEmbutido();

    [Fact]
    public void Le_as_70_operacoes_do_contrato()
    {
        Assert.Equal(70, Contrato.Operacoes.Count);
        var eu = Contrato.PorOperationId["obterEu"];
        Assert.True(eu.SemCorte);
        Assert.Equal(Perfis.Todos, eu.Perfis.Order());
        Assert.True(Contrato.PorOperationId["saudeVivo"].Publica);
        Assert.Equal("PUT", Contrato.PorOperationId["alterarItemDeConfiguracao"].Metodo);
    }

    [Fact]
    public void A_classe_do_lado_do_ref_vale_para_o_campo()
    {
        var resultado = Contrato.PorOperationId["buscarCliente"].Resposta!;
        Assert.Equal(ClasseDeCampo.Cliente, resultado.Propriedades["corGeral"].Classe);
        var produto = resultado.Propriedades["secoes"].Itens!.Propriedades["bancos"].Itens!.Propriedades["produtos"].Itens!;
        Assert.Equal(ClasseDeCampo.Tecnico, produto.Propriedades["familia"].Classe);
        Assert.Equal(ClasseDeCampo.Cliente, produto.Propriedades["motivo"].Classe);
        Assert.Equal(ClasseDeCampo.Cliente, produto.Propriedades["motivo"].Propriedades["texto"].Classe);
    }

    [Fact]
    public void Toda_operacao_tem_x_perfis_valido()
    {
        var erradas = Contrato.Operacoes
            .Where(o => o.CodigosDePerfil is null || o.CodigosDePerfil.Any(c => !Perfis.TentarLer(c, out _)))
            .Select(o => o.OperationId);
        Assert.Empty(erradas);
    }

    [Fact]
    public void Todo_campo_de_resposta_tem_x_classe_valida()
    {
        var erros = new List<string>();
        foreach (var operacao in Contrato.Operacoes.Where(o => o.Resposta is not null))
        {
            Conferir(operacao.Resposta!, operacao.OperationId, erros, 0);
        }

        Assert.Empty(erros);
    }

    private static void Conferir(NoDeEsquema no, string caminho, List<string> erros, int profundidade)
    {
        if (profundidade > 12)
        {
            return;
        }

        foreach (var (nome, propriedade) in no.Propriedades)
        {
            if (propriedade.Classe is null)
            {
                erros.Add($"{caminho}.{nome}: x-classe '{propriedade.CodigoDaClasse}'");
            }

            Conferir(propriedade, $"{caminho}.{nome}", erros, profundidade + 1);
        }

        if (no.Itens is { } itens)
        {
            Conferir(itens, caminho + "[]", erros, profundidade + 1);
        }
    }

    [Fact]
    public void Leitor_converte_os_escalares_do_yaml()
    {
        var json = LeitorDoContrato.ParaJson("""
            a: true
            b: 12
            c: 1.5
            d: ~
            e: '12'
            f: texto
            g: -3
            """)!;
        Assert.Equal("""{"a":true,"b":12,"c":1.5,"d":null,"e":"12","f":"texto","g":-3}""", json.ToJsonString());
        Assert.Null(LeitorDoContrato.ParaJson(""));
    }

    [Fact]
    public void Exemplo_e_ref_circular_no_contrato()
    {
        var contrato = LeitorDoContrato.Ler("""
            openapi: 3.1.0
            paths:
              /a:
                get:
                  operationId: a
                  responses:
                    '201':
                      content:
                        application/json:
                          example: { ok: true }
                          schema: { $ref: '#/components/schemas/No' }
              /b:
                post:
                  responses:
                    '204': { description: vazio }
            components:
              schemas:
                No:
                  type: object
                  properties:
                    filho: { $ref: '#/components/schemas/No', x-classe: tecnico }
            """);
        var a = contrato.PorOperationId["a"];
        Assert.Equal(201, a.StatusDeSucesso);
        Assert.Equal("""{"ok":true}""", a.ExemploDaResposta!.ToJsonString());
        Assert.Equal(ClasseDeCampo.Tecnico, a.Resposta!.Propriedades["filho"].Classe);
        Assert.Null(contrato.PorOperationId["post /b"].Resposta);
        Assert.Null(contrato.PorOperationId["post /b"].CodigosDePerfil);
    }
}

// RNF03, FR-018: para toda rota e cada perfil, o corte não deixa classe proibida.
public sealed class CortePorPerfilTestes
{
    private static readonly ContratoDoBff Contrato = LeitorDoContrato.LerEmbutido();

    public static TheoryData<string, Perfil> Casos()
    {
        var casos = new TheoryData<string, Perfil>();
        foreach (var operacao in Contrato.Operacoes.Where(o => o.Resposta is not null && !o.SemCorte))
        {
            foreach (var perfil in Perfis.Todos)
            {
                casos.Add(operacao.OperationId, perfil);
            }
        }

        return casos;
    }

    [Theory]
    [MemberData(nameof(Casos))]
    public void Resposta_cortada_so_tem_classe_liberada(string operationId, Perfil perfil)
    {
        var esquema = Contrato.PorOperationId[operationId].Resposta!;
        var completo = GeradorDeExemplo.Gerar(esquema);
        var cortado = CortadorDeCampos.Cortar(completo, esquema, [perfil]);
        var presentes = CortadorDeCampos.ClassesPresentes(cortado, esquema);
        var liberadas = ClassesDeCampo.Liberadas([perfil]);
        Assert.True(presentes.IsSubsetOf(liberadas), $"{operationId} para {perfil}: sobrou {string.Join(", ", presentes.Except(liberadas))}");
        // Nada liberado some: todo campo de primeiro nível com classe liberada continua lá.
        var esperados = esquema.Propriedades
            .Where(p => p.Value.Classe is { } classe && liberadas.Contains(classe))
            .Select(p => p.Key)
            .Order(StringComparer.Ordinal);
        var ficaram = ((cortado as JsonObject)?.Select(p => p.Key) ?? []).Order(StringComparer.Ordinal);
        Assert.Equal(esperados, ficaram);
    }
}

// contracts/dubles.md: o dublê responde pelo contrato do módulo.
public sealed class DubleTestes
{
    private sealed class FabricaDoDuble(string contrato, string? respostas = null) : WebApplicationFactory<dubles::Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Dubles:Contrato", Path.Combine(AppContext.BaseDirectory, "contratos", contrato));
            if (respostas is not null)
            {
                builder.UseSetting("Dubles:Respostas", Path.Combine(AppContext.BaseDirectory, "respostas", respostas));
            }
        }
    }

    [Fact]
    public async Task Responde_pelo_arquivo_com_datas_relativas()
    {
        await using var fabrica = new FabricaDoDuble("validador-pcm.yaml", "pcm.json");
        var cliente = fabrica.CreateClient();
        using var corpo = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        using var resposta = await cliente.PostAsync(new Uri("/api/v1/chamadas/consultas", UriKind.Relative), corpo, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var texto = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("{{", texto, StringComparison.Ordinal);
        var quando = DateTimeOffset.Parse(JsonNode.Parse(texto)!["itens"]![0]!["timestamp"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(DateTimeOffset.UtcNow - quando, TimeSpan.FromHours(19), TimeSpan.FromHours(21));
        using var nomes = await cliente.GetAsync(new Uri("/api/v1/participantes", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Contains("Banco Alfa", await nomes.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    // ADR-012: os fluxos da consulta trazem o resultado da coleta, com sucesso, falha e quarentena.
    [Fact]
    public async Task Coletor_devolve_o_resultado_da_coleta_na_consulta()
    {
        await using var fabrica = new FabricaDoDuble("coletor-operacao.yaml", "coletor.json");
        var cliente = fabrica.CreateClient();
        using var corpo = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        using var resposta = await cliente.PostAsync(new Uri("/api/v1/consentimentos/consultas", UriKind.Relative), corpo, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var fluxos = JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!["itens"]!.AsArray()
            .SelectMany(c => c!["fluxos"]!.AsArray()).ToList();
        Assert.Contains(fluxos, f => f!["ultimoDesfecho"]!.GetValue<string>() == "sucesso" && f["dataCoberta"] is not null);
        Assert.Contains(fluxos, f => f!["ultimoCodigoDeErro"]?.GetValue<string>() == "503" && f["falhasSeguidas"]!.GetValue<int>() >= 2);
        Assert.Contains(fluxos, f => f!["estado"]!.GetValue<string>() == "em_quarentena");
        Assert.Contains(fluxos, f => f!["ultimoDesfecho"]!.GetValue<string>() == "timeout");
        Assert.All(fluxos, f => Assert.DoesNotContain("{{", f!["ultimaColetaEm"]!.GetValue<string>(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("coletor-operacao.yaml", "/api/v1/saude")]
    [InlineData("coletor-operacao.yaml", "/api/v1/fluxos/resumo")]
    [InlineData("validador-mqd.yaml", "/api/v1/indicadores/previa-iqd")]
    [InlineData("validador-pcm.yaml", "/api/v1/indicadores")]
    public async Task Responde_a_rota_do_contrato_com_exemplo(string contrato, string rota)
    {
        await using var fabrica = new FabricaDoDuble(contrato);
        var cliente = fabrica.CreateClient();
        using var resposta = await cliente.GetAsync(new Uri(rota, UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.IsType<JsonObject>(JsonNode.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
        using var vivo = await cliente.GetAsync(new Uri("/saude/vivo", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, vivo.StatusCode);
        using var fora = await cliente.GetAsync(new Uri("/fora/do/contrato", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, fora.StatusCode);
    }
}
