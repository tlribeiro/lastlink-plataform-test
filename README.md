<p align="center">
  <img src="last-link-portal/public/last_link_logo.svg" alt="Last Link" width="180" />
</p>

# Last Link - Plataforma de Antecipação de Recebíveis

Plataforma para gestão e antecipação de recebíveis de creators. Creators solicitam antecipações, acompanham extrato e simulam valores. Admins aprovam, recusam e gerenciam a operação.

![Detalhes e histórico de antecipação](imagens/solicitacao_antecipação_detalhes_e_histórico.png)

---

## Autor

**Thiago Ribeiro**

Arquiteto de Soluções | Desenvolvedor
C# . TypeScript . Java

[LinkedIn](https://www.linkedin.com/in/tlribeiro/)

---

## Como funciona

### Login

A tela de login permite autenticação por e-mail e senha. Em ambiente de desenvolvimento, há atalhos para preencher as credenciais automaticamente — basta clicar em Admin ou Creator.

![Tela de login com seleção de perfil](imagens/login_selecao_admin_ou_creator.png)

### Solicitação de antecipação

O creator informa o valor desejado e a plataforma calcula automaticamente a taxa e o valor líquido. Após o envio, a solicitação fica pendente até aprovação do admin.

![Confirmação de solicitação de antecipação](imagens/creator_solicitacao_antecipacao.png)

### Detalhes e histórico

Cada antecipação tem um histórico com todas as ações — criação, aprovação, liberação do saldo e desconto da taxa.

![Detalhes com histórico completo](imagens/solicitacao_antecipação_detalhes_e_histórico.png)

---

## Observabilidade

As APIs exportam traces, métricas e logs via OpenTelemetry (OTLP/gRPC). O Serilog cuida do logging estruturado com `Serilog.Sinks.OpenTelemetry`. O Aspire Dashboard consolida tudo — logs com busca, traces distribuídos e métricas.

![Logs estruturados no Aspire Dashboard](imagens/observabilidade_confirmacao_solicitacao_antecipacao.png)

---

## Estrutura do Projeto

```
last-link-dev/
├── docker/                      # Docker Compose, configs do Service Bus, scripts
├── last-link-receivables-api/   # API de recebíveis (.NET 9)
├── last-link-identity-api/      # API de identidade (.NET 9)
├── last-link-portal/            # Portal web (React 19)
├── collections/                 # Collection Postman
├── imagens/                     # Imagens
├── easy-start.sh                # Sobe tudo (containers + APIs)
├── easy-stop.sh                 # Para tudo
├── back-end-unit-tests.sh       # Roda testes unitários
├── back-end-e2e-tests.sh        # Roda testes
└── identity-e2e-tests.sh        # Testes da Identity API
```

---

## Projetos

### last-link-receivables-api

API principal da plataforma. Gerencia saldos, antecipações, extrato e taxas dos creators.

**Features:** solicitação de antecipação, aprovação/recusa (admin), cancelamento (creator), simulação de antecipação, extrato de transações, gestão de saldos (disponível, pendente, bloqueado), taxas personalizadas por creator, conta da plataforma para taxas, histórico completo de ações.

**Tecnologias:** .NET 9, arquitetura hexagonal, CQRS com MediatR, EF Core + PostgreSQL, Dapper (queries de performance), FluentValidation, Azure Service Bus (processamento assíncrono com sessions), lock otimista, OpenTelemetry + Serilog.

**Swagger:** http://localhost:5028/swagger

### last-link-identity-api

API de autenticação e gestão de usuários. Emite tokens JWT e sincroniza usuários com a API de recebíveis via Service Bus.

**Features:** registro e login, geração de JWT, listagem e consulta de usuários, sincronização de usuários via tópico Service Bus.

**Tecnologias:** .NET 9, Minimal API, EF Core + PostgreSQL, Dapper, BCrypt, JWT Bearer, Azure Service Bus, OpenTelemetry + Serilog.

**Swagger:** http://localhost:5029/swagger

### last-link-portal

Portal web com visões distintas para Creator e Admin. Creator solicita e simula antecipações, acompanha extrato. Admin aprova, recusa e gerencia creators.

**Features:** login com seleção rápida de perfil (dev), dashboard com resumos, antecipações (listagem, filtros, detalhes, histórico, aprovação/recusa/cancelamento), simulação de antecipação, extrato com filtro por tipo, gestão de creators e saldos, taxas, dark mode.

**Tecnologias:** React 19, TypeScript, Vite 6, Tailwind CSS v4, Axios, Lucide React.

### docker

Infraestrutura local com Docker Compose.

**Serviços:** PostgreSQL 17, SQL Server 2022 (Service Bus), Azure Service Bus Emulator (filas com session, tópicos), Aspire Dashboard (traces, métricas, logs).

### Relação entre os projetos

A Identity API autentica usuários e publica eventos de criação no tópico `user-events` do Service Bus. A Receivables API consome esses eventos e cria as referências locais dos creators. Quando um admin aprova uma antecipação, a Receivables API publica na fila `advance-processing` (com session por creator para garantir ordem). Um consumer processa a antecipação: debita saldo pendente, credita saldo disponível, cobra taxa na conta da plataforma e registra tudo no extrato. O Portal consome ambas as APIs via REST com JWT.

---

## Decisões técnicas

Algumas decisões foram tomadas durante o desenvolvimento que, em um cenário real, seriam alinhadas com toda a equipe.

**Retornos da API em inglês** — Todos os campos de retorno das APIs seguem nomenclatura em inglês (`gross_amount`, `pending_balance`, `created_at`). A ideia é facilitar uma futura internacionalização da plataforma, mantendo o contrato da API agnóstico de idioma. Mensagens de erro e validação ficam em português por serem voltadas ao usuário final.

**Mensageria com Azure Service Bus** — As APIs se comunicam por eventos via Service Bus, não por chamadas diretas. A Identity API publica eventos de criação de usuário em um tópico, e a Receivables API consome de forma assíncrona. Isso mantém as APIs desacopladas — se uma cair, a outra continua operando, e as mensagens ficam na fila até serem processadas.

**Escala — processamento por demanda** — O fluxo atual já processa antecipações de forma assíncrona via fila com session (garantindo ordem por creator). Em um cenário de alta escala com milhares de solicitações simultâneas, a abordagem seria adicionar uma API de borda (intake) com um banco orientado a documento (como MongoDB ou CosmosDB) apenas para registrar a solicitação e responder rápido ao cliente. Essa API publicaria um evento na fila do Service Bus, e o core da aplicação processaria por demanda, enfileirando e controlando a concorrência sem sobrecarregar o banco relacional.

---

## Como rodar (Mac / Linux)

### Pré-requisitos

- Docker e Docker Compose
- .NET 9 SDK
- Node.js 18+

### Subindo o ambiente

```bash
./easy-start.sh
```

O script sobe os containers Docker, inicia as duas APIs (Receivables na 5028, Identity na 5029), instala as dependências do portal se necessário, inicia o portal na porta 3000 e exibe os endpoints.

Para parar tudo: `./easy-stop.sh`

---

## Como rodar no Windows (WSL)

O projeto foi desenvolvido em Mac. No Windows, execute tudo dentro do WSL. As portas ficam acessíveis no `localhost` do Windows normalmente.

**Pré-requisitos:**
1. WSL instalado (`wsl --install` no PowerShell como admin)
2. Docker Desktop com integração WSL ativada (Settings → Resources → WSL Integration)
3. Dentro do WSL, instalar .NET 9 SDK e Node.js 18+

**Executar:**

```bash
# No terminal WSL — clone dentro do ~/  (não no /mnt/c, é mais lento)
cd ~ && git clone <url-do-repositorio> last-link-dev && cd last-link-dev
chmod +x *.sh docker/*.sh

# Subir tudo (containers + APIs + portal)
./easy-start.sh
```

Acesse pelo navegador do Windows: http://localhost:3000

### Usuários de desenvolvimento

| Email | Senha | Perfil |
|---|---|---|
| admin@lastlink.com | Admin123! | Admin |
| creator@lastlink.com | Creator123! | Creator |

### URLs

| Serviço | URL |
|---|---|
| Portal | http://localhost:3000 |
| Receivables API | http://localhost:5028 |
| Identity API | http://localhost:5029 |
| Swagger Receivables | http://localhost:5028/swagger |
| Swagger Identity | http://localhost:5029/swagger |
| Aspire Dashboard | http://localhost:18888 |

---

## Testes

O projeto possui três camadas de testes: unitários, via scripts shell e uma collection Postman.

### Testes unitários

Aproximadamente 100 testes com xUnit, cobrindo handlers, validators, services e queries da Receivables API. Não precisam das APIs rodando — executam isolados com mocks (NSubstitute) e banco in-memory.

**Mac / Linux:**
```bash
./back-end-unit-tests.sh
```

**Windows (WSL):**
```bash
wsl ./back-end-unit-tests.sh
```

### Testes (scripts shell)

Testam o fluxo completo via curl com autenticação JWT. Criam usuários, fazem login, testam autorização, criam e gerenciam antecipações, validam saldos, taxas e histórico. Requerem ambas as APIs rodando.

**Mac / Linux:**
```bash
./back-end-e2e-tests.sh        # Receivables API (~38 testes)
./identity-e2e-tests.sh        # Identity API (~28 testes)
```

**Windows (WSL):**
```bash
wsl ./back-end-e2e-tests.sh
wsl ./identity-e2e-tests.sh
```

O `back-end-e2e-tests.sh` executa em sequência: login admin, registro de creator, criação de saldo, validações de autorização (401/403), criação e cancelamento de antecipação, aprovação e recusa pelo admin, consulta de histórico, listagem paginada, taxas e health check. Cada execução gera um creator único para não conflitar.

### Collection Postman

A pasta `collections/` contém uma collection Postman com os mesmos testes do script, organizada em 9 pastas com 22 requests sequenciais. Cada request possui scripts de teste que validam status HTTP e campos da resposta.

**Como usar:**

1. Importe os dois arquivos no Postman:
   - `collections/LastLink-E2E-Tests.postman_collection.json`
   - `collections/LastLink-E2E-Tests.postman_environment.json`
2. Selecione o environment **Last Link - Local**
3. Execute com o **Collection Runner** (Run Collection) na ordem sequencial

O environment já vem com URLs e credenciais. Tokens e IDs são preenchidos automaticamente pelos scripts de teste de cada request.

| Pasta | O que testa |
|---|---|
| 01 - Autenticação | Login admin/creator, requisição sem token |
| 02 - Saldo | Criação, consulta, autorização |
| 03 - Validações | Valor mínimo, antecipação para outro creator |
| 04 - Criar e cancelar | Fluxo completo de criação e cancelamento |
| 05 - Aprovar e recusar | Permissões e fluxo admin |
| 06 - Histórico | Rastreabilidade de ações |
| 07 - Listagem paginada | Paginação e limite de page size |
| 08 - Taxas | Consulta e autorização |
| 09 - Health check | Disponibilidade da API |
