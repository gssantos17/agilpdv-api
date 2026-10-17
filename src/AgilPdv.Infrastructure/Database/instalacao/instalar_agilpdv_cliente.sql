-- Instalador consolidado para um banco PostgreSQL NOVO do cliente.
-- Execute somente com psql; não use em banco existente.
-- A senha é solicitada sem eco e convertida em BCrypt pelo pgcrypto.
\set ON_ERROR_STOP on
\prompt 'Nome do administrador: ' admin_nome
\prompt 'Login do administrador: ' admin_login
\prompt -s 'Senha do administrador (mínimo 12 caracteres): ' admin_senha

-- Valida os campos antes de iniciar a criação do schema.
CREATE TEMP TABLE _validar_instalacao (valido BOOLEAN NOT NULL CHECK (valido));
INSERT INTO _validar_instalacao (valido)
VALUES (btrim(:'admin_nome') <> '' AND btrim(:'admin_login') <> '' AND char_length(:'admin_senha') >= 12);
DROP TABLE _validar_instalacao;

BEGIN;

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ============================================================================
-- DDL/DML original: 01_init_schema.sql
-- ============================================================================




CREATE EXTENSION IF NOT EXISTS "pg_trgm";


CREATE TABLE configuracoes_empresa (

    id SMALLINT PRIMARY KEY CHECK (id = 1),

    nome_aplicacao VARCHAR(80) NOT NULL DEFAULT 'Ágil PDV',

    razao_social VARCHAR(150) NOT NULL DEFAULT '',

    nome_fantasia VARCHAR(150) NOT NULL DEFAULT '',

    cnpj VARCHAR(18) NOT NULL DEFAULT '',

    telefone VARCHAR(20) NOT NULL DEFAULT '',

    email VARCHAR(150) NOT NULL DEFAULT '',

    cep VARCHAR(9) NOT NULL DEFAULT '',

    logradouro VARCHAR(150) NOT NULL DEFAULT '',

    numero VARCHAR(20) NOT NULL DEFAULT '',

    complemento VARCHAR(100) NOT NULL DEFAULT '',

    bairro VARCHAR(100) NOT NULL DEFAULT '',

    cidade VARCHAR(100) NOT NULL DEFAULT '',

    uf VARCHAR(2) NOT NULL DEFAULT '',

    mensagem_rodape VARCHAR(160) NOT NULL DEFAULT 'Obrigado e volte sempre!',

    logo_url VARCHAR(500),

    atualizado_em TIMESTAMPTZ

);


INSERT INTO configuracoes_empresa (id)

VALUES (1)

ON CONFLICT (id) DO NOTHING;



CREATE TABLE usuarios (

    id BIGSERIAL PRIMARY KEY,

    nome VARCHAR(100) NOT NULL,

    login VARCHAR(50) UNIQUE NOT NULL,

    senha_hash VARCHAR(255) NOT NULL,

    perfil SMALLINT NOT NULL DEFAULT 2,
    ativo BOOLEAN NOT NULL DEFAULT TRUE,

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    atualizado_em TIMESTAMPTZ

);


