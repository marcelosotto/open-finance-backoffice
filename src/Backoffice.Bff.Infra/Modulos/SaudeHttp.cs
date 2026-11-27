using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Aplicacao.Situacao;
using Backoffice.Bff.Dominio.Busca;
using Backoffice.Bff.Dominio.Situacao;

namespace Backoffice.Bff.Infra.Modulos;

/// <summary>A saúde do Coletor (C-05, C-10) e do Simulador (S-01) para a T00, sem recalcular cor (PR04).</summary>
public sealed class SaudeHttp(ClienteDosModulos envio) : ISaudeDosModulos
{
    public async Task<SaudeDaColeta?> SaudeDaColeta(QuemPede quem, CancellationToken cancelamento)
    {
        var saude = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/saude", null, quem, cancelamento);
        var alertas = envio.Enviar(ModulosHttp.Coletor, HttpMethod.Get, "/api/v1/alertas?estado=aberto&limite=500", null, quem, cancelamento);
        await Task.WhenAll(saude, alertas).ConfigureAwait(false);
        if (saude.Result.Status != HttpStatusCode.OK || saude.Result.Json is not JsonObject corpo)
        {
            return null;
        }

        try
        {
            var transmissoras = (corpo["transmissoras"] as JsonArray ?? [])
                .OfType<JsonObject>()
                .Select(t => new TransmissoraNaSaude(
                    Texto(t, "organisationId"),
                    Texto(t, "nome") ?? "Banco não identificado",
                    LerCor(Texto(t, "cor")),
                    Inteiro(t, "atrasoMinutos"),
                    Inteiro(t, "emQuarentena"),
                    Inteiro(t, "bloqueados")))
                .ToList();
            // Os alertas são um complemento: sem eles, a saúde sai sem o "desde".
            var abertos = alertas.Result.Status == HttpStatusCode.OK && alertas.Result.Json?["itens"] is JsonArray itens
                ? itens.OfType<JsonObject>()
                    .Where(a => Texto(a, "abertoEm") is not null)
                    .Select(a => new AlertaAberto(
                        Texto(a, "nivel"),
                        DateTimeOffset.Parse(Texto(a, "abertoEm")!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
                        Texto(a, "transmissora")))
                    .ToList()
                : [];
            return new SaudeDaColeta(LerCor(Texto(corpo, "semaforo")), transmissoras, abertos);
        }
        catch (Exception erro) when (erro is FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    public async Task<bool?> SimuladorResponde(QuemPede quem, CancellationToken cancelamento)
    {
        if (!envio.Configurado(ClienteDosModulos.Simulador))
        {
            return null;
        }

        var (status, _) = await envio.Enviar(ClienteDosModulos.Simulador, HttpMethod.Get, "/admin/instituicoes", null, quem, cancelamento)
            .ConfigureAwait(false);
        return status is >= HttpStatusCode.OK and < HttpStatusCode.MultipleChoices;
    }

    /// <summary>A cor do Coletor; desconhecida vira cinza, nunca verde.</summary>
    public static Cor LerCor(string? cor) => cor switch
    {
        "verde" => Cor.Verde,
        "amarelo" => Cor.Amarelo,
        "vermelho" => Cor.Vermelho,
        _ => Cor.Cinza,
    };

    private static string? Texto(JsonObject objeto, string nome) =>
        objeto[nome] is JsonValue valor && valor.TryGetValue<string>(out var texto) ? texto : null;

    private static int Inteiro(JsonObject objeto, string nome) =>
        objeto[nome] is JsonValue valor && valor.TryGetValue<int>(out var numero) ? numero : 0;
}
