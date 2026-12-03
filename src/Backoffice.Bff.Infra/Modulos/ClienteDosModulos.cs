using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Busca;

namespace Backoffice.Bff.Infra.Modulos;

/// <summary>
/// O envio comum a todo módulo (T-02, T-03, RN14): token de serviço, <c>X-Usuario</c>, <c>X-Perfil</c> e
/// <c>X-Correlation-Id</c>, tempo máximo por chamada. Falha de rede, demora ou corpo inválido devolvem
/// status nulo, que quem chama trata como "sem informação".
/// </summary>
public sealed class ClienteDosModulos(IHttpClientFactory clientes, OpcoesDosModulosHttp opcoes)
{
    public const string Simulador = "simulador";

    /// <summary>Verdadeiro se o módulo tem endereço configurado (o Simulador só existe onde existe, RN40).</summary>
    public bool Configurado(string modulo) => clientes.CreateClient(modulo).BaseAddress is not null;

    public async Task<(HttpStatusCode? Status, JsonNode? Json)> Enviar(
        string modulo, HttpMethod metodo, string caminho, JsonNode? corpo, QuemPede quem, CancellationToken cancelamento,
        IReadOnlyDictionary<string, string>? extras = null)
    {
        var (status, json, _) = await EnviarComVersao(modulo, metodo, caminho, corpo, quem, cancelamento, extras).ConfigureAwait(false);
        return (status, json);
    }

    /// <summary>Como <see cref="Enviar"/>, devolvendo também o <c>ETag</c> do módulo (RN31: a versão é a do módulo dono).</summary>
    public Task<(HttpStatusCode? Status, JsonNode? Json, string? Versao)> EnviarComVersao(
        string modulo, HttpMethod metodo, string caminho, JsonNode? corpo, QuemPede quem, CancellationToken cancelamento,
        IReadOnlyDictionary<string, string>? extras = null) =>
        EnviarConteudo(modulo, metodo, caminho, corpo is null ? null : JsonContent.Create(corpo), quem, cancelamento, extras);

    /// <summary>Como <see cref="EnviarComVersao"/>, com um conteúdo qualquer (o arquivo do retorno oficial do MQD vai em multipart).</summary>
    public async Task<(HttpStatusCode? Status, JsonNode? Json, string? Versao)> EnviarConteudo(
        string modulo, HttpMethod metodo, string caminho, HttpContent? conteudo, QuemPede quem, CancellationToken cancelamento,
        IReadOnlyDictionary<string, string>? extras = null)
    {
        ArgumentNullException.ThrowIfNull(quem);
        var cliente = clientes.CreateClient(modulo);
        if (cliente.BaseAddress is null)
        {
            return (null, null, null);
        }

        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        tempo.CancelAfter(opcoes.TempoMaximoMs);
        using var pedido = new HttpRequestMessage(metodo, caminho);
        if (!string.IsNullOrEmpty(opcoes.TokenDeServico))
        {
            pedido.Headers.Authorization = new("Bearer", opcoes.TokenDeServico);
        }

        pedido.Headers.Add("X-Usuario", quem.Usuario);
        pedido.Headers.Add("X-Perfil", quem.Perfil);
        if (quem.CorrelationId is not null)
        {
            pedido.Headers.Add("X-Correlation-Id", quem.CorrelationId);
        }

        foreach (var (nome, valor) in extras ?? new Dictionary<string, string>())
        {
            pedido.Headers.TryAddWithoutValidation(nome, valor);
        }

        pedido.Content = conteudo;

        try
        {
            using var resposta = await cliente.SendAsync(pedido, tempo.Token).ConfigureAwait(false);
            var texto = await resposta.Content.ReadAsStringAsync(tempo.Token).ConfigureAwait(false);
            return (resposta.StatusCode, string.IsNullOrWhiteSpace(texto) ? null : JsonNode.Parse(texto), resposta.Headers.ETag?.ToString());
        }
        catch (Exception erro) when (erro is HttpRequestException or OperationCanceledException or JsonException)
        {
            return (null, null, null);
        }
    }
}
