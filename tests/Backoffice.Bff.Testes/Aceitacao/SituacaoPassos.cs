using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Reqnroll;

namespace Backoffice.Bff.Testes.Aceitacao;

/// <summary>Passos de situacao-e-coleta.feature (T00, T30, T31, T34, T40; spec 003).</summary>
[Binding]
public sealed partial class SituacaoPassos(ContextoDaBusca c)
{
    private static readonly string[] Bancos = ["Banco Alfa", "Banco Lento", "Banco Beta"];

    private static readonly string[] Estados = ["ativo", "desligado", "em_quarentena", "bloqueado"];

    private DateTimeOffset Agora => c.Relogio.GetUtcNow();

    // ---------- Dado

    [Given("que a coleta conhece o Banco Alfa, o Banco Lento e o Banco Beta")]
    public void DadoOsBancosDaColeta() => Saude("verde");

    [Given("que o Coletor está verde e os três bancos estão verdes")]
    public void DadoTudoVerde() => Saude("verde");

    [Given("que o Coletor está amarelo e o Banco Lento está amarelo com {int} horas de atraso desde as {word}")]
    public void DadoAtraso(int horas, string desde)
    {
        Saude("amarelo", ("Banco Lento", "amarelo", horas * 60, 0));
        var (h, m) = (int.Parse(desde[..2], System.Globalization.CultureInfo.InvariantCulture), int.Parse(desde[3..], System.Globalization.CultureInfo.InvariantCulture));
        // A hora do alerta em Brasília, no dia do relógio dos testes.
        var abertoEm = new DateTimeOffset(Agora.UtcDateTime.Date, TimeSpan.Zero).AddHours(h + 3).AddMinutes(m);
        c.Modulos.Alertas.Add(new JsonObject
        {
            ["alertaId"] = "a-1",
            ["tipo"] = "atraso-da-coleta",
            ["nivel"] = "amarelo",
            ["estado"] = "aberto",
            ["abertoEm"] = ContextoDaBusca.Data(abertoEm),
            ["transmissora"] = BancosDeTeste.Pelo("Banco Lento").Org,
            ["detalhe"] = "Atraso acima do limite",
        });
    }