CREATE TABLE refresh_tokens (

    id BIGSERIAL PRIMARY KEY,

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,

    token VARCHAR(500) NOT NULL,

    data_expiracao TIMESTAMPTZ NOT NULL,

    revogado BOOLEAN NOT NULL DEFAULT FALSE,

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE UNIQUE INDEX ix_refresh_tokens_token ON refresh_tokens(token);

CREATE INDEX idx_refresh_tokens_usuario ON refresh_tokens(usuario_id);


CREATE TABLE clientes (

    id BIGSERIAL PRIMARY KEY,

    nome VARCHAR(150) NOT NULL,

    apelido VARCHAR(100),

    telefone VARCHAR(20),

    cpf_cnpj VARCHAR(20),

    limite_credito NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    saldo_devedor NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE movimentacoes_saldo_cliente (

    id BIGSERIAL PRIMARY KEY,

    cliente_id BIGINT NOT NULL REFERENCES clientes(id),

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    tipo SMALLINT NOT NULL,
    valor NUMERIC(12, 2) NOT NULL,

    observacao TEXT,

    saldo_anterior NUMERIC(12, 2) NOT NULL,

    saldo_posterior NUMERIC(12, 2) NOT NULL,

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE fornecedores (

    id BIGSERIAL PRIMARY KEY,

    nome_fantasia VARCHAR(150) NOT NULL,

    razao_social VARCHAR(150),

    contato_vendedor VARCHAR(100),

    telefone VARCHAR(20),

    cnpj VARCHAR(20),

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);



CREATE TABLE categorias (

    id BIGSERIAL PRIMARY KEY,

    descricao VARCHAR(100) NOT NULL UNIQUE

);


CREATE TABLE vouchers (

    id BIGSERIAL PRIMARY KEY,

    codigo VARCHAR(50) NOT NULL,

    categoria_id BIGINT REFERENCES categorias(id),

    percentual NUMERIC(5, 2) NOT NULL CHECK (percentual > 0 AND percentual <= 100),

    ativo BOOLEAN NOT NULL DEFAULT TRUE,

    valido_de TIMESTAMPTZ,

    valido_ate TIMESTAMPTZ,

    limite_usos INTEGER CHECK (limite_usos IS NULL OR limite_usos > 0),
    formas_pagamento INTEGER[] NOT NULL DEFAULT '{}',

    criado_por_usuario_id BIGINT REFERENCES usuarios(id),

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    atualizado_em TIMESTAMPTZ,

    CHECK (valido_de IS NULL OR valido_ate IS NULL OR valido_de <= valido_ate)

);


CREATE UNIQUE INDEX ux_vouchers_codigo_normalizado

    ON vouchers (UPPER(BTRIM(codigo)));


CREATE TABLE produtos (

    id BIGSERIAL PRIMARY KEY,

    nome VARCHAR(150) NOT NULL,

    codigo_barras VARCHAR(50),

    categoria_id BIGINT NOT NULL REFERENCES categorias(id),

    preco_custo NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    preco_venda NUMERIC(12, 2) NOT NULL,

    unidade_medida VARCHAR(10) NOT NULL DEFAULT 'UN',

    estoque_atual NUMERIC(12, 3) NOT NULL DEFAULT 0.000,

    estoque_minimo NUMERIC(12, 3) NOT NULL DEFAULT 0.000,

    ncm VARCHAR(10),

    cest VARCHAR(10),

    cfop_padrao VARCHAR(10),

    origem VARCHAR(5),

    ativo BOOLEAN NOT NULL DEFAULT TRUE

);


CREATE TABLE movimentacoes_estoque (

    id BIGSERIAL PRIMARY KEY,

    produto_id BIGINT NOT NULL REFERENCES produtos(id),

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    tipo SMALLINT NOT NULL,
    quantidade NUMERIC(12, 3) NOT NULL,

    observacao TEXT,

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    novo_preco_custo NUMERIC(12, 2),

    novo_preco_venda NUMERIC(12, 2)

);



CREATE TABLE caixas (

    id BIGSERIAL PRIMARY KEY,

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    data_abertura TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    data_fechamento TIMESTAMPTZ,

    valor_abertura NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    valor_fechamento_calculado NUMERIC(12, 2),

    valor_fechamento_informado NUMERIC(12, 2),

    diferenca NUMERIC(12, 2),

    status SMALLINT NOT NULL DEFAULT 1
);


CREATE TABLE movimentacoes_caixa (

    id BIGSERIAL PRIMARY KEY,

    caixa_id BIGINT NOT NULL REFERENCES caixas(id),

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    cliente_id BIGINT REFERENCES clientes(id),

    tipo SMALLINT NOT NULL,
    valor NUMERIC(12, 2) NOT NULL,

    forma_pagamento VARCHAR(10) NOT NULL,

    observacao TEXT,

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE vendas (

    id BIGSERIAL PRIMARY KEY,

    numero_sequencial BIGINT NOT NULL,

    caixa_id BIGINT NOT NULL REFERENCES caixas(id),

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    cliente_id BIGINT REFERENCES clientes(id),

    endereco_entrega TEXT,

    subtotal NUMERIC(12, 2) NOT NULL,

    desconto NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    acrescimo NUMERIC(12, 2) NOT NULL DEFAULT 0.00 CHECK (acrescimo >= 0),

    total NUMERIC(12, 2) NOT NULL,

    status SMALLINT NOT NULL DEFAULT 1,
    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE voucher_usos (

    id BIGSERIAL PRIMARY KEY,

    voucher_id BIGINT NOT NULL REFERENCES vouchers(id),

    venda_id BIGINT NOT NULL UNIQUE REFERENCES vendas(id),

    codigo_aplicado VARCHAR(50) NOT NULL,

    categoria_id BIGINT REFERENCES categorias(id),

    categoria_descricao VARCHAR(100) NOT NULL,

    percentual_aplicado NUMERIC(5, 2) NOT NULL CHECK (percentual_aplicado > 0 AND percentual_aplicado <= 100),

    subtotal_elegivel NUMERIC(12, 2) NOT NULL CHECK (subtotal_elegivel > 0),

    valor_desconto NUMERIC(12, 2) NOT NULL CHECK (valor_desconto > 0),

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),

    utilizado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE INDEX idx_voucher_usos_voucher

    ON voucher_usos(voucher_id);


CREATE SEQUENCE vendas_numero_sequencial_seq;


CREATE UNIQUE INDEX ux_vendas_numero_sequencial

    ON vendas(numero_sequencial);


CREATE TABLE itens_venda (

    id BIGSERIAL PRIMARY KEY,

    venda_id BIGINT NOT NULL REFERENCES vendas(id) ON DELETE CASCADE,

    produto_id BIGINT NOT NULL REFERENCES produtos(id),

    quantidade NUMERIC(12, 3) NOT NULL,

    preco_unitario NUMERIC(12, 2) NOT NULL,

    subtotal_item NUMERIC(12, 2) NOT NULL

);


CREATE TABLE pagamentos_venda (

    id BIGSERIAL PRIMARY KEY,

    venda_id BIGINT NOT NULL REFERENCES vendas(id) ON DELETE CASCADE,

    codigo_forma_pagamento VARCHAR(10) NOT NULL,

    valor NUMERIC(12, 2) NOT NULL,

    valor_base NUMERIC(12, 2) NOT NULL DEFAULT 0,

    percentual_acrescimo NUMERIC(7, 4) NOT NULL DEFAULT 0,

    valor_acrescimo NUMERIC(12, 2) NOT NULL DEFAULT 0

);


CREATE TABLE regras_preco_pagamento (

    id BIGSERIAL PRIMARY KEY,

    forma_pagamento SMALLINT NOT NULL UNIQUE,

    percentual_acrescimo NUMERIC(7, 4) NOT NULL CHECK (percentual_acrescimo > 0 AND percentual_acrescimo <= 100),

    ativo BOOLEAN NOT NULL DEFAULT TRUE,

    criado_por_usuario_id BIGINT REFERENCES usuarios(id),

    criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,

    atualizado_em TIMESTAMP WITHOUT TIME ZONE

);



CREATE TABLE contas_a_receber (

    id BIGSERIAL PRIMARY KEY,

    cliente_id BIGINT NOT NULL REFERENCES clientes(id),

    venda_id BIGINT NOT NULL REFERENCES vendas(id),

    descricao VARCHAR(255) NOT NULL,

    valor_total NUMERIC(12, 2) NOT NULL,

    valor_pago NUMERIC(12, 2) NOT NULL DEFAULT 0.00,

    status SMALLINT NOT NULL DEFAULT 1,
    data_vencimento DATE NOT NULL,

    data_quitacao TIMESTAMPTZ,

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE contas_a_pagar (

    id BIGSERIAL PRIMARY KEY,

    fornecedor_id BIGINT REFERENCES fornecedores(id),

    caixa_id BIGINT REFERENCES caixas(id),

    descricao VARCHAR(255) NOT NULL,

    valor NUMERIC(12, 2) NOT NULL,

    data_vencimento DATE NOT NULL,

    data_pagamento TIMESTAMPTZ,

    status SMALLINT NOT NULL DEFAULT 1,
    origem_pagamento SMALLINT,
    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE TABLE movimentacoes_financeiras (

    id BIGSERIAL PRIMARY KEY,

    tipo_conta SMALLINT NOT NULL,
    conta_id BIGINT NOT NULL,

    tipo_evento SMALLINT NOT NULL,
    valor NUMERIC(12, 2) NOT NULL,

    observacao TEXT,

    usuario_id BIGINT REFERENCES usuarios(id),

    saldo_anterior NUMERIC(12, 2),

    saldo_posterior NUMERIC(12, 2),

    status_anterior SMALLINT,

    status_posterior SMALLINT,

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    metadata JSONB,

    CHECK (tipo_conta IN (1, 2)),

    CHECK (tipo_evento BETWEEN 1 AND 6)

);



CREATE TABLE logs_sistema (

    id BIGSERIAL PRIMARY KEY,

    usuario_id BIGINT REFERENCES usuarios(id),

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    tipo_log VARCHAR(20) NOT NULL,

    metodo_http VARCHAR(10) NOT NULL,

    rota_endpoint VARCHAR(255) NOT NULL,

    status_code INTEGER NOT NULL,

    tempo_execucao_ms BIGINT NOT NULL,

    ip_origem VARCHAR(45) NOT NULL,

    trace_id VARCHAR(100) NOT NULL,

    mensagem_erro TEXT,

    payload_json JSONB

);



CREATE INDEX idx_produtos_categoria ON produtos(categoria_id);

CREATE INDEX idx_produtos_codigo_barras ON produtos(codigo_barras) WHERE codigo_barras IS NOT NULL;

CREATE INDEX idx_produtos_nome ON produtos USING gin (nome gin_trgm_ops);

CREATE INDEX idx_vendas_data_hora ON vendas(data_hora);

CREATE INDEX idx_itens_venda_venda_id ON itens_venda(venda_id);

CREATE INDEX idx_pagamentos_venda_venda_id ON pagamentos_venda(venda_id);

CREATE INDEX idx_clientes_busca ON clientes USING gin ((nome || ' ' || COALESCE(apelido, '') || ' ' || COALESCE(telefone, '')) gin_trgm_ops);

CREATE INDEX idx_movimentacoes_saldo_cliente_cliente ON movimentacoes_saldo_cliente(cliente_id, data_hora DESC);

CREATE INDEX idx_movimentacoes_saldo_cliente_usuario ON movimentacoes_saldo_cliente(usuario_id, data_hora DESC);

CREATE INDEX idx_caixas_status ON caixas(status) WHERE status = 1;

CREATE INDEX idx_vendas_caixa ON vendas(caixa_id);

CREATE INDEX idx_contas_receber_cliente ON contas_a_receber(cliente_id, status);

CREATE INDEX idx_contas_receber_data_vencimento ON contas_a_receber(data_vencimento);

CREATE INDEX idx_contas_pagar_status ON contas_a_pagar(status, data_vencimento);

CREATE INDEX idx_contas_pagar_data_vencimento ON contas_a_pagar(data_vencimento);

CREATE INDEX idx_movimentacoes_financeiras_conta ON movimentacoes_financeiras(tipo_conta, conta_id, data_hora DESC);

CREATE INDEX idx_movimentacoes_financeiras_periodo ON movimentacoes_financeiras(tipo_conta, tipo_evento, data_hora DESC);

CREATE INDEX idx_movimentacoes_financeiras_usuario ON movimentacoes_financeiras(usuario_id, data_hora DESC);


-- ============================================================================
-- DDL/DML original: 03_finance_history.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS movimentacoes_financeiras (

    id BIGSERIAL PRIMARY KEY,

    tipo_conta SMALLINT NOT NULL,
    conta_id BIGINT NOT NULL,

    tipo_evento SMALLINT NOT NULL,
    valor NUMERIC(12, 2) NOT NULL,

    observacao TEXT,

    usuario_id BIGINT REFERENCES usuarios(id),

    saldo_anterior NUMERIC(12, 2),

    saldo_posterior NUMERIC(12, 2),

    status_anterior SMALLINT,

    status_posterior SMALLINT,

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    metadata JSONB,

    CHECK (tipo_conta IN (1, 2)),

    CHECK (tipo_evento BETWEEN 1 AND 6)

);


CREATE INDEX IF NOT EXISTS idx_movimentacoes_financeiras_conta

    ON movimentacoes_financeiras(tipo_conta, conta_id, data_hora DESC);


CREATE INDEX IF NOT EXISTS idx_movimentacoes_financeiras_usuario

    ON movimentacoes_financeiras(usuario_id, data_hora DESC);


-- ============================================================================
-- DDL/DML original: 04_venda_sequence.sql
-- ============================================================================

CREATE SEQUENCE IF NOT EXISTS vendas_numero_sequencial_seq;


SELECT setval(

    'vendas_numero_sequencial_seq',

    COALESCE(MAX(numero_sequencial), 1),

    COUNT(*) > 0

)

FROM vendas;


CREATE UNIQUE INDEX IF NOT EXISTS ux_vendas_numero_sequencial

    ON vendas(numero_sequencial);


-- ============================================================================
-- DDL/DML original: 05_sync_runtime_schema.sql
-- ============================================================================

ALTER TABLE usuarios

    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMPTZ;


ALTER TABLE movimentacoes_estoque

    ADD COLUMN IF NOT EXISTS novo_preco_custo NUMERIC(12, 2),

    ADD COLUMN IF NOT EXISTS novo_preco_venda NUMERIC(12, 2);


ALTER TABLE contas_a_receber

    ADD COLUMN IF NOT EXISTS descricao VARCHAR(255) NOT NULL DEFAULT '';


ALTER TABLE produtos

    ADD COLUMN IF NOT EXISTS ativo BOOLEAN NOT NULL DEFAULT TRUE;


CREATE TABLE IF NOT EXISTS refresh_tokens (

    id BIGSERIAL PRIMARY KEY,

    usuario_id BIGINT NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE,

    token VARCHAR(500) NOT NULL,

    data_expiracao TIMESTAMPTZ NOT NULL,

    revogado BOOLEAN NOT NULL DEFAULT FALSE,

    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP

);


CREATE UNIQUE INDEX IF NOT EXISTS ix_refresh_tokens_token

    ON refresh_tokens(token);


CREATE INDEX IF NOT EXISTS idx_refresh_tokens_usuario

    ON refresh_tokens(usuario_id);


CREATE TABLE IF NOT EXISTS logs_sistema (

    id BIGSERIAL PRIMARY KEY,

    usuario_id BIGINT REFERENCES usuarios(id),

    data_hora TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    tipo_log VARCHAR(20) NOT NULL DEFAULT 'AUDITORIA',

    metodo_http VARCHAR(10) NOT NULL DEFAULT 'UNKNOWN',

    rota_endpoint VARCHAR(255) NOT NULL,

    status_code INTEGER NOT NULL DEFAULT 0,

    tempo_execucao_ms BIGINT NOT NULL DEFAULT 0,

    ip_origem VARCHAR(45) NOT NULL DEFAULT '',

    trace_id VARCHAR(100) NOT NULL DEFAULT '',

    mensagem_erro TEXT,

    payload_json JSONB

);


ALTER TABLE logs_sistema

    ADD COLUMN IF NOT EXISTS tipo_log VARCHAR(20) NOT NULL DEFAULT 'AUDITORIA',

    ADD COLUMN IF NOT EXISTS metodo_http VARCHAR(10) NOT NULL DEFAULT 'UNKNOWN',

    ADD COLUMN IF NOT EXISTS status_code INTEGER NOT NULL DEFAULT 0,

    ADD COLUMN IF NOT EXISTS tempo_execucao_ms BIGINT NOT NULL DEFAULT 0,

    ADD COLUMN IF NOT EXISTS ip_origem VARCHAR(45) NOT NULL DEFAULT '',

    ADD COLUMN IF NOT EXISTS trace_id VARCHAR(100) NOT NULL DEFAULT '',

    ADD COLUMN IF NOT EXISTS mensagem_erro TEXT;


-- ============================================================================
-- DDL/DML original: 06_relatorios_vendas.sql
-- ============================================================================

CREATE INDEX IF NOT EXISTS idx_vendas_data_hora

    ON public.vendas (data_hora);


-- ============================================================================
-- DDL/DML original: 07_relatorios_vendas_analitico.sql
-- ============================================================================

CREATE INDEX IF NOT EXISTS idx_itens_venda_venda_id

    ON public.itens_venda (venda_id);


CREATE INDEX IF NOT EXISTS idx_pagamentos_venda_venda_id

    ON public.pagamentos_venda (venda_id);


-- ============================================================================
-- DDL/DML original: 08_relatorios_financeiros.sql
-- ============================================================================

CREATE INDEX IF NOT EXISTS idx_contas_receber_data_vencimento

    ON public.contas_a_receber (data_vencimento);


CREATE INDEX IF NOT EXISTS idx_contas_pagar_data_vencimento

    ON public.contas_a_pagar (data_vencimento);


CREATE INDEX IF NOT EXISTS idx_movimentacoes_financeiras_periodo

    ON public.movimentacoes_financeiras (tipo_conta, tipo_evento, data_hora DESC);


-- ============================================================================
-- DDL/DML original: 09_configuracoes_empresa.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS configuracoes_empresa (

    id SMALLINT PRIMARY KEY CHECK (id = 1),

    nome_aplicacao VARCHAR(80) NOT NULL DEFAULT 'Ágil PDV',

    razao_social VARCHAR(150) NOT NULL DEFAULT '',

    nome_fantasia VARCHAR(150) NOT NULL DEFAULT '',

    cnpj VARCHAR(18) NOT NULL DEFAULT '',

    telefone VARCHAR(20) NOT NULL DEFAULT '',

    email VARCHAR(150) NOT NULL DEFAULT '',

    cep VARCHAR(9) NOT NULL DEFAULT '',

    logradouro VARCHAR(150) NOT NULL DEFAULT '',

    numero VARCHAR(20) NOT NULL DEFAULT '',

    complemento VARCHAR(100) NOT NULL DEFAULT '',

    bairro VARCHAR(100) NOT NULL DEFAULT '',

    cidade VARCHAR(100) NOT NULL DEFAULT '',

    uf VARCHAR(2) NOT NULL DEFAULT '',

    mensagem_rodape VARCHAR(160) NOT NULL DEFAULT 'Obrigado e volte sempre!',

    logo_url VARCHAR(500),

    atualizado_em TIMESTAMPTZ

);


INSERT INTO configuracoes_empresa (id)

VALUES (1)

ON CONFLICT (id) DO NOTHING;


-- ============================================================================
-- DDL/DML original: 11_endereco_entrega_venda.sql
-- ============================================================================
-- Armazena o endereço de entrega usado naquela venda.
-- Campo opcional: preenchido significa entrega; NULL significa retirada.
ALTER TABLE vendas
    ADD COLUMN IF NOT EXISTS endereco_entrega TEXT;


-- ============================================================================
-- DDL/DML original: 12_vouchers_por_categoria.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS vouchers (
    id BIGSERIAL PRIMARY KEY,
    codigo VARCHAR(50) NOT NULL,
    categoria_id BIGINT REFERENCES categorias(id),
    percentual NUMERIC(5, 2) NOT NULL CHECK (percentual > 0 AND percentual <= 100),
    ativo BOOLEAN NOT NULL DEFAULT TRUE,
    valido_de TIMESTAMPTZ,
    valido_ate TIMESTAMPTZ,
    limite_usos INTEGER CHECK (limite_usos IS NULL OR limite_usos > 0),
    formas_pagamento INTEGER[] NOT NULL DEFAULT '{}',
    criado_por_usuario_id BIGINT REFERENCES usuarios(id),
    criado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em TIMESTAMPTZ,
    CHECK (valido_de IS NULL OR valido_ate IS NULL OR valido_de <= valido_ate)
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_vouchers_codigo_normalizado
    ON vouchers (UPPER(BTRIM(codigo)));

CREATE TABLE IF NOT EXISTS voucher_usos (
    id BIGSERIAL PRIMARY KEY,
    voucher_id BIGINT NOT NULL REFERENCES vouchers(id),
    venda_id BIGINT NOT NULL UNIQUE REFERENCES vendas(id),
    codigo_aplicado VARCHAR(50) NOT NULL,
    categoria_id BIGINT REFERENCES categorias(id),
    categoria_descricao VARCHAR(100) NOT NULL,
    percentual_aplicado NUMERIC(5, 2) NOT NULL CHECK (percentual_aplicado > 0 AND percentual_aplicado <= 100),
    subtotal_elegivel NUMERIC(12, 2) NOT NULL CHECK (subtotal_elegivel > 0),
    valor_desconto NUMERIC(12, 2) NOT NULL CHECK (valor_desconto > 0),
    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),
    utilizado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_voucher_usos_voucher
    ON voucher_usos(voucher_id);


-- ============================================================================
-- DDL/DML original: 13_voucher_formas_pagamento.sql
-- ============================================================================
ALTER TABLE vouchers
    ADD COLUMN IF NOT EXISTS formas_pagamento INTEGER[] NOT NULL DEFAULT '{}';


-- ============================================================================
-- DDL/DML original: 14_vouchers_todas_categorias.sql
-- ============================================================================
-- Categoria nula representa voucher válido para todas as categorias.
ALTER TABLE vouchers
    ALTER COLUMN categoria_id DROP NOT NULL;

-- O histórico mantém categoria_id nula e registra a descrição "Todas as categorias".
ALTER TABLE voucher_usos
    ALTER COLUMN categoria_id DROP NOT NULL;


-- ============================================================================
-- DDL/DML original: 15_regras_preco_forma_pagamento.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS regras_preco_pagamento (
    id BIGSERIAL PRIMARY KEY,
    forma_pagamento SMALLINT NOT NULL UNIQUE,
    percentual_acrescimo NUMERIC(7,4) NOT NULL CHECK (percentual_acrescimo > 0 AND percentual_acrescimo <= 100),
    ativo BOOLEAN NOT NULL DEFAULT TRUE,
    criado_por_usuario_id BIGINT REFERENCES usuarios(id),
    criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL
);

ALTER TABLE vendas
    ADD COLUMN IF NOT EXISTS acrescimo NUMERIC(12,2) NOT NULL DEFAULT 0
        CHECK (acrescimo >= 0);

ALTER TABLE pagamentos_venda
    ADD COLUMN IF NOT EXISTS valor_base NUMERIC(12,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS percentual_acrescimo NUMERIC(7,4) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS valor_acrescimo NUMERIC(12,2) NOT NULL DEFAULT 0;

UPDATE pagamentos_venda
SET valor_base = valor
WHERE valor_base = 0 AND valor > 0;


-- ============================================================================
-- DDL/DML original: 16_configuracoes_regras_negocio.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS configuracoes_regras_negocio (
    id INTEGER PRIMARY KEY CHECK (id = 1),
    dias_vencimento_crediario INTEGER NOT NULL DEFAULT 30 CHECK (dias_vencimento_crediario BETWEEN 1 AND 365),
    bloquear_crediario_com_atraso BOOLEAN NOT NULL DEFAULT FALSE,
    dias_aviso_vencimento INTEGER NOT NULL DEFAULT 3 CHECK (dias_aviso_vencimento BETWEEN 0 AND 90),
    alertar_estoque_minimo BOOLEAN NOT NULL DEFAULT TRUE,
    taxa_entrega_padrao NUMERIC(12,2) NOT NULL DEFAULT 0 CHECK (taxa_entrega_padrao >= 0),
    percentual_maximo_voucher NUMERIC(5,2) NOT NULL DEFAULT 100 CHECK (percentual_maximo_voucher > 0 AND percentual_maximo_voucher <= 100),
    atualizado_em TIMESTAMP NULL
);

INSERT INTO configuracoes_regras_negocio (id) VALUES (1)
ON CONFLICT (id) DO NOTHING;


-- ============================================================================
-- DDL/DML original: 17_regras_desconto_produto.sql
-- ============================================================================
CREATE TABLE IF NOT EXISTS regras_desconto_produto (
    id BIGSERIAL PRIMARY KEY,
    nome VARCHAR(100) NOT NULL,
    percentual_desconto NUMERIC(7,4) NOT NULL CHECK (percentual_desconto > 0 AND percentual_desconto < 100),
    ativo BOOLEAN NOT NULL DEFAULT TRUE,
    criado_por_usuario_id BIGINT NOT NULL REFERENCES usuarios(id),
    criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL
);

-- CREATE TABLE IF NOT EXISTS não acrescenta colunas em tabelas preexistentes.
-- Mantém a migração segura para instalações que tenham criado a tabela antes.
ALTER TABLE regras_desconto_produto
    ADD COLUMN IF NOT EXISTS criado_por_usuario_id BIGINT NULL REFERENCES usuarios(id),
    ADD COLUMN IF NOT EXISTS criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL;

CREATE TABLE IF NOT EXISTS regras_desconto_produto_itens (
    regra_id BIGINT NOT NULL REFERENCES regras_desconto_produto(id) ON DELETE CASCADE,
    produto_id BIGINT NOT NULL REFERENCES produtos(id),
    PRIMARY KEY (regra_id, produto_id)
);

CREATE INDEX IF NOT EXISTS ix_regras_desconto_produto_itens_produto
    ON regras_desconto_produto_itens (produto_id);

ALTER TABLE itens_venda
    ADD COLUMN IF NOT EXISTS preco_unitario_original NUMERIC(12,2) NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS percentual_desconto_promocional NUMERIC(7,4) NULL;

UPDATE itens_venda
SET preco_unitario_original = preco_unitario
WHERE preco_unitario_original = 0 AND preco_unitario > 0;


-- ============================================================================
-- DDL/DML original: 18_corrigir_regra_desconto_produto.sql
-- ============================================================================
-- Corrige instalações onde a tabela foi criada anteriormente sem a coluna
-- usada para registrar qual administrador cadastrou a promoção.
ALTER TABLE regras_desconto_produto
    ADD COLUMN IF NOT EXISTS criado_por_usuario_id BIGINT NULL REFERENCES usuarios(id);

ALTER TABLE regras_desconto_produto
    ADD COLUMN IF NOT EXISTS criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL;


-- ============================================================================
-- DDL/DML original: 19_corrigir_regra_preco_pagamento.sql
-- ============================================================================
-- CREATE TABLE IF NOT EXISTS não completa tabelas criadas por versões antigas.
-- Acrescenta as colunas de auditoria esperadas pelo repository.
ALTER TABLE regras_preco_pagamento
    ADD COLUMN IF NOT EXISTS criado_por_usuario_id BIGINT NULL REFERENCES usuarios(id),
    ADD COLUMN IF NOT EXISTS criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL;

-- Dados essenciais da instalação: categorias genéricas, sem produtos de demonstração.
INSERT INTO categorias (descricao) VALUES
    ('Bebidas'),
    ('Mercearia'),
    ('Hortifruti'),
    ('Higiene e Limpeza'),
    ('Laticínios e Frios'),
    ('Carnes e Congelados'),
    ('Padaria e Confeitaria'),
    ('Bebidas Alcoólicas'),
    ('Doces e Biscoitos'),
    ('Utilidades Domésticas')
ON CONFLICT (descricao) DO NOTHING;

-- BCrypt compatível com BCrypt.Net-Next usado pela API. Perfil 1 = Administrador.
INSERT INTO usuarios (nome, login, senha_hash, perfil, ativo)
VALUES (btrim(:'admin_nome'), btrim(:'admin_login'), crypt(:'admin_senha', gen_salt('bf', 12)), 1, TRUE);

COMMIT;

-- Resumo sem expor hash ou senha. O instalador não cria produtos.
SELECT (SELECT COUNT(*) FROM usuarios WHERE perfil = 1 AND ativo) AS administradores_ativos,
       (SELECT COUNT(*) FROM categorias) AS categorias,
       (SELECT COUNT(*) FROM produtos) AS produtos;