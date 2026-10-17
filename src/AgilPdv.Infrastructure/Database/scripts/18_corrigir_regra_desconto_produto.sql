-- Corrige instalações onde a tabela foi criada anteriormente sem a coluna
-- usada para registrar qual administrador cadastrou a promoção.
ALTER TABLE regras_desconto_produto
    ADD COLUMN IF NOT EXISTS criado_por_usuario_id BIGINT NULL REFERENCES usuarios(id);

ALTER TABLE regras_desconto_produto
    ADD COLUMN IF NOT EXISTS criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL;
