# Ágil PDV API

API REST para as operações de um ponto de venda: usuários e autenticação, produtos, estoque, clientes, fornecedores, caixa, vendas, financeiro, relatórios e configurações da empresa.

## Tecnologias

- .NET 8 / ASP.NET Core
- PostgreSQL
- Dapper e Npgsql
- JWT em cookies de autenticação, com proteção antifalsificação (CSRF)
- Swagger para documentação interativa

## Estrutura da solução

- `src/AgilPdv.Api`: controllers, configuração da aplicação e middlewares.
- `src/AgilPdv.Application`: serviços, DTOs e validações.
- `src/AgilPdv.Domain`: entidades, enums e regras de domínio.
- `src/AgilPdv.Infrastructure`: acesso a dados e scripts SQL.
- `tests/AgilPdv.UnitTests`: testes unitários.
- `tests/AgilPdv.IntegrationTests`: testes de integração.

## Requisitos

- .NET SDK 8
- PostgreSQL

## Configuração e execução local

1. Crie um banco PostgreSQL, por exemplo `agilpdv_db`.
2. Em um banco novo, execute na ordem:
   - `src/AgilPdv.Infrastructure/Database/scripts/01_init_schema.sql`
   - `src/AgilPdv.Infrastructure/Database/scripts/02_seed_data.sql` (opcional; contém dados iniciais para desenvolvimento)
3. Configure `ConnectionStrings:DefaultConnection` com uma connection string Npgsql para o banco e defina `Jwt:SecretKey` e `Cors:AllowedOrigins`. Use User Secrets ou variáveis de ambiente para valores locais; não versione credenciais.

   Exemplo de variáveis de ambiente no PowerShell:

   ```powershell
   $env:Cors__AllowedOrigins__0 = "http://localhost:5173"
   $env:Jwt__SecretKey = "substitua-por-uma-chave-segura-com-pelo-menos-32-caracteres"
   ```

   `Cors:AllowedOrigins` deve conter ao menos uma origem do frontend. `Jwt:SecretKey` e `ConnectionStrings:DefaultConnection` são obrigatórios. Configure valores distintos e seguros para cada ambiente. Se a origem do frontend for diferente, ajuste-a; o valor acima é apenas um exemplo local.

4. Execute a API:

   ```powershell
   dotnet run --project src/AgilPdv.Api/AgilPdv.Api.csproj
   ```

   O endereço efetivo depende dos perfis em `Properties/launchSettings.json` ou da configuração do ambiente.

5. Com a API em execução, acesse `/swagger` na origem local indicada pelo processo para consultar e testar os endpoints.

## Build e publicação local no Windows

Para publicar a API como executável autocontido para Windows 64-bit, use o projeto `src/AgilPdv.Api/AgilPdv.Api.csproj`:

```powershell
dotnet publish .\src\AgilPdv.Api\AgilPdv.Api.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained true `
  --output C:\Caddy\api
```

O resultado inclui `C:\Caddy\api\AgilPdv.Api.exe` e o runtime necessário; não é preciso instalar o runtime .NET no equipamento de destino. Pare a API antes de publicar novamente no mesmo diretório, pois processos ativos bloqueiam DLLs. A publicação não inclui PostgreSQL nem cria/configura o banco.

No cenário atual de teste, o iniciador `Start-AgilPdv.bat` do repositório frontend parte de `C:\Caddy`, inicia ou verifica o PostgreSQL local e então inicia a API e o Caddy. Ele lê `ConnectionString` e `JwtSecretKey` de `C:\Caddy\AgilPdv.settings.json` e os disponibiliza para o processo da API como `ConnectionStrings__DefaultConnection` e `Jwt__SecretKey`. Consulte a seção **Deploy local de testes no Windows** do README do frontend para criar o arquivo de configuração e seguir os passos completos de build e inicialização.

O backup manual é iniciado por `POST /api/v1/backups/manual`, disponível a qualquer usuário autenticado (sem exigência de perfil administrador). O controller encaminha a chamada ao `BackupService` da Application, que coordena a operação e evita concorrência dentro da API. A Infrastructure executa diretamente `pg_dump.exe`, valida o dump com `pg_restore.exe` e cifra o arquivo; a API não inicia o BAT nem o script PowerShell. A proteção CSRF global continua aplicada ao endpoint.

O iniciador define `ASPNETCORE_ENVIRONMENT=Production` e `ASPNETCORE_URLS=http://127.0.0.1:5062`. Para desenvolvimento local executado diretamente com `dotnet run`, configure `ConnectionStrings:DefaultConnection` e `Jwt:SecretKey` por User Secrets ou variáveis de ambiente. No deploy de teste com o iniciador, configure esses valores no arquivo local `C:\Caddy\AgilPdv.settings.json`, conforme o README do frontend. Não grave segredos em `appsettings.json`, no código ou no bundle frontend. Em produção, use valores únicos por instalação e proteja o arquivo e a conta do Windows.

