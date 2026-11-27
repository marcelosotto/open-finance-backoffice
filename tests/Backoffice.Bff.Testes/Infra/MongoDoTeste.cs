using Testcontainers.MongoDb;

namespace Backoffice.Bff.Testes.Infra;

/// <summary>MongoDB real para os testes de integração (PR10, Testcontainers).</summary>
public sealed class MongoDoTeste : IAsyncLifetime
{
    private readonly MongoDbContainer _conteiner = new MongoDbBuilder("mongo:8.0")
        // O MongoDB 8.0 recusa iniciar em kernel novo com cache por CPU (SERVER-121912).
        .WithEnvironment("GLIBC_TUNABLES", "glibc.pthread.rseq=1")
        .Build();

    public string Conexao => _conteiner.GetConnectionString();

    public ValueTask InitializeAsync() => new(_conteiner.StartAsync());

    public ValueTask DisposeAsync() => _conteiner.DisposeAsync();
}
