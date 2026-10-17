```markdown
# 🛒 PDV & Gestão Comercial (MVP)

> **Sistema Integrado de Ponto de Venda, Controle de Estoque e Gestão Financeira/Fiado.**  
> Solução robusta e escalável projetada para alta performance operacional, rastreabilidade transacional e controle rigoroso de caixa.

---

## 📌 Sobre o Projeto

Este projeto consiste em uma API REST e estrutura de banco de dados relacional para **Ponto de Venda (PDV)** e **Gestão Comercial**, voltada para micro e pequenos estabelecimentos. O sistema resolve gargalos operacionais críticos como a conferência rigorosa de gaveta de caixa, concessão de crédito próprio (vendas no fiado) com validação em tempo real, movimentações atômicas de estoque e gestão financeira de contas a pagar e receber.

### 🌟 Destaques de Arquitetura
* **Modelagem Relacional Otimizada:** Banco PostgreSQL composto por 18 tabelas com alto grau de normalização e suporte a transações concorrentes.
* **Busca Otimizada via Trigramas:** Integração da extensão `pg_trgm` do PostgreSQL com índices GIN para pesquisas instantâneas por leitores de código de barras (EAN), nome/descrição de produtos ou clientes.
* **Enumerações Leves (`int2`):** Mapeamento de status e tipos operacionais armazenados como inteiros de 2 bytes (`SMALLINT`), reduzindo a ocupação em disco e acelerando os índices.
* **Sessões e Auditoria:** Autenticação JWT com access e refresh tokens em cookies `HttpOnly`, proteção antifalsificação nas alterações, refresh tokens revogáveis em banco e auditoria `JSONB`.

---

## 📦 Módulos do Sistema e Organização de Dados (18 Tabelas)

Abaixo está o mapeamento completo das 18 tabelas do banco de dados relacional, categorizadas por seu domínio de negócio:

| Módulo | Tabelas Integrantes | Responsabilidade e Escopo |
| :--- | :--- | :--- |
| 🔐 **Autenticação & Acesso** | • `usuarios`<br>• `refresh_tokens` | Controle de credenciais de operadores/administradores, perfis de acesso (RBAC), cookies de sessão `HttpOnly`, proteção CSRF e refresh tokens revogáveis. |
| 🛍️ **Estoque & Cadastros** | • `produtos`<br>• `categorias`<br>• `movimentacoes_estoque`<br>• `clientes`<br>• `movimentacoes_saldo_cliente`<br>• `fornecedores` | Cadastro de produtos/preços, controle de saldo e estoque mínimo, histórico de entradas/ajustes, cadastro de parceiros e limites de crédito. |
| 💵 **Frente de Loja (PDV)** | • `caixas`<br>• `movimentacoes_caixa`<br>• `vendas`<br>• `itens_venda`<br>• `pagamentos_venda` | Abertura/fechamento de turnos de caixa, sangrias, suprimentos, conferência cega, checkout de vendas atômicas e pagamento misto. |
| 📊 **Financeiro & Auditoria**| • `contas_a_receber`<br>• `contas_a_pagar`<br>• `movimentacoes_financeiras`<br>• `logs_sistema` | Controle de crediário/fiado, liquidação de débitos, pagamentos a fornecedores, histórico financeiro e auditoria de APIs. |
| 🏢 **Configuração** | • `configuracoes_empresa` | Dados cadastrais, marca da aplicação, mensagem de comprovante e referência à logo da empresa. |

---

## 🔢 Dicionário de Constantes e Enums (`int2` / `SMALLINT`)

| Tabela | Campo | Valor (`int2`) | Descrição do Negócio |
| :--- | :--- | :---: | :--- |
| `usuarios` | `perfil` | `1` | Administrador |
| | | `2` | Operador / Caixa |
| `caixas` | `status` | `1` | Aberto |
| | | `2` | Fechado |
| `vendas` | `status` | `1` | Concluída |
| | | `2` | Cancelada |
| `movimentacoes_caixa` | `tipo` | `1` | Sangria (Retirada de Dinheiro) |
| | | `2` | Suprimento (Entrada de Troco) |
| | | `3` | Recebimento de Fiado |
| | | `4` | Pagamento de Despesa pelo Caixa |
| `movimentacoes_estoque` | `tipo` | `1` | Saída por Venda |
| | | `2` | Entrada por Compra |
| | | `3` | Ajuste por Perda/Avaria |
| | | `4` | Ajuste por Sobra/Contagem |
| `contas_a_receber` | `status` | `1` | Pendente |
| | | `2` | Quitado Parcialmente |
| | | `3` | Quitado |
| `contas_a_pagar` | `status` | `1` | Pendente |
| | | `2` | Quitado |
| `contas_a_pagar` | `origem_pagamento` | `1` | Caixa (Dinheiro Físico da Gaveta) |
| | | `2` | Banco (Conta Corrente / PIX Direct) |

---

## 📐 Fórmulas Operacionais e Regras de Negócio

### 1. Balanço da Gaveta de Caixa (Dinheiro Físico)
Ao consultar o resumo do turno ou efetuar o fechamento, o saldo em dinheiro esperado no caixa é calculated por:

$$\text{Dinheiro Esperado} = \text{Valor Abertura} + \text{Vendas em Dinheiro} + \text{Suprimentos} + \text{Rec. Fiado em Dinheiro} - \text{Sangrias} - \text{Despesas Pagas no Caixa}$$

### 2. Apuração de Diferença de Caixa
A diferença registrada na contagem cega efetuada pelo operador ao fechar o caixa é calculada da seguinte forma:

$$\text{Diferença} = \text{Valor Fechamento Informado} - \text{Valor Fechamento Calculado}$$

### 3. Validação do Limite de Crédito para Vendas a Prazo (Fiado)
Para aprovar o pagamento fracionado ou total no fiado (`codigo_forma_pagamento = '99'`), o sistema valida o saldo disponível do cliente:

$$\text{Saldo Disponível} = \text{Limite Crédito} - \text{Saldo Devedor}$$

---

## 🔒 Matriz de Permissões (RBAC)

O controle de acesso ao sistema é granular e baseado no perfil do usuário (`usuarios.perfil`):

| Funcionalidade / Operação | Administrador (`perfil = 1`) | Operador / Caixa (`perfil = 2`) |
| :--- | :---: | :---: |
| **Login e Autenticação** | ✅ | ✅ |
| **Abertura e Fechamento de Caixa** | ✅ | ✅ |
| **Lançamento de Sangria e Suprimento** | ✅ | ✅ |
| **Realizar Vendas no PDV (Checkout)** | ✅ | ✅ |
| **Recebimento de Parcelas de Fiado** | ✅ | ✅ |
| **Consulta de Produtos e Estoque** | ✅ | ✅ |
| **Consultar Limite de Crédito de Clientes** | ✅ | ✅ |
| **Cancelar ou Estornar Vendas** | ✅ | ❌ |
| **Cadastrar / Editar / Inativar Produtos** | ✅ | ❌ |
| **Ajuste Manual e Entrada de Estoque** | ✅ | ❌ |
| **Cadastrar Clientes, Movimentar Saldo e Alterar Limite de Crédito** | ✅ | ❌ |
| **Gestão de Fornecedores e Contas a Pagar** | ✅ | ❌ |
| **Gestão de Usuários e Alteração de Perfis** | ✅ | ❌ |
| **Visualização de Relatórios e Logs do Sistema** | ✅ | ❌ |

---

## 🚀 Contratos da API REST (JSON Payloads)

### Autenticação (`/api/v1/auth`)

* **`GET /api/v1/auth/csrf-token`** — obtém o token antifalsificação para enviar no cabeçalho `X-CSRF-TOKEN` em requisições de sessão que alteram dados; clientes que usam somente Bearer token continuam sem essa exigência.

* **`POST /api/v1/auth/login`** — recebe `login` e `senha`; retorna os dados do usuário e define os cookies HttpOnly de acesso e renovação.
```json
{
  "login": "usuario",
  "senha": "senha"
}
```

* **`GET /api/v1/auth/session`** — retorna os dados da sessão autenticada.

* **`POST /api/v1/auth/refresh-token`** — renova os cookies de sessão usando o refresh token HttpOnly; não recebe token no corpo.

* **`POST /api/v1/auth/logout`** — revoga a sessão e limpa os cookies.

### Relatórios (`/api/v1/relatorios`)

* **`GET /api/v1/relatorios/vendas?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD`** — relatório administrativo de vendas concluídas, cancelamentos, faturamento, ticket médio, formas de pagamento, produtos mais vendidos e totais diários.
* **`GET /api/v1/relatorios/vendas/analitico?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD&pagina=1&limite=10`** — lista paginada de vendas, com operador, cliente, total, pagamento e status. Os itens são consultados sob demanda pela tela ao expandir uma venda.
* **`GET /api/v1/relatorios/vendas/excel?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD`** — exporta os dados para um arquivo `.xlsx`, com abas de resumo, pagamentos, vendas (uma linha por venda, sem itens), produtos e vendas por dia.
* **`GET /api/v1/relatorios/fluxo-financeiro?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD`** — resume entradas, saídas, saldo do período, movimentações diárias e categorias.
* **`GET /api/v1/relatorios/fluxo-financeiro/movimentacoes?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD&pagina=1&limite=10`** — lista paginada de movimentações realizadas. Entradas incluem pagamentos de vendas (exceto crediário) e pagamentos de contas a receber; saídas incluem baixas de contas a pagar.
* **`GET /api/v1/relatorios/fluxo-financeiro/excel?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD`** — exporta resumo, totais diários, categorias e movimentações para Excel.
* **`GET /api/v1/relatorios/contas-financeiras?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD&pagina=1&limite=10`** — exibe contas com vencimento ou liquidação no período, totais de vencimentos, recebimentos e pagamentos, saldos em aberto e valores vencidos.
* **`GET /api/v1/relatorios/contas-financeiras/excel?dataInicio=AAAA-MM-DD&dataFim=AAAA-MM-DD`** — exporta o resumo e a lista de contas para Excel.

Os endpoints de relatório aceitam períodos de até 366 dias e usam o fuso horário configurado em `Reports:TimeZoneId` (padrão `America/Sao_Paulo`). A exportação Excel de vendas inclui uma aba com uma linha por venda, sem expandir produtos em linhas separadas. O histórico individual das contas a pagar e receber continua disponível nas respectivas telas; somente a página consolidada de histórico financeiro foi substituída pelos relatórios.

### Gestão de Caixa (`/api/v1/caixas`)

* **`POST /api/v1/caixas/abrir`**

```json
{
  "valor_abertura": 100.00
}

