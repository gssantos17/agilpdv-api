CREATE TABLE IF NOT EXISTS configuracoes_empresa (

    id SMALLINT PRIMARY KEY CHECK (id = 1),

    nome_aplicacao VARCHAR(80) NOT NULL DEFAULT 'Ágil PDV',

    razao_social VARCHAR(150) NOT NULL DEFAULT '',

    nome_fantasia VARCHAR(150) NOT NULL DEFAULT '',

    cnpj VARCHAR(18) NOT NULL DEFAULT '',

    telefone VARCHAR(20) NOT NULL DEFAULT '',

    email VARCHAR(150) NOT NULL DEFAULT '',

    cep VARCHAR(9) NOT NULL DEFAULT '',

    logradouro VARCHAR(150) NOT NULL DEFAULT '',

    numero VARCHAR(20) NOT NULL DEFAULT '',

    complemento VARCHAR(100) NOT NULL DEFAULT '',

    bairro VARCHAR(100) NOT NULL DEFAULT '',

    cidade VARCHAR(100) NOT NULL DEFAULT '',

    uf VARCHAR(2) NOT NULL DEFAULT '',

    mensagem_rodape VARCHAR(160) NOT NULL DEFAULT 'Obrigado e volte sempre!',

    logo_url VARCHAR(500),

    atualizado_em TIMESTAMPTZ

);


INSERT INTO configuracoes_empresa (id)

VALUES (1)

ON CONFLICT (id) DO NOTHING;
