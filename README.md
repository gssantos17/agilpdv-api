
---

```markdown
# 🛒 PDV & Gestão Comercial (MVP)

> **Sistema Integrado de Ponto de Venda, Controle de Estoque e Gestão Financeira/Fiado.**  
> Focado em alta performance operacional, auditoria transacional e integridade de caixa.

---

## 📌 Sobre o Projeto

Este projeto consiste em uma solução de **Ponto de Venda (PDV)** e **Gestão Comercial** projetada para micro e pequenos estabelecimentos. O sistema resolve gargalos operacionais comuns como controle rigoroso de gaveta de caixa, vendas parceladas/fiado com limite de crédito individual, movimentação de estoque atômica e controle de contas a pagar/receber.

### 🌟 Destaques de Arquitetura
* **Modelagem Consolidada:** Banco PostgreSQL relacional com 15 tabelas otimizadas para leitura e escrita rápidas.
* **Busca Ultra Rápida:** Uso da extensão `pg_trgm` com índices GIN para buscas instantâneas por leitores de código de barras (EAN) ou nome/apelido de clientes e produtos.
* **Mapeamento Leve por Constantes (`int2`):** Enumerações e status armazenados como inteiros de 2 bytes (`SMALLINT`) no banco, reduzindo drásticamente o tamanho dos índices e do disco.
* **Sessões e Auditoria:** Controle de acesso com suporte a JWT + Refresh Tokens revogáveis e logs descentralizados em formato `JSONB`.

---

## 🛠️ Tecnologias Utilizadas

* **Banco de Dados:** PostgreSQL 14+
* **Tipos de Dados Chave:** `bigserial`, `timestamptz`, `int2` (`SMALLINT`), `numeric(12,2)`, `jsonb`
* **Extensões DB:** `pg_trgm` (Trigram Matching para busca textual)
* **Autenticação:** JWT (JSON Web Token) com Refresh Tokens persistidos

---

## 📊 Estrutura do Banco de Dados (15 Tabelas)


```

┌─────────────────────────────────────────────────────────────────────────────┐
│                             MÓDULOS DO SISTEMA                              │
├─────────────────┬──────────────────┬─────────────────┬──────────────────────┤
│ 🔐 Autenticação │ 🛍️ Estoque & Cat.│ 💵 Frente Loja  │ 📊 Financeiro & Aud. │
├─────────────────┼──────────────────┼─────────────────┼──────────────────────┤
│ • usuarios      │ • produtos       │ • caixas        │ • contas_a_receber   │
│ • refresh_tokens│ • categorias     │ • movimentacoes_│ • contas_a_pagar     │
│                 │ • movimentacoes_ │   caixa         │ • logs_sistema       │
│                 │   estoque        │ • vendas        │                      │
│                 │ • clientes       │ • itens_venda   │                      │
│                 │ • fornecedores   │ • pagamentos_   │                      │
│                 │                  │   venda         │                      │
└─────────────────┴──────────────────┴─────────────────┴──────────────────────┘

```

---

## ⚙️ Regras de Negócio e Fórmulas Operacionais

### 1. Cálculo do Balanço da Gaveta (Dinheiro Físico)
No fechamento do caixa, o valor esperado de dinheiro físico na gaveta é apurado dinamicamente por:

$$\text{Dinheiro Esperado} = \text{Valor Abertura} + \text{Vendas em Dinheiro} + \text{Suprimentos} + \text{Rec. Fiado (Dinheiro)} - \text{Sangrias} - \text{Despesas Pagas no Caixa}$$

### 2. Validação do Limite de Crédito (Venda a Prazo / Fiado)
Para aprovar uma venda no método fiado (`codigo_forma_pagamento = '99'`), o sistema valida:

$$\text{Saldo Disponível} = \text{Limite Crédito} - \text{Saldo Devedor}$$

*Se o valor fracionado em fiado ultrapassar o **Saldo Disponível**, a transação é bloqueada.*

---

## 🚀 Principais Endpoints da API REST

| Módulo | Método | Endpoint | Descrição |
| :--- | :---: | :--- | :--- |
| **Auth** | `POST` | `/api/v1/auth/login` | Autenticação e geração do token JWT |
| | `POST` | `/api/v1/auth/refresh` | Renova token de acesso via refresh token |
| **Caixa** | `POST` | `/api/v1/caixas/abrir` | Abertura de turno de caixa com valor inicial |
| | `POST` | `/api/v1/caixas/movimentacao` | Registra sangria, suprimento ou recebimento |
| | `POST` | `/api/v1/caixas/fechar` | Encerra o caixa e grava conferência cega |
| **Produtos**| `POST` | `/api/v1/produtos` | Cadastro de produto e dados fiscais |
| | `POST` | `/api/v1/produtos/movimentar-estoque` | Lança entrada/ajuste com reajuste de preço |
| **Vendas** | `POST` | `/api/v1/vendas` | Processa venda atômica (itens, pagamento, estoque) |
| **Financeiro**| `POST` | `/api/v1/financeiro/contas-a-receber/quitar` | Abate ou quita dívida de fiado do cliente |
| | `POST` | `/api/v1/financeiro/contas-a-pagar` | Cadastra ou quita compromissos com fornecedores |

---

## 🏁 Como Rodar o Banco de Dados Localmente

### Pré-requisitos
* PostgreSQL 14+ instalado e rodando.
* Cliente SQL (DBeaver, pgAdmin, VS Code com PostgreSQL extension, ou `psql`).

### 1. Configurar o Banco de Dados
Crie a base de dados no PostgreSQL:

```sql
CREATE DATABASE pdv_db;

```

### 2. Executar o Script DDL (Criação de Tabelas e Índices)

Rode a DDL completa contida na documentação técnica do projeto para criar a estrutura das 15 tabelas e os índices `trgm`/`btree`:

```bash
psql -U postgres -d pdv_db -f docs/schema.sql

```

### 3. Executar o Script de Seeds (Carga Inicial para Testes)

Insira os dados iniciais obrigatórios (usuário admin, categorias, produtos e clientes de teste):

```bash
psql -U postgres -d pdv_db -f docs/seeds.sql

```

#### 🔑 Credenciais Padrão para Teste (Seed Initial):

* **Login:** `admin`
* **Senha:** `admin123` *(hash Bcrypt armazenado em `usuarios`)*

---

## 🔒 Matriz de Permissões (RBAC)

* **Administrador (`perfil = 1`):** Acesso total, incluindo relatórios, cadastro/inativação de usuários, edição de produtos, cancelamento de vendas e lançamentos financeiros.
* **Operador / Caixa (`perfil = 2`):** Acesso restrito às operações de frente de loja (abertura/fechamento de caixa, registro de vendas, consulta de produtos, recebimento de fiado e sangrias/suprimentos).

---

## 📄 Licença

Este projeto está sob a licença [MIT](https://www.google.com/search?q=./LICENSE) - sinta-se livre para usar, modificar e distribuir.

```

```