### Backup PostgreSQL no deploy local de testes

O deploy local usa `Backup-AgilPdv.ps1` e o menu `AgilPdv-Backup.bat`, mantidos no repositório do servidor Caddy e instalados em `C:\Caddy`. O menu centraliza backup manual, instalação da tarefa agendada e restauração; essas operações rodam somente quando escolhidas no computador de destino. O script lê a connection string já usada pela API em `C:\Caddy\AgilPdv.settings.json`, sem duplicar a senha em outro arquivo, e grava dumps criptografados em `C:\Caddy\backups`, fora da pasta ativa de dados do PostgreSQL. Esses utilitários não fazem parte da API, não rodam durante a inicialização do ASP.NET Core e não criam nem migram o schema.

Antes de instalar a tarefa agendada, confirme que o usuário configurado na connection string consegue conectar ao banco e criar/remover um banco temporário. O script testa a restauração inicialmente e depois a cada 30 dias usando um banco `agilpdv_restore_test_*`, que remove ao final. A conta Windows que executa a tarefa também precisa ter acesso ao script, ao arquivo de configuração, ao PostgreSQL local e à chave DPAPI de backup. A chave de recuperação deve ser guardada separadamente; sem ela, a perda do perfil Windows pode tornar os arquivos criptografados irrecuperáveis.

As instruções de cópia para `C:\Caddy`, inicialização da chave, agendamento e recuperação em outra máquina estão na seção **Backup, agendamento e restauração do PostgreSQL** do README do frontend. Usuários autenticados também podem iniciar um backup manual pela interface; a API usa a connection string e os caminhos configurados em `AgilPdv.settings.json`, sem chamar o script. A tarefa agendada executa backups a cada quatro horas e no horário de fechamento escolhido, mas só roda enquanto a conta Windows configurada estiver conectada. A restauração por menu aceita a chave de recuperação quando a cópia DPAPI local não existe, valida o arquivo antes da operação e exige confirmação antes de apagar/recriar o banco de destino. A retenção que apaga arquivos antigos fica desabilitada. `C:\Caddy\backups` no mesmo computador não substitui uma cópia externa.

O endpoint `POST /api/v1/backups/manual` é disponível para qualquer usuário autenticado (não é restrito ao perfil Administrador), requer o token CSRF normal e executa o backup no contexto Windows da API. A implantação deve iniciar a API com `Start-AgilPdv.ps1` atualizado, que configura `AgilPdv:BackupDirectory`, `AgilPdv:BackupPostgresBinPath` e `AgilPdv:BackupTimeoutMinutes`. A chamada retorna conflito quando outra execução (API, agendador ou menu) já está ativa.

### Atualizar um banco existente

