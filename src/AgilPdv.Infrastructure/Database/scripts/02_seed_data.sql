-- ============================================================================
-- AGILPDV - DML
-- CARGA DE DADOS PARA TESTE / HOMOLOGAÇÃO
-- ============================================================================
-- Objetivo:
--   - Popular ambiente de testes com dados próximos de um pequeno mercado
--   - 100 produtos
--   - 10 categorias
--   - clientes, fornecedores e caixa
--   - permitir repetição do seed sem quebrar os dados
-- ============================================================================


-- ============================================================================
-- 1. USUÁRIOS
-- ============================================================================
-- ATENÇÃO:
-- O hash abaixo deve ser substituído pelo hash BCrypt real utilizado
-- pela aplicação para a senha "admin123".
--
-- Mantive o valor que você já utiliza para não alterar sua autenticação.
-- ============================================================================

INSERT INTO usuarios
(
    nome,
    login,
    senha_hash,
    perfil,
    ativo
)
VALUES
    (
        'Administrador',
        'admin',
        '$2a$11$N.u3r0R9D71XhGvS8D1D1eKjXyP0N7S8D1D1eKjXyP0N7S8D1D1e',
        1,
        TRUE
    ),
    (
        'Caixa Turno Manhã',
        'operador1',
        '$2a$11$N.u3r0R9D71XhGvS8D1D1eKjXyP0N7S8D1D1eKjXyP0N7S8D1D1e',
        2,
        TRUE
    )
    ON CONFLICT (login) DO NOTHING;


-- ============================================================================
-- 2. CATEGORIAS
-- ============================================================================

INSERT INTO categorias
(
    id,
    descricao
)
VALUES
    (1,  'Bebidas'),
    (2,  'Mercearia'),
    (3,  'Hortifruti'),
    (4,  'Higiene e Limpeza'),
    (5,  'Laticínios e Frios'),
    (6,  'Carnes e Congelados'),
    (7,  'Padaria e Confeitaria'),
    (8,  'Bebidas Alcoólicas'),
    (9,  'Doces e Biscoitos'),
    (10, 'Utilidades Domésticas')
    ON CONFLICT (id) DO UPDATE
                            SET descricao = EXCLUDED.descricao;


-- ============================================================================
-- 3. PRODUTOS
-- ============================================================================
-- 100 produtos no total.
--
-- Os produtos 1-4 já existiam. Eles são atualizados para os valores abaixo.
-- Os produtos 5-100 são adicionados.
--
-- Produtos KG possuem estoque decimal.
-- Produtos UN possuem estoque inteiro, embora a coluna aceite decimal.
-- ============================================================================


-- ----------------------------------------------------------------------------
-- PRODUTOS EXISTENTES - ATUALIZAÇÃO
-- ----------------------------------------------------------------------------

UPDATE produtos
SET
    nome = 'Refrigerante Coca-Cola 2L',
    codigo_barras = '7894900011517',
    categoria_id = 1,
    preco_custo = 7.20,
    preco_venda = 10.49,
    unidade_medida = 'UN',
    estoque_atual = 48.000,
    estoque_minimo = 10.000
WHERE id = 1;

UPDATE produtos
SET
    nome = 'Feijão Carioca Tipo 1 1kg',
    codigo_barras = '7891000200202',
    categoria_id = 2,
    preco_custo = 5.20,
    preco_venda = 8.10,
    unidade_medida = 'UN',
    estoque_atual = 74.000,
    estoque_minimo = 25.000
WHERE id = 2;

UPDATE produtos
SET
    nome = 'Manteiga com Sal 200g',
    codigo_barras = '7891000300301',
    categoria_id = 5,
    preco_custo = 8.90,
    preco_venda = 12.00,
    unidade_medida = 'UN',
    estoque_atual = 21.000,
    estoque_minimo = 5.000
WHERE id = 3;

UPDATE produtos
SET
    nome = 'Tomate Carmem',
    codigo_barras = NULL,
    categoria_id = 3,
    preco_custo = 4.20,
    preco_venda = 7.99,
    unidade_medida = 'KG',
    estoque_atual = 12.500,
    estoque_minimo = 5.000
