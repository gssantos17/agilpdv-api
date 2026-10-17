-- Categoria nula representa voucher válido para todas as categorias.
ALTER TABLE vouchers
    ALTER COLUMN categoria_id DROP NOT NULL;

-- O histórico mantém categoria_id nula e registra a descrição "Todas as categorias".
ALTER TABLE voucher_usos
    ALTER COLUMN categoria_id DROP NOT NULL;
