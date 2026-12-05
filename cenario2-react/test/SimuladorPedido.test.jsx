import { afterEach, beforeEach, describe, expect, test, vi } from "vitest";
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import SimuladorPedido from "../src/SimuladorPedido.jsx";
import { criarApiFalsa } from "../mock/api-falsa.js";

// Cada teste corresponde a um problema apontado na revisão do componente original.

let api;
let fetchMock;
let interceptarPost; // permite segurar/forçar a resposta do POST em testes específicos

const respostaJson = (status, corpo) =>
  new Response(JSON.stringify(corpo), { status, headers: { "Content-Type": "application/json" } });

beforeEach(() => {
  api = criarApiFalsa();
  interceptarPost = null;
  fetchMock = vi.fn(async (url, opcoes = {}) => {
    const metodo = opcoes.method ?? "GET";
    if (metodo === "POST" && interceptarPost) return interceptarPost(url, opcoes);
    const r = await api.responder(metodo, url, opcoes.body, opcoes.headers);
    return respostaJson(r.status, r.json);
  });
  vi.stubGlobal("fetch", fetchMock);
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const textoTotal = () => screen.getByText(/Total estimado:/).textContent;
const chamadas = () => fetchMock.mock.calls.map(([url, opcoes]) => ({ url: String(url), opcoes: opcoes ?? {} }));
const posts = () => chamadas().filter((c) => c.opcoes.method === "POST");

async function carregar(clienteId = "42") {
  const utils = render(<SimuladorPedido clienteId={clienteId} />);
  expect(screen.getByRole("status")).toHaveProperty("textContent", "Carregando simulação…");
  await screen.findByText(clienteId === "7" ? "Bloco de concreto 14 cm" : "Cimento CP-II 50 kg");
  return utils;
}

describe("SimuladorPedido (refatorado)", () => {
  test("carrega itens e preços e mostra o total formatado, sem NaN nem undefined", async () => {
    await carregar();

    // 200 × 38,90 + 50 × 29,50 + 30 × 15,75 = 9.727,50 (abaixo do limite: sem desconto)
    expect(textoTotal()).toMatch(/R\$\s9\.727,50/);
    expect(document.body.textContent).not.toMatch(/NaN|undefined/);
    expect(screen.queryByText(/Desconto estimado/)).toBeNull();
  });

  test("[segurança] nenhuma API key nem URL interna no front; preços buscados em uma única chamada", async () => {
    await carregar();

    const urls = chamadas().map((c) => c.url);
    expect(urls.join(" ")).not.toMatch(/apiKey|pricing-api/i);
    expect(urls.filter((u) => u.startsWith("/api/precos"))).toHaveLength(1); // sem N+1
  });

  test("[estado imutável] alterar a quantidade re-renderiza e recalcula o total com desconto", async () => {
    const user = userEvent.setup();
    await carregar();

    const cimento = screen.getByRole("spinbutton", { name: "Cimento CP-II 50 kg" });
    await user.clear(cimento);
    await user.type(cimento, "300");

    expect(cimento).toHaveProperty("value", "300");
    // subtotal 13.617,50 > 10.000 → desconto 5% = 680,88 → total 12.936,62
    expect(screen.getByText(/Desconto estimado/).textContent).toMatch(/680,88/);
    expect(textoTotal()).toMatch(/R\$\s12\.936,62/);
  });

  test("[key estável] remover um item atualiza o total e não troca a quantidade das outras linhas", async () => {
    const user = userEvent.setup();
    await carregar();

    await user.click(screen.getByRole("button", { name: "Remover Argamassa AC-III 20 kg" }));

    expect(screen.queryByText("Argamassa AC-III 20 kg")).toBeNull();
    expect(screen.getByRole("spinbutton", { name: "Cimento CP-II 50 kg" })).toHaveProperty("value", "200");
    expect(screen.getByRole("spinbutton", { name: "Cal hidratada 20 kg" })).toHaveProperty("value", "30");
    expect(textoTotal()).toMatch(/R\$\s8\.252,50/);
  });

  test("[XSS] a observação é exibida como texto, sem interpretar HTML", async () => {
    const user = userEvent.setup();
    await carregar();

    const ataque = '<img src=x onerror="window.__xss = true">';
    await user.type(screen.getByLabelText("Observação"), ataque);

    expect(document.querySelector('img[src="x"]')).toBeNull();
    expect(window.__xss).toBeUndefined();
    expect(screen.getByText(ataque, { selector: "p" })).toBeTruthy(); // aparece como texto literal
  });

  test("[campo de quantidade] apagar deixa o campo vazio e bloqueia o envio até redigitar", async () => {
    const user = userEvent.setup();
    await carregar();

    const cal = screen.getByRole("spinbutton", { name: "Cal hidratada 20 kg" });
    await user.clear(cal);

    expect(cal).toHaveProperty("value", "");
    expect(screen.getByRole("button", { name: "Enviar pedido" })).toHaveProperty("disabled", true);

    await user.type(cal, "12");
    expect(cal).toHaveProperty("value", "12");
    expect(screen.getByRole("button", { name: "Enviar pedido" })).toHaveProperty("disabled", false);
  });

  test("[envio] manda só id e quantidade + observação, como JSON, com Idempotency-Key e sem total", async () => {
    const user = userEvent.setup();
    await carregar();

    await user.type(screen.getByLabelText("Observação"), "Entregar pela manhã");
    await user.click(screen.getByRole("button", { name: "Enviar pedido" }));
    await screen.findByText("Pedido enviado com sucesso.");

    const [post] = posts();
    expect(post.opcoes.headers["Content-Type"]).toBe("application/json");
    expect(post.opcoes.headers["Idempotency-Key"]).toMatch(/^[0-9a-f-]{36}$/);
    expect(JSON.parse(post.opcoes.body)).toEqual({
      clienteId: "42",
      observacao: "Entregar pela manhã", // no original a observação nunca era enviada
      itens: [
        { produtoId: "CIM-50", quantidade: 200 },
        { produtoId: "ARG-20", quantidade: 50 },
        { produtoId: "CAL-20", quantidade: 30 },
      ],
    });
  });

  test("[duplo clique] o botão fica desabilitado durante o envio e só um pedido é criado", async () => {
    const user = userEvent.setup();
    let liberar;
    interceptarPost = () => new Promise((resolve) => { liberar = () => resolve(respostaJson(201, { id: 1 })); });
    await carregar();

    const botao = screen.getByRole("button", { name: "Enviar pedido" });
    await user.dblClick(botao);

    expect(screen.getByRole("button", { name: "Enviando…" })).toHaveProperty("disabled", true);
    liberar();
    await screen.findByText("Pedido enviado com sucesso.");
    expect(posts()).toHaveLength(1);
  });

  test("[retry seguro] após falha no envio, nova tentativa reutiliza a mesma Idempotency-Key", async () => {
    const user = userEvent.setup();
    let tentativas = 0;
    interceptarPost = async () => (++tentativas === 1 ? respostaJson(500, {}) : respostaJson(201, { id: 1 }));
    await carregar();

    await user.click(screen.getByRole("button", { name: "Enviar pedido" }));
    expect(await screen.findByRole("alert")).toHaveProperty("textContent", "Falha ao enviar o pedido. Tente novamente.");

    await user.click(screen.getByRole("button", { name: "Enviar pedido" }));
    await screen.findByText("Pedido enviado com sucesso.");

    const [primeira, segunda] = posts();
    expect(segunda.opcoes.headers["Idempotency-Key"]).toBe(primeira.opcoes.headers["Idempotency-Key"]);
  });

  test("[clienteId nas dependências] trocar de cliente recarrega os itens do novo cliente", async () => {
    const { rerender } = await carregar("42");

    rerender(<SimuladorPedido clienteId="7" />);

    await screen.findByText("Bloco de concreto 14 cm");
    expect(screen.queryByText("Cimento CP-II 50 kg")).toBeNull();
  });

  test("[preço pendente] produto sem preço não gera NaN e bloqueia o envio", async () => {
    await carregar("7");

    expect(screen.getByText("Aguardando preço de alguns produtos…")).toBeTruthy();
    expect(textoTotal()).toMatch(/R\$\s3\.200,00/); // só o item com preço entra na prévia
    expect(document.body.textContent).not.toMatch(/NaN|undefined/);
    expect(screen.getByRole("button", { name: "Enviar pedido" })).toHaveProperty("disabled", true);
  });

  test("[erro] falha ao carregar mostra mensagem ao usuário", async () => {
    render(<SimuladorPedido clienteId="erro" />);

    expect(await screen.findByRole("alert")).toHaveProperty(
      "textContent",
      "Não foi possível carregar a simulação. Tente novamente."
    );
  });

  test("[URL segura] clienteId com caracteres especiais é codificado", async () => {
    render(<SimuladorPedido clienteId="a/b?c" />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());

    expect(chamadas()[0].url).toBe("/api/clientes/a%2Fb%3Fc/itens");
  });
});