```

* **`POST /api/v1/caixas/movimentacao`** *(Sangria / Suprimento)*

```json
{
  "caixa_id": 1,
  "cliente_id": null,
  "tipo": 1,
  "valor": 150.00,
  "forma_pagamento": "01",
  "observacao": "Sangria de notas altas para o cofre"
}

```

* **`POST /api/v1/caixas/fechar`**

```json
{
  "caixa_id": 1,
  "valor_fechamento_informado": 220.00
}

```

### Produtos & Estoque (`/api/v1/produtos`)

* **`POST /api/v1/produtos`**

```json
{
  "nome": "Refrigerante Guaraná 2L",
  "codigo_barras": "7891000111222",
  "categoria_id": 1,
  "preco_custo": 4.50,
  "preco_venda": 8.00,
  "unidade_medida": "UN",
  "estoque_atual": 50.000,
  "estoque_minimo": 10.000,
  "ncm": "22021000",
  "cest": "0300700",
  "cfop_padrao": "5102",
  "origem": "0",
  "ativo": true
}

```

* **`POST /api/v1/produtos/movimentar-estoque`**

```json
{
  "produto_id": 1,
  "tipo": 2,
  "quantidade": 24.000,
  "observacao": "Entrada Nota Fiscal Nº 4021",
  "novo_preco_custo": 4.80,
  "novo_preco_venda": 8.50
}

