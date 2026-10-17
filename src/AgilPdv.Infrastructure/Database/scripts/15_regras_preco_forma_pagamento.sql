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