WHERE id = 4;


-- ----------------------------------------------------------------------------
-- NOVOS PRODUTOS
-- ----------------------------------------------------------------------------

INSERT INTO produtos
(
    id,
    nome,
    codigo_barras,
    categoria_id,
    preco_custo,
    preco_venda,
    unidade_medida,
    estoque_atual,
    estoque_minimo
)
VALUES

-- ============================================================================
-- 1 - BEBIDAS
-- ============================================================================

(5,  'Refrigerante Coca-Cola 350ml',
 '7894900010015', 1, 2.65, 4.49, 'UN', 72.000, 15.000),

(6,  'Refrigerante Guaraná Antarctica 2L',
 '7891991010831', 1, 6.10, 8.99, 'UN', 36.000, 10.000),

(7,  'Refrigerante Guaraná Antarctica 350ml',
 '7891991010824', 1, 2.35, 3.99, 'UN', 60.000, 15.000),

(8,  'Refrigerante Pepsi 2L',
 '7892840810004', 1, 5.90, 8.49, 'UN', 42.000, 10.000),

(9,  'Refrigerante Fanta Laranja 2L',
 '7894900031515', 1, 5.80, 8.49, 'UN', 35.000, 10.000),

(10, 'Água Mineral 500ml',
 '7896005800018', 1, 0.75, 1.99, 'UN', 120.000, 30.000),

(11, 'Água Mineral 1,5L',
 '7896005800025', 1, 1.20, 2.99, 'UN', 80.000, 20.000),

(12, 'Suco de Laranja 1L',
 '7896000599990', 1, 5.40, 7.99, 'UN', 25.000, 8.000),

(13, 'Energético 250ml',
 '9002490100070', 1, 5.90, 9.99, 'UN', 30.000, 8.000),

(14, 'Água de Coco 1L',
 '7896005800032', 1, 6.20, 8.99, 'UN', 18.000, 5.000),


-- ============================================================================
-- 2 - MERCEARIA
-- ============================================================================

(15, 'Café Pilão Tradicional 500g',
 '7896089010127', 2, 15.80, 21.90, 'UN', 28.000, 8.000),

(16, 'Café Santa Clara 500g',
 '7896006800120', 2, 14.90, 20.90, 'UN', 32.000, 8.000),

(17, 'Açúcar Cristal 1kg',
 '7896005200013', 2, 3.40, 4.99, 'UN', 55.000, 15.000),

(18, 'Arroz Branco Tipo 1 5kg',
 '7896006710015', 2, 21.50, 29.90, 'UN', 40.000, 10.000),

(19, 'Feijão Preto Tipo 1 1kg',
 '7896004400113', 2, 5.60, 8.49, 'UN', 35.000, 10.000),

(20, 'Macarrão Espaguete 500g',
 '7896004400229', 2, 2.80, 4.49, 'UN', 60.000, 15.000),

(21, 'Molho de Tomate 300g',
 '7896036090012', 2, 1.75, 2.99, 'UN', 48.000, 12.000),

(22, 'Óleo de Soja 900ml',
 '7891107100011', 2, 5.20, 7.49, 'UN', 45.000, 12.000),

(23, 'Farinha de Trigo 1kg',
 '7896002300018', 2, 4.10, 6.49, 'UN', 30.000, 8.000),

(24, 'Sal Refinado 1kg',
 '7896004400335', 2, 1.60, 2.49, 'UN', 40.000, 10.000),

(25, 'Milho Verde Lata 170g',
 '7896036090159', 2, 2.50, 3.99, 'UN', 36.000, 10.000),

(26, 'Ervilha Lata 170g',
 '7896036090166', 2, 2.30, 3.79, 'UN', 30.000, 8.000),

(27, 'Sardinha em Óleo 125g',
 '7891167010018', 2, 4.80, 7.49, 'UN', 24.000, 6.000),

