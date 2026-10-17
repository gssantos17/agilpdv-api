BEGIN;

CREATE TEMP TABLE _limpeza_vendas
ON COMMIT DROP
AS
SELECT id, status
FROM vendas;

CREATE TEMP TABLE _limpeza_contas_receber
ON COMMIT DROP
AS
SELECT id, cliente_id, status, valor_total, valor_pago
FROM contas_a_receber;

CREATE TEMP TABLE _limpeza_contas_pagar
ON COMMIT DROP
AS
SELECT id
FROM contas_a_pagar;

DO $$
BEGIN
    RAISE NOTICE 'Vendas a remover: %',
        (SELECT COUNT(*) FROM _limpeza_vendas);
    RAISE NOTICE 'Contas a receber a remover: %',
        (SELECT COUNT(*) FROM _limpeza_contas_receber);
    RAISE NOTICE 'Contas a pagar a remover: %',
        (SELECT COUNT(*) FROM _limpeza_contas_pagar);
END
$$;

-- Repõe o estoque somente para vendas concluídas; vendas canceladas já o repuseram.
UPDATE produtos AS p
SET estoque_atual = p.estoque_atual + itens.quantidade
FROM (
    SELECT iv.produto_id, SUM(iv.quantidade) AS quantidade
    FROM itens_venda AS iv
    INNER JOIN _limpeza_vendas AS v ON v.id = iv.venda_id
    WHERE v.status = 1
    GROUP BY iv.produto_id
) AS itens
WHERE p.id = itens.produto_id;

-- Remove do saldo dos clientes apenas o valor ainda em aberto.
UPDATE clientes AS c
SET saldo_devedor = GREATEST(c.saldo_devedor - saldos.valor_em_aberto, 0)
FROM (
    SELECT
        cliente_id,
        SUM(GREATEST(valor_total - valor_pago, 0)) AS valor_em_aberto
    FROM _limpeza_contas_receber
    WHERE status <> 4
    GROUP BY cliente_id
) AS saldos
WHERE c.id = saldos.cliente_id;

-- O histórico financeiro é polimórfico e não possui chave estrangeira para as contas.
DELETE FROM movimentacoes_financeiras AS mf
WHERE (mf.tipo_conta = 1 AND mf.conta_id IN (
          SELECT id FROM _limpeza_contas_receber
      ))
   OR (mf.tipo_conta = 2 AND mf.conta_id IN (
          SELECT id FROM _limpeza_contas_pagar
      ));

DELETE FROM contas_a_pagar
WHERE id IN (SELECT id FROM _limpeza_contas_pagar);

DELETE FROM contas_a_receber
WHERE id IN (SELECT id FROM _limpeza_contas_receber);

-- Itens e pagamentos são removidos pela regra ON DELETE CASCADE.
DELETE FROM vendas
WHERE id IN (SELECT id FROM _limpeza_vendas);

COMMIT;
