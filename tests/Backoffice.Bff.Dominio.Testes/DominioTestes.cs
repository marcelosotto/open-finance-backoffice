using Backoffice.Bff.Dominio;
using Backoffice.Bff.Dominio.Privacidade;

namespace Backoffice.Bff.Dominio.Testes;

// RN02, ADR-004: perfis, classes, ações e usuário.
public sealed class PerfisTestes
{
    [Theory]
    [InlineData("atendimento", Perfil.Atendimento)]
    [InlineData(" Engenharia ", Perfil.Engenharia)]
    [InlineData("ENGENHARIA", Perfil.Engenharia)]
    public void Le_sem_diferenca_de_maiuscula_e_sem_espaco(string codigo, Perfil esperado)
    {
        Assert.True(Perfis.TentarLer(codigo, out var perfil));
        Assert.Equal(esperado, perfil);
    }

    [Theory]
    [InlineData("visitante")]
    [InlineData("configuracao")]
    [InlineData(" Configuracao ")]
    [InlineData("")]
    [InlineData(null)]
    public void Desconhecido_nao_e_lido(string? codigo) => Assert.False(Perfis.TentarLer(codigo, out _));

    [Fact]
    public void Lista_ignora_desconhecido_e_repetido()
    {
        var perfis = Perfis.LerLista(" Engenharia , visitante,atendimento,engenharia");
        Assert.Equal([Perfil.Atendimento, Perfil.Engenharia], perfis);
    }

    [Fact]
    public void Lista_nula_ou_vazia_nao_tem_perfil()
    {
        Assert.Empty(Perfis.LerLista(null));
        Assert.Empty(Perfis.LerLista(""));
    }

    [Fact]
    public void Ler_recusa_nulo() => Assert.Throws<ArgumentNullException>(() => Perfis.Ler(null!));

    [Fact]
    public void Codigo_de_cada_perfil()
    {
        Assert.Equal(["atendimento", "engenharia"], Perfis.Todos.Select(Perfis.Codigo));
    }

    [Fact]
    public void Configuracao_deixou_de_ser_perfil()
    {
        // ADR-011: a Configuração foi unificada na Engenharia; o código antigo é ignorado como qualquer desconhecido.
        Assert.False(Perfis.TentarLer("configuracao", out _));
        Assert.Equal([Perfil.Engenharia], Perfis.LerLista("configuracao,engenharia"));
        Assert.Empty(Perfis.LerLista("configuracao"));
    }
}

public sealed class ClassesDeCampoTestes
{
    [Fact]
    public void Codigos_das_seis_classes_vao_e_voltam()
    {
        Assert.Equal(6, ClassesDeCampo.Todas.Count);
        foreach (var classe in ClassesDeCampo.Todas)
        {
            Assert.True(ClassesDeCampo.TentarLer(ClassesDeCampo.Codigo(classe), out var lida));
            Assert.Equal(classe, lida);
        }

        Assert.Equal("corpo-bruto", ClassesDeCampo.Codigo(ClasseDeCampo.CorpoBruto));
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("pessoal")]
    [InlineData(null)]
    public void Codigo_desconhecido_nao_e_lido(string? codigo) => Assert.False(ClassesDeCampo.TentarLer(codigo, out _));

    [Fact]
    public void Tabela_do_adr_004()
    {
        Assert.Equal([ClasseDeCampo.Cliente], ClassesDeCampo.Liberadas([Perfil.Atendimento]));
        Assert.Equal(
            new HashSet<ClasseDeCampo>
            {
                ClasseDeCampo.Agregado, ClasseDeCampo.Cliente, ClasseDeCampo.Tecnico, ClasseDeCampo.Corpo, ClasseDeCampo.Configuracao,
            },
            ClassesDeCampo.Liberadas([Perfil.Engenharia]));
    }

    [Fact]
    public void Corpo_bruto_nao_sai_pelo_corte_comum() =>
        Assert.DoesNotContain(ClasseDeCampo.CorpoBruto, ClassesDeCampo.Liberadas(Perfis.Todos));