(28, 'Atum Ralado 170g',
 '7891167010025', 2, 7.90, 11.90, 'UN', 18.000, 5.000),

(29, 'Maionese 500g',
 '7896004400441', 2, 5.90, 8.49, 'UN', 27.000, 6.000),

(30, 'Ketchup 400g',
 '7896004400458', 2, 4.20, 6.49, 'UN', 24.000, 6.000),

(31, 'Vinagre de Álcool 750ml',
 '7896004400465', 2, 2.30, 3.79, 'UN', 35.000, 8.000),

(32, 'Tempero Completo 300g',
 '7896004400472', 2, 3.10, 4.99, 'UN', 20.000, 5.000),


-- ============================================================================
-- 3 - HORTIFRUTI
-- ============================================================================

(33, 'Banana Prata',
 NULL, 3, 3.20, 5.99, 'KG', 18.500, 6.000),

(34, 'Maçã Fuji',
 NULL, 3, 5.50, 8.99, 'KG', 14.200, 5.000),

(35, 'Laranja Pera',
 NULL, 3, 2.80, 4.99, 'KG', 22.000, 7.000),

(36, 'Batata Inglesa',
 NULL, 3, 3.60, 6.49, 'KG', 25.500, 8.000),

(37, 'Cebola Branca',
 NULL, 3, 3.80, 6.99, 'KG', 18.000, 6.000),

(38, 'Cenoura',
 NULL, 3, 3.20, 5.49, 'KG', 15.500, 5.000),

(39, 'Alface Crespa',
 NULL, 3, 1.40, 2.99, 'UN', 30.000, 8.000),

(40, 'Pimentão Verde',
 NULL, 3, 5.00, 8.99, 'KG', 7.500, 3.000),

(41, 'Limão Tahiti',
 NULL, 3, 3.50, 6.49, 'KG', 10.500, 4.000),

(42, 'Mandioca',
 NULL, 3, 2.90, 5.49, 'KG', 12.000, 4.000),

(43, 'Melancia',
 NULL, 3, 2.20, 3.99, 'KG', 35.000, 10.000),

(44, 'Mamão Formosa',
 NULL, 3, 3.40, 5.99, 'KG', 9.500, 4.000),


-- ============================================================================
-- 4 - HIGIENE E LIMPEZA
-- ============================================================================

(45, 'Sabão em Pó Omo 1kg',
 '7891035900014', 4, 12.00, 18.90, 'UN', 16.000, 5.000),

(46, 'Sabão em Pó Brilhante 1kg',
 '7891150050011', 4, 10.90, 16.90, 'UN', 22.000, 5.000),

(47, 'Detergente Líquido 500ml',
 '7891022630018', 4, 1.60, 2.49, 'UN', 70.000, 20.000),

(48, 'Água Sanitária 1L',
 '7896098900016', 4, 2.30, 3.99, 'UN', 45.000, 10.000),

(49, 'Desinfetante 500ml',
 '7896098900023', 4, 3.20, 5.49, 'UN', 40.000, 10.000),

(50, 'Amaciante 2L',
 '7896098900030', 4, 7.90, 11.99, 'UN', 25.000, 6.000),

(51, 'Limpador Multiuso 500ml',
 '7896098900047', 4, 3.50, 5.99, 'UN', 35.000, 8.000),

(52, 'Esponja de Aço 8 Unidades',
 '7896098900054', 4, 2.10, 3.49, 'UN', 50.000, 12.000),

(53, 'Esponja Multiuso 4 Unidades',
 '7896098900061', 4, 2.40, 3.99, 'UN', 45.000, 10.000),

(54, 'Papel Higiênico 12 Rolos',
 '7896098900078', 4, 13.50, 19.90, 'UN', 30.000, 8.000),

(55, 'Sabonete 90g',
 '7898422740010', 4, 2.90, 4.99, 'UN', 50.000, 12.000),

(56, 'Shampoo 350ml',
 '7898422740027', 4, 8.90, 13.90, 'UN', 25.000, 6.000),

