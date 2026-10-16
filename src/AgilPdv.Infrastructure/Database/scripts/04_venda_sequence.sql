-- Execute uma vez em bancos existentes para inicializar a sequencia usada pelas vendas.
CREATE SEQUENCE IF NOT EXISTS vendas_numero_sequencial_seq;

SELECT setval(
    'vendas_numero_sequencial_seq',
    COALESCE(MAX(numero_sequencial), 1),
    COUNT(*) > 0
)
FROM vendas;

CREATE UNIQUE INDEX IF NOT EXISTS ux_vendas_numero_sequencial
    ON vendas(numero_sequencial);