```

### Vendas (`/api/v1/vendas`)

* **`POST /api/v1/vendas`**

```json
{
  "numero_sequencial": 101,
  "caixa_id": 1,
  "cliente_id": 1,
  "subtotal": 24.00,
  "desconto": 2.00,
  "total": 22.00,
  "itens": [
    {
      "produto_id": 1,
      "quantidade": 3.000,
      "preco_unitario": 8.00,
      "subtotal_item": 24.00
    }
  ],
  "pagamentos": [
    {
      "codigo_forma_pagamento": "01",
      "valor": 12.00
    },
    {
      "codigo_forma_pagamento": "99",
      "valor": 10.00
    }
  ]
}

```

### Financeiro (`/api/v1/financeiro`)

* **`POST /api/v1/financeiro/contas-a-pagar`**

```json
{
  "fornecedor_id": 1,
  "caixa_id": 1,
  "descricao": "Pagamento Fatura Fornecedor Ambev",
  "valor": 150.00,
  "data_vencimento": "2026-08-15",
  "status": 1,
  "origem_pagamento": 1
}

```

* **`POST /api/v1/financeiro/contas-a-receber/quitar`**

```json
{
  "contas_a_receber_id": 1,
  "cliente_id": 1,
  "valor_pago": 10.00,
  "caixa_id": 1,
  "forma_pagamento": "01"
}

