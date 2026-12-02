using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Busca;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Backoffice.Bff.Infra.Mongo;

/// <summary>
/// Buscas registradas (TTL em <c>expiraEm</c>, RN15), registros de acesso (só inserção, RN16) e o contador
/// do limite de buscas (TTL de 10 minutos, RN17). Só pseudônimos: nunca o valor em claro (PR05).
/// </summary>
public sealed class RepositorioDaBusca(IMongoDatabase banco) : IRepositorioDaBusca
{
    public const string Buscas = "buscas";
    public const string Acessos = "registros_de_acesso";
    public const string Contador = "buscas_por_usuario";

    // Os índices são criados uma vez, no primeiro uso; uma falha é tentada de novo no pedido seguinte.
    private Lazy<Task> _indices = new(() => CriarIndicesAgora(banco));

    public async Task Guardar(BuscaRegistrada busca, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(busca);
        await CriarIndices(cancelamento).ConfigureAwait(false);
        var documento = new BsonDocument
        {
            ["_id"] = busca.BuscaId,
            ["usuario"] = busca.Usuario,
            ["tipoDeCriterio"] = Criterios.Codigo(busca.Tipo),
            ["criterioMascarado"] = busca.CriterioMascarado,
            ["documentHashes"] = Pseudonimos(busca.DocumentHashes),
            ["accountHashes"] = Pseudonimos(busca.AccountHashes),
            ["consentId"] = (BsonValue?)busca.ConsentId ?? BsonNull.Value,
            ["fapiInteractionId"] = (BsonValue?)busca.FapiInteractionId ?? BsonNull.Value,
            ["periodoDias"] = busca.PeriodoDias,
            ["criadaEm"] = busca.CriadaEm.UtcDateTime,
            ["expiraEm"] = busca.ExpiraEm.UtcDateTime,
        };
        await banco.GetCollection<BsonDocument>(Buscas).InsertOneAsync(documento, cancellationToken: cancelamento).ConfigureAwait(false);
    }

    public async Task<BuscaRegistrada?> Ler(string buscaId, CancellationToken cancelamento)
    {
        var documento = await banco.GetCollection<BsonDocument>(Buscas)
            .Find(new BsonDocument("_id", buscaId))
            .FirstOrDefaultAsync(cancelamento)
            .ConfigureAwait(false);
        if (documento is null || !Criterios.TentarLerTipo(documento["tipoDeCriterio"].AsString, out var tipo))
        {
            return null;
        }

        return new BuscaRegistrada(
            documento["_id"].AsString,
            documento["usuario"].AsString,
            tipo,
            documento["criterioMascarado"].AsString,
            LerPseudonimos(documento["documentHashes"]),
            LerPseudonimos(documento["accountHashes"]),
            documento["consentId"].IsBsonNull ? null : documento["consentId"].AsString,
            documento["fapiInteractionId"].IsBsonNull ? null : documento["fapiInteractionId"].AsString,
            documento["periodoDias"].AsInt32,
            new DateTimeOffset(documento["criadaEm"].ToUniversalTime()),
            new DateTimeOffset(documento["expiraEm"].ToUniversalTime()));
    }

    public async Task RegistrarAcesso(RegistroDeAcesso acesso, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(acesso);
        await CriarIndices(cancelamento).ConfigureAwait(false);
        var documento = new BsonDocument
        {
            ["usuario"] = acesso.Usuario,
            ["perfil"] = acesso.Perfil,
            ["tipo"] = acesso.Acesso,
            ["tipoDeCriterio"] = Criterios.Codigo(acesso.Tipo),
            ["pseudonimos"] = Pseudonimos(acesso.Pseudonimos),
            ["buscaId"] = acesso.BuscaId,
            ["resultados"] = acesso.Resultados,
            ["em"] = acesso.Em.UtcDateTime,
        };
        if (acesso.FluxoId is not null)
        {
            documento["fluxoId"] = acesso.FluxoId;
        }

        await banco.GetCollection<BsonDocument>(Acessos).InsertOneAsync(documento, cancellationToken: cancelamento).ConfigureAwait(false);
    }

    public async Task<(int Quantidade, DateTimeOffset? MaisAntiga)> BuscasDesde(string usuario, DateTimeOffset desde, CancellationToken cancelamento)
    {
        var filtro = new BsonDocument { ["usuario"] = usuario, ["em"] = new BsonDocument("$gt", desde.UtcDateTime) };
        var colecao = banco.GetCollection<BsonDocument>(Contador);
        var quantidade = (int)await colecao.CountDocumentsAsync(filtro, cancellationToken: cancelamento).ConfigureAwait(false);
        if (quantidade == 0)
        {
            return (0, null);
        }

        var maisAntiga = await colecao.Find(filtro).Sort(new BsonDocument("em", 1)).FirstAsync(cancelamento).ConfigureAwait(false);
        return (quantidade, new DateTimeOffset(maisAntiga["em"].ToUniversalTime()));
    }

    public async Task ContarBusca(string usuario, DateTimeOffset em, DateTimeOffset expiraEm, CancellationToken cancelamento)
    {
        await CriarIndices(cancelamento).ConfigureAwait(false);
        await banco.GetCollection<BsonDocument>(Contador).InsertOneAsync(new BsonDocument
        {
            ["usuario"] = usuario,
            ["em"] = em.UtcDateTime,
            ["expiraEm"] = expiraEm.UtcDateTime,
        }, cancellationToken: cancelamento).ConfigureAwait(false);
    }

    private async Task CriarIndices(CancellationToken cancelamento)
    {
        var indices = _indices;
        try
        {
            await indices.Value.WaitAsync(cancelamento).ConfigureAwait(false);
        }
        catch (MongoException)
        {
            Interlocked.CompareExchange(ref _indices, new(() => CriarIndicesAgora(banco)), indices);
            throw;
        }
    }

    private static async Task CriarIndicesAgora(IMongoDatabase banco)
    {
        var ttl = new CreateIndexOptions { ExpireAfter = TimeSpan.Zero };
        await banco.GetCollection<BsonDocument>(Buscas).Indexes.CreateOneAsync(
            new CreateIndexModel<BsonDocument>(new BsonDocument("expiraEm", 1), ttl)).ConfigureAwait(false);
        await banco.GetCollection<BsonDocument>(Contador).Indexes.CreateManyAsync(
        [
            new CreateIndexModel<BsonDocument>(new BsonDocument("expiraEm", 1), ttl),
            new CreateIndexModel<BsonDocument>(new BsonDocument { ["usuario"] = 1, ["em"] = 1 }),
        ]).ConfigureAwait(false);
        await banco.GetCollection<BsonDocument>(Acessos).Indexes.CreateManyAsync(
        [
            new CreateIndexModel<BsonDocument>(new BsonDocument("em", -1)),
            new CreateIndexModel<BsonDocument>(new BsonDocument { ["usuario"] = 1, ["em"] = -1 }),
        ]).ConfigureAwait(false);
    }

    private static BsonArray Pseudonimos(IEnumerable<PseudonimoDaBusca> pseudonimos) =>
        [.. pseudonimos.Select(p => new BsonDocument { ["hash"] = p.Hash, ["hmacKeyVersion"] = p.Versao })];

    private static List<PseudonimoDaBusca> LerPseudonimos(BsonValue valor) =>
        [.. valor.AsBsonArray.Select(p => new PseudonimoDaBusca(p["hash"].AsString, p["hmacKeyVersion"].AsString))];
}
