# Salgados Trigo — API de gestão

API HTTP do sistema da fábrica Salgados Trigo. Cobre cadastros, estoque, compras, produção, pedidos, boletos e relatórios. O código deste repositório é C# em ASP.NET Core (.NET 10), com PostgreSQL e Entity Framework Core.

**Autor:** Fábio Costa Silva, desenvolvedor full stack freelancer para o cliente Salgados Trigo desde outubro de 2026. O cliente autorizou tornar o código público.

**Front-end complementar (PWA de pedidos do vendedor e telas da fábrica, Next.js):** [github.com/fabiocosta123/SalgadosTrigoFrontend](https://github.com/fabiocosta123/SalgadosTrigoFrontend)

**Este repositório:** [github.com/fabiocosta123/SalgadosTrigoBackend](https://github.com/fabiocosta123/SalgadosTrigoBackend)

Não há URL pública de aplicação em execução ligada a estes repositórios. Os dois links acima responderam HTTP 200 na verificação feita para este README.

O código (classes, tabelas, migrations) está em inglês. As mensagens de erro da API estão em português.

---

## 1. Visão geral

A fábrica vende salgados no atacado e no varejo. O vendedor registra o pedido no celular. A fábrica confirma o pedido, baixa o estoque de produto acabado, produz a partir da ficha técnica, compra matéria-prima e acompanha boletos e relatórios.

A API é o único ponto de persistência. O front-end Next.js chama `/api/...` no próprio domínio; o Next.js encaminha essas rotas para esta API.

| Camada | Tecnologia | Onde aparece no código |
| --- | --- | --- |
| Runtime | .NET 10 (`net10.0`) | `SalgadosTrigo.Api/SalgadosTrigo.Api.csproj` |
| HTTP | ASP.NET Core, controllers | `Program.cs`, pasta `Controllers/` |
| Persistência | Entity Framework Core 10.0.13 + Npgsql 10.0.3 | `AppDbContext`, pasta `Migrations/` |
| Banco | PostgreSQL | `UseNpgsql(connectionString)` |
| Autenticação | Cookie de sessão (`AddCookie`) | `Program.cs`, `LoginController`, `LogoutController` |
| Senha | `PasswordHasher<User>` (ASP.NET Core Identity, só o hasher) | `Program.cs`, `LoginService`, `UserService` |
| Autorização | Policies por papel (`RequireRole`) | `Authorization/RolePolicies.cs` |
| Contrato HTTP | JSON + `ProblemDetails` | controllers |
| Documentação em Development | OpenAPI (`MapOpenApi`) | `Program.cs` |
| Testes | xUnit 2.9.3 | `SalgadosTrigo.Api.Tests/` |
| Front-end | Next.js 16, React 19, PWA | repositório `SalgadosTrigoFrontend` |

Pacotes da API: `Microsoft.AspNetCore.OpenApi` 10.0.11, `Microsoft.EntityFrameworkCore.Design` 10.0.13, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3.

Não há Dockerfile nem `docker-compose` neste repositório.

---

## 2. Arquitetura

A solução `SalgadosTrigo.slnx` tem dois projetos:

- `SalgadosTrigo.Api` — API web
- `SalgadosTrigo.Api.Tests` — testes xUnit

Dentro da API, o código está organizado por responsabilidade, em um único projeto (sem camadas em assemblies separados):

| Pasta | Papel |
| --- | --- |
| `Controllers/` | Rotas HTTP, status e `ProblemDetails` |
| `Services/` | Regras de negócio e acesso ao `DbContext` |
| `Entities/` | Modelo persistido |
| `Contracts/` | Pedidos e respostas JSON |
| `Data/` | `AppDbContext` e `IEntityTypeConfiguration` |
| `Authorization/` | Policies de papel |
| `Migrations/` | Evolução do esquema |

Injeção de dependência: cada serviço é `AddScoped`. O `DbContext` usa a connection string `ConnectionStrings:Default`.

### Entidades e tabelas

O `AppDbContext` expõe 18 `DbSet`. Depois de aplicar as migrations em um PostgreSQL vazio, o banco ficou com essas 18 tabelas de aplicação mais `__EFMigrationsHistory` (19 relações no schema `public`):

| Área | Tabelas |
| --- | --- |
| Identidade | `roles`, `users` |
| Cadastros | `customers`, `suppliers`, `products`, `recipes`, `recipe_items` |
| Estoque | `stock_balances`, `stock_movements`, `purchase_entries`, `purchase_entry_items` |
| Produção | `parameters`, `production_orders`, `production_consumptions` |
| Vendas | `orders`, `order_items` |
| Financeiro | `payment_term_rules`, `receivables` |

Migrations, nesta ordem:

1. `Identity` — `roles` e `users`; seed dos cinco papéis
2. `Catalogs` — clientes, fornecedores, produtos, fichas
3. `Stock` — saldos, movimentos e compras
4. `Production` — parâmetro de perda, ordens e consumos
5. `Orders` — pedidos e itens
6. `Receivables` — faixas de boleto (seed) e contas a receber
7. `ReportIndexes` — índices para consultas de relatório
8. `OrderDates` — data de entrega pedida e data de produção programada
9. `StockLevels` — custo médio no saldo e quantidade mínima no produto

Dados iniciais gravados pelas migrations:

- cinco papéis: `administrador`, `gerente`, `funcionario`, `vendedor`, `financeiro`
- quatro faixas de boleto (valor × prazo em dias)
- parâmetro `perda_producao_percent` = `10`

A tabela `users` nasce vazia. Não há usuário seed.

Produto tem `Kind` `materia_prima` ou `produto_acabado` e unidade `un`, `kg`, `g` ou `l`. Cliente tem segmento `atacado` ou `varejo`. Pedido tem situação `rascunho`, `confirmado` ou `cancelado` e pagamento `dinheiro`, `pix`, `boleto`, `prazo` ou `cartao`.

O saldo não pode ficar negativo (`StockPostingService`). Entrada com custo atualiza o custo médio. Movimentos registram motivo (`compra`, `producao_consumo`, `producao_entrada`, `venda`, `ajuste`) e origem (`purchase_entry`, `production_order`, `order`).

### Fluxo de uma requisição

1. O cliente HTTP chama uma rota `/api/...`.
2. `UseAuthentication` lê o cookie de sessão, se existir.
3. `UseAuthorization` aplica `[Authorize]` e, quando houver, a policy do controller ou da action.
4. Sem cookie válido, a API responde **401**. Com cookie válido e papel insuficiente, responde **403**. Os eventos `OnRedirectToLogin` e `OnRedirectToAccessDenied` foram trocados para esses status, em vez de redirecionar para uma página de login.
5. O controller lê o id do usuário em `ClaimTypes.NameIdentifier` quando a operação precisa de autor.
6. O serviço valida a regra, grava no PostgreSQL (com transação quando o provedor é relacional) e devolve o contrato.
7. Erro de regra volta como `ProblemDetails` (`title`, `detail`, `status`).

Em Development, `GET /openapi/v1.json` descreve as rotas. Fora de Development o OpenAPI não é mapeado.

### Front-end ↔ API

O front-end está no repositório público citado acima. Pontos verificados no código dele:

- `next.config.ts` encaminha `/api/:path*` para `process.env.API_URL`, com padrão `http://localhost:5278`.
- O browser chama caminhos relativos (`/api/login`, `/api/orders`, …) com `credentials: "include"` em `src/lib/api.ts`, para o cookie da API ir junto na mesma origem do Next.js.
- `POST /api/login` devolve `id`, `name`, `email`, `roleId` e `roleCode`. O front-end guarda esse JSON em `sessionStorage` só para montar a interface. A autorização real continua no cookie da API.
- Papel `vendedor` abre `/vendedor` (PWA de pedidos). Os outros papéis abrem `/painel` (telas da fábrica).
- No PWA, o vendedor lista saldo de produto acabado, clientes e os próprios pedidos do dia; cadastra prospecto; grava o pedido como `rascunho` e em seguida chama `POST /api/orders/{id}/confirm`.
- O service worker ignora `/api/` e não coloca respostas da API em cache.
- A tela de pedidos da fábrica pede o número do pedido e chama confirmar ou cancelar. A API não expõe listagem geral de pedidos; só `GET /api/orders/mine?date=`.
- O botão Sair chama `POST /api/logout` com `credentials: "include"`, depois apaga o `sessionStorage` e volta para `/login`. Se a API falhar, a sessão local ainda é encerrada.

A API não configura CORS. O desenho atual depende do rewrite do Next.js (mesma origem no browser).

---

## 3. Autenticação e autorização

### Login e sessão

`POST /api/login` recebe `email` e `password`.

`LoginService.Authenticate`:

1. Busca o usuário pelo e-mail exatamente como veio no JSON.
2. Recusa se o usuário não existe ou `IsActive` é falso.
3. Confere a senha com `PasswordHasher<User>.VerifyHashedPassword`.
4. Lê o `Code` do papel e devolve o `LoginResponse` (sem hash e sem senha).

O controller monta um `ClaimsIdentity` com:

- `ClaimTypes.NameIdentifier` = id do usuário
- `ClaimTypes.Role` = código do papel (`administrador`, `gerente`, `funcionario`, `vendedor` ou `financeiro`)

Em seguida chama `SignInAsync` no esquema de cookie. A resposta HTTP é o próprio `LoginResponse`.

A senha fica só como hash em `users.PasswordHash` (até 500 caracteres). O cadastro (`UserService.Register`) também grava hash. A resposta de usuário não inclui senha nem hash.

Usuário inativo não entra. A desativação (`POST /api/users/{id}/deactivate`) só marca `IsActive = false`; um cookie já emitido continua válido até o cookie expirar, porque as requests seguintes não reconsultam `IsActive`.

`AddCookie` no `Program.cs` só customiza os redirecionamentos 401/403. Nome do cookie, `HttpOnly`, `SameSite`, prazo e renovação ficam nos padrões do ASP.NET Core.

`POST /api/logout` exige cookie autenticado, chama `SignOutAsync` no esquema de cookie e responde **204**. Sem cookie, responde **401**. Não há refresh, troca de senha nem “quem está logado”.

### Os cinco perfis

A migration `Identity` grava:

| Id | Código | Nome |
| --- | --- | --- |
| 1 | `administrador` | Administrador |
| 2 | `gerente` | Gerente |
| 3 | `funcionario` | Funcionário |
| 4 | `vendedor` | Vendedor |
| 5 | `financeiro` | Financeiro |

O papel do usuário é `users.RoleId`. No cookie entra o **código**, e as policies comparam esse código com `RequireRole`.

### O que cada policy libera

Definidas em `RolePolicies`:

| Policy | Papéis aceitos |
| --- | --- |
| `suppliers` | administrador, gerente, funcionario, financeiro |
| `costs` | administrador, gerente, funcionario, financeiro |
| `finance` | administrador, gerente, funcionario, financeiro |
| `payment-terms` | administrador |
| `users` | administrador |

Nas três primeiras, o único papel de fora é `vendedor`. Gerente, funcionário e financeiro recebem o mesmo conjunto nessas policies. A diferença de administrador aparece só em usuários e faixas de boleto.

### Como isso é aplicado

Não há policy global (`FallbackPolicy`). Cada controller declara o próprio atributo:

| Recurso | Atributo | Quem entra |
| --- | --- | --- |
| `POST /api/login` | nenhum | qualquer um |
| `POST /api/logout` | `[Authorize]` | qualquer usuário autenticado |
| `/api/users` | policy `users` | administrador |
| `/api/payment-term-rules` | policy `payment-terms` | administrador |
| `/api/suppliers`, `/api/purchase-entries` | policy `suppliers` | todos menos vendedor |
| estoque de custo, alertas, ajuste, sugestão de compra, produção | policy `costs` | todos menos vendedor |
| boletos (lista, exportação, pagamento), painel, relatórios | policy `finance` | todos menos vendedor |
| clientes, produtos, fichas, pedidos, saldo de produto acabado | só `[Authorize]` | qualquer usuário autenticado, inclusive vendedor |
| `POST /api/receivables/due-date` | `[Authorize]` no controller, sem policy `finance` | qualquer usuário autenticado |

`RolesController` (`/api/roles`) existe e está vazio: não há action.

Os testes `RolePolicyTests`, `UserServiceTests` e `ReportAccessTests` conferem as policies em memória (`IAuthorizationService`) e o atributo do controller. Eles não sobem o pipeline HTTP completo.

### Decisões e trade-offs visíveis no código

- **Cookie em vez de token no JSON.** O login grava a sessão no cookie e devolve só os dados do usuário. O front-end envia o cookie com `credentials: "include"`. Isso combina com o rewrite do Next.js na mesma origem. Sem CORS configurado, um front-end em outro domínio não autentica o browser direto na API.
- **Papel no claim, não em cada request ao banco.** A autorização lê `ClaimTypes.Role`. É simples e rápido. Troca de papel ou desativação só vale no próximo login.
- **Cinco papéis no banco, três faixas de permissão na API.** Administrador é o único que cadastra usuário e altera faixa de boleto. Vendedor fica de fora de custo, fornecedor, boleto e relatório. Gerente, funcionário e financeiro compartilham o restante.
- **Cadastros só pedem autenticação.** Qualquer sessão válida lista e grava clientes, produtos e fichas. Pedidos também exigem só `[Authorize]`.
- **Posse do pedido.** `OrderService.Confirm` e `Cancel` recebem o id e o papel do cookie. Se o papel é `vendedor` e `orders.SellerId` é de outro usuário, a API responde **403** com `ProblemDetails` (`Este pedido é de outro vendedor.`). O próprio vendedor confirma e cancela o pedido dele. Administrador, gerente, funcionário e financeiro continuam confirmando e cancelando qualquer pedido.
- **Custo separado do saldo do vendedor.** `GET /api/finished-stock` (qualquer autenticado) devolve quantidade e preço de venda. Custo médio, último custo de produção e movimentos de matéria-prima ficam atrás da policy `costs`.
- **Hash de senha sem ASP.NET Core Identity completo.** Usa só `PasswordHasher<User>`. Não há política de complexidade, bloqueio por tentativa nem Identity UI.
- **Primeiro administrador.** `users` começa vazia e `POST /api/users` exige policy `users`. Em um banco novo não há como criar o primeiro administrador pela API.

---

## 4. Fluxos principais

### Cadastros

- Clientes: listar, obter, cadastrar cliente completo, cadastrar prospecto (nome, telefone, segmento). Documento duplicado responde 409.
- Produtos: listar, obter, cadastrar, gravar quantidade mínima.
- Fichas técnicas: uma ficha por produto acabado; itens só de matéria-prima; atualização substitui os itens.
- Fornecedores: listar, obter, cadastrar (policy `suppliers`).

### Pedido

1. `POST /api/orders` grava o pedido com o id do cookie como vendedor. Só aceita produto acabado ativo com preço de venda. Preço unitário vem do cadastro, não do JSON. Desconto não pode passar do subtotal.
2. Situação pode nascer `rascunho`, `confirmado` ou `cancelado`.
3. Se nascer ou for confirmado como `confirmado` e o pagamento for `boleto`, a API escolhe a faixa ativa pelo valor total e abre um recebível (`aberto`) com vencimento = data UTC + dias da faixa.
4. Na confirmação, baixa do estoque de produto acabado até o saldo disponível (pode baixar menos que a quantidade pedida). Saldo não fica negativo.
5. Cancelar pedido confirmado devolve ao estoque as saídas de venda daquele pedido e cancela recebível ainda `aberto`.
6. Vendedor só confirma ou cancela pedido em que `SellerId` é o id da sessão. Pedido de outro vendedor responde 403. Papéis da fábrica seguem podendo confirmar e cancelar qualquer pedido.
7. `GET /api/orders/mine?date=` lista só os pedidos daquele vendedor na data UTC.

Faixas seed de boleto:

| Valor | Prazo |
| --- | --- |
| 0,00 a 200,00 | 7 dias |
| 200,01 a 399,99 | 14 dias |
| 400,00 a 600,00 | 21 dias |
| a partir de 600,01 | 28 dias |

`POST /api/receivables/due-date` só calcula a prévia. Lista, CSV e pagamento de boleto exigem policy `finance`. Pagamento aceito só em boleto `aberto`; a lista marca `vencido` quando o aberto já passou da data.

### Compra e estoque

- `POST /api/purchase-entries` aceita só matéria-prima, grava a compra e lança entrada com o custo unitário (atualiza custo médio).
- `GET /api/stock-balances/{productId}` consulta matéria-prima, saldo, custo médio e movimentos.
- `POST /api/stock-adjustments` lança entrada ou saída com motivo `ajuste`.
- `GET /api/stock-alerts` lista produtos ativos com mínimo preenchido e saldo abaixo do mínimo.
- `GET /api/purchase-suggestions?date=` sugere compra: necessidade da produção do dia + mínimo − saldo, quando o resultado é positivo.
- `GET /api/factory-finished-stock` lista produto acabado com quantidade e último custo de produção.

### Produção

- `GET /api/production-forecasts/{finishedProductId}` estima quanto dá para produzir com o saldo atual das matérias-primas da ficha e o percentual de perda.
- `GET /api/production-days?date=` junta pedidos confirmados com aquela data de produção programada, quantidade pedida, quantidade já baixada e o que falta produzir, mais matéria-prima necessária.
- `POST /api/production-orders` consome matéria-prima pela ficha (quantidade × rendimento) e dá entrada no produto acabado, na mesma transação.
- `PUT /api/production-orders/{id}/actual-loss` grava a perda real.

### Painel e relatórios

Todos exigem policy `finance`.

- `GET /api/daily-board?date=` — vendas confirmadas do dia, pedidos em aberto, produção do dia, estoque baixo, boletos a vencer e vencidos.
- Relatórios de venda: top clientes, top produtos, top gastos, clientes parados, venda por vendedor, margem, faturamento e CSV do faturamento.
- `GET /api/reports/supplier-cost` — custo por fornecedor no período.
- `GET /api/reports/loss` — perda de produção no período.

Não há tabela de relatório: as consultas leem pedidos, itens, clientes e movimentos. A migration `ReportIndexes` cria índices para isso.

### Usuários

Só administrador:

- `POST /api/users` — nome, e-mail, papel e senha; e-mail duplicado responde 409
- `POST /api/users/{id}/deactivate`

Não há listagem nem edição de usuário.

---

## 5. Rodar em uma máquina limpa

### Pré-requisitos

- SDK .NET 10
- PostgreSQL (a verificação deste README usou PostgreSQL 16)
- Ferramenta EF: `dotnet tool install --global dotnet-ef --version 10.0.13`
- Para o front-end: Node.js e npm (o `package.json` do front-end não fixa versão)

Não há Docker neste repositório.

### Banco e connection string

Crie um banco vazio. A senha **não** entra no Git. `appsettings.json` e `appsettings.Development.json` não trazem connection string.

Opção A — User Secrets (o `.csproj` já tem `UserSecretsId`):

```bash
cd SalgadosTrigo.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=salgados_trigo;Username=SEU_USUARIO;Password=SUA_SENHA"
```

Opção B — variável de ambiente (o host do ASP.NET Core lê `ConnectionStrings__Default`):

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=salgados_trigo;Username=SEU_USUARIO;Password=SUA_SENHA"
```

Aplique as migrations na pasta da solução:

```bash
dotnet ef database update --project SalgadosTrigo.Api
```

Isso cria as 18 tabelas, os cinco papéis, as faixas de boleto e o parâmetro de perda. A tabela `users` continua vazia.

### API

```bash
dotnet run --project SalgadosTrigo.Api --launch-profile http
```

Perfil `http`: `http://localhost:5278`. Perfil `https`: `https://localhost:7204` e `http://localhost:5278`.

Sem usuário no banco, `POST /api/login` responde 401. Como o primeiro administrador não nasce pela API, é preciso inserir um usuário com hash gerado por `PasswordHasher<User>` (o mesmo tipo usado em `UserService`) antes do primeiro login. Não há script de seed neste repositório.

Exemplo de login, depois que existir um usuário ativo:

```bash
curl -i -c cookies.txt -H "Content-Type: application/json" \
  -d '{"email":"SEU_EMAIL","password":"SUA_SENHA"}' \
  http://localhost:5278/api/login
```

As demais rotas pedem o cookie devolvido nesse login. Para encerrar a sessão:

```bash
curl -i -b cookies.txt -c cookies.txt -X POST http://localhost:5278/api/logout
```

Em Development, o documento OpenAPI fica em `http://localhost:5278/openapi/v1.json`.

### Front-end

```bash
git clone https://github.com/fabiocosta123/SalgadosTrigoFrontend.git
cd SalgadosTrigoFrontend
npm install
API_URL=http://localhost:5278 npm run dev
```

Abra `http://localhost:3000`. O Next.js encaminha `/api` para a API. Suba a API antes.

---

## 6. Testes

Na pasta da solução:

```bash
dotnet test
```

Os testes **não** precisam de PostgreSQL em execução. Conferido neste ambiente: `dotnet test SalgadosTrigo.slnx` terminou com **142 aprovados, 0 falhas, 0 ignorados**.

Há 130 métodos `[Fact]` e 2 `[Theory]`. As theories de faixa de boleto (`DueDatePreviewTests` e `ReceivableServiceTests`) têm 6 `InlineData` cada, então o xUnit conta 142 casos.

O que a suíte cobre:

| Área | O que os testes exercitam |
| --- | --- |
| Modelo EF | tabelas, tamanhos, índices, papéis seed, colunas de `users` (só hash, sem senha em claro). Usam `UseNpgsql` só para montar o modelo; a connection string local dos testes não abre o banco. |
| Login e usuários | senha certa/errada, usuário inativo, hash gravado, e-mail duplicado, desativação, policy de administrador, atributos de `POST /api/logout` |
| Policies | vendedor recusado em fornecedores, custos e financeiro; administrador nas faixas |
| Cadastros | produto, cliente, prospecto, fornecedor, ficha |
| Estoque | lançamento, saldo, compra, ajuste, alerta, sugestão, custo médio, saldo de produto acabado |
| Produção | ordem, consumo, previsão, dia, perda real; parte dos testes usa SQLite em memória para transação |
| Pedidos | registro, confirmação, cancelamento, baixa e devolução de estoque, pedidos do vendedor, bloqueio quando o vendedor mexe no pedido de outro, papel da fábrica liberado |
| Financeiro | faixas, prévia de vencimento, lista, pagamento, situação `vencido` |
| Relatórios | painel, vendas, margem, perda, custo de fornecedor, acesso do vendedor recusado |

A maior parte dos serviços usa `UseInMemoryDatabase`. Os testes de modelo usam o provedor Npgsql sem conectar. Dois arquivos de produção usam SQLite.

A suíte não sobe o Kestrel nem testa cookie HTTP de ponta a ponta. Autorização HTTP foi conferida à parte, com a API no ar: rota autenticada sem cookie respondeu 401; login com e-mail inexistente respondeu 401 com `ProblemDetails`; vendedor cancelando pedido de outro vendedor respondeu 403; `POST /api/logout` autenticado respondeu 204 e a request seguinte sem cookie válido respondeu 401.

---

## 7. Decisões técnicas e próximos passos

Decisões que o código já mostra:

- Um projeto de API, serviços por caso de uso, contratos separados das entidades.
- Esquema só por migrations; seed mínimo (papéis, faixas, percentual de perda).
- Estoque por movimento + saldo, com custo médio na entrada.
- Pedido, estoque e boleto na mesma transação quando o banco é relacional.
- Cookie de sessão, `POST /api/logout` e policies por código de papel.
- Vendedor só confirma ou cancela o próprio pedido; papéis da fábrica seguem com acesso a qualquer pedido.
- Testes de serviço e de modelo, sem servidor HTTP.

Próximos passos alinhados ao que ainda não está no código:

- Revalidação de `IsActive` (ou equivalente) nas requests autenticadas.
- Caminho seguro para criar o primeiro administrador em banco vazio.
- Policies mais estreitas nos cadastros, se vendedor não deve gravar produto ou ficha.
- Distinguir gerente, funcionário e financeiro, se esses papéis precisarem de permissões diferentes.
- Listagem de pedidos para a fábrica (hoje só existe `GET /api/orders/mine`).
- CORS, se o front-end deixar de encaminhar `/api` na mesma origem.
- Testes HTTP de login, 401 e 403 no pipeline real.
