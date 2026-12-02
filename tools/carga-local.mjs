// Carga do ambiente local com o Coletor real (perfil "coletor" do compose). Usa só as APIs públicas:
// a administração do Simulador e a API de operação do Coletor. Nenhum código dos módulos é mudado.
//
//   1. Cria bancos simulados fictícios, cada um com um perfil de comportamento do catálogo do Simulador.
//   2. Cria um lote de clientes com consentimentos nesses bancos (o Coletor lê a lista e começa a coletar). Os bancos
//      oferecem os 12 produtos, e a maior parte dos clientes tem todos eles (perfil "carteira-completa").
//   3. Liga no Coletor os fluxos de todas as famílias, quando a configuração gravada tem só parte deles.
//   4. Dá a cada banco um nome no cadastro de transmissoras do Coletor (sem nome, a tela mostra o organisationId).
//
// Pode rodar de novo: banco e transmissora que já existem só são conferidos; o lote só é criado se ainda não
// há clientes (ou com CARGA_MAIS=1). Roda pelo tools/carga-local.sh, dentro da rede do compose.

const SIMULADOR = process.env.SIMULADOR_ADMIN ?? 'http://simulador:8081';
const COLETOR = process.env.COLETOR_URL ?? 'http://coletor:8080';
const TOKEN = process.env.TOKEN_DE_SERVICO ?? 'token-de-servico-local';
const CLIENTES = Number(process.env.CARGA_CLIENTES ?? 300);
const CONSENTIMENTOS_POR_CLIENTE = Number(process.env.CARGA_CONSENTIMENTOS_POR_CLIENTE ?? 2);
const MAIS = process.env.CARGA_MAIS === '1';
const AUTOR = 'carga-local';

// Nomes fictícios. O peso é a fatia dos clientes que cai em cada banco.
const BANCOS = [
  { nome: 'Banco Alfa', perfil: 'estavel', peso: 40 },
  { nome: 'Banco Gama', perfil: 'lento', peso: 25 },
  { nome: 'Banco Beta', perfil: 'instavel', peso: 20 },
  { nome: 'Banco Delta', perfil: 'timeout', peso: 15 },
];

async function pedir(metodo, url, { corpo, cabecalhos = {}, aceitar = [] } = {}) {
  const resposta = await fetch(url, {
    method: metodo,
    headers: { ...(corpo === undefined ? {} : { 'Content-Type': 'application/json' }), ...cabecalhos },
    body: corpo === undefined ? undefined : JSON.stringify(corpo),
  });
  const texto = await resposta.text();
  const json = texto ? JSON.parse(texto) : undefined;
  if (!resposta.ok && !aceitar.includes(resposta.status)) {
    throw new Error(`${metodo} ${url} respondeu ${resposta.status}: ${texto.slice(0, 400)}`);
  }
  return { status: resposta.status, json, etag: resposta.headers.get('etag') };
}

const doSimulador = (metodo, caminho, opcoes = {}) =>
  pedir(metodo, SIMULADOR + caminho, { ...opcoes, cabecalhos: { 'x-sim-autor': AUTOR, ...(opcoes.cabecalhos ?? {}) } });

const doColetor = (metodo, caminho, opcoes = {}) =>
  pedir(metodo, COLETOR + caminho, {
    ...opcoes,
    cabecalhos: {
      Authorization: `Bearer ${TOKEN}`,
      'X-Usuario': AUTOR,
      'X-Perfil': 'engenharia',
      'X-Motivo': encodeURIComponent('Carga do ambiente local com nomes ficticios'),
      ...(opcoes.cabecalhos ?? {}),
    },
  });

// Os 12 produtos do Simulador: com eles, o Coletor tem o que coletar em todas as famílias da API de Recursos.
const PRODUTOS = [
  'contas', 'cartoes', 'emprestimos', 'financiamentos', 'adiantamentos', 'direitos-creditorios',
  'investimentos', 'cambio', 'fundos', 'renda-variavel', 'renda-fixa-credito', 'tesouro-direto',
];

// O perfil de dados do cliente com todos os produtos; o resto como o "cliente-comum" do Simulador.
const CARTEIRA_COMPLETA = {
  transacoesMin: 0,
  transacoesMax: 4,
  valorMin: 10,
  valorMax: 2000,
  saldoInicial: 5000,
  tiposDeLancamento: ['PIX', 'TED', 'BOLETO', 'CARTAO'],
  produtos: PRODUTOS,
};

// A tabela de fluxos do Coletor (API de operação 0.5.0), com a periodicidade padrão de cada um.
const FLUXOS = [
  ['contas', 'transacoes', 'P1D'],
  ['cartao', 'transacoes', 'P6D'],
  ['cartao', 'faturas', 'P1M'],
  ['emprestimo', 'pagamentos', 'P7D'],
  ['financiamento', 'pagamentos', 'P7D'],
  ['adiantamento_a_depositantes', 'pagamentos', 'P7D'],
  ['direitos_creditorios', 'pagamentos', 'P7D'],
  ['cambio', 'eventos', 'P7D'],
  ['renda_fixa_bancaria', 'transacoes', 'P2D'],
  ['renda_fixa_credito', 'transacoes', 'P2D'],
  ['renda_variavel', 'transacoes', 'P6D'],
  ['tesouro_direto', 'transacoes', 'P2D'],
  ['fundos', 'transacoes', 'P2D'],
].map(([familia, fluxo, periodicidade]) => ({ familia, fluxo, periodicidade }));

