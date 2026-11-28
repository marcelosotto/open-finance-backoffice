using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backoffice.Bff.Api.Erros;
using Backoffice.Bff.Api.Matriz;
using Backoffice.Bff.Aplicacao.Busca;
using Backoffice.Bff.Dominio.Configuracao;
using Backoffice.Bff.Infra.Modulos;
using Backoffice.Bff.Infra.Mongo;

namespace Backoffice.Bff.Api.Rotas;

/// <summary>
/// Os cadastros do Simulador (spec 008, T40 a T42, S-01): criar e remover bancos, e ler, criar, mudar e remover perfis
/// de dados e regras de cenário. O Simulador não devolve ETag (T-04): a versão é o resumo do valor, conferida com
/// <c>If-Match</c> antes de mandar. Toda escrita pede motivo, leva o autor em <c>x-sim-autor</c> e fica na auditoria
/// (RN35, RN36, RN40).
/// </summary>
internal static class RotasDosCadastrosDoSimulador
{
    private const string Modulo = ClienteDosModulos.Simulador;
    private const string Recusa = "O Simulador recusou o pedido.";
    private const string Perfis = "/admin/massa/perfis";
    private const string Regras = "/admin/cenarios/regras";
    private static readonly string[] CamposDoCadastro = ["nome", "perfil", "publico", "produtos"];

