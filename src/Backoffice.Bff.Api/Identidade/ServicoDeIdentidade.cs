using Backoffice.Bff.Api.Opcoes;
using Backoffice.Bff.Dominio;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Backoffice.Bff.Api.Identidade;

/// <summary>
/// Descobre quem fez o pedido (RN01, RN05): no modo local, pelos cabeçalhos de teste; senão, pelo
/// token assinado do portal, com as declarações <c>sub</c>, <c>name</c> e <c>perfis</c>.
/// </summary>
internal sealed class ServicoDeIdentidade(IOptions<OpcoesDoBff> opcoes)
{
    public const string CabecalhoDePerfil = "X-Perfil-Teste";
    public const string CabecalhoDeUsuario = "X-Usuario-Teste";
    public const string UsuarioDeTestePadrao = "usuario.teste";
    private const string Chave = "usuario";

    public static bool TemCabecalhoDeTeste(HttpContext contexto) =>
        contexto.Request.Headers.ContainsKey(CabecalhoDePerfil) || contexto.Request.Headers.ContainsKey(CabecalhoDeUsuario);

    public async Task<Usuario?> Identificar(HttpContext contexto)
    {
        if (opcoes.Value.EhModoLocal && contexto.Request.Headers.TryGetValue(CabecalhoDePerfil, out var perfisDeTeste))
        {
            var id = contexto.Request.Headers[CabecalhoDeUsuario].ToString().Trim();
            id = id.Length == 0 ? UsuarioDeTestePadrao : id;
            return Guardar(contexto, new Usuario(id, id, Perfis.LerLista(perfisDeTeste.ToString())));
        }

        var resultado = await contexto.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme).ConfigureAwait(false);
        var principal = resultado.Principal;
        var sub = principal?.FindFirst("sub")?.Value;
        if (!resultado.Succeeded || string.IsNullOrWhiteSpace(sub))
        {
            return null;
        }

        var perfis = principal!.FindAll("perfis").SelectMany(c => c.Value.Split(','));
        return Guardar(contexto, new Usuario(sub, principal.FindFirst("name")?.Value ?? sub, Perfis.Ler(perfis)));
    }

    public static Usuario? Atual(HttpContext contexto) => contexto.Items[Chave] as Usuario;

    private static Usuario Guardar(HttpContext contexto, Usuario usuario)
    {
        contexto.Items[Chave] = usuario;
        return usuario;
    }

    /// <summary>Configura a conferência do token: assinatura, emissor, público e validade, com 30 s de folga.</summary>
    public static void Configurar(JwtBearerOptions jwt, OpcoesDoBff bff)
    {
        var chave = string.IsNullOrWhiteSpace(bff.Identidade.ChaveDeAssinatura)
            ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
            : Convert.FromBase64String(bff.Identidade.ChaveDeAssinatura);
        jwt.MapInboundClaims = false;
        jwt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = bff.Identidade.Emissor,
            ValidAudience = bff.Identidade.Publico,
            IssuerSigningKey = new SymmetricSecurityKey(chave),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    }
}
