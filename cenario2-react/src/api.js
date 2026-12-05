// Todas as chamadas passam pelo backend da aplicação (BFF), que guarda a credencial da
// pricing-api no servidor. Nenhuma API key vai para o bundle do navegador.
// A URL base vem de configuração de build (ex.: Vite), não fica fixa no código.

const BASE_URL = import.meta.env?.VITE_API_BASE_URL ?? "";

async function requisitar(caminho, { signal, ...opcoes } = {}) {
  const resposta = await fetch(`${BASE_URL}${caminho}`, {
    credentials: "include",
    signal,
    ...opcoes,
    headers: { Accept: "application/json", ...opcoes.headers },
  });

  if (!resposta.ok) {
    throw new Error(`Falha na requisição (${resposta.status}) em ${caminho}`);
  }

  return resposta.status === 204 ? null : resposta.json();
}

export function buscarItensDoCliente(clienteId, signal) {
  return requisitar(`/api/clientes/${encodeURIComponent(clienteId)}/itens`, { signal });
}

/** Uma única chamada para todos os produtos (evita N+1 requisições). Retorna [{ produtoId, valor }]. */
export function buscarPrecos(produtoIds, signal) {
  const query = new URLSearchParams(produtoIds.map((id) => ["produtoId", String(id)]));
  return requisitar(`/api/precos?${query}`, { signal });
}

/** Envia só identificadores e quantidades: preço, desconto e total são calculados pelo servidor. */
export function enviarPedido(pedido, chaveIdempotencia) {
  return requisitar("/api/pedidos", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "Idempotency-Key": chaveIdempotencia,
    },
    body: JSON.stringify(pedido),
  });
}
