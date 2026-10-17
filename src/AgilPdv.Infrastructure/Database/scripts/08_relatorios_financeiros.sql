-- Índices para filtrar vencimentos e movimentações financeiras por período.
CREATE INDEX IF NOT EXISTS idx_contas_receber_data_vencimento
    ON public.contas_a_receber (data_vencimento);

CREATE INDEX IF NOT EXISTS idx_contas_pagar_data_vencimento
    ON public.contas_a_pagar (data_vencimento);

CREATE INDEX IF NOT EXISTS idx_movimentacoes_financeiras_periodo
    ON public.movimentacoes_financeiras (tipo_conta, tipo_evento, data_hora DESC);
