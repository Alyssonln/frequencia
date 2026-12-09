# Instalar no computador da empresa

Passo a passo para pôr a Ata de frequência para funcionar no computador onde o Empregador vai usá-la, e para
atualizar, trocar de computador e resolver os problemas mais comuns.

## Antes: o que você precisa ter

1. **O Supabase configurado**, uma vez só: projeto, cadastro público desligado, usuário de backup, bucket e
   policies. Veja [configurar-supabase.md](configurar-supabase.md).
2. **O Setup gerado** no seu computador de desenvolvimento, com o `supabase.json` preenchido:

   ```powershell
   .\scripts\gerar-instalador.ps1
   ```

   Ele sai em `artifacts\Setup-AtaDeFrequencia-<versão>.exe`. Veja "Gerar o instalador" no [README](../README.md).
3. **O e-mail e a senha do usuário de backup** (os do passo 3 do configurar-supabase.md), à mão, de preferência no
   seu gerenciador de senhas.

> **O Setup não é para publicar.** Ele leva dentro o `supabase.json` (endereço do projeto e publishable key).
> Leve-o por pendrive ou por uma pasta só sua; nunca o anexe no GitHub (Releases), em e-mail aberto ou em grupo.

## 1. Levar o Setup para o computador

Copie o `Setup-AtaDeFrequencia-<versão>.exe` para o computador da empresa (pendrive, por exemplo).

Entre no Windows **com a conta de usuário que o Empregador vai usar**: o programa e os dados ficam na pasta dessa
conta (`%LOCALAPPDATA%`). Outra conta do Windows não vê os mesmos dados.

## 2. Rodar o Setup

1. Dê dois cliques no Setup.
2. Se aparecer **"O Windows protegeu o computador"** (SmartScreen): clique em **Mais informações** e depois em
   **Executar assim mesmo**. O aviso aparece porque o Setup não tem assinatura digital paga; é esperado.
3. Se quiser, marque **Criar um atalho na área de trabalho**. Clique em **Instalar**.
   - Não pede senha de administrador: instala só para este usuário, em
     `%LOCALAPPDATA%\Programs\Ata de Frequencia`.
   - Se o computador não tiver o **WebView2** (Windows 10 mais antigo), o Setup instala, **baixando da internet**:
     deixe o computador conectado. Se der errado, ele avisa; conecte à internet e rode o Setup de novo.
4. No fim, deixe marcado **Abrir a Ata de frequência** e clique em **Concluir**.

## 3. Primeira abertura

O programa pergunta como começar:

- **Começar do zero**: computador novo numa empresa que ainda não usava o programa.
- **Restaurar de um backup**: trocando de computador ou depois de formatar. Entre com o e-mail e a senha do
  usuário de backup, escolha o backup pela data e hora (o mais recente fica em cima) e confirme.

## 4. Configurar o backup (se começou do zero)

1. No rodapé, clique em **Configurações…** e depois em **Configurar backup…**.
2. Digite o **e-mail e a senha do usuário de backup** e clique em **Entrar**. A senha não fica guardada: o programa
   guarda só a sessão, protegida pelo Windows.
3. Clique em **Fazer backup agora**. O rodapé deve mostrar **"Último backup: <data e hora>"**.

Se aparecer "Backup indisponível: falta o arquivo …supabase.json", o Setup foi gerado sem ele: gere de novo com o
`supabase.json` preenchido e reinstale.

## 5. Cadastrar e usar

1. **Funcionários…** → cadastre cada Funcionário com a data de Admissão.
2. Na tela do dia, marque cada Funcionário. Quem ficar sem marcação vira Dia em aberto, listado à direita.
3. **Grade do mês** mostra o mês inteiro e exporta o Relatório mensal e a Ficha do funcionário em PDF.

O backup é automático **ao fechar o programa** (feche pelo X). Se falhar (sem internet, por exemplo), o programa
tenta de novo na próxima abertura. Se passar de 3 dias sem backup, aparece um aviso amarelo no topo com o motivo
provável e o que fazer.

## Atualizar para uma versão nova

1. No computador de desenvolvimento, suba a `<Version>` em `src/Frequencia.App/Frequencia.App.csproj` e gere o
   Setup de novo.
2. No computador da empresa, **feche o programa pelo X** (para o backup ao fechar rodar). Se ele estiver aberto, o
   Setup pede para fechar antes de continuar.
3. Rode o Setup novo. Ele substitui o programa e **mantém todos os dados**: Funcionários, Registros de dia, backup
   configurado.

Não há atualização automática: o programa só muda quando você roda um Setup novo.

## Trocar de computador

1. No computador antigo, se ainda funcionar: feche o programa pelo X (faz um último backup) ou use
   **Fazer backup agora**.
2. No computador novo: siga os passos 1 a 3 e escolha **Restaurar de um backup**.

## Problemas comuns

| O que aparece | O que fazer |
|---|---|
| Aviso "Há mais de 3 dias sem backup… sem internet" | Confira a internet e clique em **Fazer backup agora**. |
| Aviso "…o projeto do Supabase está pausado" | O plano gratuito pausa o projeto depois de uma semana sem uso. Entre em [supabase.com/dashboard](https://supabase.com/dashboard), abra o projeto, clique em **Restore project**, espere ficar pronto e clique em **Fazer backup agora**. |
| Aviso "…a sessão do usuário de backup expirou" | **Configurações… → Configurar backup…** e entre de novo. |
| O PDF não é gerado | Falta o WebView2: rode o Setup de novo com internet. |
| Restaurou o backup errado | Antes de cada restauração, o programa guarda o banco anterior em `%LOCALAPPDATA%\Frequencia\copias-locais`. Restaure outro backup ou peça ajuda para voltar essa cópia. |

## Desinstalar

**Configurações do Windows → Aplicativos → Ata de frequência → Desinstalar.** Os dados continuam em
`%LOCALAPPDATA%\Frequencia`: reinstalar traz tudo de volta.
