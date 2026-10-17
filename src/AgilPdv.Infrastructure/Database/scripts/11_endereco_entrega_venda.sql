-- Armazena o endereço de entrega usado naquela venda.
-- Campo opcional: preenchido significa entrega; NULL significa retirada.
ALTER TABLE vendas
    ADD COLUMN IF NOT EXISTS endereco_entrega TEXT;
