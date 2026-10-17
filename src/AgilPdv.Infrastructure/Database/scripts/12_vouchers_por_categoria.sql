CREATE TABLE IF NOT EXISTS vouchers (
    id BIGSERIAL PRIMARY KEY,
    codigo VARCHAR(50) NOT NULL,
    categoria_id BIGINT NOT NULL REFERENCES categorias(id),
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
    categoria_id BIGINT NOT NULL REFERENCES categorias(id),
    categoria_descricao VARCHAR(100) NOT NULL,
    percentual_aplicado NUMERIC(5, 2) NOT NULL CHECK (percentual_aplicado > 0 AND percentual_aplicado <= 100),
    subtotal_elegivel NUMERIC(12, 2) NOT NULL CHECK (subtotal_elegivel > 0),
    valor_desconto NUMERIC(12, 2) NOT NULL CHECK (valor_desconto > 0),
    usuario_id BIGINT NOT NULL REFERENCES usuarios(id),
    utilizado_em TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_voucher_usos_voucher
    ON voucher_usos(voucher_id);
