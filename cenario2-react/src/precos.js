// Regras de cálculo puras (sem React) => fáceis de testar.
// Valores monetários trafegam em CENTAVOS (inteiros) para evitar erros de ponto flutuante
// (ex.: 0.1 + 0.2 !== 0.3).
//
// IMPORTANTE: este cálculo é apenas uma PRÉVIA para o usuário. O backend deve recalcular
// preços, desconto e total ao receber o pedido; o valor enviado pelo navegador não é confiável.

/** Faixa a partir da qual a prévia exibe desconto (R$ 10.000,00). O ideal é vir do backend. */
export const LIMITE_DESCONTO_CENTAVOS = 1_000_000;
export const PERCENTUAL_DESCONTO = 0.05;

/** Converte reais (number/string da API) em centavos inteiros. Retorna null se inválido. */
export function paraCentavos(valor) {
  const numero = Number(valor);
  return Number.isFinite(numero) && numero >= 0 ? Math.round(numero * 100) : null;
}

/** Quantidade sempre inteira e >= 0 (input de texto, vazio, negativo ou "abc" viram 0). */
export function normalizarQuantidade(valor) {
  const numero = Number.parseInt(valor, 10);
  return Number.isFinite(numero) && numero > 0 ? numero : 0;
}

/**
 * @param {{produtoId: string|number, quantidade: number}[]} itens
 * @param {Record<string, number>} precosCentavos  produtoId -> preço unitário em centavos
 */
export function calcularResumo(itens, precosCentavos) {
  let subtotal = 0;
  const produtosSemPreco = [];

  for (const item of itens) {
    const preco = precosCentavos[item.produtoId];
    if (preco == null) {
      produtosSemPreco.push(item.produtoId);
      continue;
    }
    subtotal += preco * normalizarQuantidade(item.quantidade);
  }

  const desconto = subtotal > LIMITE_DESCONTO_CENTAVOS ? Math.round(subtotal * PERCENTUAL_DESCONTO) : 0;

  return {
    subtotal,
    desconto,
    total: subtotal - desconto,
    completo: produtosSemPreco.length === 0,
    produtosSemPreco,
  };
}

const formatador = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });

export function formatarMoeda(centavos) {
  return centavos == null ? "—" : formatador.format(centavos / 100);
}
