-- Índices para consultar pagamentos e itens das vendas analíticas.
CREATE INDEX IF NOT EXISTS idx_itens_venda_venda_id
    ON public.itens_venda (venda_id);

CREATE INDEX IF NOT EXISTS idx_pagamentos_venda_venda_id
    ON public.pagamentos_venda (venda_id);
