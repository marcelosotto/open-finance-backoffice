using System.Text.Json.Nodes;
using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Testes.Configuracao;

// RN31, RN38, T40, T41, T42: cadastros do Simulador (spec 008).
public sealed class CadastroDoSimuladorTestes
{
    private static JsonObject Valor(string json) => JsonNode.Parse(json)!.AsObject();

    private static string[] Campos(IReadOnlyList<ErroDoValor> erros) => [.. erros.Select(e => e.Campo)];

    [Theory]
    [InlineData("simulador.instituicoes.banco-lento", "simulador.instituicoes", "banco-lento")]
    [InlineData("simulador.massa-perfis.cliente-comum", "simulador.massa-perfis", "cliente-comum")]
    [InlineData("simulador.cenarios-regras.r-abc123", "simulador.cenarios-regras", "r-abc123")]
    public void Membro_da_chave(string chave, string colecao, string id) =>
        Assert.Equal(new MembroDoSimulador(colecao, id), CadastroDoSimulador.Membro(chave));

    [Theory]
    [InlineData("simulador.massa-perfis.Maiuscula")]
    [InlineData("simulador.massa-perfis.")]
    [InlineData("simulador.instituicoes")]
    [InlineData("coletor.cota")]
    [InlineData(null)]
    public void Chave_que_nao_e_membro(string? chave) => Assert.Null(CadastroDoSimulador.Membro(chave));

    [Fact]
    public void Catalogos()
    {
        Assert.Equal(12, CadastroDoSimulador.Produtos.Count);
        Assert.Equal(10, CadastroDoSimulador.Lancamentos.Count);
        Assert.Equal(3, CadastroDoSimulador.Colecoes.Count);
        Assert.True(CadastroDoSimulador.EhPronto("cliente-comum"));
        Assert.False(CadastroDoSimulador.EhPronto("meu-perfil"));
    }

    [Fact]
    public void Versao_nao_depende_da_ordem_nem_dos_nulos()
    {
        var versao = CadastroDoSimulador.Versao(Valor("""{"a":1,"b":[1,2],"c":null,"d":{"y":1,"x":2}}"""));
        Assert.Matches("^\"[0-9a-f]{16}\"$", versao);
        Assert.Equal(versao, CadastroDoSimulador.Versao(Valor("""{"d":{"x":2,"y":1},"b":[1,2],"a":1}""")));
        Assert.NotEqual(versao, CadastroDoSimulador.Versao(Valor("""{"a":2,"b":[1,2],"d":{"x":2,"y":1}}""")));
        Assert.Equal("null", CadastroDoSimulador.Canonico(null));
    }

