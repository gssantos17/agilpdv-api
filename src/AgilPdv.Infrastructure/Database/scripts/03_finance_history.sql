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
