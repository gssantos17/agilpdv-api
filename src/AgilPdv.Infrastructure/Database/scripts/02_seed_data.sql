-- ============================================================================
-- AGILPDV - DML (CARGA DE DADOS DE TESTE E POPULAÇÃO)
-- ============================================================================

-- 1. Usuários (Senha do Admin e Operador: admin123)
INSERT INTO usuarios (nome, login, senha_hash, perfil, ativo) VALUES 
('Administrador', 'admin', '$2a$11$N.u3r0R9D71XhGvS8D1D1eKjXyP0N7S8D1D1eKjXyP0N7S8D1D1e', 1, TRUE),
('Caixa Turno Manha', 'operador1', '$2a$11$N.u3r0R9D71XhGvS8D1D1eKjXyP0N7S8D1D1eKjXyP0N7S8D1D1e', 2, TRUE)
ON CONFLICT (login) DO NOTHING;

-- 2. Categorias
INSERT INTO categorias (id, descricao) VALUES 
(1, 'Bebidas'),
(2, 'Mercearia'),
(3, 'Hortifruti'),
(4, 'Higiene e Limpeza')
ON CONFLICT (id) DO NOTHING;

-- 3. Produtos
INSERT INTO produtos (id, nome, codigo_barras, categoria_id, preco_custo, preco_venda, unidade_medida, estoque_atual, estoque_minimo) VALUES 
(1, 'Refrigerante Coca-Cola 2L', '7894900011517', 1, 6.50, 9.50, 'UN', 50.000, 10.000),
(2, 'Feijão Carioca 1kg', '7891000200202', 2, 4.80, 7.50, 'UN', 100.000, 20.000),
(3, 'Manteiga com Sal 200g', '7891000300301', 2, 8.90, 12.00, 'UN', 30.000, 5.000),
(4, 'Tomate Carmem (Kg)', NULL, 3, 4.00, 7.99, 'KG', 15.500, 5.000)
ON CONFLICT (id) DO NOTHING;

-- 4. Clientes
INSERT INTO clientes (id, nome, apelido, telefone, cpf_cnpj, limite_credito, saldo_devedor) VALUES 
(1, 'João da Silva', 'Seu João do Bar', '(79) 99888-1122', '123.456.789-00', 500.00, 45.00),
(2, 'Maria Oliveira', 'Dona Maria', '(79) 98765-4321', '987.654.321-11', 300.00, 0.00)
ON CONFLICT (id) DO NOTHING;

-- 5. Fornecedores
INSERT INTO fornecedores (id, nome_fantasia, razao_social, contato_vendedor, telefone, cnpj) VALUES
(1, 'Distribuidora Ambev', 'Ambev S.A.', 'Carlos (Rota)', '(79) 3000-4000', '07.526.557/0001-00')
ON CONFLICT (id) DO NOTHING;

-- 6. Caixa Aberto para testes de PDV
INSERT INTO caixas (id, usuario_id, data_abertura, valor_abertura, status) VALUES
(1, 2, CURRENT_TIMESTAMP - INTERVAL '2 hours', 100.00, 1)
ON CONFLICT (id) DO NOTHING;

-- Resincroniza as sequences do Postgres para que novos registros via API não colidam com os IDs manuais acima
SELECT setval('categorias_id_seq', (SELECT MAX(id) FROM categorias));
SELECT setval('produtos_id_seq', (SELECT MAX(id) FROM produtos));
SELECT setval('clientes_id_seq', (SELECT MAX(id) FROM clientes));
SELECT setval('fornecedores_id_seq', (SELECT MAX(id) FROM fornecedores));
SELECT setval('caixas_id_seq', (SELECT MAX(id) FROM caixas));
SELECT setval('usuarios_id_seq', (SELECT MAX(id) FROM usuarios));