using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Backoffice.Bff.Testes.Infra;

/// <summary>O BFF em memória, com a configuração de cada cenário.</summary>
public sealed class FabricaDoBff(
    IReadOnlyDictionary<string, string?> configuracao,
    Action<IServiceCollection>? servicos = null,
    ILoggerProvider? log = null)
    : WebApplicationFactory<Program>
{
    /// <summary>Endereço onde nada responde: o MongoDB fica fora.</summary>
    public const string MongoAusente = "mongodb://127.0.0.1:1/?connectTimeoutMS=500";

    /// <summary>Modo local, como no docker compose (RN05).</summary>
    public static FabricaDoBff Local(string? mongo = null, Action<IServiceCollection>? servicos = null) => new(
        new Dictionary<string, string?>
        {
            ["Bff:Ambiente"] = "local",
            ["Bff:ModoLocal"] = "true",
            ["Bff:Mongo:Conexao"] = mongo ?? MongoAusente,
            ["Bff:Modulos:Simulador:Url"] = "http://simulador:8081",
        },
        servicos);

    /// <summary>Fora do modo local: identidade só pelo token do portal (RN01).</summary>
    public static FabricaDoBff Portal(string ambiente = "homologacao") => new(new Dictionary<string, string?>
    {
        ["Bff:Ambiente"] = ambiente,
        ["Bff:ModoLocal"] = "false",
        ["Bff:Identidade:ChaveDeAssinatura"] = Tokens.ChaveBase64,
        ["Bff:Mongo:Conexao"] = MongoAusente,
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        foreach (var (chave, valor) in configuracao)
        {
            builder.UseSetting(chave, valor);
        }

        if (servicos is not null)
        {
            builder.ConfigureTestServices(servicos);
        }

        if (log is not null)
        {
            // Tudo, de Trace para cima, para a varredura de privacidade (RNF02).
            builder.ConfigureLogging(l =>
            {
                l.AddProvider(log);
                l.Services.Configure<LoggerFilterOptions>(o => o.Rules.Add(new LoggerFilterRule(log.GetType().FullName, null, LogLevel.Trace, null)));
            });
        }
    }
}

/// <summary>Tokens do portal assinados com a chave de teste.</summary>
public static class Tokens
{
    private static readonly byte[] Chave = [.. Enumerable.Range(1, 32).Select(i => (byte)i)];

    public static string ChaveBase64 => Convert.ToBase64String(Chave);

    public static string Criar(string sub, string[] perfis, DateTime? expiraEm = null, string emissor = "portal-interno", byte[]? chave = null)
    {
        var expira = expiraEm ?? DateTime.UtcNow.AddMinutes(10);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emissor,
            Audience = "backoffice-bff",
            IssuedAt = expira.AddHours(-2),
            NotBefore = expira.AddHours(-2),
            Expires = expira,
            Claims = new Dictionary<string, object> { ["sub"] = sub, ["name"] = "Nome de " + sub, ["perfis"] = perfis },
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(chave ?? Chave), SecurityAlgorithms.HmacSha256),
        });
    }

    public static string Vencido(string sub = "bruna.teste") =>
        Criar(sub, ["atendimento"], DateTime.UtcNow.AddHours(-1));
}

/// <summary>Monta uma rota de exemplo a partir do modelo do contrato.</summary>
public static class Rotas
{
    public static string Exemplo(string modelo) =>
        System.Text.RegularExpressions.Regex.Replace(modelo, @"\{(\w+)\}", m => m.Groups[1].Value switch
        {
            "fapiInteractionId" or "ocorrenciaId" => "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34",
            "chave" => "bff.semaforo-do-cliente",
            _ => "exemplo-1",
        });

    public static HttpRequestMessage Pedido(string metodo, string modelo)
    {
        var pedido = new HttpRequestMessage(new HttpMethod(metodo), Exemplo(modelo));
        if (metodo is "POST" or "PUT" or "PATCH")
        {
            pedido.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        return pedido;
    }
}
