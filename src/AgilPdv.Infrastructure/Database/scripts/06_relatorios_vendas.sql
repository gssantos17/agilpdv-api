-- Índice usado pelos relatórios de vendas filtrados por período.
CREATE INDEX IF NOT EXISTS idx_vendas_data_hora
    ON public.vendas (data_hora);
