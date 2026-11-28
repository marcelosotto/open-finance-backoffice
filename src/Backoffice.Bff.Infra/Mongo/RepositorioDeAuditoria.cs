using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Backoffice.Bff.Infra.Mongo;

/// <summary>Um registro de auditoria (RN36, modelo de dados): de configuração ou, com <c>Tipo</c> "operacao", de operação (RN47).</summary>
public sealed record RegistroDeMudanca(
    string Usuario,
    string Perfil,
    DateTimeOffset Em,
    string Modulo,
    string Chave,
    string Operacao,
    JsonNode? Antes,
    JsonNode? Depois,
    string Motivo,
    string Resultado,
    string? VersaoAnterior,
    string? VersaoNova,
    string? CorrelationId,
    string? Detalhe = null,
    string Tipo = "configuracao");

/// <summary>A auditoria do BFF, só de inserção (RN36, RNF04): nada aqui altera nem apaga um registro.</summary>
public sealed class RepositorioDeAuditoria(IMongoDatabase banco)
{
    public const string Colecao = "auditoria";

    private Lazy<Task> _indices = new(() => CriarIndices(banco));

    public async Task<string> Registrar(RegistroDeMudanca registro, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(registro);
        await Indices(cancelamento).ConfigureAwait(false);
        var id = ObjectId.GenerateNewId();
        await banco.GetCollection<BsonDocument>(Colecao).InsertOneAsync(new BsonDocument
        {
            ["_id"] = id,
            ["tipo"] = registro.Tipo,
            ["usuario"] = registro.Usuario,
            ["perfil"] = registro.Perfil,
            ["em"] = registro.Em.UtcDateTime,
            ["modulo"] = registro.Modulo,
            ["chave"] = registro.Chave,
            ["operacao"] = registro.Operacao,
            ["antes"] = Bson(registro.Antes),
            ["depois"] = Bson(registro.Depois),
            ["motivo"] = registro.Motivo,
            ["resultado"] = registro.Resultado,
            ["versaoAnterior"] = (BsonValue?)registro.VersaoAnterior ?? BsonNull.Value,
            ["versaoNova"] = (BsonValue?)registro.VersaoNova ?? BsonNull.Value,
            ["correlationId"] = (BsonValue?)registro.CorrelationId ?? BsonNull.Value,
            ["detalhe"] = (BsonValue?)registro.Detalhe ?? BsonNull.Value,
        }, cancellationToken: cancelamento).ConfigureAwait(false);
        return id.ToString();
    }

    /// <summary>Os registros do mais novo para o mais antigo, no formato do contrato (RegistroDeAuditoria).</summary>
    public async Task<JsonArray> Listar(string? chave, int limite, CancellationToken cancelamento)
    {
        var filtro = chave is null ? new BsonDocument() : new BsonDocument("chave", chave);
        var documentos = await banco.GetCollection<BsonDocument>(Colecao)
            .Find(filtro).Sort(new BsonDocument("em", -1)).Limit(Math.Clamp(limite, 1, 500))
            .ToListAsync(cancelamento).ConfigureAwait(false);
        return [.. documentos.Select(d => (JsonNode)new JsonObject
        {
            ["id"] = d["_id"].ToString(),
            ["tipo"] = d["tipo"].AsString,
            ["em"] = d["em"].ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture),
            ["usuario"] = d["usuario"].AsString,
            ["perfil"] = d["perfil"].AsString,
            ["modulo"] = d["modulo"].AsString,
            ["chave"] = d["chave"].AsString,
            ["operacao"] = d["operacao"].AsString,
            ["antes"] = Json(d["antes"]),
            ["depois"] = Json(d["depois"]),
            ["motivo"] = d["motivo"].AsString,
            ["resultado"] = d["resultado"].AsString,
            ["versaoAnterior"] = d["versaoAnterior"].IsBsonNull ? null : d["versaoAnterior"].AsString,
            ["versaoNova"] = d["versaoNova"].IsBsonNull ? null : d["versaoNova"].AsString,
            ["correlationId"] = d["correlationId"].IsBsonNull ? null : d["correlationId"].AsString,
        })];
    }

    private async Task Indices(CancellationToken cancelamento)
    {
        var atual = _indices;
        try
        {
            await atual.Value.WaitAsync(cancelamento).ConfigureAwait(false);
        }
        catch (MongoException)
        {
            Interlocked.CompareExchange(ref _indices, new(() => CriarIndices(banco)), atual);
            throw;
        }
    }

    private static async Task CriarIndices(IMongoDatabase banco) =>
        await banco.GetCollection<BsonDocument>(Colecao).Indexes.CreateManyAsync(
        [
            new CreateIndexModel<BsonDocument>(new BsonDocument("em", -1)),
            new CreateIndexModel<BsonDocument>(new BsonDocument { ["chave"] = 1, ["em"] = -1 }),
        ]).ConfigureAwait(false);

    private static BsonValue Bson(JsonNode? json) => json is null ? BsonNull.Value : BsonDocument.Parse(json.ToJsonString());

    private static JsonNode? Json(BsonValue valor) =>
        valor.IsBsonNull ? null : JsonNode.Parse(valor.ToJson(new MongoDB.Bson.IO.JsonWriterSettings { OutputMode = MongoDB.Bson.IO.JsonOutputMode.RelaxedExtendedJson }));
}
