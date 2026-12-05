import { useEffect, useMemo, useRef, useState } from "react";
import { buscarItensDoCliente, buscarPrecos, enviarPedido } from "./api.js";
import { calcularResumo, formatarMoeda, normalizarQuantidade, paraCentavos } from "./precos.js";

const novaChave = () => crypto.randomUUID();

export default function SimuladorPedido({ clienteId }) {
  const [itens, setItens] = useState([]);
  const [precos, setPrecos] = useState({}); // produtoId -> centavos
  const [observacao, setObservacao] = useState("");
  const [carregamento, setCarregamento] = useState("carregando"); // carregando | pronto | erro
  const [envio, setEnvio] = useState("ocioso"); // ocioso | enviando | enviado | erro
  const chaveIdempotencia = useRef(novaChave());

  // Recarrega quando o cliente muda; cancela requisições antigas (evita race condition
  // e setState após desmontar o componente).
  useEffect(() => {
    const controller = new AbortController();
    setCarregamento("carregando");
    setItens([]);
    setPrecos({});

    (async () => {
      try {
        const dados = await buscarItensDoCliente(clienteId, controller.signal);
        const produtoIds = [...new Set(dados.map((item) => item.produtoId))];
        const listaPrecos = produtoIds.length ? await buscarPrecos(produtoIds, controller.signal) : [];

        setItens(dados.map((item) => ({ ...item, quantidade: normalizarQuantidade(item.quantidade) })));
        setPrecos(Object.fromEntries(listaPrecos.map((p) => [p.produtoId, paraCentavos(p.valor)])));
        setCarregamento("pronto");
      } catch (erro) {
        if (erro.name !== "AbortError") setCarregamento("erro");
      }
    })();

    return () => controller.abort();
  }, [clienteId]);

  // Total é DERIVADO do estado (não é outro estado sincronizado por useEffect).
  const resumo = useMemo(() => calcularResumo(itens, precos), [itens, precos]);

  // Atualizações imutáveis: sempre um novo array/objeto, para o React re-renderizar.
  function alterarQuantidade(produtoId, valor) {
    setItens((atuais) =>
      atuais.map((item) =>
        item.produtoId === produtoId ? { ...item, quantidade: normalizarQuantidade(valor) } : item
      )
    );
  }

  function removerItem(produtoId) {
    setItens((atuais) => atuais.filter((item) => item.produtoId !== produtoId));
  }

  async function enviar() {
    setEnvio("enviando");
    try {
      await enviarPedido(
        {
          clienteId,
          observacao,
          itens: itens.map(({ produtoId, quantidade }) => ({ produtoId, quantidade })),
        },
        chaveIdempotencia.current
      );
      chaveIdempotencia.current = novaChave();
      setEnvio("enviado");
    } catch {
      setEnvio("erro"); // mantém a mesma chave: um novo clique é um retry seguro
    }
  }

  if (carregamento === "carregando") return <p role="status">Carregando simulação…</p>;
  if (carregamento === "erro") return <p role="alert">Não foi possível carregar a simulação. Tente novamente.</p>;

  const podeEnviar =
    itens.length > 0 &&
    resumo.completo &&
    itens.every((item) => item.quantidade > 0) &&
    envio !== "enviando";

  return (
    <section aria-labelledby="titulo-simulacao">
      <h2 id="titulo-simulacao">Simulação</h2>

      {itens.length === 0 && <p>Nenhum item para este cliente.</p>}

      <ul>
        {itens.map((item) => (
          <li key={item.produtoId}>
            <span id={`nome-${item.produtoId}`}>{item.nome}</span>
            <input
              type="number"
              min={1}
              step={1}
              inputMode="numeric"
              aria-labelledby={`nome-${item.produtoId}`}
              // 0 é exibido como campo vazio: permite apagar e redigitar sem virar "0300".
              value={item.quantidade || ""}
              onChange={(e) => alterarQuantidade(item.produtoId, e.target.value)}
            />
            <span>{formatarMoeda(precos[item.produtoId])}</span>
            <button type="button" onClick={() => removerItem(item.produtoId)} aria-label={`Remover ${item.nome}`}>
              <img src="/icones/remover.svg" alt="" />
            </button>
          </li>
        ))}
      </ul>

      <label htmlFor="observacao">Observação</label>
      <textarea id="observacao" maxLength={500} value={observacao} onChange={(e) => setObservacao(e.target.value)} />
      {/* Renderizado como TEXTO: o React escapa o conteúdo, sem risco de XSS. */}
      {observacao && <p style={{ whiteSpace: "pre-wrap" }}>{observacao}</p>}

      {!resumo.completo && <p role="status">Aguardando preço de alguns produtos…</p>}
      <p>Subtotal: {formatarMoeda(resumo.subtotal)}</p>
      {resumo.desconto > 0 && <p>Desconto estimado: −{formatarMoeda(resumo.desconto)}</p>}
      <p>
        <strong>Total estimado: {formatarMoeda(resumo.total)}</strong>
        <small> (valor final confirmado pelo servidor)</small>
      </p>

      <button type="button" onClick={enviar} disabled={!podeEnviar}>
        {envio === "enviando" ? "Enviando…" : "Enviar pedido"}
      </button>
      {envio === "enviado" && <p role="status">Pedido enviado com sucesso.</p>}
      {envio === "erro" && <p role="alert">Falha ao enviar o pedido. Tente novamente.</p>}
    </section>
  );
}
