using MongoDB.Bson;
using MongoDB.Driver;

namespace Backoffice.Bff.Infra.Mongo;

/// <summary>Confere se o MongoDB do BFF responde, para <c>/saude/pronto</c> (FR-015).</summary>
public sealed class SaudeDoMongo(IMongoClient cliente)
{
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(2);

    public async Task<bool> EstaPronto(CancellationToken cancelamento)
    {
        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        tempo.CancelAfter(Limite);
        try
        {
            await cliente.GetDatabase("admin")
                .RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: tempo.Token)
                .ConfigureAwait(false);
            return true;
        }
        catch (Exception erro) when (erro is MongoException or TimeoutException or OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>Cliente com espera curta pela seleção do servidor, para a saúde não travar.</summary>
    public static IMongoClient CriarCliente(string conexao)
    {
        var configuracao = MongoClientSettings.FromConnectionString(conexao);
        configuracao.ServerSelectionTimeout = Limite;
        configuracao.ConnectTimeout = Limite;
        return new MongoClient(configuracao);
    }
}