```

### Configurações da empresa (`/api/v1/configuracoes/empresa`)

* `GET` e `PUT /api/v1/configuracoes/empresa` são restritos a administradores.
* `POST /api/v1/configuracoes/empresa/logo` recebe multipart/form-data no campo `arquivo`; formatos PNG, JPEG e WEBP até 2 MB.
* `DELETE /api/v1/configuracoes/empresa/logo` remove a imagem.
* `GET /api/v1/configuracoes/empresa/publica` e `GET /api/v1/configuracoes/empresa/logo/{arquivo}` expõem apenas dados de identificação e a logo usados na aplicação/comprovantes.

---

## 🛠️ Guia de Instalação e Inicialização

### Pré-requisitos

* **PostgreSQL 14+** instalado e em execução.
* Cliente SQL de sua preferência (`psql`, DBeaver, pgAdmin).
* Configure `Cors:AllowedOrigins` com as origens exatas do frontend; o arquivo de configuração inclui apenas origens locais comuns para desenvolvimento.
* Cookies de sessão usam `HttpOnly`, `SameSite=Lax` e `Secure` automaticamente em produção. Se frontend e API estiverem em sites diferentes, configure `Cookies:SameSite` como `None`, use HTTPS em ambos e liste a origem exata do frontend em `Cors:AllowedOrigins`.
* Requisições que alteram dados devem buscar `GET /api/v1/auth/csrf-token` e enviar o valor de `dados.requestToken` no cabeçalho `X-CSRF-TOKEN`. O frontend faz isso automaticamente.

### Configuração local de credenciais

As credenciais de desenvolvimento são carregadas pelo .NET User Secrets e não devem ser salvas em `appsettings*.json` nem commitadas. O `UserSecretsId` já está configurado no projeto da API. Configure sua conexão local com:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=agilpdv_db;Username=SEU_USUARIO;Password=SUA_SENHA" --project src\AgilPdv.Api\AgilPdv.Api.csproj
```

A chave `Jwt:SecretKey` já foi criada e rotacionada no User Secrets desta máquina. Se precisar substituí-la, gere uma nova chave aleatória com pelo menos 32 bytes e salve-a usando `dotnet user-secrets set "Jwt:SecretKey" "SUA_CHAVE_ALEATORIA" --project src\AgilPdv.Api\AgilPdv.Api.csproj`.

User Secrets é armazenamento local de desenvolvimento, não criptografado. Em produção, configure `ConnectionStrings__DefaultConnection` e `Jwt__SecretKey` no gerenciador de segredos do ambiente de hospedagem. Como credenciais anteriores estiveram em arquivos versionados, trate a senha do banco anterior como exposta, troque-a no PostgreSQL e atualize o User Secret acima. A rotação da chave JWT invalida tokens de acesso existentes.

### 1. Criar o Banco de Dados

```sql
CREATE DATABASE pdv_db;

```

---

### 2. DDL Oficial Consolidado (18 Tabelas)

Execute a estrutura abaixo para criar as tabelas, relacionamentos e índices:

