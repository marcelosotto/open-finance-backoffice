namespace Backoffice.Bff.Api.Opcoes;

/// <summary>Seção <c>Bff</c> da configuração (execução local, RN05).</summary>
internal sealed class OpcoesDoBff
{
    public const string Secao = "Bff";
    public const string AmbienteLocal = "local";

    /// <summary>Marca do ambiente: <c>local</c>, <c>homologacao</c>, <c>producao</c>...</summary>
    public string Ambiente { get; set; } = string.Empty;

    /// <summary>Liga os cabeçalhos de teste. Só vale com <see cref="Ambiente"/> <c>local</c>.</summary>
    public bool ModoLocal { get; set; }

    public OpcoesDeIdentidade Identidade { get; set; } = new();

    public OpcoesDoMongo Mongo { get; set; } = new();

    public OpcoesDosModulos Modulos { get; set; } = new();

    /// <summary>Modo local efetivo; a guarda de subida garante que só existe com o ambiente local.</summary>
    public bool EhModoLocal => ModoLocal && string.Equals(Ambiente, AmbienteLocal, StringComparison.Ordinal);

    /// <summary>Recusa a subida em configuração proibida (RN05, RNF11, FR-009).</summary>
    public void ConferirSubida()
    {
        if (ModoLocal && !string.Equals(Ambiente, AmbienteLocal, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"O modo local só liga com Bff:Ambiente=local, e o ambiente é '{Ambiente}'. O BFF não sobe (RN05).");
        }

        if (!EhModoLocal && string.IsNullOrWhiteSpace(Identidade.ChaveDeAssinatura))
        {
            throw new InvalidOperationException(
                "Fora do modo local, Bff:Identidade:ChaveDeAssinatura é obrigatória para conferir o token do portal (RN01).");
        }
    }
}

/// <summary>Token do portal (RN01). O formato final depende da Q02.</summary>
internal sealed class OpcoesDeIdentidade
{
    public string Emissor { get; set; } = "portal-interno";

    public string Publico { get; set; } = "backoffice-bff";

    /// <summary>Chave HS256 em base64, com pelo menos 32 bytes.</summary>
    public string ChaveDeAssinatura { get; set; } = string.Empty;
}

internal sealed class OpcoesDoMongo
{
    public string Conexao { get; set; } = "mongodb://localhost:27017";

    public string Banco { get; set; } = "backoffice";
}

internal sealed class OpcoesDosModulos
{
    public OpcoesDeModulo Mqd { get; set; } = new();

    public OpcoesDeModulo Pcm { get; set; } = new();

    public OpcoesDeModulo Coletor { get; set; } = new();

    public OpcoesDeModulo Simulador { get; set; } = new();
}

internal sealed class OpcoesDeModulo
{
    public string Url { get; set; } = string.Empty;
}
