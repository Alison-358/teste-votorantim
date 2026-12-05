import { test } from "node:test";
import assert from "node:assert/strict";
import {
  calcularResumo,
  formatarMoeda,
  LIMITE_DESCONTO_CENTAVOS,
  normalizarQuantidade,
  paraCentavos,
} from "../src/precos.js";

test("converte reais para centavos sem erro de ponto flutuante", () => {
  assert.equal(paraCentavos(0.1) + paraCentavos(0.2), paraCentavos(0.3));
  assert.equal(paraCentavos("19.99"), 1999);
  assert.equal(paraCentavos("abc"), null);
  assert.equal(paraCentavos(-1), null);
});

test("normaliza quantidade vinda do input", () => {
  assert.equal(normalizarQuantidade("3"), 3);
  assert.equal(normalizarQuantidade(""), 0);
  assert.equal(normalizarQuantidade("abc"), 0);
  assert.equal(normalizarQuantidade("-2"), 0);
  assert.equal(normalizarQuantidade("2.7"), 2);
});

test("preço ainda não carregado não gera NaN (bug do componente original)", () => {
  const resumo = calcularResumo(
    [
      { produtoId: "A", quantidade: 2 },
      { produtoId: "B", quantidade: 1 },
    ],
    { A: 1000 }
  );

  assert.equal(resumo.total, 2000);
  assert.equal(resumo.completo, false);
  assert.deepEqual(resumo.produtosSemPreco, ["B"]);
});

test("aplica 5% de desconto somente acima do limite", () => {
  const noLimite = calcularResumo([{ produtoId: "A", quantidade: 1 }], { A: LIMITE_DESCONTO_CENTAVOS });
  assert.equal(noLimite.desconto, 0);

  const acima = calcularResumo([{ produtoId: "A", quantidade: 2 }], { A: LIMITE_DESCONTO_CENTAVOS });
  assert.equal(acima.subtotal, 2_000_000);
  assert.equal(acima.desconto, 100_000);
  assert.equal(acima.total, 1_900_000);
});

test("formata em reais (pt-BR)", () => {
  assert.match(formatarMoeda(123456), /R\$\s?1\.234,56/);
  assert.equal(formatarMoeda(null), "—");
});