```sql
-- SCHEMA DEFINITION
CREATE SCHEMA IF NOT EXISTS public AUTHORIZATION pg_database_owner;

-- EXTENSÕES REQUERIDAS
CREATE EXTENSION IF NOT EXISTS "pg_trgm";

-- CONFIGURAÇÕES DA EMPRESA
CREATE TABLE public.configuracoes_empresa (
    id smallint PRIMARY KEY CHECK (id = 1),
    nome_aplicacao varchar(80) NOT NULL DEFAULT 'Ágil PDV',
    razao_social varchar(150) NOT NULL DEFAULT '',
    nome_fantasia varchar(150) NOT NULL DEFAULT '',
    cnpj varchar(18) NOT NULL DEFAULT '',
    telefone varchar(20) NOT NULL DEFAULT '',
    email varchar(150) NOT NULL DEFAULT '',
    cep varchar(9) NOT NULL DEFAULT '',
    logradouro varchar(150) NOT NULL DEFAULT '',
    numero varchar(20) NOT NULL DEFAULT '',
    complemento varchar(100) NOT NULL DEFAULT '',
    bairro varchar(100) NOT NULL DEFAULT '',
    cidade varchar(100) NOT NULL DEFAULT '',
    uf varchar(2) NOT NULL DEFAULT '',
    mensagem_rodape varchar(160) NOT NULL DEFAULT 'Obrigado e volte sempre!',
    logo_url varchar(500),
    atualizado_em timestamptz
);
INSERT INTO public.configuracoes_empresa (id) VALUES (1);

-- 1. USUÁRIOS E REFRESH TOKENS
CREATE TABLE public.usuarios (
	id bigserial NOT NULL,
	nome varchar(100) NOT NULL,
	login varchar(50) NOT NULL,
	senha_hash varchar(255) NOT NULL,
	perfil int2 DEFAULT 2 NOT NULL,
	ativo bool DEFAULT true NOT NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	atualizado_em timestamptz NULL,
	CONSTRAINT usuarios_pkey PRIMARY KEY (id),
	CONSTRAINT usuarios_login_key UNIQUE (login)
);

CREATE TABLE public.refresh_tokens (
	id bigserial NOT NULL,
	usuario_id int8 NOT NULL,
	token varchar(500) NOT NULL,
	data_expiracao timestamptz NOT NULL,
	revogado bool DEFAULT false NOT NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT refresh_tokens_pkey PRIMARY KEY (id),
	CONSTRAINT fk_refresh_tokens_usuarios FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX ix_refresh_tokens_token ON public.refresh_tokens USING btree (token);
CREATE INDEX ix_refresh_tokens_usuario_id ON public.refresh_tokens USING btree (usuario_id);

-- 2. CLIENTES E FORNECEDORES
CREATE TABLE public.clientes (
	id bigserial NOT NULL,
	nome varchar(150) NOT NULL,
	apelido varchar(100) NULL,
	telefone varchar(20) NULL,
	cpf_cnpj varchar(20) NULL,
	limite_credito numeric(12, 2) DEFAULT 0.00 NOT NULL,
	saldo_devedor numeric(12, 2) DEFAULT 0.00 NOT NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT clientes_pkey PRIMARY KEY (id)
);
CREATE INDEX idx_clientes_busca ON public.clientes USING gin (((((((nome)::text || ' '::text) || (COALESCE(apelido, ''::character varying))::text) || ' '::text) || (COALESCE(telefone, ''::character varying))::text)) gin_trgm_ops);

CREATE TABLE public.movimentacoes_saldo_cliente (
	id bigserial NOT NULL,
	cliente_id int8 NOT NULL,
	usuario_id int8 NOT NULL,
	tipo int2 NOT NULL,
	valor numeric(12, 2) NOT NULL,
	observacao text NULL,
	saldo_anterior numeric(12, 2) NOT NULL,
	saldo_posterior numeric(12, 2) NOT NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT movimentacoes_saldo_cliente_pkey PRIMARY KEY (id),
	CONSTRAINT movimentacoes_saldo_cliente_cliente_id_fkey FOREIGN KEY (cliente_id) REFERENCES public.clientes(id),
	CONSTRAINT movimentacoes_saldo_cliente_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);
CREATE INDEX idx_movimentacoes_saldo_cliente_cliente ON public.movimentacoes_saldo_cliente USING btree (cliente_id, data_hora DESC);
CREATE INDEX idx_movimentacoes_saldo_cliente_usuario ON public.movimentacoes_saldo_cliente USING btree (usuario_id, data_hora DESC);

CREATE TABLE public.fornecedores (
	id bigserial NOT NULL,
	nome_fantasia varchar(150) NOT NULL,
	razao_social varchar(150) NULL,
	contato_vendedor varchar(100) NULL,
	telefone varchar(20) NULL,
	cnpj varchar(20) NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT fornecedores_pkey PRIMARY KEY (id)
);

-- 3. PRODUTOS, CATEGORIAS E MOVIMENTAÇÃO DE ESTOQUE
CREATE TABLE public.categorias (
	id bigserial NOT NULL,
	descricao varchar(100) NOT NULL,
	CONSTRAINT categorias_pkey PRIMARY KEY (id),
	CONSTRAINT categorias_descricao_key UNIQUE (descricao)
);

CREATE TABLE public.produtos (
	id bigserial NOT NULL,
	nome varchar(150) NOT NULL,
	codigo_barras varchar(50) NULL,
	categoria_id int8 NOT NULL,
	preco_custo numeric(12, 2) DEFAULT 0.00 NOT NULL,
	preco_venda numeric(12, 2) NOT NULL,
	unidade_medida varchar(10) DEFAULT 'UN'::character varying NOT NULL,
	estoque_atual numeric(12, 3) DEFAULT 0.000 NOT NULL,
	estoque_minimo numeric(12, 3) DEFAULT 0.000 NOT NULL,
	ncm varchar(10) NULL,
	cest varchar(10) NULL,
	cfop_padrao varchar(10) NULL,
	origem varchar(5) NULL,
	ativo bool DEFAULT true NOT NULL,
	CONSTRAINT produtos_pkey PRIMARY KEY (id),
	CONSTRAINT produtos_categoria_id_fkey FOREIGN KEY (categoria_id) REFERENCES public.categorias(id)
);
CREATE INDEX idx_produtos_categoria ON public.produtos USING btree (categoria_id);
CREATE INDEX idx_produtos_codigo_barras ON public.produtos USING btree (codigo_barras) WHERE (codigo_barras IS NOT NULL);
CREATE INDEX idx_produtos_nome ON public.produtos USING gin (nome gin_trgm_ops);

CREATE TABLE public.movimentacoes_estoque (
	id bigserial NOT NULL,
	produto_id int8 NOT NULL,
	usuario_id int8 NOT NULL,
	tipo int2 NOT NULL,
	quantidade numeric(12, 3) NOT NULL,
	observacao text NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	novo_preco_custo numeric(12, 2) NULL,
	novo_preco_venda numeric(12, 2) NULL,
	CONSTRAINT movimentacoes_estoque_pkey PRIMARY KEY (id),
	CONSTRAINT movimentacoes_estoque_produto_id_fkey FOREIGN KEY (produto_id) REFERENCES public.produtos(id),
	CONSTRAINT movimentacoes_estoque_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);

-- 4. CAIXAS E MOVIMENTAÇÕES DE CAIXA
CREATE TABLE public.caixas (
	id bigserial NOT NULL,
	usuario_id int8 NOT NULL,
	data_abertura timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	data_fechamento timestamptz NULL,
	valor_abertura numeric(12, 2) DEFAULT 0.00 NOT NULL,
	valor_fechamento_calculado numeric(12, 2) NULL,
	valor_fechamento_informado numeric(12, 2) NULL,
	diferenca numeric(12, 2) NULL,
	status int2 DEFAULT 1 NOT NULL,
	CONSTRAINT caixas_pkey PRIMARY KEY (id),
	CONSTRAINT caixas_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);
CREATE INDEX idx_caixas_status ON public.caixas USING btree (status) WHERE (status = 1);

CREATE TABLE public.movimentacoes_caixa (
	id bigserial NOT NULL,
	caixa_id int8 NOT NULL,
	usuario_id int8 NOT NULL,
	cliente_id int8 NULL,
	tipo int2 NOT NULL,
	valor numeric(12, 2) NOT NULL,
	forma_pagamento varchar(10) NOT NULL,
	observacao text NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT movimentacoes_caixa_pkey PRIMARY KEY (id),
	CONSTRAINT movimentacoes_caixa_caixa_id_fkey FOREIGN KEY (caixa_id) REFERENCES public.caixas(id),
	CONSTRAINT movimentacoes_caixa_cliente_id_fkey FOREIGN KEY (cliente_id) REFERENCES public.clientes(id),
	CONSTRAINT movimentacoes_caixa_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);

-- 5. VENDAS, ITENS E PAGAMENTOS
CREATE TABLE public.vendas (
	id bigserial NOT NULL,
	numero_sequencial int8 NOT NULL,
	caixa_id int8 NOT NULL,
	usuario_id int8 NOT NULL,
	cliente_id int8 NULL,
	subtotal numeric(12, 2) NOT NULL,
	desconto numeric(12, 2) DEFAULT 0.00 NOT NULL,
	total numeric(12, 2) NOT NULL,
	status int2 DEFAULT 1 NOT NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT vendas_pkey PRIMARY KEY (id),
	CONSTRAINT vendas_caixa_id_fkey FOREIGN KEY (caixa_id) REFERENCES public.caixas(id),
	CONSTRAINT vendas_cliente_id_fkey FOREIGN KEY (cliente_id) REFERENCES public.clientes(id),
	CONSTRAINT vendas_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);
CREATE INDEX idx_vendas_caixa ON public.vendas USING btree (caixa_id);
CREATE SEQUENCE vendas_numero_sequencial_seq;
CREATE UNIQUE INDEX ux_vendas_numero_sequencial ON public.vendas (numero_sequencial);

CREATE TABLE public.itens_venda (
	id bigserial NOT NULL,
	venda_id int8 NOT NULL,
	produto_id int8 NOT NULL,
	quantidade numeric(12, 3) NOT NULL,
	preco_unitario numeric(12, 2) NOT NULL,
	subtotal_item numeric(12, 2) NOT NULL,
	CONSTRAINT itens_venda_pkey PRIMARY KEY (id),
	CONSTRAINT itens_venda_produto_id_fkey FOREIGN KEY (produto_id) REFERENCES public.produtos(id),
	CONSTRAINT itens_venda_venda_id_fkey FOREIGN KEY (venda_id) REFERENCES public.vendas(id) ON DELETE CASCADE
);

CREATE TABLE public.pagamentos_venda (
	id bigserial NOT NULL,
	venda_id int8 NOT NULL,
	codigo_forma_pagamento varchar(10) NOT NULL,
	valor numeric(12, 2) NOT NULL,
	CONSTRAINT pagamentos_venda_pkey PRIMARY KEY (id),
	CONSTRAINT pagamentos_venda_venda_id_fkey FOREIGN KEY (venda_id) REFERENCES public.vendas(id) ON DELETE CASCADE
);

-- 6. FINANCEIRO (CONTAS A RECEBER E PAGAR)
CREATE TABLE public.contas_a_receber (
	id bigserial NOT NULL,
	cliente_id int8 NOT NULL,
	venda_id int8 NOT NULL,
	descricao varchar(255) NOT NULL,
	valor_total numeric(12, 2) NOT NULL,
	valor_pago numeric(12, 2) DEFAULT 0.00 NOT NULL,
	status int2 DEFAULT 1 NOT NULL,
	data_vencimento date NOT NULL,
	data_quitacao timestamptz NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT contas_a_receber_pkey PRIMARY KEY (id),
	CONSTRAINT contas_a_receber_cliente_id_fkey FOREIGN KEY (cliente_id) REFERENCES public.clientes(id),
	CONSTRAINT contas_a_receber_venda_id_fkey FOREIGN KEY (venda_id) REFERENCES public.vendas(id)
);
CREATE INDEX idx_contas_receber_cliente ON public.contas_a_receber USING btree (cliente_id, status);

CREATE TABLE public.contas_a_pagar (
	id bigserial NOT NULL,
	fornecedor_id int8 NULL,
	caixa_id int8 NULL,
	descricao varchar(255) NOT NULL,
	valor numeric(12, 2) NOT NULL,
	data_vencimento date NOT NULL,
	data_pagamento timestamptz NULL,
	status int2 DEFAULT 1 NOT NULL,
	origem_pagamento int2 NULL,
	criado_em timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	CONSTRAINT contas_a_pagar_pkey PRIMARY KEY (id),
	CONSTRAINT contas_a_pagar_caixa_id_fkey FOREIGN KEY (caixa_id) REFERENCES public.caixas(id),
	CONSTRAINT contas_a_pagar_fornecedor_id_fkey FOREIGN KEY (fornecedor_id) REFERENCES public.fornecedores(id)
);
CREATE INDEX idx_contas_pagar_status ON public.contas_a_pagar USING btree (status, data_vencimento);

CREATE TABLE public.movimentacoes_financeiras (
	id bigserial NOT NULL,
	tipo_conta int2 NOT NULL,
	conta_id int8 NOT NULL,
	tipo_evento int2 NOT NULL,
	valor numeric(12, 2) NOT NULL,
	observacao text NULL,
	usuario_id int8 NULL,
	saldo_anterior numeric(12, 2) NULL,
	saldo_posterior numeric(12, 2) NULL,
	status_anterior int2 NULL,
	status_posterior int2 NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	metadata jsonb NULL,
	CONSTRAINT movimentacoes_financeiras_pkey PRIMARY KEY (id),
	CONSTRAINT movimentacoes_financeiras_tipo_conta_check CHECK (tipo_conta IN (1, 2)),
	CONSTRAINT movimentacoes_financeiras_tipo_evento_check CHECK (tipo_evento BETWEEN 1 AND 6),
	CONSTRAINT movimentacoes_financeiras_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);
CREATE INDEX idx_movimentacoes_financeiras_conta ON public.movimentacoes_financeiras USING btree (tipo_conta, conta_id, data_hora DESC);
CREATE INDEX idx_movimentacoes_financeiras_usuario ON public.movimentacoes_financeiras USING btree (usuario_id, data_hora DESC);

-- 7. AUDITORIA
CREATE TABLE public.logs_sistema (
	id bigserial NOT NULL,
	usuario_id int8 NULL,
	data_hora timestamptz DEFAULT CURRENT_TIMESTAMP NOT NULL,
	tipo_log varchar(20) NOT NULL,
	metodo_http varchar(10) NOT NULL,
	rota_endpoint varchar(255) NOT NULL,
	status_code integer NOT NULL,
	tempo_execucao_ms bigint NOT NULL,
	ip_origem varchar(45) NOT NULL,
	trace_id varchar(100) NOT NULL,
	mensagem_erro text NULL,
	payload_json jsonb NULL,
	CONSTRAINT logs_sistema_pkey PRIMARY KEY (id),
	CONSTRAINT logs_sistema_usuario_id_fkey FOREIGN KEY (usuario_id) REFERENCES public.usuarios(id)
);

```

