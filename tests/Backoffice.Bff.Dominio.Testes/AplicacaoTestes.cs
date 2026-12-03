using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;
using Backoffice.Bff.Aplicacao.Menus;
using Backoffice.Bff.Dominio;
using Backoffice.Bff.Infra.Contrato;

namespace Backoffice.Bff.Dominio.Testes;

// RN03, FR-005: corte por classe de campo.
public sealed class CortadorDeCamposTestes
{
    private static NoDeEsquema Folha(string? classe) => new() { CodigoDaClasse = classe, Tipo = "string" };

    private static readonly NoDeEsquema Esquema = new()
    {
        Propriedades = new Dictionary<string, NoDeEsquema>
        {
            ["buscaId"] = Folha("cliente"),
            ["organisationId"] = Folha("tecnico"),
            ["semClasse"] = Folha(null),
            ["valor"] = new() { CodigoDaClasse = "configuracao", Tipo = "object" },
            ["bancos"] = new()
            {
                CodigoDaClasse = "cliente",
                Itens = new()
                {
                    Propriedades = new Dictionary<string, NoDeEsquema>
                    {
                        ["banco"] = Folha("cliente"),
                        ["familia"] = Folha("tecnico"),
                    },
                },
            },
        },
    };

    private static JsonNode Valor() => JsonNode.Parse("""
        {
          "buscaId": "b-1", "organisationId": "o-1", "semClasse": "x", "foraDoEsquema": 1,
          "valor": { "livre": { "a": 1 } },
          "bancos": [ { "banco": "Banco Alfa", "familia": "accounts" }, null, "texto" ]
        }
        """)!;

    [Fact]
    public void Atendimento_fica_so_com_cliente()
    {
        var cortado = CortadorDeCampos.Cortar(Valor(), Esquema, [Perfil.Atendimento])!;
        Assert.Equal("""{"buscaId":"b-1","bancos":[{"banco":"Banco Alfa"},null,"texto"]}""", cortado.ToJsonString());
    }

    [Fact]
    public void Engenharia_ve_o_valor_livre_inteiro()
    {
        // A classe configuracao continua; quem a vê agora é só a Engenharia (ADR-011).
        var cortado = CortadorDeCampos.Cortar(Valor(), Esquema, [Perfil.Engenharia])!.AsObject();
        Assert.Equal("""{"livre":{"a":1}}""", cortado["valor"]!.ToJsonString());
        Assert.False(CortadorDeCampos.Cortar(Valor(), Esquema, [Perfil.Atendimento])!.AsObject().ContainsKey("valor"));
    }

    [Fact]
    public void Uniao_e_campo_sem_classe_sempre_sai()
    {
        var cortado = CortadorDeCampos.Cortar(Valor(), Esquema, [Perfil.Atendimento, Perfil.Engenharia])!.AsObject();
        Assert.True(cortado.ContainsKey("organisationId"));
        Assert.False(cortado.ContainsKey("semClasse"));
        Assert.False(cortado.ContainsKey("foraDoEsquema"));
    }

    [Fact]
    public void Nulo_e_lista_sem_itens()
    {
        Assert.Null(CortadorDeCampos.Cortar(null, Esquema, [Perfil.Engenharia]));
        var lista = new NoDeEsquema { Propriedades = new Dictionary<string, NoDeEsquema> { ["a"] = new() { CodigoDaClasse = "cliente", Itens = new() } } };
        var cortado = CortadorDeCampos.Cortar(JsonNode.Parse("""{"a":[1,2]}"""), lista, [Perfil.Atendimento]);
        Assert.Equal("""{"a":[1,2]}""", cortado!.ToJsonString());
        var semItens = new NoDeEsquema { Propriedades = new Dictionary<string, NoDeEsquema> { ["a"] = Folha("cliente") } };
        Assert.Equal("[]", CortadorDeCampos.Cortar(new JsonArray(), semItens, [Perfil.Atendimento])!.ToJsonString());
        Assert.Equal("3", CortadorDeCampos.Cortar(JsonValue.Create(3), semItens, [Perfil.Atendimento])!.ToJsonString());
    }

    [Fact]
    public void Classes_presentes()
    {
        var classes = CortadorDeCampos.ClassesPresentes(Valor(), Esquema);
        Assert.Equal(new HashSet<ClasseDeCampo> { ClasseDeCampo.Cliente, ClasseDeCampo.Tecnico, ClasseDeCampo.Configuracao }, classes);
        Assert.Empty(CortadorDeCampos.ClassesPresentes(JsonValue.Create(1), Esquema));
    }

    [Fact]
    public void Recusa_esquema_nulo()
    {
        Assert.Throws<ArgumentNullException>(() => CortadorDeCampos.Cortar(null, null!, []));
        Assert.Throws<ArgumentNullException>(() => CortadorDeCampos.ClassesPresentes(null, null!));
    }
}

