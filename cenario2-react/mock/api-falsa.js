// API falsa usada pelos testes do componente.
// Simula o backend/BFF: itens do cliente, preços em lote e criação de pedido.
// Nenhuma requisição sai da máquina.

export const PRECOS = {
  "CIM-50": 38.9,
  "ARG-20": 29.5,
  "CAL-20": 15.75,
  "BLC-14": 3.2,
  // "TEL-01" propositalmente sem preço: simula preço ainda indisponível
};

export const ITENS_POR_CLIENTE = {
  42: [
    { produtoId: "CIM-50", nome: "Cimento CP-II 50 kg", quantidade: 200 },
    { produtoId: "ARG-20", nome: "Argamassa AC-III 20 kg", quantidade: 50 },
    { produtoId: "CAL-20", nome: "Cal hidratada 20 kg", quantidade: 30 },
  ],
  7: [
    { produtoId: "BLC-14", nome: "Bloco de concreto 14 cm", quantidade: 1000 },
    { produtoId: "TEL-01", nome: "Telha cerâmica (sem preço cadastrado)", quantidade: 10 },
  ],
};

export function criarApiFalsa() {
  const pedidos = [];

  async function responder(metodo, url, corpo, headers = {}) {
    const u = new URL(url, "http://localhost");

    const itens = u.pathname.match(/^\/api\/clientes\/([^/]+)\/itens$/);
    if (metodo === "GET" && itens) {
      const clienteId = decodeURIComponent(itens[1]);
      if (clienteId === "erro") return { status: 500, json: { title: "Falha simulada na API" } };
      return { status: 200, json: structuredClone(ITENS_POR_CLIENTE[clienteId] ?? []) };
    }

    if (metodo === "GET" && u.pathname === "/api/precos") {
      const ids = u.searchParams.getAll("produtoId");
      return { status: 200, json: ids.filter((id) => id in PRECOS).map((id) => ({ produtoId: id, valor: PRECOS[id] })) };
    }

    if (metodo === "POST" && u.pathname === "/api/pedidos") {
      const pedido = JSON.parse(corpo);
      pedidos.push({ pedido, idempotencyKey: headers["idempotency-key"] ?? headers["Idempotency-Key"] });
      return { status: 201, json: { id: pedidos.length } };
    }

    if (metodo === "GET" && u.pathname === "/api/__pedidos") {
      return { status: 200, json: pedidos };
    }

    return { status: 404, json: { title: "Não encontrado" } };
  }

  return { responder, pedidos };
}