(57, 'Creme Dental 90g',
 '7898422740034', 4, 3.80, 6.49, 'UN', 40.000, 10.000),

(58, 'Papel Toalha 2 Rolos',
 '7896098900085', 4, 5.90, 8.99, 'UN', 25.000, 6.000),

(59, 'Desodorante Aerosol 150ml',
 '7898422740041', 4, 8.50, 12.90, 'UN', 30.000, 8.000),


-- ============================================================================
-- 5 - LATICÍNIOS E FRIOS
-- ============================================================================

(60, 'Margarina 500g',
 NULL, 5, 4.90, 7.49, 'UN', 35.000, 8.000),

(61, 'Leite Integral 1L',
 NULL, 5, 4.20, 5.99, 'UN', 60.000, 15.000),

(62, 'Leite Desnatado 1L',
 NULL, 5, 4.50, 6.49, 'UN', 35.000, 10.000),

(63, 'Leite Condensado 395g',
 NULL, 5, 5.20, 7.49, 'UN', 25.000, 6.000),

(64, 'Creme de Leite 200g',
 NULL, 5, 2.90, 4.49, 'UN', 40.000, 10.000),

(65, 'Queijo Mussarela',
 NULL, 5, 32.90, 44.90, 'KG', 8.500, 3.000),

(66, 'Presunto Cozido',
 NULL, 5, 23.90, 32.90, 'KG', 7.200, 2.000),

(67, 'Iogurte Natural 170g',
 NULL, 5, 2.30, 3.49, 'UN', 30.000, 8.000),

(68, 'Requeijão Cremoso 200g',
 NULL, 5, 6.50, 9.49, 'UN', 20.000, 5.000),

(69, 'Queijo Coalho',
 NULL, 5, 29.90, 42.90, 'KG', 5.500, 2.000),

(70, 'Iogurte de Morango 170g',
 NULL, 5, 2.40, 3.79, 'UN', 32.000, 8.000),


-- ============================================================================
-- 6 - CARNES E CONGELADOS
-- ============================================================================

(71, 'Frango Congelado Inteiro',
 NULL, 6, 8.90, 13.90, 'KG', 15.500, 5.000),

(72, 'Peito de Frango',
 NULL, 6, 12.90, 19.90, 'KG', 12.000, 4.000),

(73, 'Coxa e Sobrecoxa',
 NULL, 6, 9.90, 14.90, 'KG', 10.500, 4.000),

(74, 'Carne Moída',
 NULL, 6, 22.90, 32.90, 'KG', 8.000, 3.000),

(75, 'Acém Bovino',
 NULL, 6, 24.90, 34.90, 'KG', 9.500, 3.000),

(76, 'Linguiça Toscana',
 NULL, 6, 16.90, 24.90, 'KG', 7.500, 2.500),

(77, 'Hambúrguer Bovino 672g',
 NULL, 6, 12.90, 18.90, 'UN', 20.000, 5.000),

(78, 'Nuggets de Frango 300g',
 NULL, 6, 7.90, 11.90, 'UN', 25.000, 6.000),

(79, 'Pizza Congelada Mussarela',
 NULL, 6, 9.90, 14.90, 'UN', 18.000, 5.000),

(80, 'Batata Palito Congelada 1kg',
 NULL, 6, 10.90, 15.90, 'UN', 20.000, 5.000),


-- ============================================================================
-- 7 - PADARIA E CONFEITARIA
-- ============================================================================

(81, 'Pão Francês',
 NULL, 7, 8.50, 14.90, 'KG', 8.500, 3.000),

(82, 'Pão de Forma Tradicional 500g',
 NULL, 7, 6.90, 9.49, 'UN', 25.000, 6.000),

(83, 'Pão de Leite 500g',
 NULL, 7, 7.20, 9.99, 'UN', 18.000, 5.000),

(84, 'Bolo de Chocolate',
 NULL, 7, 14.90, 24.90, 'UN', 8.000, 2.000),

(85, 'Pão de Queijo 400g',
 NULL, 7, 8.90, 12.90, 'UN', 20.000, 5.000),


