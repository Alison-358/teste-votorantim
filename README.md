# Desafio Técnico — Revisão de Código (Cenários 1 e 2)

[![CI](https://github.com/Alison-358/teste-votorantim/actions/workflows/ci.yml/badge.svg)](https://github.com/Alison-358/teste-votorantim/actions/workflows/ci.yml)

O enunciado completo, com um checklist que aponta onde cada atividade foi respondida, está em [`docs/DESAFIO.md`](docs/DESAFIO.md).

Entrega:

| Pasta | Conteúdo |
|---|---|
| `src/` | **Cenário 1**: API ASP.NET Core 9 + EF Core + SQL Server, refatorada em camadas (Clean Architecture) |
| `tests/Propostas.UnitTests` | 41 testes unitários (sem banco): domínio, casos de uso, controller e arquitetura |
| `tests/Propostas.IntegrationTests` | 10 testes de integração contra **SQL Server real** (Testcontainers): migrations, repositório, concorrência e API HTTP com JWT |
| `.github/workflows/ci.yml` | CI: build, testes unitários, integração, testes do React e smoke test do `docker compose` a cada push |
| `cenario2-react` | **Cenário 2**: componente `SimuladorPedido` refatorado + testes do cálculo (`node --test`) |
| `docker-compose.yml` | Sobe SQL Server + API com um comando |

## Arquitetura

```
src/
  Propostas.Domain          Agregado Proposta e suas invariantes. Zero dependências.
  Propostas.Application     Casos de uso (PropostaService), DTOs e portas (IPropostaRepository, IUnitOfWork).
  Propostas.Infrastructure  EF Core / SQL Server: DbContext, mapeamentos, migrations, repositório, unit of work.
  Propostas.Api             HTTP: controller, autenticação JWT, tratamento de erros, composition root.
```

Regra de dependência: `Api → Application ← Infrastructure`, e todos → `Domain`. A Application não conhece EF Core nem HTTP. Isso é **verificado por testes** (`ArquiteturaTests`).

Decisões deliberadas para não cair em over-engineering: nada de MediatR, AutoMapper ou repositório genérico. É um único agregado, e essas peças só acrescentariam indireção.

### Clean Code e SOLID aplicados

| Princípio | Onde |
|---|---|
| **S**RP | Controller só traduz HTTP; `PropostaService` orquestra o caso de uso; `PropostaRepository` só consulta/persiste; `PropostaConfiguration` só mapeia; `ValidadorDeModelo` só valida; regras de negócio ficam na entidade. |
| **O**CP | Novos tratamentos de erro entram como novos `IExceptionHandler` (ex.: `RegraDeNegocioExceptionHandler`), sem alterar o pipeline. Mapeamentos EF por `IEntityTypeConfiguration`, descobertos automaticamente. |
| **L**SP | Testes trocam implementações reais por outras (repositório em memória e `UnitOfWorkFake` no lugar do EF Core, `RelogioFixo` no lugar de `TimeProvider.System`) sem mudar o comportamento dos consumidores. |
| **I**SP | Portas pequenas e específicas (`IPropostaRepository`, `IUnitOfWork`) em vez de um `IRepository<T>` genérico com métodos que ninguém usa. |
| **D**IP | `PropostaService` depende de abstrações definidas na própria Application; a Infrastructure implementa. A exceção do EF (`DbUpdateConcurrencyException`) é traduzida para `ConflitoDeConcorrenciaException` e não vaza para a Application. |
| Clean Code | Nomes do domínio (em português, como o negócio fala); métodos curtos; sem números mágicos (`TamanhoMaximoNome`, `TamanhoMaximoPagina`); entidade sem setters públicos (encapsulamento); `Resultado<T>` explícito em vez de exceções para fluxos esperados; tempo injetado (`TimeProvider`) para testes determinísticos. |

---

## Como executar

**Único pré-requisito:** Docker (Docker Desktop no Windows/macOS) **aberto e rodando**, com pelo menos **2 GB de memória** livres para o SQL Server. Não é preciso instalar .NET, SQL Server nem Node para rodar a API.

```bash
git clone https://github.com/Alison-358/teste-votorantim.git
cd teste-votorantim
docker compose up --build -d
```

- **Na primeira vez leva de 3 a 6 minutos** (download das imagens do .NET e do SQL Server). Nas próximas, segundos.
- O SQL Server sobe com healthcheck; a API só inicia quando o banco está pronto, aplica as **migrations** e popula dados de exemplo.
- **Swagger:** <http://localhost:8080/swagger> — o jeito mais simples de testar, funciona em qualquer sistema operacional.
- Health check: <http://localhost:8080/health>

### Testando pelo Swagger (passo a passo)

1. Abra <http://localhost:8080/swagger>.
2. Em **Desenvolvimento → `POST /api/dev/token`**, clique em *Try it out*. Marque `gestor = true` se quiser testar a exclusão, e clique em *Execute*.
3. Copie o valor de `access_token` da resposta.
4. Clique em **Authorize** (cadeado no topo), cole o token e confirme.
5. Use os endpoints de **Propostas**. No `PUT`, envie a `versao` que veio no `GET`; reenviar a mesma versão retorna **409**.

### Problemas comuns

| Sintoma | Causa provável | Solução |
|---|---|---|
| `port is already allocated` / `bind: address already in use` | Porta 8080 ou 14333 em uso na máquina | Copie `.env.example` para `.env`, troque `API_PORT` e/ou `SQLSERVER_PORT` e rode `docker compose up -d` de novo |
| `error during connect` / `cannot find the file specified` | Docker Desktop não está aberto | Abra o Docker Desktop e aguarde ficar "running" |
| SQL Server reiniciando, container `sqlserver` não fica *healthy* | Pouca memória para o Docker | Docker Desktop → Settings → Resources: reserve ao menos 2 GB |
| Mac com Apple Silicon (M1/M2/M3) | A imagem do SQL Server é só x86-64 | Já tratado no compose (`platform: linux/amd64`). Mantenha *Use Rosetta for x86/amd64 emulation* ativado no Docker Desktop |
| Quero zerar o banco | — | `docker compose down -v` e suba de novo |

### Autenticação (ambiente de avaliação)

A API exige JWT. Em `Development` existe um emissor de token **apenas para avaliação**:

```bash
# perfil "comercial" (consultar, criar, atualizar)
curl -X POST http://localhost:8080/api/dev/token

# perfil "comercial-gestor" (também pode excluir)
curl -X POST "http://localhost:8080/api/dev/token?gestor=true"
```

No Swagger, clique em **Authorize** e cole o `access_token`.

### Exemplos

```bash
TOKEN=$(curl -s -X POST "http://localhost:8080/api/dev/token?gestor=true" | sed -E 's/.*"access_token":"([^"]+)".*/\1/')

curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/propostas?cliente=Horizonte&pagina=1&tamanhoPagina=10"
curl -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
     -d '{"nomeCliente":"Cliente Novo","valor":15000.50}' http://localhost:8080/api/propostas
curl -X PUT -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
     -d '{"valor":16000,"status":"EmAnalise","versao":1}' http://localhost:8080/api/propostas/6
curl -X DELETE -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/propostas/6
```

### Testes

```bash
dotnet test tests/Propostas.UnitTests         # unitários: ~1s, não precisa de Docker
dotnet test tests/Propostas.IntegrationTests  # integração: sobe um SQL Server real (precisa do Docker rodando)
dotnet test                                   # todos
cd cenario2-react && node --test  # cálculo do simulador (Node 18+)
```

### Encerrar

```bash
docker compose down        # mantém os dados
docker compose down -v     # remove também o volume do banco
```

> Senhas/chaves do `docker-compose.yml` são valores padrão **só para avaliação local**. Para trocar, copie `.env.example` para `.env`. Em produção viriam de um cofre (Key Vault/Secrets Manager) e o acesso ao banco seria com usuário de menor privilégio ou identidade gerenciada, nunca `sa`.

---

## Cenário 1 — API de Propostas (C# / ASP.NET Core / EF Core)

### Problemas encontrados

| # | Problema | Gravidade | Impacto | Correção aplicada |
|---|---|---|---|---|
| 1 | **Nenhuma autenticação/autorização** no controller | **Crítica** | Qualquer pessoa com acesso à rede lista, altera e exclui propostas comerciais (vazamento de dados de clientes/valores, fraude, sabotagem). | `[Authorize(Roles = "comercial")]` no controller e política `PodeExcluirPropostas` (perfil gestor) no `DELETE`. JWT validado (issuer, audience, assinatura, expiração). |
| 2 | **Over-posting / mass assignment**: a entidade `Proposta` é recebida direto no `POST` e no `PUT` | **Crítica** | O cliente pode enviar `Id`, `Status = "Aprovada"`, `DataCriacao` etc. — criar proposta já aprovada ou burlar o fluxo comercial. | DTOs específicos (`CriarPropostaRequest`, `AtualizarPropostaRequest`). Id, status inicial, datas e versão são definidos pelo servidor; entidade com setters privados e invariantes garantidas no domínio (`Proposta.Criar`/`Atualizar`). |
| 3 | `GetPropostas` faz `_context.Propostas.ToList()` **antes** de filtrar; sem paginação | **Alta** | Carrega a tabela inteira em memória a cada chamada: lentidão crescente, alto consumo de memória/CPU/rede, risco de indisponibilidade (DoS acidental) conforme a base cresce. | Filtros sobre `IQueryable`, executados no SQL Server; `AsNoTracking`; paginação obrigatória (máx. 100) com total; ordenação determinística. |
| 4 | `PUT` e `DELETE` não tratam id inexistente → `NullReferenceException` | **Alta** | Erro 500 em vez de 404, log poluído, exposição de detalhes internos e cliente sem saber o que houve. | Retorna **404**. |
| 5 | **Nenhuma validação** de entrada | **Alta** | Valor negativo/zero, nome vazio, status inexistente gravados no banco; dados comerciais inconsistentes. | DataAnnotations nos DTOs (validação automática do `[ApiController]` → 400 `ValidationProblemDetails`) e revalidação no serviço. |
| 6 | **Concorrência**: `PUT` sobrescreve sem checar versão (last-write-wins) | **Alta** | Dois vendedores editando a mesma proposta: a alteração de um some silenciosamente. | Token de concorrência otimista `Versao`: o cliente envia a versão lida; se mudou, **409 Conflict**. O `UPDATE` inclui `WHERE Versao = @lida`, cobrindo também a corrida entre SELECT e UPDATE. |
| 7 | Sem regra de transição: proposta **aprovada/recusada pode ser alterada** | **Alta** | Valor de proposta já aprovada pode ser mudado depois da aprovação. | Propostas finalizadas são imutáveis (**409**). *(Regra assumida — validar com o negócio.)* |
| 8 | `GetProposta` retorna `Ok(null)` | **Média** | O ASP.NET responde **204 No Content** para id inexistente; o consumidor não distingue "não existe" de "sem corpo". | Retorna **404**. |
| 9 | Operações **síncronas** (`ToList`, `FirstOrDefault`, `SaveChanges`) e sem `CancellationToken` | **Média** | Bloqueia threads do pool em I/O: sob carga, thread starvation e latência alta; requisições canceladas continuam rodando no banco. | `async/await` de ponta a ponta com `CancellationToken`. |
| 10 | Entidade do EF exposta na resposta | **Média** | Acopla o contrato público ao modelo do banco; vaza campos internos; risco de ciclos de serialização ao adicionar navegações. | `PropostaResponse` (projeção direto no SQL). |
| 11 | Status HTTP incorretos: `POST` → 200, `DELETE` → 200 | **Média** | Contrato REST impreciso; o cliente não recebe a URL do recurso criado. | `POST` → **201 Created** + header `Location`; `DELETE` → **204**. |
| 12 | Sem auditoria das alterações; exclusão física | **Média** | Não há rastro de quem mudou valor/status ou apagou uma proposta — problema para compliance comercial. | Log estruturado (antes → depois) no serviço. **Recomendado:** soft delete (`Excluida`, `ExcluidaPor`, `ExcluidaEm`) e tabela de auditoria com o usuário (`sub` do token). |
| 13 | Filtro em memória com `string.Contains` (case-sensitive) e sem proteção a `NomeCliente` nulo | **Baixa** | Resultado diferente do esperado ("horizonte" ≠ "Horizonte"); `NullReferenceException` se houver registro com nome nulo. | Filtro executado no SQL (collation do banco); coluna `NOT NULL`. |
| 14 | Controller acessa `DbContext` diretamente (acoplamento a infraestrutura, sem camadas); rota `{id}` sem restrição; sem tratamento global de erros | **Média** | Regra de negócio, HTTP e persistência misturados: difícil testar, reaproveitar e trocar tecnologia; rotas ambíguas; exceções vazando stack trace. | Camadas Domain/Application/Infrastructure/Api com portas (DIP), rota `{id:int}`, `UseExceptionHandler` + `ProblemDetails` (RFC 7807). |
| 15 | Modelo sem configuração (tamanho de string, precisão de decimal, índices) | **Baixa** | `nvarchar(max)` e `decimal(18,2)` implícitos/avisos do EF; consultas por cliente/data sem índice. | `HasMaxLength(200)`, `HasPrecision(18,2)`, status como string, índices em `NomeCliente` e `DataCriacao`. |

### Método refatorado — `GetPropostas`

**Antes** (carrega tudo, filtra em memória, sem paginação, síncrono):

```csharp
var propostas = _context.Propostas.ToList();
if (!string.IsNullOrEmpty(cliente))
    propostas = propostas.Where(p => p.NomeCliente.Contains(cliente)).ToList();
if (dataInicio.HasValue)
    propostas = propostas.Where(p => p.DataCriacao >= dataInicio).ToList();
return Ok(propostas);
```

**Depois**: a responsabilidade foi dividida.

- `Api/Controllers/PropostasController.Listar`: recebe o filtro e traduz o resultado para HTTP.
- `Application/Propostas/PropostaService.ListarAsync`: valida o filtro (paginação, tamanho) e chama a porta.
- `Infrastructure/Repositories/PropostaRepository.ListarAsync`: executa a consulta no banco:

```csharp
var query = Filtrar(db.Propostas.AsNoTracking(), filtro);   // cliente e data viram WHERE no SQL

var total = await query.CountAsync(ct);

var itens = await query
    .OrderByDescending(p => p.DataCriacao).ThenByDescending(p => p.Id)
    .Skip((filtro.Pagina - 1) * filtro.TamanhoPagina)
    .Take(filtro.TamanhoPagina)
    .Select(p => new PropostaResponse(p.Id, p.NomeCliente, p.Valor, p.Status,
                                      p.DataCriacao, p.DataAtualizacao, p.Versao))
    .ToListAsync(ct);
```

SQL gerado: um `SELECT COUNT(*) ... WHERE` e um `SELECT ... WHERE ... ORDER BY ... OFFSET/FETCH` — só as colunas e linhas necessárias trafegam.

Os demais métodos também foram refatorados (`Obter`, `Criar`, `Atualizar`, `Excluir`); o controller ficou responsável apenas por traduzir o resultado para HTTP.

### Testes automatizados

Como o time não tem QA dedicado, os próprios devs garantem a qualidade. Por isso há dois níveis de teste, e os dois rodam no CI a cada push:

| Nível | Projeto | O que garante | Velocidade |
|---|---|---|---|
| **Unitário** | `tests/Propostas.UnitTests` (41) | Regras de negócio e casos de uso isolados. Portas substituídas por fakes, sem banco nem rede. | ~1 s |
| **Integração** | `tests/Propostas.IntegrationTests` (10) | Que as peças funcionam juntas com a infraestrutura **real**: SQL Server 2022 em container (Testcontainers), migrations, SQL gerado pelo EF, JWT e pipeline HTTP completo. | ~10 s (+ download da imagem na 1ª vez) |

**Unitários:**

- **Domínio:** estado inicial, normalização do nome, invariantes de nome/valor/status, imutabilidade de proposta finalizada, incremento de versão.
- **Casos de uso** (com `RepositorioEmMemoria` e `UnitOfWorkFake`): paginação inválida não consulta o repositório; criar define status/data/versão no servidor e persiste uma vez; dados inválidos não persistem; atualizar inexistente → não encontrado; versão desatualizada → conflito sem persistir; conflito vindo do banco → conflito; proposta finalizada → conflito; exclusão.
- **Controller:** mapeamento para 200/201/204/400/404/409 e atributos de autorização (controller protegido, `DELETE` só para gestor, nenhum endpoint anônimo).
- **Arquitetura:** Domain sem dependências; Application sem EF Core/ASP.NET; Infrastructure sem referência à Api.

**Integração (SQL Server real):**

- **Migrations** aplicadas e modelo sem mudanças pendentes (pega migration esquecida).
- **Listagem no banco:** filtro por cliente sem diferenciar maiúsculas (o código original, em memória, não achava "horizonte"), filtro por data, paginação e ordenação.
- **Tipos:** `decimal(18,2)` preserva centavos; datas voltam em UTC.
- **Concorrência real:** duas transações leem a mesma versão e a segunda gravação é barrada pelo `WHERE Versao = @lida`.
- **API HTTP completa:** 401 sem token ou com token inválido; over-posting ignorado; 201 + `Location` válido; filtro; 200/409 no PUT; 403 para perfil comercial no DELETE; 204 para gestor; 400 em `application/problem+json`; `/health` conectando no banco.
  > O teste de integração pegou um bug real que os unitários não pegavam: o JwtBearer do .NET 8+ renomeia a claim `role` para o URI de `ClaimTypes.Role` (`MapInboundClaims`), e toda requisição autenticada voltava **403**. Corrigido com `MapInboundClaims = false`.

**CI** (`.github/workflows/ci.yml`): build, unitários, integração (o Docker do runner do GitHub roda o Testcontainers), testes do React e um **smoke test** que sobe o `docker compose` e chama a API de verdade.

**Próximos passos que eu implementaria:**

- **Autenticação:** token expirado, issuer/audience errados.
- **Contrato:** snapshot do OpenAPI para detectar quebra de contrato em PR.
- **Performance:** teste com base volumosa garantindo que a listagem usa paginação e índice.
- **Mutation testing** (Stryker.NET) para medir a qualidade dos testes de regra.
- **Cobertura** publicada no PR (coverlet + ReportGenerator).
---

## Cenário 2 — Componente React `SimuladorPedido`

> "A tela abre e mostra o total no ambiente local" — funciona localmente por acaso: a URL `pricing-api.interno` só resolve na rede interna, o total aparece por causa de um `useEffect` que roda a cada render, e os problemas de estado/segurança não aparecem no caminho feliz.

### Problemas encontrados

| # | Problema | Gravidade | Impacto | Correção |
|---|---|---|---|---|
| 1 | **API key de produção** (`pk-pricing-prd-...`) no código do front e na **query string** | **Crítica** | Qualquer usuário vê a chave no bundle/DevTools; ela fica em logs de proxy, histórico e no Git. Permite usar a pricing-api fora da aplicação. | **Revogar/rotacionar a chave imediatamente** (já está no histórico do repositório). Chamadas via backend/BFF, que guarda a credencial no servidor e autentica o usuário por sessão/token. |
| 2 | **XSS**: `dangerouslySetInnerHTML={{ __html: observacao }}` com texto digitado | **Crítica** | Execução de script arbitrário (`<img src=x onerror=...>`). Hoje é self-XSS; vira **stored XSS** assim que a observação for salva e exibida para outros usuários (roubo de sessão, ações em nome da vítima). | Renderizar como texto (`{observacao}`), que o React escapa. Se precisar de formatação, sanitizar com DOMPurify. |
| 3 | **Total calculado no navegador e enviado no pedido**; o total enviado é **sem desconto**, mas a tela mostra **com desconto** | **Crítica** | Um usuário pode alterar o valor do pedido (DevTools/proxy) e, se o backend confiar, comprar pelo preço que quiser. Além disso o valor exibido diverge do enviado. | O pedido envia só `produtoId` + `quantidade`; **o backend recalcula** preços, desconto e total. A tela mostra "total estimado". |
| 4 | **Mutação direta de estado**: `precos[id] = ...; setPrecos(precos)` e `itens[index].quantidade = ...; setItens(itens)` | **Alta** | Mesma referência → React não re-renderiza: o input de quantidade "não aceita" digitação e preços podem não aparecer. Só parece funcionar por causa do efeito do item 5. | Atualizações imutáveis (`map`/spread) com updater funcional. |
| 5 | `useEffect` **sem array de dependências** calculando o total com `setTotal` | **Alta** | Roda após **todo** render; estado derivado duplicado e renders extras; fonte clássica de loops quando alguém mexer no efeito. | Total **derivado** com `useMemo(() => calcularResumo(itens, precos))`, sem estado `total`. |
| 6 | Primeiro `useEffect` com `[]` mas usa `clienteId` | **Alta** | Ao trocar de cliente, a tela continua com os itens do cliente anterior — pedido para o cliente errado. | Dependência `[clienteId]`. |
| 7 | **NaN no total**: preço ainda não carregado (`undefined * qtd`) ou quantidade inválida (`"abc"`) | **Alta** | Tela mostra "R$ NaN" e o pedido é enviado com `total: NaN` (vira `null` no JSON). | Cálculo puro que ignora itens sem preço (sinaliza "aguardando preço"), quantidade normalizada para inteiro ≥ 0, envio bloqueado enquanto incompleto. |
| 8 | **Sem cancelamento** (AbortController) e `forEach(async ...)` | **Alta** | Race conditions: resposta antiga sobrescreve a nova; `setState` após desmontar; ordem de chegada imprevisível. | `AbortController` no cleanup do efeito; fluxo `async` sequencial controlado. |
| 9 | **Envio do pedido**: sem `Content-Type: application/json`, sem tratar resposta/erro, botão clicável várias vezes | **Alta** | Backend pode não interpretar o corpo; usuário não sabe se o pedido foi criado; duplo clique gera **pedidos duplicados**. | Header correto, `res.ok` verificado, botão desabilitado durante o envio, **`Idempotency-Key`** (retry seguro), feedback de sucesso/erro. |
| 10 | **Sem tratamento de erro e de carregamento** nos `fetch` (não verifica `res.ok`, sem `catch`) | **Média** | Erros silenciosos, promises rejeitadas não tratadas, tela vazia sem explicação. | Estados `carregando`/`erro`/`pronto` e mensagens com `role="status"/"alert"`. |
| 11 | **N+1 requisições** de preço (uma por item) | **Média** | Lento e caro com muitos itens; carga desnecessária na pricing-api. | Uma chamada em lote: `GET /api/precos?produtoId=...&produtoId=...`. |
| 12 | **Dinheiro em ponto flutuante** e `toFixed(2)` | **Média** | Arredondamentos errados (`0.1 + 0.2`); formatação fora do padrão brasileiro (`R$ 1234.5`). | Cálculo em **centavos inteiros** e `Intl.NumberFormat('pt-BR', { currency: 'BRL' })`. |
| 13 | `key={index}` em lista com remoção | **Média** | Ao remover um item, o React reaproveita o DOM da linha errada (input mostra a quantidade de outro produto). | `key={item.produtoId}` (id estável). |
| 14 | Regra de desconto (5% acima de R$ 10.000) **fixa no front** | **Média** | Regra comercial duplicada e divergente do backend; mudar exige deploy do front. | Isolada em `precos.js` como prévia; o valor oficial vem do backend (idealmente a própria regra também). |
| 15 | **Acessibilidade**: `<img onClick>` para remover, inputs sem label | **Baixa** | Não funciona por teclado nem leitor de tela (WCAG); sem `alt`. | `<button aria-label="Remover ...">`, `label`/`aria-labelledby`, `input type="number"`. |
| 16 | URL da API **fixa no código** (`https://pricing-api.interno`) | **Baixa** | Não funciona em outros ambientes (por isso "só funciona local"); exige rebuild por ambiente. | URL base por configuração (`VITE_API_BASE_URL`), chamadas relativas ao BFF. |
| 17 | Lógica de negócio misturada ao componente, sem tipos | **Baixa** | Difícil testar e evoluir. | Cálculo em módulo puro testável (`precos.js`) e chamadas HTTP isoladas (`api.js`). TypeScript recomendado. |

### Refatoração

- `cenario2-react/src/precos.js` — cálculo puro em centavos (`calcularResumo`, `normalizarQuantidade`, `paraCentavos`, `formatarMoeda`).
- `cenario2-react/src/api.js` — chamadas ao BFF, sem API key, com tratamento de erro, preços em lote e `Idempotency-Key`.
- `cenario2-react/src/SimuladorPedido.jsx` — estado imutável, total derivado com `useMemo`, `AbortController`, `[clienteId]` nas dependências, estados de carregamento/erro, observação como texto, `key` estável, botões acessíveis, envio protegido contra duplo clique.
- `cenario2-react/test/precos.test.js` — testes do cálculo (ponto flutuante, NaN, quantidade inválida, limite do desconto, formatação).

Testes de componente que eu adicionaria: React Testing Library + MSW (mock da API) cobrindo carregamento, erro, troca de `clienteId` (cancelamento), alteração de quantidade, remoção, botão desabilitado durante o envio e o conteúdo exato do payload enviado (sem `total`).
