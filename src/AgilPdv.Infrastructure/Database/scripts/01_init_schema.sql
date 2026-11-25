



CREATE EXTENSION IF NOT EXISTS "pg_trgm";
CREATE EXTENSION IF NOT EXISTS "unaccent";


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
