# Enunciado do Desafio Técnico

> Transcrição do documento original `Desafio Técnico.docx` recebido no processo seletivo.
> Segundo o próprio documento, todo o conteúdo é fictício e não será usado fora deste contexto.

**Prazo:** o candidato deve retornar a resolução em até **2 dias úteis** após o recebimento do documento.

---

## Cenário 1 — API de propostas (C# / ASP.NET Core)

Você recebeu a responsabilidade de revisar uma API usada pelo time comercial para consultar e atualizar propostas.

**Stack:** C# / ASP.NET Core, Entity Framework Core, SQL Server, APIs REST.

### Atividades e onde foram respondidas

| # | Atividade pedida | Onde está a resposta |
|---|---|---|
| 1 | Identifique os problemas existentes no código | [README → Cenário 1](../README.md#cenário-1--api-de-propostas-c--aspnet-core--ef-core) (15 problemas) |
| 2 | Classifique cada problema por gravidade: crítica, alta, média ou baixa | Mesma tabela, coluna **Gravidade** |
| 3 | Explique o impacto de cada problema | Mesma tabela, coluna **Impacto** |
| 4 | Proponha as correções necessárias | Mesma tabela, coluna **Correção aplicada** + código em `src/` |
| 5 | Refatore pelo menos um método | Todos os métodos foram refatorados; `GetPropostas` em destaque no README (`PropostaRepository.ListarAsync`) |
| 6 | Descreva quais testes automatizados implementaria | Implementados: `tests/Propostas.UnitTests` e `tests/Propostas.IntegrationTests` (SQL Server real via Testcontainers) + seção de testes no README |

### Código original para avaliação

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/propostas")]
public class PropostasController : ControllerBase
{
    private readonly AppDbContext _context;

    public PropostasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult GetPropostas(
        string cliente,
        DateTime? dataInicio)
    {
        var propostas = _context.Propostas.ToList();

        if (!string.IsNullOrEmpty(cliente))
        {
            propostas = propostas
                .Where(p => p.NomeCliente.Contains(cliente))
                .ToList();
        }

        if (dataInicio.HasValue)
        {
            propostas = propostas
                .Where(p => p.DataCriacao >= dataInicio)
                .ToList();
        }

        return Ok(propostas);
    }

    [HttpGet("{id}")]
    public IActionResult GetProposta(int id)
    {
        var proposta = _context.Propostas
            .FirstOrDefault(p => p.Id == id);

        return Ok(proposta);
    }

    [HttpPost]
    public IActionResult CriarProposta(Proposta proposta)
    {
        _context.Propostas.Add(proposta);
        _context.SaveChanges();

        return Ok(proposta);
    }

    [HttpPut("{id}")]
    public IActionResult AtualizarProposta(
        int id,
        Proposta proposta)
    {
        var propostaAtual = _context.Propostas
            .FirstOrDefault(p => p.Id == id);

        propostaAtual.Valor = proposta.Valor;
        propostaAtual.Status = proposta.Status;

        _context.SaveChanges();

        return Ok(propostaAtual);
    }

    [HttpDelete("{id}")]
    public IActionResult ExcluirProposta(int id)
    {
        var proposta = _context.Propostas
            .FirstOrDefault(p => p.Id == id);

        _context.Propostas.Remove(proposta);
        _context.SaveChanges();

        return Ok();
    }
}
```

---

## Cenário 2 — Componente React do simulador

Você recebeu a responsabilidade de revisar a tela de um simulador e abriu um pull request com o componente abaixo. A tela abre e mostra o total no ambiente local.

### Atividades e onde foram respondidas

| # | Atividade pedida | Onde está a resposta |
|---|---|---|
| 1 | Identifique os problemas existentes no código | [README → Cenário 2](../README.md#cenário-2--componente-react-simuladorpedido) (17 problemas) |
| 2 | Classifique cada problema por gravidade | Mesma tabela, coluna **Gravidade** |
| 3 | Explique o impacto de cada problema | Mesma tabela, coluna **Impacto** |
| 4 | Proponha as correções necessárias | Mesma tabela, coluna **Correção** |
| 5 | Refatore pelo menos um método | Componente inteiro refatorado em `cenario2-react/src/` (+ testes em `cenario2-react/test/`) |

### Código original para avaliação

```jsx
import { useState, useEffect } from "react";

const API_KEY = "pk-pricing-prd-8f3a2c91d7";

export default function SimuladorPedido({ clienteId }) {
  const [itens, setItens] = useState([]);
  const [precos, setPrecos] = useState({});
  const [total, setTotal] = useState(0);
  const [observacao, setObservacao] = useState("");

  useEffect(() => {
    fetch(`https://pricing-api.interno/clientes/${clienteId}/itens?apiKey=${API_KEY}`)
      .then((res) => res.json())
      .then((dados) => setItens(dados));
  }, []);

  useEffect(() => {
    itens.forEach(async (item) => {
      const res = await fetch(
        `https://pricing-api.interno/precos/${item.produtoId}?apiKey=${API_KEY}`
      );
      const preco = await res.json();
      precos[item.produtoId] = preco.valor;
      setPrecos(precos);
    });
  }, [itens]);

  useEffect(() => {
    let soma = 0;
    itens.forEach((item) => {
      soma += precos[item.produtoId] * item.quantidade;
    });
    setTotal(soma);
  });

  function alterarQuantidade(index, valor) {
    itens[index].quantidade = valor;
    setItens(itens);
  }

  function removerItem(index) {
    setItens(itens.filter((_, i) => i !== index));
  }

  const desconto = total > 10000 ? 0.05 : 0;

  return (
    <div>
      <h2>Simulação</h2>
      {itens.map((item, index) => (
        <div key={index}>
          <span>{item.nome}</span>
          <input
            value={item.quantidade}
            onChange={(e) => alterarQuantidade(index, e.target.value)}
          />
          <span>R$ {precos[item.produtoId]}</span>
          <img src="/icones/remover.svg" onClick={() => removerItem(index)} />
        </div>
      ))}

      <textarea value={observacao} onChange={(e) => setObservacao(e.target.value)} />
      <div dangerouslySetInnerHTML={{ __html: observacao }} />

      <p>Total: R$ {(total * (1 - desconto)).toFixed(2)}</p>
      <button
        onClick={() =>
          fetch("/api/pedidos", {
            method: "POST",
            body: JSON.stringify({ clienteId, itens, total }),
          })
        }
      >
        Enviar pedido
      </button>
    </div>
  );
}
```
