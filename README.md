# Desafio Técnico — Revisão de Código (Cenários 1 e 2)

[![CI](https://github.com/Alison-358/teste-votorantim/actions/workflows/ci.yml/badge.svg)](https://github.com/Alison-358/teste-votorantim/actions/workflows/ci.yml)

**Resposta formal ao desafio** (documento Word, na ordem das atividades pedidas): [`docs/Resposta - Desafio Técnico.docx`](docs/Resposta%20-%20Desafio%20T%C3%A9cnico.docx) · [PDF](docs/Resposta%20-%20Desafio%20T%C3%A9cnico.pdf)

O enunciado completo, com um checklist que aponta onde cada atividade foi respondida, está em [`docs/DESAFIO.md`](docs/DESAFIO.md).

Entrega:

| Pasta | Conteúdo |
|---|---|
| `src/` | **Cenário 1**: API ASP.NET Core 9 + EF Core + SQL Server, refatorada em camadas (Clean Architecture) |
| `tests/Propostas.UnitTests` | 41 testes unitários (sem banco): domínio, casos de uso, controller e arquitetura |
| `tests/Propostas.IntegrationTests` | 10 testes de integração contra **SQL Server real** (Testcontainers): migrations, repositório, concorrência e API HTTP com JWT |
| `.github/workflows/ci.yml` | CI: build, testes unitários, integração, testes do React e smoke test do `docker compose` a cada push |
| `cenario2-react` | **Cenário 2**: componente `SimuladorPedido` refatorado + 18 testes (componente e cálculo, Vitest + React Testing Library) |
| `docker-compose.yml` | Sobe SQL Server + API com um comando |

## Arquitetura

```
src/
  Propostas.Domain          Agregado Proposta e suas invariantes. Zero dependências.
  Propostas.Application     Casos de uso (PropostaService), DTOs e portas (IPropostaRepository, IUnitOfWork).
  Propostas.Infrastructure  EF Core / SQL Server: DbContext, mapeamentos, migrations, repositório, unit of work.
  Propostas.Api             HTTP: controller, autenticação JWT, tratamento de erros, composition root.
```

Regra de dependência: `Api → Application ← Infrastructure`, e todos → `Domain`. A Application não conhece EF Core nem HTTP. Isso é **verificado por testes** (`ArchitectureTests`).

Decisões deliberadas para não cair em over-engineering: nada de MediatR, AutoMapper ou repositório genérico. É um único agregado, e essas peças só acrescentariam indireção.

### Clean Code e SOLID aplicados

| Princípio | Onde |
|---|---|
| **S**RP | Controller só traduz HTTP; `PropostaService` orquestra o caso de uso; `PropostaRepository` só consulta/persiste; `PropostaConfiguration` só mapeia; `ModelValidator` só valida; regras de negócio ficam na entidade. |
| **O**CP | Novos tratamentos de erro entram como novos `IExceptionHandler` (ex.: `RegraDeNegocioExceptionHandler`), sem alterar o pipeline. Mapeamentos EF por `IEntityTypeConfiguration`, descobertos automaticamente. |
| **L**SP | Testes trocam implementações reais por outras (repositório em memória e `FakeUnitOfWork` no lugar do EF Core, `FixedTimeProvider` no lugar de `TimeProvider.System`) sem mudar o comportamento dos consumidores. |
| **I**SP | Portas pequenas e específicas (`IPropostaRepository`, `IUnitOfWork`) em vez de um `IRepository<T>` genérico com métodos que ninguém usa. |
| **D**IP | `PropostaService` depende de abstrações definidas na própria Application; a Infrastructure implementa. A exceção do EF (`DbUpdateConcurrencyException`) é traduzida para `ConcurrencyConflictException` e não vaza para a Application. |
| Clean Code | Nomenclatura do enunciado: conceitos do negócio em português (`Proposta`, `NomeCliente`, `CriarProposta`) e padrões técnicos em inglês (`PropostasController`, `PropostaService`, `IPropostaRepository`, `Result<T>`); um tipo por arquivo; métodos curtos; sem números mágicos (`TamanhoMaximoNome`, `TamanhoMaximoPagina`); entidade sem setters públicos (encapsulamento); `Result<T>` explícito em vez de exceções para fluxos esperados; tempo injetado (`TimeProvider`) para testes determinísticos. |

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
cd cenario2-react && npm ci && npm test  # componente e cálculo do simulador (Node 18+)
```

**Testes do front sem instalar Node** (só Docker). O código é copiado para dentro do container, sem alterar os seus arquivos. Rode na raiz do repositório:

```bash
# Linux / macOS / PowerShell
docker run --rm -v "${PWD}/cenario2-react:/src:ro" node:22 sh -c "mkdir /app && tar -C /src --exclude=node_modules -cf - . | tar -C /app -xf - && cd /app && npm ci && npm test"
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

| # | Problema | Gravidade | Impacto | Correção |
|---|---|---|---|---|
| 1 | Nenhuma autenticação/autorização no controller | **Crítica** | Qualquer pessoa com acesso à rede lista, altera e exclui propostas comerciais: vazamento de dados de clientes e valores, fraude e sabotagem. | [Authorize] por perfil (comercial) em todo o controller e política específica (gestor) para excluir. JWT validado: emissor, audiência, assinatura e expiração. |
| 2 | Over-posting: a entidade Proposta é recebida diretamente no POST e no PUT | **Crítica** | O cliente pode enviar Id, Status = "Aprovada", DataCriacao etc. Uma proposta pode nascer aprovada, burlando o fluxo comercial. | DTOs de entrada (CriarPropostaRequest / AtualizarPropostaRequest). Id, status inicial, datas e versão definidos pelo servidor; entidade com setters privados. |
| 3 | GetPropostas executa ToList() antes de filtrar; sem paginação | **Alta** | Carrega a tabela inteira na memória a cada chamada. Fica mais lento conforme a base cresce, consome memória, CPU e rede, e pode derrubar a API (DoS acidental). | Filtros sobre IQueryable executados no SQL Server, AsNoTracking, paginação obrigatória (máx. 100 por página) com total e ordenação determinística. |
| 4 | PUT e DELETE não tratam id inexistente (NullReferenceException) | **Alta** | Retorna 500 em vez de 404, polui os logs, pode expor detalhes internos e o consumidor não sabe o que aconteceu. | Verificar nulo e retornar 404 Not Found. |
| 5 | Nenhuma validação de entrada | **Alta** | Valor negativo ou zero, nome vazio e status inexistente são gravados: dados comerciais inconsistentes. | DataAnnotations nos DTOs (validação automática do [ApiController] → 400 com ValidationProblemDetails) e invariantes na própria entidade. |
| 6 | PUT sem controle de concorrência (last-write-wins) | **Alta** | Dois vendedores editando a mesma proposta: a alteração de um é sobrescrita silenciosamente pela do outro. | Concorrência otimista com coluna Versao. O cliente envia a versão lida; se mudou, 409 Conflict. O UPDATE leva WHERE Versao = @lida (cobre a corrida entre leitura e escrita). |
| 7 | Parâmetro string cliente não anulável | **Alta** | Com [ApiController] e nullable habilitado (padrão no .NET 6+), o parâmetro vira obrigatório: GET /api/propostas sem cliente retorna 400. O filtro deixa de ser opcional e a listagem geral fica impossível. | Declarar como string? dentro de um objeto de filtro ([FromQuery] PropostaFilter). |
| 8 | GetProposta retorna Ok(null) para id inexistente | **Média** | O ASP.NET responde 204 No Content. O consumidor não distingue "não existe" de "sem corpo". | Retornar 404 Not Found. |
| 9 | Operações síncronas (ToList, FirstOrDefault, SaveChanges) e sem CancellationToken | **Média** | Bloqueia threads do pool durante o I/O do banco: sob carga, thread starvation e latência alta. Requisições canceladas continuam executando no banco. | async/await de ponta a ponta, repassando o CancellationToken. |
| 10 | Entidade do EF exposta na resposta | **Média** | Acopla o contrato público ao modelo do banco, vaza campos internos e cria risco de ciclos de serialização quando surgirem navegações. | DTO de saída (PropostaResponse) projetado direto na consulta SQL. |
| 11 | Status HTTP incorretos: POST retorna 200 e DELETE retorna 200 | **Média** | Contrato REST impreciso; o consumidor não recebe a URL do recurso criado. | POST → 201 Created + header Location (CreatedAtAction); DELETE → 204 No Content. |
| 12 | Status alterável livremente: proposta já aprovada ou recusada pode ter valor/status alterados | **Média** | O valor de uma proposta aprovada pode mudar depois da aprovação, sem nenhum controle. | Propostas finalizadas são imutáveis (409). Regra assumida: confirmar o fluxo de status com o negócio. |
| 13 | Sem auditoria e com exclusão física | **Média** | Não há rastro de quem alterou valor/status ou apagou uma proposta. Problema de compliance comercial. | Log estruturado (antes → depois, usuário). Recomendado: soft delete e tabela de auditoria. |
| 14 | Sem tratamento global de erros (ex.: DbUpdateException em SaveChanges) | **Média** | Violação de constraint ou timeout viram 500 genérico, possivelmente com stack trace exposto. | UseExceptionHandler + ProblemDetails (RFC 7807); tratar DbUpdateConcurrencyException como 409. |
| 15 | Filtro em memória com string.Contains (case-sensitive) e sem proteção a NomeCliente nulo | **Baixa** | "horizonte" não encontra "Horizonte"; registro com nome nulo gera NullReferenceException na listagem. | Filtro executado no SQL (usa a collation do banco); coluna NOT NULL. |
| 16 | PUT ignora o Id que vem no corpo | **Baixa** | Se o Id do corpo diverge do da rota, nada é validado; o contrato fica ambíguo. | DTO de atualização sem Id: a rota é a única fonte do identificador. |
| 17 | dataInicio sem tratamento de fuso horário | **Baixa** | O resultado do filtro depende de como o cliente envia a data (local vs. UTC). | Padronizar UTC na gravação, na leitura e no contrato (datas com "Z"). |
| 18 | Controller acessa o DbContext diretamente; rota {id} sem restrição de tipo | **Baixa** | Regra de negócio, HTTP e persistência misturados: difícil testar e evoluir. Rotas ambíguas. | Camada de serviço/casos de uso e rota {id:int}. No repositório: Domain / Application / Infrastructure / Api. |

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

Os testes estão organizados em dois níveis, e os dois rodam no CI a cada push:

| Nível | Projeto | O que garante | Velocidade |
|---|---|---|---|
| **Unitário** | `tests/Propostas.UnitTests` (41) | Regras de negócio e casos de uso isolados. Portas substituídas por fakes, sem banco nem rede. | ~1 s |
| **Integração** | `tests/Propostas.IntegrationTests` (10) | Que as peças funcionam juntas com a infraestrutura **real**: SQL Server 2022 em container (Testcontainers), migrations, SQL gerado pelo EF, JWT e pipeline HTTP completo. | ~10 s (+ download da imagem na 1ª vez) |

**Unitários:**

- **Domínio:** estado inicial, normalização do nome, invariantes de nome/valor/status, imutabilidade de proposta finalizada, incremento de versão.
- **Casos de uso** (com `InMemoryPropostaRepository` e `FakeUnitOfWork`): paginação inválida não consulta o repositório; criar define status/data/versão no servidor e persiste uma vez; dados inválidos não persistem; atualizar inexistente → não encontrado; versão desatualizada → conflito sem persistir; conflito vindo do banco → conflito; proposta finalizada → conflito; exclusão.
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
| 1 | API key de produção (pk-pricing-prd-...) no código do front e na query string | **Crítica** | Qualquer usuário vê a chave no bundle ou no DevTools. Ela fica em logs de proxy, no histórico do navegador e no Git, e permite usar a pricing-api fora da aplicação. | Revogar e rotacionar a chave imediatamente (ela já está no histórico do repositório). As chamadas passam por um backend/BFF, que guarda a credencial no servidor. |
| 2 | XSS: dangerouslySetInnerHTML com o texto digitado na observação | **Crítica** | Executa script arbitrário (ex.: <img src=x onerror=...>). Hoje é self-XSS; vira stored XSS assim que a observação for salva e exibida a outros usuários (roubo de sessão). | Renderizar como texto ({observacao}), que o React escapa. Se precisar de formatação, sanitizar com DOMPurify. |
| 3 | Total e desconto calculados no navegador e enviados no pedido; o total enviado não tem desconto, mas a tela mostra com desconto | **Crítica** | O usuário pode alterar o valor do pedido (DevTools/proxy) e, se o backend confiar, comprar pelo preço que quiser. O valor exibido diverge do valor enviado. | Enviar só produtoId + quantidade; o backend recalcula preços, desconto e total. A tela exibe "total estimado". |
| 4 | Mutação direta do estado: precos[id] = ...; setPrecos(precos) e itens[i].quantidade = ...; setItens(itens) | **Alta** | Mesma referência de objeto: o React não re-renderiza. O campo de quantidade não reflete a digitação e os preços podem não aparecer. | Atualizações imutáveis (map/spread) com a forma funcional do setState. |
| 5 | useEffect sem array de dependências calculando o total com setTotal | **Alta** | Roda após todo render: estado derivado duplicado, renders extras e risco de loop. É ele que "mascara" o problema 4 no ambiente local. | Total derivado com useMemo (calcularResumo(itens, precos)); remover o estado total. |
| 6 | Primeiro useEffect com [] mas usa clienteId | **Alta** | Ao trocar de cliente, a tela continua com os itens do cliente anterior: risco de pedido para o cliente errado. | Dependência [clienteId], com cancelamento da requisição anterior. |
| 7 | NaN e "R$ undefined" com preço ainda não carregado ou quantidade inválida | **Alta** | A tela mostra R$ NaN / R$ undefined e o pedido pode ser enviado com total NaN (vira null no JSON). | Cálculo puro que ignora itens sem preço (sinaliza "aguardando preço"), quantidade normalizada para inteiro ≥ 0 e envio bloqueado enquanto incompleto. |
| 8 | A observação digitada nunca é enviada no pedido | **Alta** | Bug funcional: o usuário preenche a observação e ela se perde silenciosamente. | Incluir observacao no corpo do POST (com limite de tamanho). |
| 9 | forEach(async ...) sem AbortController | **Alta** | Condições de corrida: respostas fora de ordem sobrescrevem dados novos; setState após o componente desmontar. | Fluxo async controlado com AbortController no cleanup do useEffect. |
| 10 | Envio do pedido sem Content-Type: application/json, sem tratar a resposta e com botão clicável várias vezes | **Alta** | O backend pode não interpretar o corpo; o usuário não sabe se o pedido foi criado; duplo clique gera pedidos duplicados. | Header correto, verificação de res.ok, botão desabilitado durante o envio, Idempotency-Key e feedback de sucesso/erro. |
| 11 | Sem tratamento de erro e de carregamento nos fetch (não verifica res.ok, sem catch) | **Média** | Erros silenciosos, promises rejeitadas sem tratamento e tela vazia sem explicação. | Estados carregando / erro / pronto, com mensagens acessíveis (role="status"/"alert"). |
| 12 | N+1 requisições de preço (uma por item) | **Média** | Lento e caro com muitos itens; carga desnecessária na pricing-api. | Uma chamada em lote: GET /api/precos?produtoId=...&produtoId=... |
| 13 | Dinheiro em ponto flutuante e toFixed(2) | **Média** | Arredondamentos errados (0.1 + 0.2) e formatação fora do padrão brasileiro (R$ 1234.5). | Cálculo em centavos inteiros e Intl.NumberFormat("pt-BR", { currency: "BRL" }). |
| 14 | key={index} em lista que permite remoção | **Média** | Ao remover um item, o React reaproveita a linha errada: um input pode exibir a quantidade de outro produto. | key estável: item.produtoId. |
| 15 | Regra de desconto (5% acima de R$ 10.000) fixa no front | **Média** | Regra comercial duplicada e divergente do backend; mudar exige deploy do front. | Isolar como prévia; o valor oficial vem do backend. |
| 16 | clienteId interpolado na URL sem encodeURIComponent; POST envia o objeto item completo | **Baixa** | URL malformada com caracteres especiais; payload maior que o necessário e acoplado à tela. | encodeURIComponent(clienteId) e enviar só { produtoId, quantidade }. |
| 17 | Acessibilidade: <img onClick> para remover; inputs sem label | **Baixa** | Não funciona por teclado nem leitor de tela (WCAG); imagem sem alt. | <button aria-label="Remover ...">, label/aria-labelledby e input type="number". |
| 18 | URL da API fixa no código (https://pricing-api.interno) | **Baixa** | Só resolve na rede interna (por isso "funciona no local") e exige rebuild por ambiente. | URL base por configuração (VITE_API_BASE_URL) e chamadas relativas ao BFF. |

### Refatoração

- `cenario2-react/src/precos.js` — cálculo puro em centavos (`calcularResumo`, `normalizarQuantidade`, `paraCentavos`, `formatarMoeda`).
- `cenario2-react/src/api.js` — chamadas ao BFF, sem API key, com tratamento de erro, preços em lote e `Idempotency-Key`.
- `cenario2-react/src/SimuladorPedido.jsx` — estado imutável, total derivado com `useMemo`, `AbortController`, `[clienteId]` nas dependências, estados de carregamento/erro, observação como texto, `key` estável, botões acessíveis, envio protegido contra duplo clique.
- `cenario2-react/test/precos.test.js` — testes do cálculo (ponto flutuante, NaN, quantidade inválida, limite do desconto, formatação).
- `cenario2-react/test/SimuladorPedido.test.jsx` — testes do componente montado (Vitest + React Testing Library, API simulada): um teste por problema da revisão — sem API key nem N+1, quantidade recalcula o total, remoção com `key` estável, observação exibida como texto (XSS), payload só com id/quantidade + observação e sem total, duplo clique gera um único pedido, retry com a mesma `Idempotency-Key`, troca de `clienteId`, preço pendente sem NaN, erro de carregamento e `clienteId` codificado na URL.
  > Esses testes encontraram um defeito na própria refatoração: ao apagar a quantidade e digitar 300, o campo exibia `0300`. Corrigido (campo vazio = quantidade 0, que bloqueia o envio).