Os scripts de evolução estão em `src/AgilPdv.Infrastructure/Database/scripts`. Aplique, em ordem numérica, apenas as migrações ainda não aplicadas: `03_finance_history.sql` a `09_configuracoes_empresa.sql`, `11_endereco_entrega_venda.sql`, `12_vouchers_por_categoria.sql`, `13_voucher_formas_pagamento.sql` e `14_vouchers_todas_categorias.sql`. O script `10_limpar_dados_transacionais.sql` é uma ferramenta destrutiva de limpeza e não deve ser executado como migração. O script `01_init_schema.sql` é destinado à criação do schema inicial e `02_seed_data.sql` aos dados de desenvolvimento; não execute o seed repetidamente como se fosse uma migração. Para bancos existentes, aplique cada nova migração antes de publicar a versão que a utiliza.

### Vouchers

O cadastro e a alteração de vouchers são restritos a Administradores. A API valida vouchers no servidor, aplica o percentual apenas aos produtos da categoria cadastrada e registra cada utilização associada a uma venda. `limite_usos` define o máximo global de utilizações; nulo significa sem limite. `formas_pagamento` associa o voucher às formas elegíveis; se a venda usar mais de uma forma, todas precisam estar permitidas. Vendas canceladas deixam de consumir o limite, mas a associação histórica do uso permanece. A auditoria de criação e alteração usa o `AuditLoggerMiddleware` existente.

### Revisão pendente do crediário

O crediário atual é por venda: exige cliente, valida limite, gera uma conta a receber com vencimento fixo em 30 dias e permite pagamentos parciais. Antes de ampliar esse fluxo, revisar os cenários e correções anotados em `docs/crediario-pendencias.md`, em especial cancelamento de conta parcialmente paga e a semântica do limite zero.

Os scripts versionados são a referência do schema e dos dados iniciais. Evite copiar DDL ou seeds antigos deste README para o banco.

> O seed inclui usuários `admin` e `operador1`, mas não documenta uma senha de acesso. Confira os hashes e defina credenciais de desenvolvimento seguras antes de usar essas contas.

## Convenções da API

- Prefixo das rotas: `/api/v1`.
- Os exemplos de JSON usam `camelCase`.
- Enums são enviados como números, a menos que um endpoint documente explicitamente outro formato.
- Endpoints protegidos exigem uma sessão autenticada; ações administrativas exigem o perfil `Administrador`.
- Respostas de sucesso seguem os DTOs de cada endpoint. Erros de validação e de aplicação são retornados como respostas HTTP de erro.
- Para operações que alteram dados, obtenha um token CSRF em `GET /api/v1/auth/csrf-token` e envie o token retornado no cabeçalho `X-CSRF-TOKEN`.
- A autenticação usa cookies. Clientes de navegador devem preservar/enviar cookies nas requisições (`withCredentials: true` no Axios ou `credentials: "include"` no Fetch) e enviar a origem permitida configurada no CORS.

## Autenticação

| Método | Endpoint | Acesso |
|---|---|---|
| `GET` | `/api/v1/auth/csrf-token` | Público |
| `POST` | `/api/v1/auth/login` | Público; sujeito a limite específico contra tentativas de força bruta |
| `POST` | `/api/v1/auth/refresh-token` | Público; usa o cookie de refresh |
| `POST` | `/api/v1/auth/logout` | Autenticado |
| `GET` | `/api/v1/auth/session` | Autenticado |

Exemplo de login:

```json
{
  "login": "admin",
  "senha": "sua-senha"
}
```

O login e a renovação retornam a sessão e configuram os cookies de autenticação. O cliente deve chamar o endpoint de CSRF antes de enviar operações protegidas contra CSRF.

## Endpoints principais

Os nomes dos controllers compõem a rota base. O roteamento ASP.NET Core não diferencia maiúsculas de minúsculas.

