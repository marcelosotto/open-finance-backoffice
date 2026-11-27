namespace Backoffice.Bff.Dominio;

/// <summary>Ação de uma tela, como em <c>GET /v1/eu</c> (RN04).</summary>
public enum Acao
{
    Ver,
    Fazer,
    Alterar,
}

/// <summary>Códigos das ações.</summary>
public static class Acoes
{
    /// <summary>O código da ação no contrato.</summary>
    public static string Codigo(Acao acao) => acao switch
    {
        Acao.Ver => "ver",
        Acao.Fazer => "fazer",
        _ => "alterar",
    };
}

/// <summary>Quem fez o pedido: vem do token do portal ou, no modo local, dos cabeçalhos de teste (RN01, RN05).</summary>
public sealed class Usuario
{
    public Usuario(string id, string nome, IReadOnlySet<Perfil> perfis)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(perfis);
        Id = id;
        Nome = string.IsNullOrWhiteSpace(nome) ? id : nome;
        Perfis = perfis;
    }

    public string Id { get; }

    public string Nome { get; }

    /// <summary>Só os perfis reconhecidos.</summary>
    public IReadOnlySet<Perfil> Perfis { get; }

    /// <summary>Sem nenhum dos três perfis, o BFF responde 403 (RN02).</summary>
    public bool TemPerfilConhecido => Perfis.Count > 0;

    /// <summary>Verdadeiro se algum perfil do usuário está entre os permitidos (união, RN02).</summary>
    public bool PodeChamar(IEnumerable<Perfil> permitidos) => permitidos.Any(Perfis.Contains);
}