public sealed class GeradorDeExemploTestes
{
    [Fact]
    public void Gera_todo_campo_e_um_item_por_lista()
    {
        var esquema = new NoDeEsquema
        {
            Propriedades = new Dictionary<string, NoDeEsquema>
            {
                ["id"] = new() { Tipo = "string", Formato = "uuid" },
                ["quando"] = new() { Tipo = "string", Formato = "date-time" },
                ["dia"] = new() { Tipo = "string", Formato = "date" },
                ["n"] = new() { Tipo = "integer" },
                ["x"] = new() { Tipo = "number" },
                ["ok"] = new() { Tipo = "boolean" },
                ["livre"] = new() { Tipo = "object" },
                ["vazia"] = new() { Tipo = "array" },
                ["texto"] = new(),
                ["cor"] = new() { Tipo = "string", ValorSugerido = "verde" },
                ["itens"] = new() { Itens = new() { Tipo = "integer" } },
            },
        };
        var exemplo = GeradorDeExemplo.Gerar(esquema)!.ToJsonString();
        Assert.Equal(
            """{"id":"8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34","quando":"2026-11-27T12:00:00Z","dia":"2026-11-27","n":1,"x":1.5,"ok":true,"livre":{},"vazia":[],"texto":"exemplo","cor":"verde","itens":[1]}""",
            exemplo);
    }

    [Fact]
    public void Para_na_profundidade_maxima()
    {
        var no = new NoDeEsquema { Tipo = "string" };
        for (var i = 0; i < 20; i++)
        {
            no = new NoDeEsquema { Itens = no };
        }

        Assert.NotNull(GeradorDeExemplo.Gerar(no));
        Assert.Throws<ArgumentNullException>(() => GeradorDeExemplo.Gerar(null!));
    }
}

// RN04, RN40, RN50: menus de GET /v1/eu a partir do x-perfis.
public sealed class MontadorDeMenusTestes
{
    private static readonly ContratoDoBff Contrato = LeitorDoContrato.LerEmbutido();

    private static Usuario Com(params Perfil[] perfis) => new("teste", "Teste", new HashSet<Perfil>(perfis));

    private static string Menus(MontadorDeMenus montador, Usuario usuario) =>
        string.Join(", ", montador.Montar(usuario).Select(m => m.Nome));

    [Fact]
    public void Toda_operacao_do_catalogo_existe_no_contrato() =>
        Assert.Empty(new MontadorDeMenus(Contrato, true).OperacoesAusentes());

    [Theory]
    [InlineData(new[] { Perfil.Atendimento }, "Atendimento")]
    [InlineData(new[] { Perfil.Engenharia }, "Atendimento, MQD, PCM, Coletor, Simulador, Configuração")]
    [InlineData(new[] { Perfil.Atendimento, Perfil.Engenharia }, "Atendimento, MQD, PCM, Coletor, Simulador, Configuração")]
    [InlineData(new Perfil[0], "")]
    public void Menus_por_perfil(Perfil[] perfis, string esperado) =>
        Assert.Equal(esperado, Menus(new MontadorDeMenus(Contrato, true), Com(perfis)));

    [Fact]
    public void Sem_simulador_o_menu_some() =>
        Assert.Equal("Atendimento, MQD, PCM, Coletor, Configuração", Menus(new MontadorDeMenus(Contrato, false), Com(Perfil.Engenharia)));

    [Fact]
    public void Engenharia_altera_o_que_a_configuracao_alterava()
    {
        // ADR-011: as telas que eram da Configuração passam à Engenharia, com o alterar.
        var telas = new MontadorDeMenus(Contrato, true).Montar(Com(Perfil.Engenharia)).SelectMany(m => m.Telas)
            .ToDictionary(t => t.Codigo, t => t.Acoes);
        foreach (var codigo in new[] { "T17", "T25", "T32", "T33", "T40", "T41", "T42", "T43", "T44", "T45", "T50", "T51" })
        {
            Assert.Equal(["ver", "alterar"], telas[codigo]);
        }

        Assert.Equal(["ver"], telas["T53"]);
    }

    [Fact]
    public void Agenda_da_coleta_so_para_a_engenharia()
    {
        var montador = new MontadorDeMenus(Contrato, true);
        string[] Coletor(Usuario usuario) =>
            [.. montador.Montar(usuario).Single(m => m.Codigo == "coletor").Telas.Select(t => t.Codigo)];
        Assert.Equal(["T30", "T31", "T34", "T35", "T32", "T33"], Coletor(Com(Perfil.Engenharia)));
        Assert.DoesNotContain(montador.Montar(Com(Perfil.Atendimento)), m => m.Codigo == "coletor");
        var t34 = montador.Montar(Com(Perfil.Engenharia)).SelectMany(m => m.Telas).Single(t => t.Codigo == "T34");
        Assert.Equal("Agenda da coleta", t34.Nome);
        Assert.Equal(["ver"], t34.Acoes);
    }

    [Fact]
    public void Atendimento_so_tem_as_telas_dele()
    {
        var telas = new MontadorDeMenus(Contrato, true).Montar(Com(Perfil.Atendimento)).Single().Telas.Select(t => t.Codigo);
        Assert.Equal(["T01", "T02", "T03"], telas);
    }

    [Fact]
    public void Recusa_nulos()
    {
        Assert.Throws<ArgumentNullException>(() => new MontadorDeMenus(null!, true));
        Assert.Throws<ArgumentNullException>(() => new MontadorDeMenus(Contrato, true).Montar(null!));
        Assert.Throws<ArgumentNullException>(() => new ContratoDoBff(null!));
    }
}
