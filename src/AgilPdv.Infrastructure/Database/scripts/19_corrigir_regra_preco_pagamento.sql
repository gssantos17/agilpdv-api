-- CREATE TABLE IF NOT EXISTS não completa tabelas criadas por versões antigas.
-- Acrescenta as colunas de auditoria esperadas pelo repository.
ALTER TABLE regras_preco_pagamento
    ADD COLUMN IF NOT EXISTS criado_por_usuario_id BIGINT NULL REFERENCES usuarios(id),
    ADD COLUMN IF NOT EXISTS criado_em TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS atualizado_em TIMESTAMP WITHOUT TIME ZONE NULL;