    [Given("que a última releitura da lista falhou com {string}")]
    public void DadoReleituraQueFalhou(string falha)
    {
        Saude("verde");
        c.Modulos.SaudeDoColetor!["releitura"] = new JsonObject
        {
            ["ultima"] = new JsonObject
            {
                ["tipo"] = "mudancas",
                ["inicio"] = ContextoDaBusca.Data(Agora.AddMinutes(-2)),
                ["fim"] = ContextoDaBusca.Data(Agora.AddMinutes(-2).AddSeconds(9)),
                ["resultado"] = "falha",
                ["lidos"] = 0,
                ["gravados"] = 0,
                ["falha"] = falha,
            },
            ["ultimaComSucessoEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-5)),
        };
    }

    [Given("que o Coletor está vermelho e o Banco Beta está vermelho com fluxos em quarentena")]
    public void DadoColetaParada() => Saude("vermelho", ("Banco Beta", "vermelho", 0, 3));

    [Given("que o Coletor não responde")]
    public void DadoColetorNaoResponde()
    {
        c.Modulos.AtrasoDoColetor = TimeSpan.FromSeconds(3);
        Saude("verde");
    }

    [Given("que o Simulador responde")]
    public void DadoSimuladorResponde() => c.Modulos.SimuladorFora = false;

    [Given("que o Simulador não responde")]
    public void DadoSimuladorNaoResponde() => c.Modulos.SimuladorFora = true;

    [Given("que este ambiente não tem Simulador")]
    public void DadoSemSimulador() => c.SemSimulador = true;

    [Given("que o Banco Beta tem um fluxo em quarentena")]
    public void DadoFluxoEmQuarentena() => c.Modulos.Fluxos.Add(new JsonObject
    {
        ["fluxoId"] = "f-1",
        ["transmissora"] = BancosDeTeste.Pelo("Banco Beta").Org,
        ["consentId"] = "urn:bancobeta:B7731",
        ["resourceId"] = "r-beta-conta",
        ["familia"] = "accounts",
        ["fluxo"] = "contas-saldos",
        ["estado"] = "em_quarentena",
        ["falhasSeguidas"] = 6,
        ["ultimoDesfecho"] = "5xx",
        ["ultimoCodigoDeErro"] = null,
        ["ultimaColetaEm"] = ContextoDaBusca.Data(Agora.AddHours(-1)),
    });

    [Given("que o Coletor tem um fluxo em cada estado")]
    public void DadoUmFluxoEmCadaEstado()
    {
        var beta = BancosDeTeste.Pelo("Banco Beta").Org;
        foreach (var estado in Estados)
        {
            c.Modulos.Fluxos.Add(new JsonObject
            {
                ["fluxoId"] = $"f-{estado}",
                ["transmissora"] = beta,
                ["consentId"] = "urn:bancobeta:B7731",
                ["resourceId"] = $"r-beta-{estado}",
                ["familia"] = "contas",
                ["fluxo"] = "transacoes",
                ["estado"] = estado,
                ["motivo"] = estado == "desligado" ? "fluxo_desligado" : null,
                ["periodicidade"] = "P1D",
                ["dataCoberta"] = "2026-11-22",
                ["ultimaColetaEm"] = ContextoDaBusca.Data(Agora.AddHours(-26)),
                ["ultimoDesfecho"] = "timeout",
                ["ultimoCodigoDeErro"] = null,
                ["falhasSeguidas"] = 2,
                ["proximoVencimento"] = estado == "ativo" ? ContextoDaBusca.Data(Agora.AddMinutes(-45)) : null,
                ["atrasoMinutos"] = estado == "ativo" ? 45 : 0,
                ["campoQueOContratoNaoTem"] = "x",
            });
        }
    }

    [Given("que o Banco Beta está cadastrado no Coletor")]
    public void DadoBetaCadastrado()
    {
        var beta = BancosDeTeste.Pelo("Banco Beta").Org;
        c.Modulos.TransmissorasDoColetor[beta] = (new JsonObject { ["organisationId"] = beta, ["nome"] = "Banco Beta", ["ativa"] = true }, 1);
    }

    [Given("que o Coletor tem o resumo dos fluxos do Banco Beta")]
    public void DadoOResumoDosFluxos()
    {
        var beta = BancosDeTeste.Pelo("Banco Beta").Org;
        static JsonObject Contagem() => new()
        {
            ["total"] = 10,
            ["ativos"] = 6,
            ["desligados"] = 1,
            ["emQuarentena"] = 1,
            ["bloqueados"] = 2,
            ["vencidos"] = 2,
        };

        // Sem cadastro do lado do Coletor, o nome vem igual ao id; o BFF põe o nome cadastrado.
        var item = Contagem();
        item["organisationId"] = beta;
        item["nome"] = beta;
        item["ativa"] = true;
        item["vencidoMaisAntigoEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-45));
        item["atrasoMinutos"] = 45;
        item["ultimaColetaEm"] = ContextoDaBusca.Data(Agora.AddMinutes(-3));
        var familia = Contagem();
        familia["familia"] = "contas";
        item["familias"] = new JsonArray(familia);
        c.Modulos.ResumoDosFluxos = new JsonObject
        {
            ["atualizadoEm"] = ContextoDaBusca.Data(Agora),
            ["totais"] = Contagem(),
            ["itens"] = new JsonArray(item),
        };
    }

    [Given("que o Simulador tem o {string} e o {string}")]
    public void DadoBancosDoSimulador(string primeiro, string segundo)
    {
        foreach (var nome in new[] { primeiro, segundo })
        {
            c.Modulos.BancosDoSimulador.Add(new JsonObject
            {
                ["endereco"] = nome.ToLowerInvariant().Replace(' ', '-'),
                ["nome"] = nome,
                ["perfil"] = "estavel",
                ["situacao"] = "ativa",
                ["anomaliasLigadas"] = new JsonArray(),
            });
        }
    }

    private void Saude(string semaforo, params (string Banco, string Cor, int Atraso, int Quarentena)[] diferentes)
    {
        c.Modulos.SaudeDoColetor = new JsonObject
        {
            ["semaforo"] = semaforo,
            ["motivo"] = "motivo técnico do Coletor",
            ["atualizadoEm"] = ContextoDaBusca.Data(Agora),
            ["transmissoras"] = new JsonArray([.. Bancos.Select(nome =>
            {
                var diferente = diferentes.FirstOrDefault(d => d.Banco == nome);
                return (JsonNode)new JsonObject
                {
                    ["organisationId"] = BancosDeTeste.Pelo(nome).Org,
                    ["nome"] = nome,
                    ["cor"] = diferente.Banco is null ? "verde" : diferente.Cor,
                    ["vencidos"] = 12,
                    ["atrasoMinutos"] = diferente.Banco is null ? 2 : diferente.Atraso,
                    ["coletasUltimaHora"] = 1230,
                    ["respostas429"] = 0,
                    ["respostas423"] = 0,
                    ["respostas529"] = 0,
                    ["taxaDeErro"] = 0.004,
                    ["emQuarentena"] = diferente.Banco is null ? 0 : diferente.Quarentena,
                    ["bloqueados"] = 0,
                };
            })]),
            ["captura"] = new JsonObject { ["chamadasPorResultado"] = new JsonObject { ["2xx"] = 100 } },
            ["envio"] = new JsonObject { ["bufferTamanho"] = 0, ["bufferIdadeMaisAntigoSegundos"] = 0 },
            ["baseDeTransacoes"] = new JsonObject { ["gravadosUltimaHora"] = 10, ["falhasUltimaHora"] = 0 },
            ["instancias"] = new JsonObject { ["ativas"] = 3, ["paradas"] = 0 },
        };
    }

    // ---------- Quando

    [When("{string} com o perfil {string} abre a situação da plataforma")]
    public Task QuandoAbreASituacao(string usuario, string perfil) => Abrir(usuario, perfil, "/v1/situacao");

    [When("{string} com o perfil {string} abre a saúde do Coletor")]
    public Task QuandoAbreASaude(string usuario, string perfil) => Abrir(usuario, perfil, "/v1/coletor/saude");

    [When("{string} com o perfil {string} lista os fluxos {string}")]
    public Task QuandoListaOsFluxos(string usuario, string perfil, string estado) =>
        Abrir(usuario, perfil, estado.Length == 0 ? "/v1/coletor/fluxos" : $"/v1/coletor/fluxos?estado={estado}");

    [When("{string} com o perfil {string} lista os fluxos pela consulta {string}")]
    public Task QuandoListaOsFluxosPelaConsulta(string usuario, string perfil, string consulta) =>
        Abrir(usuario, perfil, $"/v1/coletor/fluxos?{consulta}");

    [When("{string} com o perfil {string} abre o resumo dos fluxos")]
    public Task QuandoAbreOResumo(string usuario, string perfil) => Abrir(usuario, perfil, "/v1/coletor/fluxos/resumo");

    [When("{string} com o perfil {string} lista os bancos do Simulador")]
    public Task QuandoListaOsBancos(string usuario, string perfil) => Abrir(usuario, perfil, "/v1/simulador/bancos");

    private Task Abrir(string usuario, string perfil, string caminho)
    {
        c.Usuario = usuario;
        c.Perfil = perfil;
        return c.Obter(caminho);
    }

    // ---------- Então

    private JsonNode Bloco(string nome) =>
        c.Corpo!["blocos"]!.AsArray().Single(b => b!["nome"]!.GetValue<string>() == nome)!;

    [Then("o bloco {string} deve estar {word} com a frase {string}")]
    public void EntaoOBloco(string nome, string cor, string frase)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var bloco = Bloco(nome);
        Assert.Equal(cor, bloco["cor"]!.GetValue<string>());
        Assert.Equal(frase, bloco["frase"]!["texto"]!.GetValue<string>());
    }

    [Then("o bloco {string} deve dizer {string}")]
    public void EntaoOBlocoDeveDizer(string nome, string desde) => Assert.Equal(desde, Bloco(nome)["desde"]!.GetValue<string>());

    [Then("o banco {string} deve estar {word} com a frase {string}")]
    public void EntaoOBanco(string nome, string cor, string frase)
    {
        var banco = c.Corpo!["bancos"]!.AsArray().Single(b => b!["banco"]!.GetValue<string>() == nome)!;
        Assert.Equal(cor, banco["cor"]!.GetValue<string>());
        Assert.Equal(frase, banco["frase"]!["texto"]!.GetValue<string>());
    }

    [Then("a cor geral deve ser verde, com informação faltando")]
    public void EntaoVerdeComFalta()
    {
        Assert.Equal("verde", c.Corpo!["cor"]!.GetValue<string>());
        Assert.True(c.Corpo["informacaoFaltando"]!.GetValue<bool>());
        Assert.Equal("ST-21", c.Corpo["frase"]!["codigo"]!.GetValue<string>());
    }

    [Then("a cor geral deve ser {word}")]
    public void EntaoACorGeral(string cor) => Assert.Equal(cor, c.Corpo!["cor"]!.GetValue<string>());

    [Then("a frase geral deve ser {string}")]
    public void EntaoAFraseGeral(string frase) => Assert.Equal(frase, c.Corpo!["frase"]!["texto"]!.GetValue<string>());

    [Then("o texto {string} deve ser {string}")]
    public void EntaoOTextoDeveSer(string bloco, string texto)
    {
        Assert.Equal("o que dizer ao cliente", bloco);
        Assert.Equal(texto, c.Corpo!["oQueDizer"]!["texto"]!.GetValue<string>());
    }

    [Then("a resposta deve chegar em até {int} segundos")]
    public void EntaoEmAte(int segundos)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.True(c.UltimaDuracao < TimeSpan.FromSeconds(segundos), $"levou {c.UltimaDuracao}");
    }