-- ============================================================================
-- 8 - BEBIDAS ALCOÓLICAS
-- ============================================================================

(86, 'Cerveja Skol Lata 350ml',
 '7891149100018', 8, 2.60, 4.49, 'UN', 96.000, 24.000),

(87, 'Cerveja Brahma Lata 350ml',
 '7891991010015', 8, 2.70, 4.49, 'UN', 90.000, 24.000),

(88, 'Cerveja Antarctica Lata 350ml',
 '7891991010022', 8, 2.65, 4.49, 'UN', 84.000, 24.000),

(89, 'Cerveja Heineken Lata 350ml',
 '8711326000017', 8, 4.50, 6.99, 'UN', 72.000, 18.000),

(90, 'Cerveja Budweiser Lata 350ml',
 '7891991010039', 8, 3.80, 5.99, 'UN', 60.000, 15.000),

(91, 'Cerveja Stella Artois Lata 350ml',
 '7891991010046', 8, 4.20, 6.49, 'UN', 48.000, 12.000),

(92, 'Cerveja Spaten Lata 350ml',
 '7891991010053', 8, 3.90, 5.99, 'UN', 54.000, 12.000),

(93, 'Cerveja Skol 600ml',
 '7891149100025', 8, 5.50, 8.49, 'UN', 36.000, 10.000),

(94, 'Cerveja Brahma 600ml',
 '7891991010060', 8, 5.60, 8.49, 'UN', 36.000, 10.000),

(95, 'Cerveja Heineken 600ml',
 '8711326000024', 8, 9.50, 13.90, 'UN', 24.000, 6.000),


-- ============================================================================
-- 9 - DOCES E BISCOITOS
-- ============================================================================

(96, 'Biscoito Recheado Chocolate 140g',
 '7891000300303', 9, 1.68, 2.75, 'UN', 111.000, 10.000),

(97, 'Biscoito Cream Cracker 350g',
 NULL, 9, 3.90, 5.99, 'UN', 45.000, 10.000),

(98, 'Biscoito Maisena 350g',
 NULL, 9, 4.20, 6.49, 'UN', 40.000, 10.000),

(99, 'Wafer Chocolate 110g',
 NULL, 9, 2.50, 3.99, 'UN', 35.000, 8.000),

(100, 'Chocolate ao Leite 90g',
 NULL, 9, 4.90, 7.49, 'UN', 30.000, 8.000)

    ON CONFLICT (id) DO UPDATE
                            SET
                                nome = EXCLUDED.nome,
                            codigo_barras = EXCLUDED.codigo_barras,
                            categoria_id = EXCLUDED.categoria_id,
                            preco_custo = EXCLUDED.preco_custo,
                            preco_venda = EXCLUDED.preco_venda,
                            unidade_medida = EXCLUDED.unidade_medida,
                            estoque_atual = EXCLUDED.estoque_atual,
                            estoque_minimo = EXCLUDED.estoque_minimo;


-- ============================================================================
-- 4. CLIENTES
-- ============================================================================

INSERT INTO clientes
(
    id,
    nome,
    apelido,
    telefone,
    cpf_cnpj,
    limite_credito,
    saldo_devedor
)
VALUES
    (
        1,
        'João da Silva',
        'Seu João do Bar',
        '(79) 99888-1122',
        '123.456.789-00',
        500.00,
        45.00
    ),
    (
        2,
        'Maria Oliveira',
        'Dona Maria',
        '(79) 98765-4321',
        '987.654.321-11',
        300.00,
        0.00
    ),
    (
        3,
        'Carlos Eduardo Santos',
        'Carlos',
        '(79) 99654-7788',
        '456.789.123-00',
        800.00,
        120.50
    ),
    (
        4,
        'Ana Paula Souza',
        'Ana',
        '(79) 99123-4455',
        '321.654.987-00',
        400.00,
        0.00
    ),
    (
        5,
        'Mercadinho São José',
        'São José',
        '(79) 98877-6655',
        '12.345.678/0001-90',
        1500.00,
        350.00
    )
    ON CONFLICT (id) DO UPDATE
                            SET
                                nome = EXCLUDED.nome,
                            apelido = EXCLUDED.apelido,
                            telefone = EXCLUDED.telefone,
                            cpf_cnpj = EXCLUDED.cpf_cnpj,
                            limite_credito = EXCLUDED.limite_credito,
                            saldo_devedor = EXCLUDED.saldo_devedor;


