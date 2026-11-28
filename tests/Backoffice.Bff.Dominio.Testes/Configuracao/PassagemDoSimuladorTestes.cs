using System.Text.Json.Nodes;
using Backoffice.Bff.Dominio.Configuracao;

namespace Backoffice.Bff.Dominio.Testes.Configuracao;

// RN40a, S-08: o que passa da administração do Simulador.
public sealed class PassagemDoSimuladorTestes
{
    [Fact]
    public void Tira_as_credenciais_em_qualquer_nivel()
    {
        var json = JsonNode.Parse("""[{"organisationId":"o1","nome":"App","usuario":"teste-1","senha":"teste-senha-1","detalhe":{"Senha":"x","ok":1}}]""");
        Assert.Equal("""[{"organisationId":"o1","nome":"App","detalhe":{"ok":1}}]""", PassagemDoSimulador.SemCredenciais(json)!.ToJsonString());
        Assert.Null(PassagemDoSimulador.SemCredenciais(null));
        Assert.Equal("3", PassagemDoSimulador.SemCredenciais(JsonValue.Create(3))!.ToJsonString());
    }

    [Fact]
    public void Lista_vira_objeto()
    {
        Assert.Equal("""{"itens":[1,2]}""", PassagemDoSimulador.ComoObjeto(JsonNode.Parse("[1,2]")).ToJsonString());
        Assert.Equal("""{"a":1}""", PassagemDoSimulador.ComoObjeto(JsonNode.Parse("""{"a":1}""")).ToJsonString());
        Assert.Equal("{}", PassagemDoSimulador.ComoObjeto(null).ToJsonString());
    }

    [Fact]
    public void Mensagem_da_recusa()
    {
        Assert.Equal("nome é obrigatório outro", PassagemDoSimulador.Mensagem(JsonNode.Parse("""{"erros":["nome é obrigatório","outro"]}""")));
        Assert.Equal("""{"campo":"x"}""", PassagemDoSimulador.Mensagem(JsonNode.Parse("""{"erros":[{"campo":"x"}]}""")));
        Assert.Equal("3 ", PassagemDoSimulador.Mensagem(JsonNode.Parse("""{"erros":[3,null]}""")));
        Assert.Null(PassagemDoSimulador.Mensagem(JsonNode.Parse("""{"erros":[]}""")));
        Assert.Null(PassagemDoSimulador.Mensagem(JsonNode.Parse("""{"erros":"texto"}""")));
        Assert.Null(PassagemDoSimulador.Mensagem(null));
    }
}
