using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Dominio;

namespace Backoffice.Bff.Aplicacao.Menus;

/// <summary>Tela liberada a um usuário, com as ações dele.</summary>
public sealed record TelaLiberada(string Codigo, string Nome, IReadOnlyList<string> Acoes);

/// <summary>Menu liberado a um usuário.</summary>
public sealed record MenuLiberado(string Codigo, string Nome, IReadOnlyList<TelaLiberada> Telas);

/// <summary>
/// Monta os menus de <c>GET /v1/eu</c> (RN04, RN50): a ação vale se algum perfil do usuário está no
/// <c>x-perfis</c> de alguma operação dela; a tela aparece com uma ação; o menu, com uma tela.
/// O menu Simulador só aparece onde o Simulador existe (RN40).
/// </summary>
public sealed class MontadorDeMenus
{
    private readonly ContratoDoBff _contrato;
    private readonly bool _simuladorExiste;

    public MontadorDeMenus(ContratoDoBff contrato, bool simuladorExiste)
    {
        ArgumentNullException.ThrowIfNull(contrato);
        _contrato = contrato;
        _simuladorExiste = simuladorExiste;
    }

    /// <summary>As <c>operationId</c> do catálogo que não existem no contrato (deve ser vazio).</summary>
    public IReadOnlyList<string> OperacoesAusentes() =>
    [
        .. CatalogoDeTelas.Telas
            .SelectMany(t => t.Acoes.Values.SelectMany(ids => ids))
            .Distinct(StringComparer.Ordinal)
            .Where(id => !_contrato.PorOperationId.ContainsKey(id)),
    ];

    public IReadOnlyList<MenuLiberado> Montar(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        var menus = new List<MenuLiberado>();
        foreach (var menu in CatalogoDeTelas.Menus)
        {
            if (menu.Codigo == CatalogoDeTelas.MenuSimulador && !_simuladorExiste)
            {
                continue;
            }

            var telas = CatalogoDeTelas.Telas
                .Where(t => t.Menu == menu.Codigo)
                .Select(t => Liberar(t, usuario))
                .OfType<TelaLiberada>()
                .ToList();
            if (telas.Count > 0)
            {
                menus.Add(new MenuLiberado(menu.Codigo, menu.Nome, telas));
            }
        }

        return menus;
    }

    private TelaLiberada? Liberar(Tela tela, Usuario usuario)
    {
        var acoes = tela.Acoes
            .Where(par => par.Value.Any(id => _contrato.PorOperationId.TryGetValue(id, out var operacao)
                && usuario.PodeChamar(operacao.Perfis)))
            .Select(par => par.Key)
            .Order()
            .Select(Acoes.Codigo)
            .ToList();
        return acoes.Count == 0 ? null : new TelaLiberada(tela.Codigo, tela.Nome, acoes);
    }
}
