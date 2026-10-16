-- Alinha bancos existentes ao schema utilizado pela API.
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