const esperar = (ms) => new Promise((r) => setTimeout(r, ms));

async function bancos() {
  const existentes = (await doSimulador('GET', '/admin/instituicoes')).json;
  const prontos = [];
  for (const banco of BANCOS) {
    let achado = existentes.find((b) => b.nome === banco.nome);
    if (!achado) {
      achado = (
        await doSimulador('POST', '/admin/instituicoes', {
          corpo: { nome: banco.nome, perfil: banco.perfil, publico: 'ambos', marca: banco.nome, produtos: PRODUTOS },
        })
      ).json;
      console.log(`  banco criado: ${banco.nome} (${banco.perfil})`);
    } else {
      console.log(`  banco já existe: ${banco.nome} (${achado.perfil})`);
    }
    let detalhe = (await doSimulador('GET', `/admin/instituicoes/${achado.endereco}`)).json;
    const faltam = PRODUTOS.filter((p) => !(detalhe.produtos ?? []).includes(p));
    if (faltam.length > 0) {
      detalhe = (await doSimulador('PATCH', `/admin/instituicoes/${achado.endereco}`, { corpo: { produtos: PRODUTOS } })).json;
      console.log(`  ${banco.nome} passa a oferecer também: ${faltam.join(', ')}`);
    }
    prontos.push({ ...banco, endereco: detalhe.endereco, organisationId: detalhe.organisationId });
  }
  return prontos;
}

async function lote(prontos) {
  const resumo = (await doSimulador('GET', '/admin/massa/resumo')).json;
  if (resumo.clientes > 0 && !MAIS) {
    console.log(`  já há ${resumo.clientes} clientes e ${resumo.consentimentos} consentimentos; lote pulado (CARGA_MAIS=1 cria outro)`);
    return;
  }
  await doSimulador('PUT', '/admin/massa/perfis/carteira-completa', { corpo: CARTEIRA_COMPLETA });
  const distribuicao = {
    bancos: Object.fromEntries(prontos.map((b) => [b.endereco, b.peso])),
    perfis: { 'carteira-completa': 60, 'cliente-comum': 25, 'sem-movimento': 15 },
    pjPct: 10,
  };
  const criado = (
    await doSimulador('POST', '/admin/massa/lotes', {
      corpo: { quantidade: CLIENTES, distribuicao, consentimentosPorCliente: CONSENTIMENTOS_POR_CLIENTE, historicoMeses: 3 },
    })
  ).json;
  console.log(`  lote ${criado.id}: ${CLIENTES} clientes, ${CONSENTIMENTOS_POR_CLIENTE} consentimentos por cliente`);
  for (let i = 0; i < 120; i++) {
    const agora = (await doSimulador('GET', `/admin/massa/lotes/${criado.id}`)).json;
    if (agora.situacao !== 'em_andamento') {
      console.log(`  lote ${agora.situacao}: ${agora.processados} clientes, ${agora.consentimentos} consentimentos`);
      return;
    }
    await esperar(1000);
  }
  console.log('  o lote segue em andamento; o Coletor pega o que já estiver pronto');
}

// Uma configuração de fluxos gravada antes da API 0.5.0 continua com os 4 fluxos antigos; os que faltam entram aqui,
// sem mudar a periodicidade dos que já estão ligados.
async function fluxos() {
  const atual = await doColetor('GET', '/api/v1/configuracao/fluxos');
  const ligados = atual.json.ligados ?? [];
  const faltam = FLUXOS.filter((f) => !ligados.some((l) => l.familia === f.familia && l.fluxo === f.fluxo));
  if (faltam.length === 0) {
    console.log(`  os ${ligados.length} fluxos já estão ligados`);
    return;
  }
  await doColetor('PUT', '/api/v1/configuracao/fluxos', {
    corpo: { ...atual.json, ligados: [...ligados, ...faltam] },
    cabecalhos: { 'If-Match': atual.etag },
  });
  console.log(`  fluxos ligados: ${faltam.map((f) => `${f.familia} · ${f.fluxo}`).join(', ')}`);
}

async function transmissoras(prontos) {
  for (const banco of prontos) {
    const criada = await doColetor('POST', '/api/v1/transmissoras', {
      corpo: { organisationId: banco.organisationId, nome: banco.nome, ativa: true },
      aceitar: [409],
    });
    if (criada.status !== 409) {
      console.log(`  transmissora cadastrada: ${banco.nome} (${banco.organisationId})`);
      continue;
    }
    const atual = await doColetor('GET', `/api/v1/transmissoras/${banco.organisationId}`);
    if (atual.json.nome === banco.nome) {
      console.log(`  transmissora já tem nome: ${banco.nome}`);
      continue;
    }
    await doColetor('PATCH', `/api/v1/transmissoras/${banco.organisationId}`, {
      corpo: { nome: banco.nome },
      cabecalhos: { 'If-Match': atual.etag },
    });
    console.log(`  transmissora renomeada: ${atual.json.nome} -> ${banco.nome}`);
  }
}

console.log('== Bancos simulados');
const prontos = await bancos();
console.log('== Clientes e consentimentos');
await lote(prontos);
console.log('== Fluxos da coleta no Coletor');
await fluxos();
console.log('== Nomes das transmissoras no Coletor');
await transmissoras(prontos);
console.log('== Carga pronta. O Coletor relê a lista de consentimentos sozinho; a coleta aparece no T00 e no T30 em poucos minutos.');
