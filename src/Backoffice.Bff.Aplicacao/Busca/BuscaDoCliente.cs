using Backoffice.Bff.Dominio.Busca;

namespace Backoffice.Bff.Aplicacao.Busca;

/// <summary>O pedido de <c>POST /v1/atendimento/buscas</c>, como chegou (o valor em claro só vive aqui, PR05).</summary>
public sealed record PedidoDeBusca(string? Tipo, string? Valor, ContaDigitada? Conta, int? PeriodoDias);

public sealed record ErroDeCampo(string Campo, string Mensagem);

/// <summary>O resultado do cliente com o que a tela precisa além das frases (RN13, RN15).</summary>
public sealed record ResultadoDoCliente(
    string BuscaId,
    string CriterioMascarado,
    DateTimeOffset De,
    DateTimeOffset Ate,
    ResultadoDaBusca Resultado,
    IReadOnlyList<string> ModulosSemInformacao);

/// <summary>Desfechos possíveis da busca.</summary>
public abstract record DesfechoDaBusca
{
    public sealed record Pronto(ResultadoDoCliente Resultado) : DesfechoDaBusca;

    public sealed record Invalido(IReadOnlyList<ErroDeCampo> Erros) : DesfechoDaBusca;

    public sealed record MuitasBuscas(TimeSpan TenteEm) : DesfechoDaBusca;

    public sealed record Vencida : DesfechoDaBusca;
}