    [Fact]
    public void Perfis_combinados_recebem_a_uniao()
    {
        var classes = ClassesDeCampo.Liberadas([Perfil.Atendimento, Perfil.Engenharia]);
        Assert.Equal(ClassesDeCampo.Liberadas([Perfil.Engenharia]), classes);
        Assert.Contains(ClasseDeCampo.Cliente, classes);
        Assert.Contains(ClasseDeCampo.Configuracao, classes);
    }

    [Fact]
    public void Sem_perfil_nao_ve_nada() => Assert.Empty(ClassesDeCampo.Liberadas([]));

    [Fact]
    public void Liberadas_recusa_nulo() => Assert.Throws<ArgumentNullException>(() => ClassesDeCampo.Liberadas(null!));
}

public sealed class UsuarioTestes
{
    [Fact]
    public void Codigos_das_acoes()
    {
        Assert.Equal("ver", Acoes.Codigo(Acao.Ver));
        Assert.Equal("fazer", Acoes.Codigo(Acao.Fazer));
        Assert.Equal("alterar", Acoes.Codigo(Acao.Alterar));
    }

    [Fact]
    public void Nome_vazio_vira_o_id()
    {
        var usuario = new Usuario("bruna.teste", " ", new HashSet<Perfil> { Perfil.Atendimento });
        Assert.Equal("bruna.teste", usuario.Nome);
        Assert.Equal("bruna.teste", usuario.Id);
        Assert.Equal("Bruna", new Usuario("bruna.teste", "Bruna", new HashSet<Perfil>()).Nome);
    }

    [Fact]
    public void Id_e_perfis_sao_obrigatorios()
    {
        Assert.ThrowsAny<ArgumentException>(() => new Usuario(" ", "x", new HashSet<Perfil>()));
        Assert.Throws<ArgumentNullException>(() => new Usuario("x", "x", null!));
    }

    [Fact]
    public void Pode_chamar_pela_uniao_dos_perfis()
    {
        var usuario = new Usuario("igor", "Igor", new HashSet<Perfil> { Perfil.Engenharia });
        Assert.True(usuario.TemPerfilConhecido);
        Assert.True(usuario.PodeChamar([Perfil.Atendimento, Perfil.Engenharia]));
        Assert.True(usuario.PodeChamar([Perfil.Engenharia]));
        Assert.False(usuario.PodeChamar([Perfil.Atendimento]));
        var ambos = new Usuario("ana", "Ana", new HashSet<Perfil> { Perfil.Atendimento, Perfil.Engenharia });
        Assert.True(ambos.PodeChamar([Perfil.Atendimento]));
        Assert.True(ambos.PodeChamar([Perfil.Engenharia]));
        Assert.False(usuario.PodeChamar([]));
    }

    [Fact]
    public void Sem_perfil_conhecido() =>
        Assert.False(new Usuario("x", "x", new HashSet<Perfil>()).TemPerfilConhecido);
}

// PR05, RNF02: nada de documento nem token no log.
public sealed class RedatorDeTextoTestes
{
    [Theory]
    [InlineData("cpf 123.456.789-09 na busca", "cpf [redigido] na busca")]
    [InlineData("cpf 12345678909.", "cpf [redigido].")]
    [InlineData("cnpj 12.345.678/0001-95", "cnpj [redigido]")]
    [InlineData("cnpj 12345678000195", "cnpj [redigido]")]
    [InlineData("cnpj AB.12C.D3E/F4G5-67 novo", "cnpj [redigido] novo")]
    [InlineData("Authorization: Bearer eyJhbGciOi.abc-def_1.xyz=", "Authorization: Bearer [redigido]")]
    [InlineData("bearer abc", "Bearer [redigido]")]
    public void Redige_documento_e_token(string texto, string esperado) =>
        Assert.Equal(esperado, RedatorDeTexto.Redigir(texto));

    [Theory]
    [InlineData("GET /v1/eu respondeu 200 em 12 ms")]
    [InlineData("protocolo 8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34")]
    [InlineData("1234567890 dez dígitos e 123456789012 doze")]
    public void Nao_mexe_no_que_nao_e_documento(string texto) => Assert.Equal(texto, RedatorDeTexto.Redigir(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Nulo_ou_vazio_vira_vazio(string? texto) => Assert.Equal(string.Empty, RedatorDeTexto.Redigir(texto));
}