    public static async Task<object> Obter(HttpContext contexto, string chave, MembroDoSimulador membro)
    {
        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(Modulo))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var (status, valor) = await Ler(envio, membro, RotasDaConfiguracao.Quem(contexto), contexto.RequestAborted).ConfigureAwait(false);
        if (valor is null)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var versao = CadastroDoSimulador.Versao(valor);
        contexto.Response.Headers.ETag = versao;
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = chave,
            ["modulo"] = Modulo,
            ["nome"] = valor["nome"]?.DeepClone(),
            ["somenteLeitura"] = membro.Colecao == CadastroDoSimulador.PerfisDeDados && CadastroDoSimulador.EhPronto(membro.Id),
            ["versao"] = versao,
            ["valor"] = valor,
            ["ultimaMudanca"] = null,
        });
    }

    public static async Task<object> Alterar(HttpContext contexto, string chave, MembroDoSimulador membro)
    {
        if (Motivo(contexto) is not { } motivo)
        {
            return SemMotivo(contexto);
        }

        var ifMatch = contexto.Request.Headers.IfMatch.ToString().Trim();
        if (ifMatch.Length == 0)
        {
            return Problemas.SemVersao(contexto);
        }

        if (await Corpo(contexto).ConfigureAwait(false) is not { } valor)
        {
            return Problemas.Invalido(contexto, "Confira o valor.", [new ErroDoProblema("valor", "Mande o valor do item como objeto.")]);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(Modulo))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = RotasDaConfiguracao.Quem(contexto);
        var (status, atual) = await Ler(envio, membro, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (atual is null)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var versaoAnterior = CadastroDoSimulador.Versao(atual);
        if (ifMatch != versaoAnterior)
        {
            return Problemas.VersaoMudou(contexto);
        }

        HttpMethod metodo;
        string caminho;
        JsonObject? corpo;
        IReadOnlyList<ErroDoValor> erros;
        var id = Uri.EscapeDataString(membro.Id);
        if (membro.Colecao == CadastroDoSimulador.PerfisDeDados)
        {
            if (CadastroDoSimulador.EhPronto(membro.Id))
            {
                return Problemas.Invalido(contexto, "O perfil pronto não muda.", [new ErroDoProblema("valor.nome", "Use Copiar para criar um parecido.")]);
            }

            var junto = (JsonObject)atual.DeepClone();
            foreach (var (campo, novo) in valor)
            {
                junto[campo] = novo?.DeepClone();
            }

            erros = CadastroDoSimulador.ConferirPerfil(junto, novo: false);
            (metodo, caminho, corpo) = (HttpMethod.Put, $"{Perfis}/{id}", CadastroDoSimulador.CorpoDoPerfil(junto));
        }
        else
        {
            var pedido = CadastroDoSimulador.PedidoDaRegra(atual, valor);
            erros = CadastroDoSimulador.ConferirRegra(pedido);
            (metodo, caminho, corpo) = CadastroDoSimulador.SoLigada(atual, pedido)
                ? (HttpMethod.Post, $"{Regras}/{id}/{(pedido["ligada"] is JsonValue l && l.TryGetValue<bool>(out var ligada) && ligada ? "ligar" : "desligar")}", (JsonObject?)null)
                : (HttpMethod.Put, $"{Regras}/{id}", pedido);
        }

        if (erros.Count > 0)
        {
            return Invalido(contexto, erros);
        }

        return await Escrever(contexto, envio, quem, chave, "alterar", motivo, atual, versaoAnterior, metodo, caminho, corpo ?? valor, corpo,
            async _ => (chave, (await Ler(envio, membro, quem, contexto.RequestAborted).ConfigureAwait(false)).Valor)).ConfigureAwait(false);
    }

    public static async Task<object> Criar(HttpContext contexto, string colecao)
    {
        if (Motivo(contexto) is not { } motivo)
        {
            return SemMotivo(contexto);
        }

        if (await Corpo(contexto).ConfigureAwait(false) is not { } valor)
        {
            return Problemas.Invalido(contexto, "Confira o valor.", [new ErroDoProblema("valor", "Mande o valor do item como objeto.")]);
        }

        var erros = colecao switch
        {
            CadastroDoSimulador.Bancos => CadastroDoSimulador.ConferirBanco(valor, novo: true),
            CadastroDoSimulador.PerfisDeDados => CadastroDoSimulador.ConferirPerfil(valor, novo: true),
            _ => CadastroDoSimulador.ConferirRegra(CadastroDoSimulador.PedidoDaRegra(null, valor)),
        };
        if (erros.Count > 0)
        {
            return Invalido(contexto, erros);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(Modulo))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = RotasDaConfiguracao.Quem(contexto);
        switch (colecao)
        {
            case CadastroDoSimulador.Bancos:
                // O cadastro do Simulador só aceita nome, perfil, público e produtos; os limites mudam depois, em Editar.
                var banco = new JsonObject();
                foreach (var campo in CamposDoCadastro.Where(valor.ContainsKey))
                {
                    banco[campo] = valor[campo]?.DeepClone();
                }

                return await Escrever(contexto, envio, quem, colecao, "criar", motivo, null, null, HttpMethod.Post, "/admin/instituicoes", banco, banco,
                    json => Task.FromResult<(string, JsonObject?)>(($"{colecao}.{json?["endereco"]}", json as JsonObject))).ConfigureAwait(false);

            case CadastroDoSimulador.PerfisDeDados:
                var nome = valor["nome"]!.GetValue<string>().Trim();
                var (status, existentes) = await envio.Enviar(Modulo, HttpMethod.Get, Perfis, null, quem, contexto.RequestAborted).ConfigureAwait(false);
                if (status != HttpStatusCode.OK)
                {
                    return Problemas.ModuloIndisponivel(contexto);
                }

                if ((existentes as JsonArray ?? []).Any(p => p?["nome"]?.ToString() == nome))
                {
                    return Problemas.Conflito(contexto, "Já existe um perfil de dados com esse nome.", null);
                }

                var membro = new MembroDoSimulador(colecao, nome);
                return await Escrever(contexto, envio, quem, $"{colecao}.{nome}", "criar", motivo, null, null, HttpMethod.Put,
                    $"{Perfis}/{Uri.EscapeDataString(nome)}", valor, CadastroDoSimulador.CorpoDoPerfil(valor),
                    async _ => ($"{colecao}.{nome}", (await Ler(envio, membro, quem, contexto.RequestAborted).ConfigureAwait(false)).Valor)).ConfigureAwait(false);

            default:
                var pedido = CadastroDoSimulador.PedidoDaRegra(null, valor);
                return await Escrever(contexto, envio, quem, colecao, "criar", motivo, null, null, HttpMethod.Post, Regras, pedido, pedido,
                    json => Task.FromResult<(string, JsonObject?)>(($"{colecao}.{json?["id"]}", json as JsonObject))).ConfigureAwait(false);
        }
    }

    /// <summary>Remove: o banco o Simulador apaga (sem clientes) ou inativa (com clientes); perfil de dados e regra saem.</summary>
    public static async Task<object> Remover(HttpContext contexto, string chave, MembroDoSimulador membro)
    {
        if (Motivo(contexto) is not { } motivo)
        {
            return SemMotivo(contexto);
        }

        var envio = contexto.RequestServices.GetRequiredService<ClienteDosModulos>();
        if (!envio.Configurado(Modulo))
        {
            return Problemas.SimuladorAusente(contexto);
        }

        var quem = RotasDaConfiguracao.Quem(contexto);
        var (status, atual) = await Ler(envio, membro, quem, contexto.RequestAborted).ConfigureAwait(false);
        if (atual is null)
        {
            return status == HttpStatusCode.NotFound ? Problemas.NaoEncontrado(contexto) : Problemas.ModuloIndisponivel(contexto);
        }

        var caminho = Caminho(membro);
        return await Escrever(contexto, envio, quem, chave, "remover", motivo, atual, CadastroDoSimulador.Versao(atual), HttpMethod.Delete, caminho, null, null,
            json => Task.FromResult<(string, JsonObject?)>((chave, json as JsonObject ?? new JsonObject { ["resultado"] = "apagado" }))).ConfigureAwait(false);
    }

    /// <summary>
    /// Manda a escrita ao Simulador e grava a auditoria, aplicada ou recusada. Na aplicada, <paramref name="concluir"/>
    /// diz a chave do item e o valor depois, que dá a versão nova.
    /// </summary>
    private static async Task<object> Escrever(
        HttpContext contexto, ClienteDosModulos envio, QuemPede quem, string chave, string operacao, string motivo, JsonObject? antes, string? versaoAnterior,
        HttpMethod metodo, string caminho, JsonObject? pedido, JsonObject? corpo, Func<JsonNode?, Task<(string Chave, JsonObject? Depois)>> concluir)
    {
        var extras = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["x-sim-autor"] = quem.Usuario,
            ["X-Motivo"] = Uri.EscapeDataString(motivo),
        };
        var (status, json) = await envio.Enviar(Modulo, metodo, caminho, corpo, quem, contexto.RequestAborted, extras).ConfigureAwait(false);
        if (status is null || (int)status >= 500)
        {
            return Problemas.ModuloIndisponivel(contexto);
        }

        var auditoria = contexto.RequestServices.GetRequiredService<RepositorioDeAuditoria>();
        var agora = contexto.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if ((int)status >= 300)
        {
            var mensagem = PassagemDoSimulador.Mensagem(json);
            await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, chave, operacao, antes?.DeepClone(), pedido?.DeepClone(), motivo,
                "recusada_pelo_modulo", versaoAnterior, null, quem.CorrelationId, mensagem), contexto.RequestAborted).ConfigureAwait(false);
            return status switch
            {
                HttpStatusCode.NotFound => Problemas.NaoEncontrado(contexto),
                HttpStatusCode.Conflict => Problemas.Conflito(contexto, "O Simulador não deixou: o item já existe ou está em uso.", mensagem),
                _ => Problemas.RecusadaPeloModulo(contexto, Recusa, mensagem),
            };
        }

        var (chaveFinal, depois) = await concluir(json).ConfigureAwait(false);
        var versaoNova = operacao == "remover" || depois is null ? null : CadastroDoSimulador.Versao(depois);
        var id = await auditoria.Registrar(new RegistroDeMudanca(quem.Usuario, quem.Perfil, agora, Modulo, chaveFinal, operacao, antes?.DeepClone(), depois?.DeepClone(),
            motivo, "aplicada", versaoAnterior, versaoNova, quem.CorrelationId), contexto.RequestAborted).ConfigureAwait(false);
        if (versaoNova is not null)
        {
            contexto.Response.Headers.ETag = versaoNova;
        }

        // O status de sucesso (200 ou 201) sai do contrato, no filtro da matriz.
        return new RespostaDoBff(new JsonObject
        {
            ["chave"] = chaveFinal,
            ["versao"] = versaoNova,
            ["resultado"] = depois?.DeepClone(),
            ["auditoriaId"] = id,
        });
    }

    /// <summary>O valor atual do membro no Simulador; o perfil de dados vem da lista, com a origem (pronto ou criado).</summary>
    private static async Task<(HttpStatusCode? Status, JsonObject? Valor)> Ler(ClienteDosModulos envio, MembroDoSimulador membro, QuemPede quem, CancellationToken cancelamento)
    {
        if (membro.Colecao == CadastroDoSimulador.PerfisDeDados)
        {
            var (status, lista) = await envio.Enviar(Modulo, HttpMethod.Get, Perfis, null, quem, cancelamento).ConfigureAwait(false);
            if (status != HttpStatusCode.OK)
            {
                return (status, null);
            }

            return (lista as JsonArray ?? []).OfType<JsonObject>().FirstOrDefault(p => p["nome"]?.ToString() == membro.Id) is { } perfil
                ? (status, ComOrigem(perfil))
                : (HttpStatusCode.NotFound, null);
        }

        var (situacao, json) = await envio.Enviar(Modulo, HttpMethod.Get, Caminho(membro), null, quem, cancelamento).ConfigureAwait(false);
        return (situacao, situacao == HttpStatusCode.OK ? json as JsonObject : null);
    }

    /// <summary>O perfil de dados com a origem: "pronto" (não muda nem sai) ou "criado".</summary>
    internal static JsonObject ComOrigem(JsonObject perfil)
    {
        var copia = (JsonObject)perfil.DeepClone();
        copia["origem"] = CadastroDoSimulador.EhPronto(perfil["nome"]?.ToString() ?? string.Empty) ? "pronto" : "criado";
        return copia;
    }

    private static string Caminho(MembroDoSimulador membro) => membro.Colecao switch
    {
        CadastroDoSimulador.Bancos => "/admin/instituicoes/" + Uri.EscapeDataString(membro.Id),
        CadastroDoSimulador.PerfisDeDados => $"{Perfis}/{Uri.EscapeDataString(membro.Id)}",
        _ => $"{Regras}/{Uri.EscapeDataString(membro.Id)}",
    };

    private static IResult Invalido(HttpContext contexto, IReadOnlyList<ErroDoValor> erros) =>
        Problemas.Invalido(contexto, "Confira os campos.", [.. erros.Select(e => new ErroDoProblema("valor." + e.Campo, e.Mensagem))]);

    /// <summary>O motivo, já decodificado (o portal manda por percentual, como o contrato diz); nulo se não serve.</summary>
    private static string? Motivo(HttpContext contexto)
    {
        var motivo = Uri.UnescapeDataString(contexto.Request.Headers["X-Motivo"].ToString());
        return ItemDoSimulador.ConferirMotivo(motivo) is null ? motivo.Trim() : null;
    }

    private static IResult SemMotivo(HttpContext contexto)
    {
        var frase = ItemDoSimulador.ConferirMotivo(null)!;
        return Problemas.Invalido(contexto, frase, [new ErroDoProblema("X-Motivo", frase)]);
    }

    private static async Task<JsonObject?> Corpo(HttpContext contexto)
    {
        try
        {
            // Serializar de novo pega texto que não é UTF-8 válido dentro do JSON: vira 422, não 500.
            return await JsonNode.ParseAsync(contexto.Request.Body, cancellationToken: contexto.RequestAborted).ConfigureAwait(false) is JsonObject { } corpo
                && corpo["valor"] is JsonObject valor
                ? JsonNode.Parse(valor.ToJsonString())!.AsObject()
                : null;
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