---

### 3. Carga Inicial de Dados para Testes (Seeds SQL)

Execute o script SQL abaixo para povoar o banco com registros e validar a integridade de todas as tabelas:

```sql
-- 1. CADASTRO DE USUÁRIO ADMINISTRADOR
INSERT INTO public.usuarios (nome, login, senha_hash, perfil, ativo, criado_em)
VALUES ('Administrador do Sistema', 'admin', '$2a$11$q31LAncQ8hZ0A/J3eB4Gce/Uo1U9H2y1L2E1N.z4yE2E1N.z4yE2E', 1, TRUE, CURRENT_TIMESTAMP);

-- 2. CATEGORIAS DE PRODUTOS
INSERT INTO public.categorias (descricao) VALUES 
('Bebidas'),
('Mercearia'),
('Hortifruti');

-- 3. CATÁLOGO DE PRODUTOS
INSERT INTO public.produtos (nome, codigo_barras, categoria_id, preco_custo, preco_venda, unidade_medida, estoque_atual, estoque_minimo, ativo)
VALUES 
('Refrigerante Guaraná 2L', '7891000111222', 1, 4.50, 8.00, 'UN', 50.000, 10.000, TRUE),
('Arroz Branco 1kg', '7891000333444', 2, 3.80, 6.00, 'UN', 100.000, 20.000, TRUE),
('Banana Prata (Kg)', NULL, 3, 2.50, 5.99, 'KG', 25.500, 5.000, TRUE);

-- 4. CADASTRO DE CLIENTES E FORNECEDORES
INSERT INTO public.clientes (nome, apelido, telefone, cpf_cnpj, limite_credito, saldo_devedor)
VALUES ('Carlos Andrade', 'Carlinhos', '(79) 99999-1111', '123.456.789-00', 300.00, 0.00);

INSERT INTO public.fornecedores (nome_fantasia, razao_social, contato_vendedor, telefone, cnpj)
VALUES ('Distribuidora Sergipe', 'Sergipe Bebidas LTDA', 'Marcos Vendedor', '(79) 3222-0000', '12.345.678/0001-90');

-- 5. ABERTURA DE CAIXA
INSERT INTO public.caixas (usuario_id, valor_abertura, status)
VALUES (1, 100.00, 1);

-- 6. REGISTRO DE VENDA (COMPRA MISTA: DINHEIRO + FIADO)
INSERT INTO public.vendas (numero_sequencial, caixa_id, usuario_id, cliente_id, subtotal, desconto, total, status)
VALUES (101, 1, 1, 1, 24.00, 2.00, 22.00, 1);

INSERT INTO public.itens_venda (venda_id, produto_id, quantidade, preco_unitario, subtotal_item)
VALUES (1, 1, 3.000, 8.00, 24.00);

INSERT INTO public.pagamentos_venda (venda_id, codigo_forma_pagamento, valor)
VALUES 
(1, '01', 12.00), -- R$ 12,00 no Dinheiro
(1, '99', 10.00); -- R$ 10,00 no Fiado

-- 7. MOVIMENTAÇÃO DE ESTOQUE (SAÍDA DA VENDA)
INSERT INTO public.movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, observacao)
VALUES (1, 1, 1, 3.000, 'Saída automática referente à Venda Nº 101');

-- 8. REGISTRO DE TÍTULO EM CONTAS A RECEBER (FIADO)
INSERT INTO public.contas_a_receber (cliente_id, venda_id, descricao, valor_total, valor_pago, status, data_vencimento)
VALUES (1, 1, 'Venda Fiado N° 101', 10.00, 0.00, 1, CURRENT_DATE + INTERVAL '30 days');

-- ATUALIZA SALDO DEVEDOR DO CLIENTE
UPDATE public.clientes SET saldo_devedor = 10.00 WHERE id = 1;

-- 9. MOVIMENTAÇÃO DE CAIXA (SUPRIMENTO DE TROCO)
INSERT INTO public.movimentacoes_caixa (caixa_id, usuario_id, tipo, valor, forma_pagamento, observacao)
VALUES (1, 1, 2, 50.00, '01', 'Suprimento inicial de troco');

-- 10. CONTAS A PAGAR (DESPESA OPERACIONAL)
INSERT INTO public.contas_a_pagar (fornecedor_id, caixa_id, descricao, valor, data_vencimento, status, origem_pagamento)
VALUES (1, 1, 'Compra de Estoque Inicial', 150.00, CURRENT_DATE + INTERVAL '15 days', 1, 1);

-- 11. REFRESH TOKEN E LOG DE SISTEMA
INSERT INTO public.refresh_tokens (usuario_id, token, data_expiracao, revogado)
VALUES (1, 'ref_8f9a2b1c3d4e5f6g7h8i9j0k', CURRENT_TIMESTAMP + INTERVAL '7 days', FALSE);

INSERT INTO public.logs_sistema
	(usuario_id, tipo_log, metodo_http, rota_endpoint, status_code, tempo_execucao_ms, ip_origem, trace_id, mensagem_erro, payload_json)
VALUES
	(1, 'AUDITORIA', 'POST', '/api/v1/auth/login', 200, 25, '127.0.0.1', 'seed', NULL, '{"request":{"login":"admin"}}'::jsonb);

```

---

### Banco já existente

Para bancos existentes, execute `src/AgilPdv.Infrastructure/Database/scripts/04_venda_sequence.sql`, `05_sync_runtime_schema.sql`, `06_relatorios_vendas.sql`, `07_relatorios_vendas_analitico.sql`, `08_relatorios_financeiros.sql` e `09_configuracoes_empresa.sql` uma vez. O primeiro inicializa a sequência e o índice único das vendas; o segundo alinha refresh tokens, produtos e logs à aplicação; os relatórios adicionam índices; o último cria a configuração única da empresa.

### Configurações da empresa

Administradores podem editar os dados da empresa, identidade da aplicação e mensagem de rodapé em `Configurações da empresa`. A logo aceita PNG, JPEG ou WEBP de até 2 MB e é armazenada em `src/AgilPdv.Api/wwwroot/assets/empresa`; mantenha essa pasta em armazenamento persistente ao publicar a API. A migration `09_configuracoes_empresa.sql` deve ser executada em bancos existentes antes de abrir essa tela.

---

## 📄 Licença

Este projeto é distribuído sob a licença [MIT](https://www.google.com/search?q=./LICENSE).

```

```
