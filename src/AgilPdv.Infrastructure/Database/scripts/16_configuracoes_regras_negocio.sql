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
