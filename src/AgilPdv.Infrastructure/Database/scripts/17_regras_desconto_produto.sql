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
