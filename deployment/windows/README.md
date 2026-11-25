# Ágil PDV - pacote Windows

O pacote pronto para instalação é gerado em uma pasta separada do Caddy ativo. Ele contém a API publicada, o frontend compilado, Caddy, PostgreSQL, runtimes e os arquivos do instalador. Não copie para o pacote configurações ativas, banco de dados, logs, backups ou chaves.

## Instalação

1. Extraia o ZIP e execute `Install-AgilPdv.bat`.
2. O instalador configura PostgreSQL e Caddy em `C:\Caddy`, cria uma connection string e uma chave JWT próprias e limita o acesso ao arquivo de configuração.
3. Ao concluir o schema, o instalador exibe uma senha inicial aleatória para o usuário `admin`. Guarde-a e altere-a depois do primeiro login.
4. Abra `https://localhost:8443`. A autenticação, os cookies HttpOnly e a proteção CSRF permanecem habilitados. O Caddy usa TLS interno para a instalação local.

## Backup e restauração

O botão no sistema e o menu `AgilPdv-Backup.bat` produzem o mesmo formato PostgreSQL custom, com extensão `.dump`. Os arquivos não são criptografados. O diretório `C:\Caddy\backups` deve permanecer acessível somente à conta Windows da instalação, Administradores e SYSTEM; proteja também toda cópia externa.

- Use o botão da página inicial ou o menu para criar um dump validado por `pg_restore --list`.
- O menu permite agendar um backup diário às 23:00 para a conta Windows atual, quando ela estiver conectada.
- Para restaurar, valide o arquivo e confirme digitando `RESTAURAR nome_do_banco`. A restauração substitui objetos no banco indicado pela configuração.
- Mantenha uma cópia externa e teste a restauração. O agendamento não apaga arquivos antigos.

O backup contém dados do negócio e pode ser lido por quem tiver acesso ao arquivo. Não o publique nem o coloque em uma pasta compartilhada sem controles de acesso apropriados.

## Gerar o pacote

Com .NET 8 SDK, Node.js/npm e o payload-base em `C:\Caddy\AgilPdv-Installer`, execute `deployment\windows\Build-AgilPdvInstaller.ps1` na raiz do repositório backend. O script atualiza as publicações da API e do frontend em `C:\AgilPdv-Installer-Limpo` e cria o ZIP em `Documents\AgilPdv-Installer-Limpo.zip`, sem modificar o pacote-base. Os caminhos podem ser personalizados pelos parâmetros do script.