    [Fact]
    public void Banco_novo_valido_e_invalido()
    {
        Assert.Empty(CadastroDoSimulador.ConferirBanco(Valor("""{"nome":"Banco Novo","perfil":"lento","publico":"PF","produtos":["contas"]}"""), true));
        Assert.Equal(["nome"], Campos(CadastroDoSimulador.ConferirBanco(Valor("{}"), true)));
        Assert.Empty(CadastroDoSimulador.ConferirBanco(Valor("{}"), false));
        Assert.Equal(["nome", "perfil", "publico", "produtos", "situacao"], Campos(CadastroDoSimulador.ConferirBanco(
            Valor("""{"nome":" ","perfil":"","publico":"outro","produtos":["contas","contas"],"situacao":"inativa"}"""), false)));
        Assert.Equal(["produtos"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"produtos":[]}"""), false)));
        Assert.Equal(["produtos"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"produtos":"contas"}"""), false)));
        Assert.Equal(["produtos"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"produtos":["pix"]}"""), false)));
        Assert.Equal(["produtos"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"produtos":[1]}"""), false)));
        Assert.Empty(CadastroDoSimulador.ConferirBanco(Valor("""{"situacao":"ativa"}"""), false));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.ConferirBanco(null!, false));
    }

    [Fact]
    public void Limites_do_banco()
    {
        Assert.Empty(CadastroDoSimulador.ConferirBanco(Valor("""{"limites":{"qca":0,"capacidadeTps":300,"limiteOperacionalLigado":false}}"""), false));
        Assert.Empty(CadastroDoSimulador.ConferirBanco(Valor("""{"limites":{}}"""), false));
        Assert.Equal(["limites.qca", "limites.capacidadeTps", "limites.limiteOperacionalLigado"], Campos(CadastroDoSimulador.ConferirBanco(
            Valor("""{"limites":{"qca":-1,"capacidadeTps":299,"limiteOperacionalLigado":"sim"}}"""), false)));
        Assert.Equal(["limites.qca", "limites.capacidadeTps"], Campos(CadastroDoSimulador.ConferirBanco(
            Valor("""{"limites":{"qca":1.5,"capacidadeTps":"300"}}"""), false)));
        Assert.Equal(["limites"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"limites":5}"""), false)));
        Assert.Equal(["limites.limiteOperacionalLigado"], Campos(CadastroDoSimulador.ConferirBanco(Valor("""{"limites":{"limiteOperacionalLigado":{}}}"""), false)));
    }

    [Fact]
    public void Patch_do_banco_leva_so_o_que_mudou()
    {
        var detalhe = Valor("""{"nome":"Banco Alfa","publico":"ambos","produtos":["contas"],"limites":{"qca":0,"capacidadeTps":300,"tpm":{"media":1}}}""");
        var patch = CadastroDoSimulador.PatchDoBanco(detalhe,
            Valor("""{"nome":"Banco Alfa","publico":"PF","produtos":["contas","cartoes"],"perfil":"lento","limites":{"qca":0,"capacidadeTps":500,"x":null}}"""));
        Assert.Equal("""{"publico":"PF","produtos":["contas","cartoes"],"limites":{"capacidadeTps":500}}""", patch!.ToJsonString());
        Assert.Null(CadastroDoSimulador.PatchDoBanco(detalhe, Valor("""{"nome":"Banco Alfa","limites":{"qca":0}}""")));
        Assert.Equal("""{"limites":{"qca":3}}""", CadastroDoSimulador.PatchDoBanco(Valor("{}"), Valor("""{"limites":{"qca":3}}"""))!.ToJsonString());
        Assert.Null(CadastroDoSimulador.PatchDoBanco(detalhe, Valor("""{"publico":"ambos"}""")));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.PatchDoBanco(null!, detalhe));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.PatchDoBanco(detalhe, null!));
    }

    private const string PerfilValido =
        """{"nome":"meu-perfil","transacoesMin":0,"transacoesMax":4,"valorMin":10,"valorMax":2000,"saldoInicial":5000,"tiposDeLancamento":["PIX"],"produtos":["contas"]}""";

    [Fact]
    public void Perfil_de_dados_valido_e_invalido()
    {
        Assert.Empty(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido), true));
        Assert.Equal(["nome"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido.Replace("meu-perfil", "Meu Perfil", StringComparison.Ordinal)), true)));
        Assert.Empty(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido.Replace("meu-perfil", "Meu Perfil", StringComparison.Ordinal)), false));
        Assert.Equal(["transacoesMin", "valorMin"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(
            """{"transacoesMin":5,"transacoesMax":4,"valorMin":3000,"valorMax":2000,"saldoInicial":0,"tiposDeLancamento":["PIX"],"produtos":["contas"]}"""), false)));
        Assert.Equal(["transacoesMin", "transacoesMax", "valorMin", "valorMax", "saldoInicial", "produtos"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(
            """{"transacoesMin":1.5,"transacoesMax":-1,"valorMin":-1,"valorMax":"x","saldoInicial":-5,"tiposDeLancamento":[],"produtos":[]}"""), false)));
        Assert.Equal(["tiposDeLancamento"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(
            """{"transacoesMin":0,"transacoesMax":2,"valorMin":0,"valorMax":0,"saldoInicial":0,"tiposDeLancamento":[],"produtos":["contas"]}"""), false)));
        Assert.Equal(["tiposDeLancamento"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(
            """{"transacoesMin":0,"transacoesMax":0,"valorMin":0,"valorMax":0,"saldoInicial":0,"tiposDeLancamento":["PAGAMENTO"],"produtos":["contas"]}"""), false)));
        Assert.Empty(CadastroDoSimulador.ConferirPerfil(Valor(
            """{"transacoesMin":0,"transacoesMax":0,"valorMin":0,"valorMax":0,"saldoInicial":0,"tiposDeLancamento":[],"produtos":["contas"]}"""), false));
        Assert.Empty(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido.Replace("\"transacoesMax\":4", "\"transacoesMax\":100", StringComparison.Ordinal)), false));
        Assert.Equal(["transacoesMax"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido.Replace("\"transacoesMax\":4", "\"transacoesMax\":101", StringComparison.Ordinal)), false)));
        Assert.Equal(["nome"], Campos(CadastroDoSimulador.ConferirPerfil(Valor(PerfilValido.Replace("\"nome\":\"meu-perfil\",", string.Empty, StringComparison.Ordinal)), true)));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.ConferirPerfil(null!, true));
    }

    [Fact]
    public void Corpo_do_perfil_sem_nome_nem_origem()
    {
        var corpo = CadastroDoSimulador.CorpoDoPerfil(Valor("""{"nome":"x","origem":"criado","saldoInicial":1}"""));
        Assert.Equal("""{"saldoInicial":1}""", corpo.ToJsonString());
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.CorpoDoPerfil(null!));
    }

    [Theory]
    [InlineData("""{"tipo":"status","status":500}""")]
    [InlineData("""{"tipo":"status","status":200}""")]
    [InlineData("""{"tipo":"indisponibilidade","resultado":"corte"}""")]
    [InlineData("""{"tipo":"latencia","latenciaMs":16000}""")]
    [InlineData("""{"tipo":"defeito","defeito":"enum-invalido"}""")]
    [InlineData("""{"tipo":"transporte","falha":"json-invalido"}""")]
    public void Regra_valida_por_tipo_de_efeito(string efeito) =>
        Assert.Empty(CadastroDoSimulador.ConferirRegra(Valor($$"""{"nome":"regra-1","instituicao":"banco-alfa","efeito":{{efeito}},"frequenciaPct":50,"inicio":"2026-11-28T10:00:00Z","fim":"2026-11-28T11:00:00Z"}""")));

    [Theory]
    [InlineData("""{"tipo":"status","status":302}""", "efeito.status")]
    [InlineData("""{"tipo":"status","status":500.5}""", "efeito.status")]
    [InlineData("""{"tipo":"status"}""", "efeito.status")]
    [InlineData("""{"tipo":"indisponibilidade","resultado":"502"}""", "efeito.resultado")]
    [InlineData("""{"tipo":"latencia","latenciaMs":-1}""", "efeito.latenciaMs")]
    [InlineData("""{"tipo":"defeito","defeito":""}""", "efeito.defeito")]
    [InlineData("""{"tipo":"defeito"}""", "efeito.defeito")]
    [InlineData("""{"tipo":"transporte","falha":"outra"}""", "efeito.falha")]
    [InlineData("""{"tipo":"timeout"}""", "efeito.tipo")]
    [InlineData("""{"status":500}""", "efeito.tipo")]
    [InlineData("5", "efeito.tipo")]
    [InlineData("""{"tipo":"latencia"}""", "efeito.latenciaMs")]
    public void Regra_com_efeito_errado(string efeito, string campo) =>
        Assert.Equal([campo], Campos(CadastroDoSimulador.ConferirRegra(Valor($$"""{"nome":"regra-1","endpoint":"accountsGetAccounts","efeito":{{efeito}}}"""))));

    [Fact]
    public void Regra_sem_nome_alcance_frequencia_ou_periodo_certo()
    {
        Assert.Equal(["nome", "instituicao", "frequenciaPct", "fim"], Campos(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"Regra","cliente":" ","efeito":{"tipo":"latencia","latenciaMs":10},"frequenciaPct":101,"inicio":"2026-11-28T11:00:00Z","fim":"2026-11-28T10:00:00Z"}"""))));
        Assert.Equal(["inicio", "efeito.tipo"], Campos(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"regra-1","recurso":"r1","inicio":"amanhã"}"""))));
        Assert.Equal(["fim"], Campos(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"regra-1","cliente":"12345678900","efeito":{"tipo":"latencia","latenciaMs":1},"fim":7}"""))));
        Assert.Equal(["frequenciaPct"], Campos(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"regra-1","cliente":"1","efeito":{"tipo":"latencia","latenciaMs":1},"frequenciaPct":"x"}"""))));
        Assert.Equal(["nome"], Campos(CadastroDoSimulador.ConferirRegra(Valor(
            """{"cliente":"1","efeito":{"tipo":"latencia","latenciaMs":1}}"""))));
        Assert.Empty(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"regra-1","cliente":"1","efeito":{"tipo":"latencia","latenciaMs":1},"inicio":"2026-11-28T10:00:00Z"}""")));
        Assert.Empty(CadastroDoSimulador.ConferirRegra(Valor(
            """{"nome":"regra-1","cliente":"1","efeito":{"tipo":"latencia","latenciaMs":1},"fim":"2026-11-28T10:00:00Z"}""")));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.ConferirRegra(null!));
    }

    [Fact]
    public void Pedido_da_regra_junta_o_atual_com_o_valor()
    {
        var atual = Valor("""{"id":"r-1","nome":"regra-1","instituicao":"banco-alfa","efeito":{"tipo":"timeout"},"ligada":true,"inicio":"2026-11-28T10:00:00Z","criadaEm":"x"}""");
        var pedido = CadastroDoSimulador.PedidoDaRegra(atual, Valor("""{"endpoint":"accountsGetAccounts","inicio":null,"ligada":false}"""));
        Assert.Equal("""{"nome":"regra-1","instituicao":"banco-alfa","endpoint":"accountsGetAccounts","efeito":{"tipo":"timeout"},"ligada":false}""", pedido.ToJsonString());
        Assert.Equal("""{"nome":"n"}""", CadastroDoSimulador.PedidoDaRegra(null, Valor("""{"nome":"n","outro":1}""")).ToJsonString());
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.PedidoDaRegra(atual, null!));
    }

    [Fact]
    public void So_ligada()
    {
        var atual = Valor("""{"id":"r-1","nome":"regra-1","instituicao":"banco-alfa","ligada":true}""");
        Assert.True(CadastroDoSimulador.SoLigada(atual, Valor("""{"nome":"regra-1","instituicao":"banco-alfa","ligada":false}""")));
        Assert.False(CadastroDoSimulador.SoLigada(atual, Valor("""{"nome":"regra-1","instituicao":"banco-beta","ligada":false}""")));
        Assert.False(CadastroDoSimulador.SoLigada(atual, Valor("""{"nome":"regra-1","instituicao":"banco-alfa","ligada":true}""")));
        Assert.True(CadastroDoSimulador.SoLigada(Valor("""{"nome":"regra-1"}"""), Valor("""{"nome":"regra-1","ligada":false}""")));
        Assert.True(CadastroDoSimulador.SoLigada(atual, Valor("""{"nome":"regra-1","instituicao":"banco-alfa"}""")));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.SoLigada(null!, atual));
        Assert.Throws<ArgumentNullException>(() => CadastroDoSimulador.SoLigada(atual, null!));
    }
}