/// <summary>
/// A busca do Atendimento (UC02, UC03, sequência 01): confere o critério, calcula o HMAC, consulta os módulos
/// em paralelo, monta o resultado e registra a busca e o acesso.
/// </summary>
public sealed class BuscaDoCliente(
    IPseudonimizador pseudonimizador,
    IModulosDaBusca modulos,
    IRepositorioDaBusca repositorio,
    TimeProvider relogio,
    OpcoesDaBusca opcoes)
{
    public const string ModuloColetor = "coletor";
    public const string ModuloPcm = "pcm";
    public const string ModuloMqd = "mqd";

    private static readonly int[] Periodos = [7, 30, 90];

    public async Task<DesfechoDaBusca> Buscar(PedidoDeBusca pedido, QuemPede quem, CancellationToken cancelamento)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        ArgumentNullException.ThrowIfNull(quem);
        var erros = Conferir(pedido, out var tipo);
        if (erros.Count > 0)
        {
            return new DesfechoDaBusca.Invalido(erros);
        }

        // Limite contra varredura de clientes (RN17).
        var agora = relogio.GetUtcNow();
        var janela = TimeSpan.FromMinutes(opcoes.JanelaDoLimiteMinutos);
        var (quantidade, maisAntiga) = await repositorio.BuscasDesde(quem.Usuario, agora - janela, cancelamento).ConfigureAwait(false);
        if (quantidade >= opcoes.LimiteDeBuscas)
        {
            var espera = (maisAntiga ?? agora) + janela - agora;
            return new DesfechoDaBusca.MuitasBuscas(espera < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : espera);
        }

        await repositorio.ContarBusca(quem.Usuario, agora, agora + janela, cancelamento).ConfigureAwait(false);

        // O valor em claro vira HMAC aqui e não segue adiante (RN12, RN13).
        var criterio = tipo switch
        {
            TipoDeCriterio.Cpf or TipoDeCriterio.Cnpj => new CriterioParaOsModulos(pseudonimizador.Documento(pedido.Valor!), [], null, null),
            TipoDeCriterio.Conta => new CriterioParaOsModulos(
                [], pseudonimizador.Conta(pedido.Conta!.CompeCode, pedido.Conta.Agencia, pedido.Conta.Numero, pedido.Conta.Digito), null, null),
            TipoDeCriterio.Consentimento => new CriterioParaOsModulos([], [], pedido.Valor, null),
            _ => new CriterioParaOsModulos([], [], null, pedido.Valor!.ToLowerInvariant()),
        };
        var mascarado = Criterios.Mascarar(tipo, pedido.Valor, pedido.Conta);
        var periodo = pedido.PeriodoDias ?? 30;
        var busca = new BuscaRegistrada(
            Guid.NewGuid().ToString("N"),
            quem.Usuario,
            tipo,
            mascarado,
            criterio.DocumentHashes,
            criterio.AccountHashes,
            criterio.ConsentId,
            criterio.FapiInteractionId,
            periodo,
            agora,
            agora.AddHours(opcoes.DuracaoDaBuscaHoras));
        var resultado = await Consultar(busca, agora, quem, cancelamento).ConfigureAwait(false);

        await repositorio.Guardar(busca, cancelamento).ConfigureAwait(false);
        await repositorio.RegistrarAcesso(new RegistroDeAcesso(
            quem.Usuario,
            quem.Perfil,
            tipo,
            [.. criterio.DocumentHashes, .. criterio.AccountHashes],
            busca.BuscaId,
            resultado.Resultado.Secoes.Sum(s => s.Bancos.Sum(b => b.Produtos.Count)),
            agora), cancelamento).ConfigureAwait(false);
        return new DesfechoDaBusca.Pronto(resultado);
    }

    /// <summary>Reabre a busca registrada, recalculando pelos módulos (RN15).</summary>
    public async Task<DesfechoDaBusca> Reabrir(string buscaId, QuemPede quem, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var busca = await repositorio.Ler(buscaId, cancelamento).ConfigureAwait(false);
        if (busca is null || busca.ExpiraEm <= agora)
        {
            return new DesfechoDaBusca.Vencida();
        }

        return new DesfechoDaBusca.Pronto(await Consultar(busca, agora, quem, cancelamento).ConfigureAwait(false));
    }

    private async Task<ResultadoDoCliente> Consultar(BuscaRegistrada busca, DateTimeOffset agora, QuemPede quem, CancellationToken cancelamento)
    {
        var de = agora.AddDays(-busca.PeriodoDias);
        var criterio = new CriterioParaOsModulos(busca.DocumentHashes, busca.AccountHashes, busca.ConsentId, busca.FapiInteractionId);
        var porProtocolo = busca.Tipo == TipoDeCriterio.Protocolo;

        // Os três módulos em paralelo; cada adaptador tem o tempo máximo dele (RN14).
        var chamadas = modulos.Chamadas(criterio, de, agora, quem, cancelamento);
        var validacoes = modulos.Validacoes(criterio, de, agora, quem, cancelamento);
        var nomes = modulos.NomesDosBancos(quem, cancelamento);
        var consentimentos = porProtocolo ? null : modulos.Consentimentos(criterio, quem, cancelamento);
        await Task.WhenAll(chamadas, validacoes, nomes).ConfigureAwait(false);

        RespostaDoModulo<ConsentimentoDoColetor> doColetor;
        if (consentimentos is not null)
        {
            doColetor = await consentimentos.ConfigureAwait(false);
        }
        else
        {
            // Pelo protocolo, o consentId da chamada completa a consulta ao Coletor (sequência 01).
            var consentId = (chamadas.Result.Itens ?? []).Select(c => c.ConsentId).FirstOrDefault(c => c is not null);
            doColetor = consentId is null
                ? new RespostaDoModulo<ConsentimentoDoColetor>([])
                : await modulos.Consentimentos(new CriterioParaOsModulos([], [], consentId, null), quem, cancelamento).ConfigureAwait(false);
        }

        var semInformacao = new List<string>();
        if (!doColetor.TemInformacao)
        {
            semInformacao.Add(ModuloColetor);
        }

        if (!chamadas.Result.TemInformacao)
        {
            semInformacao.Add(ModuloPcm);
        }

        if (!validacoes.Result.TemInformacao)
        {
            semInformacao.Add(ModuloMqd);
        }

        var dados = new DadosDosModulos(
            doColetor.Itens ?? [],
            chamadas.Result.Itens ?? [],
            validacoes.Result.Itens ?? [],
            nomes.Result,
            semInformacao);
        var resultado = MontadorDoResultado.Montar(dados, busca.Tipo == TipoDeCriterio.Conta, agora, opcoes.Semaforo);
        return new ResultadoDoCliente(busca.BuscaId, busca.CriterioMascarado, de, agora, resultado, semInformacao);
    }

    /// <summary>Confere o pedido (RN10, T01). As frases por campo são as da tela T01.</summary>
    public static List<ErroDeCampo> Conferir(PedidoDeBusca pedido, out TipoDeCriterio tipo)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        var erros = new List<ErroDeCampo>();
        if (pedido.PeriodoDias is { } dias && !Periodos.Contains(dias))
        {
            erros.Add(new("periodoDias", "Escolha 7, 30 ou 90 dias."));
        }

        if (!Criterios.TentarLerTipo(pedido.Tipo, out tipo))
        {
            erros.Add(new("tipo", "Confira o número digitado"));
            return erros;
        }

        var (valido, campo, mensagem) = tipo switch
        {
            TipoDeCriterio.Cpf => (pedido.Conta is null && Criterios.CpfValido(pedido.Valor), "valor", "Confira o número digitado"),
            TipoDeCriterio.Cnpj => (pedido.Conta is null && Criterios.CnpjValido(pedido.Valor), "valor", "Confira o número digitado"),
            TipoDeCriterio.Consentimento => (pedido.Conta is null && Criterios.ConsentIdValido(pedido.Valor), "valor", "Confira o código da autorização"),
            TipoDeCriterio.Protocolo => (pedido.Conta is null && Criterios.ProtocoloValido(pedido.Valor), "valor",
                "Confira o protocolo. Ele tem 36 caracteres, com letras, números e hífens"),
            _ => (pedido.Valor is null && Criterios.ContaValida(pedido.Conta), "conta", "Confira a agência e a conta"),
        };
        if (!valido)
        {
            erros.Add(new(campo, mensagem));
        }

        return erros;
    }
}
