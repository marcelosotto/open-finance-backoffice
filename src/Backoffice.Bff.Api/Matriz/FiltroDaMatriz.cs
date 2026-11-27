using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Identidade;
using Backoffice.Bff.Aplicacao.Contrato;
using Backoffice.Bff.Aplicacao.Matriz;

namespace Backoffice.Bff.Api.Matriz;

/// <summary>Valor de sucesso que o filtro corta pelo esquema da operação antes de responder (FR-005).</summary>
internal sealed record RespostaDoBff(object Valor);

/// <summary>
/// A matriz em toda operação do contrato (RN01 a RN03, FR-002 a FR-005): 401 sem identidade, 403 sem
/// perfil conhecido ou fora do <c>x-perfis</c>; na resposta de sucesso, o corte por classe.
/// </summary>
internal sealed class FiltroDaMatriz(ServicoDeIdentidade identidade) : IEndpointFilter
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        // Acentos legíveis nas frases da tela; os caracteres de HTML continuam escapados.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var contexto = context.HttpContext;
        var operacao = contexto.GetEndpoint()?.Metadata.GetMetadata<Operacao>()
            ?? throw new InvalidOperationException("Rota sem operação do contrato.");
        if (operacao.Publica)
        {
            return await next(context).ConfigureAwait(false);
        }

        var usuario = await identidade.Identificar(contexto).ConfigureAwait(false);
        if (usuario is null)
        {
            return Problemas.NaoAutenticado(contexto);
        }

        if (!usuario.TemPerfilConhecido || !usuario.PodeChamar(operacao.Perfis))
        {
            return Problemas.SemPermissao(contexto);
        }

        var resultado = await next(context).ConfigureAwait(false);
        if (resultado is not RespostaDoBff resposta)
        {
            return resultado;
        }

        var json = JsonSerializer.SerializeToNode(resposta.Valor, Json);
        if (!operacao.SemCorte)
        {
            // Sem esquema no contrato, nada sai: fecha por padrão.
            json = operacao.Resposta is null ? null : CortadorDeCampos.Cortar(json, operacao.Resposta, usuario.Perfis);
        }

        return Results.Json(json, Json, statusCode: operacao.StatusDeSucesso);
    }
}