-- ============================================================================
-- 5. FORNECEDORES
-- ============================================================================

INSERT INTO fornecedores
(
    id,
    nome_fantasia,
    razao_social,
    contato_vendedor,
    telefone,
    cnpj
)
VALUES
    (
        1,
        'Distribuidora Ambev',
        'Ambev S.A.',
        'Carlos - Rota',
        '(79) 3000-4000',
        '07.526.557/0001-00'
    ),
    (
        2,
        'Atacadão dos Alimentos',
        'Atacadão Comercial de Alimentos LTDA',
        'Marcos',
        '(79) 3211-4455',
        '12.345.678/0001-91'
    ),
    (
        3,
        'Distribuidora Nordeste',
        'Nordeste Distribuição LTDA',
        'Ricardo',
        '(79) 3222-5566',
        '23.456.789/0001-82'
    ),
    (
        4,
        'Hortifruti Central',
        'Hortifruti Central LTDA',
        'Paulo',
        '(79) 3333-7788',
        '34.567.890/0001-73'
    )
    ON CONFLICT (id) DO UPDATE
                            SET
                                nome_fantasia = EXCLUDED.nome_fantasia,
                            razao_social = EXCLUDED.razao_social,
                            contato_vendedor = EXCLUDED.contato_vendedor,
                            telefone = EXCLUDED.telefone,
                            cnpj = EXCLUDED.cnpj;


-- ============================================================================
-- 6. CAIXA PARA TESTE
-- ============================================================================

INSERT INTO caixas
(
    id,
    usuario_id,
    data_abertura,
    valor_abertura,
    status
)
VALUES
    (
        1,
        2,
        CURRENT_TIMESTAMP - INTERVAL '2 hours',
        100.00,
        1
    )
    ON CONFLICT (id) DO NOTHING;


-- ============================================================================
-- 7. SINCRONIZAÇÃO DAS SEQUENCES
-- ============================================================================

SELECT setval(
               'categorias_id_seq',
               COALESCE((SELECT MAX(id) FROM categorias), 1),
               true
       );

SELECT setval(
               'produtos_id_seq',
               COALESCE((SELECT MAX(id) FROM produtos), 1),
               true
       );

SELECT setval(
               'clientes_id_seq',
               COALESCE((SELECT MAX(id) FROM clientes), 1),
               true
       );

SELECT setval(
               'fornecedores_id_seq',
               COALESCE((SELECT MAX(id) FROM fornecedores), 1),
               true
       );

SELECT setval(
               'caixas_id_seq',
               COALESCE((SELECT MAX(id) FROM caixas), 1),
               true
       );

SELECT setval(
               'usuarios_id_seq',
               COALESCE((SELECT MAX(id) FROM usuarios), 1),
               true
       );


-- ============================================================================
-- 8. VALIDAÇÃO DA CARGA
-- ============================================================================

SELECT
    COUNT(*) AS total_produtos
FROM produtos;

SELECT
    c.id,
    c.descricao,
    COUNT(p.id) AS quantidade_produtos
FROM categorias c
         LEFT JOIN produtos p
                   ON p.categoria_id = c.id
GROUP BY
    c.id,
    c.descricao
ORDER BY
    c.id;

SELECT
    COUNT(*) AS total_clientes
FROM clientes;

SELECT
    COUNT(*) AS total_fornecedores
FROM fornecedores;

SELECT
    id,
    nome,
    estoque_atual,
    estoque_minimo
FROM produtos
WHERE estoque_atual <= estoque_minimo
ORDER BY estoque_atual;