    [Then("não deve haver o bloco {string}")]
    public void EntaoSemOBloco(string nome) =>
        Assert.DoesNotContain(c.Corpo!["blocos"]!.AsArray(), b => b!["nome"]!.GetValue<string>() == nome);

    [Then("o resumo para copiar deve ter a hora, a cor e a frase de cada bloco e de cada banco")]
    public void EntaoOResumoTemTudo()
    {
        var resumo = c.Corpo!["resumoParaCopiar"]!.GetValue<string>();
        Assert.StartsWith("Situação da plataforma em 23/11 às 09:00 (horário de Brasília)", resumo, StringComparison.Ordinal);
        foreach (var bloco in c.Corpo["blocos"]!.AsArray())
        {
            Assert.Contains($"{bloco!["nome"]}: ", resumo, StringComparison.Ordinal);
            Assert.Contains(bloco["frase"]!["texto"]!.GetValue<string>(), resumo, StringComparison.Ordinal);
        }

        foreach (var banco in c.Corpo["bancos"]!.AsArray())
        {
            Assert.Contains($"{banco!["banco"]}: ", resumo, StringComparison.Ordinal);
        }

        Assert.Contains("Coleta: Atenção.", resumo, StringComparison.Ordinal);
    }

    [Then("o resumo não deve ter identificador técnico, status HTTP nem nome de campo")]
    public void EntaoOResumoSemNadaTecnico()
    {
        var resumo = c.Corpo!["resumoParaCopiar"]!.GetValue<string>();
        Assert.DoesNotMatch(NadaTecnico(), resumo);
        Assert.DoesNotContain(BancosDeTeste.Pelo("Banco Lento").Org, resumo, StringComparison.Ordinal);
    }