| Recurso | Rotas principais |
|---|---|
| Usuários | `/api/v1/usuarios` — operações administrativas de usuários |
| Categorias | `/api/v1/categorias` |
| Produtos | `/api/v1/produtos`, `/buscar`, `/pdv`, `/codigo-barras/{codigoBarras}` |
| Estoque | `/api/v1/produtos/{id}/estoque/entrada` e `/api/v1/produtos/{id}/estoque/saida` |
| Clientes | `/api/v1/clientes`, `/buscar`, `/cpf-cnpj/{cpfCnpj}` e rotas de saldo e movimentações |
| Fornecedores | `/api/v1/fornecedores` — acesso administrativo |
| Caixa | `/api/v1/caixas/abrir`, `/aberto`, `/{id}/fechar`, `/{id}/fechamento` e `/{id}/movimentacoes` |
| Vendas | `/api/v1/vendas`, `/{id}`, `/caixa/{caixaId}`, `/{id}/cancelar` e endpoints de comprovante |
| Financeiro | `/api/v1/financeiro/contas-a-receber` e `/api/v1/financeiro/contas-a-pagar` |
| Relatórios | `/api/v1/relatorios` — acesso administrativo |
| Configuração da empresa | `/api/v1/configuracoes/empresa` |

### Venda

`POST /api/v1/vendas` recebe produtos por ID e quantidade; preço e subtotal de cada item não são informados pelo cliente. O usuário da sessão é associado à venda pela API.

```json
{
  "caixaId": 21,
  "clienteId": 15,
  "desconto": 0,
  "itens": [
    {
      "produtoId": 48,
      "quantidade": 2
    }
  ],
  "pagamentos": [
    {
      "formaPagamento": 1,
      "valor": 13.98
    }
  ]
}
```

`formaPagamento` usa os valores do enum `FormaPagamento`, por exemplo `1` para dinheiro, `3` para cartão de crédito, `4` para cartão de débito, `5` para crediário e `17` para PIX.

### Caixa e estoque

- Movimentar caixa: `POST /api/v1/caixas/{id}/movimentacoes`. O DTO recebe `tipo`, `valor`, `formaPagamento` e `observacao`; `tipo` usa `1` para sangria, `2` para suprimento, `3` para recebimento de fiado e `4` para pagamento de despesa.
- Fechar caixa: `POST /api/v1/caixas/{id}/fechar`.
- Registrar entrada: `POST /api/v1/produtos/{id}/estoque/entrada`.
- Registrar saída: `POST /api/v1/produtos/{id}/estoque/saida`.

As movimentações de estoque e de caixa, assim como a criação e alteração de produtos, são restritas ao administrador quando indicado pelo endpoint.

### Financeiro

- Pagamento de conta a receber: `POST /api/v1/financeiro/contas-a-receber/{id}/pagamento`, com `{"valorPago": 50.00}`.
- Baixa de conta a pagar: `POST /api/v1/financeiro/contas-a-pagar/{id}/baixar`; recebe o `caixaId` opcional.
- Cadastro e operações de contas a pagar são restritos ao administrador. A criação de conta a receber e a consulta de histórico também exigem administrador.

Os demais campos aceitos pelas operações financeiras correspondem aos DTOs da API; consulte o Swagger para os contratos completos e parâmetros de consulta.

### Configuração da empresa

- `GET /api/v1/configuracoes/empresa`: configuração completa (administrador).
- `PUT /api/v1/configuracoes/empresa`: atualiza dados cadastrais e nome da aplicação (administrador).
- `POST /api/v1/configuracoes/empresa/logo` e `DELETE /api/v1/configuracoes/empresa/logo`: gerenciam a logo (administrador).
- `GET /api/v1/configuracoes/empresa/publica` e `GET /api/v1/configuracoes/empresa/logo/{nomeArquivo}`: recursos públicos usados, por exemplo, na exibição da marca.

### Relatórios

Os relatórios são restritos ao administrador. Incluem vendas, vendas analíticas, fluxo financeiro e contas financeiras, com endpoints para exportação Excel e consulta paginada de movimentações do fluxo.

## Testes

Execute os testes a partir da raiz do repositório:

```powershell
dotnet test tests/AgilPdv.UnitTests/AgilPdv.UnitTests.csproj
dotnet test tests/AgilPdv.IntegrationTests/AgilPdv.IntegrationTests.csproj
```

Os testes de integração podem depender de serviços e configuração externa definidos pelo próprio projeto de testes.

## Licença

Este repositório não contém um arquivo `LICENSE`; portanto, não há uma licença de uso declarada aqui.