    [Then("a resposta deve ter os blocos e os bancos")]
    public void EntaoTemBlocosEBancos()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(["coleta", "simulador", "mqd", "pcm"], c.Corpo!["blocos"]!.AsArray().Select(b => b!["codigo"]!.GetValue<string>()));
        Assert.Equal(3, c.Corpo["bancos"]!.AsArray().Count);
        Assert.False(string.IsNullOrWhiteSpace(c.Corpo["resumoParaCopiar"]!.GetValue<string>()));
    }

    [Then("a resposta deve trazer o atraso de {int} minutos do {string}")]
    public void EntaoOAtraso(int minutos, string banco)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var linha = c.Corpo!["transmissoras"]!.AsArray().Single(t => t!["nome"]!.GetValue<string>() == banco)!;
        Assert.Equal(minutos, linha["atrasoMinutos"]!.GetValue<int>());
        Assert.Equal("amarelo", c.Corpo["semaforo"]!.GetValue<string>());
        Assert.Equal(3, c.Corpo["instancias"]!["ativas"]!.GetValue<int>());
    }

    [Then("a resposta deve trazer o alerta aberto do {string}")]
    public void EntaoOAlerta(string banco) =>
        Assert.Contains(c.Corpo!["alertasAbertos"]!.AsArray(), a => a!["banco"]?.GetValue<string>() == banco);

    [Then("a releitura deve trazer a falha e a última que deu certo")]
    public void EntaoAReleitura()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var releitura = c.Corpo!["releitura"]!;
        Assert.Equal("falha", releitura["ultima"]!["resultado"]!.GetValue<string>());
        Assert.Equal("mudancas", releitura["ultima"]!["tipo"]!.GetValue<string>());
        Assert.Equal(0, releitura["ultima"]!["gravados"]!.GetValue<int>());
        Assert.Equal(ContextoDaBusca.Data(Agora.AddMinutes(-5)), releitura["ultimaComSucessoEm"]!.GetValue<string>());
    }

    [Then("o motivo da falha deve aparecer")]
    public void EntaoOMotivoAparece() =>
        Assert.Contains("NameResolutionError", c.Corpo!["releitura"]!["ultima"]!["falha"]!.GetValue<string>(), StringComparison.Ordinal);

    [Then("o motivo da falha não deve aparecer")]
    public void EntaoOMotivoNaoAparece() => Assert.Null(c.Corpo!["releitura"]!["ultima"]!["falha"]);

    [Then("a resposta não deve ter {string}")]
    public void EntaoSemOCampo(string campo) => Assert.DoesNotContain(campo, c.Corpo!.ToJsonString(), StringComparison.Ordinal);

    [Then("a resposta da coleta deve ser {int}")]
    public void EntaoAResposta(int status)
    {
        Assert.Equal(status, (int)c.Resposta!.StatusCode);
        Assert.Equal("application/problem+json", c.Resposta.Content.Headers.ContentType!.MediaType);
    }

    [Then("a resposta deve ter {int} fluxo do {string}")]
    public void EntaoOsFluxos(int quantidade, string banco)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var itens = c.Corpo!["itens"]!.AsArray();
        Assert.Equal(quantidade, itens.Count);
        Assert.All(itens, f => Assert.Equal(BancosDeTeste.Pelo(banco).Org, f!["transmissora"]!.GetValue<string>()));
    }

    [Then("cada transmissora da saúde deve trazer o organisationId dela")]
    public void EntaoASaudeTemOrganisationId()
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var transmissoras = c.Corpo!["transmissoras"]!.AsArray();
        Assert.Equal(Bancos.Length, transmissoras.Count);
        Assert.All(transmissoras, t => Assert.Equal(
            BancosDeTeste.Pelo(t!["nome"]!.GetValue<string>()).Org, t["organisationId"]!.GetValue<string>()));
    }

    [Then("a resposta deve ter os fluxos {string}")]
    public void EntaoOsFluxosNosEstados(string estados)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(estados.Split(", "), c.Corpo!["itens"]!.AsArray().Select(f => f!["estado"]!.GetValue<string>()));
        Assert.True(c.Corpo.AsObject().ContainsKey("proximoCursor"));
    }

    [Then("o campo com erro deve ser {string}")]
    public void EntaoOCampoComErro(string campo) =>
        Assert.Equal(campo, c.Corpo!["errors"]![0]!["campo"]!.GetValue<string>());

    private System.Collections.Specialized.NameValueCollection ConsultaAoColetor()
    {
        var pedido = c.Modulos.Pedidos.Single(p => p.Modulo == "coletor" && new Uri(p.Url).AbsolutePath == "/api/v1/fluxos");
        return System.Web.HttpUtility.ParseQueryString(new Uri(pedido.Url).Query);
    }

    [Then("o Coletor deve receber {string}")]
    public void EntaoOColetorRecebe(string filtros)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var consulta = ConsultaAoColetor();
        foreach (var par in filtros.Split(", "))
        {
            var igual = par.IndexOf('=', StringComparison.Ordinal);
            Assert.Equal(par[(igual + 1)..], consulta[par[..igual]]);
        }
    }

    [Then("o Coletor não deve receber {string}")]
    public void EntaoOColetorNaoRecebe(string nome) => Assert.Null(ConsultaAoColetor()[nome]);

    [Then("o fluxo ativo deve vir com o nome {string}, o organisationId e os campos da agenda")]
    public void EntaoOFluxoDaAgenda(string nome)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        var fluxo = c.Corpo!["itens"]!.AsArray().Single()!.AsObject();
        Assert.Equal(nome, fluxo["transmissora"]!.GetValue<string>());
        Assert.Equal(BancosDeTeste.Pelo(nome).Org, fluxo["organisationId"]!.GetValue<string>());
        Assert.Equal("transacoes", fluxo["fluxo"]!.GetValue<string>());
        Assert.Equal("P1D", fluxo["periodicidade"]!.GetValue<string>());
        Assert.Equal("2026-11-22", fluxo["dataCoberta"]!.GetValue<string>());
        Assert.Equal(ContextoDaBusca.Data(Agora.AddMinutes(-45)), fluxo["proximoVencimento"]!.GetValue<string>());
        Assert.Equal(45, fluxo["atrasoMinutos"]!.GetValue<int>());
        Assert.True(fluxo.ContainsKey("motivo"));
        Assert.Null(fluxo["motivo"]);

        // O corte do contrato tira o que o contrato não traz.
        Assert.False(fluxo.ContainsKey("campoQueOContratoNaoTem"));
    }

    [Then("o resumo deve trazer o {string} com o organisationId, os números e as famílias")]
    public void EntaoOResumo(string nome)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal(10, c.Corpo!["totais"]!["total"]!.GetValue<int>());
        var item = c.Corpo["itens"]!.AsArray().Single()!;
        Assert.Equal(nome, item["nome"]!.GetValue<string>());
        Assert.Equal(BancosDeTeste.Pelo(nome).Org, item["organisationId"]!.GetValue<string>());
        Assert.Equal(2, item["vencidos"]!.GetValue<int>());
        Assert.Equal(45, item["atrasoMinutos"]!.GetValue<int>());
        Assert.True(item["ativa"]!.GetValue<bool>());
        Assert.Equal("contas", item["familias"]![0]!["familia"]!.GetValue<string>());
        Assert.Equal(6, item["familias"]![0]!["ativos"]!.GetValue<int>());
    }

    [Then("a resposta deve ter os bancos {string} e {string}")]
    public void EntaoOsBancosDoSimulador(string primeiro, string segundo)
    {
        Assert.Equal(HttpStatusCode.OK, c.Resposta!.StatusCode);
        Assert.Equal([primeiro, segundo], c.Corpo!["itens"]!.AsArray().Select(b => b!["nome"]!.GetValue<string>()));
    }

    [GeneratedRegex(@"\b[1-5]\d\d\b|[a-z]+[A-Z][a-zA-Z]*|[{}\[\]""]|[0-9a-f]{8}-[0-9a-f]{4}|urn:")]
    private static partial Regex NadaTecnico();
}
