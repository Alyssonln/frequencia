# Ata de frequência

Programa para Windows com que o Empregador registra a frequência dos Funcionários, dia a dia: um controle
interno, não um registro de ponto. Exporta o Relatório mensal e a Ficha do funcionário em PDF e faz backup no
Supabase. O vocabulário do domínio está no [GLOSSARY.md](GLOSSARY.md).

- `src/Frequencia.Nucleo`: as regras e a persistência (SQLite via EF Core), sem WPF.
- `src/Frequencia.App`: as telas (WPF), a impressão em PDF (WebView2) e o adaptador do Supabase.
- `tests/Frequencia.Nucleo.Testes`: os testes do núcleo (xUnit, SQLite real).

## Desenvolver

Precisa do SDK do .NET 10.

```powershell
dotnet build
dotnet test
dotnet run --project src/Frequencia.App
```

O backup precisa do `src/Frequencia.App/supabase.json`, que fica fora do git. Copie o
`supabase.exemplo.json` e siga o [docs/configurar-supabase.md](docs/configurar-supabase.md).

## Gerar o instalador

Precisa do [Inno Setup 6](https://jrsoftware.org/isinfo.php), uma vez:

```powershell
winget install JRSoftware.InnoSetup
```

Depois, na raiz do repositório:

```powershell
.\scripts\gerar-instalador.ps1
```

O Setup sai em `artifacts\Setup-AtaDeFrequencia-<versão>.exe`. O script publica o programa self-contained (o PC
não precisa ter .NET), baixa o instalador do WebView2 da Microsoft e confere a assinatura dele, e leva junto o
`supabase.json` (sem ele, o script para: um Setup sem ele apagaria o de uma instalação existente, e o backup
pararia).

A versão do Setup é a `<Version>` de `src/Frequencia.App/Frequencia.App.csproj`: suba-a a cada versão nova.

Por que Inno Setup: gera um único Setup.exe, instala por usuário sem pedir administrador, não traz atualização
automática (o projeto não quer) e permite instalar o WebView2 só quando ele falta.

## Instalar e atualizar

- **Instalar:** rode o Setup. Ele instala em `%LOCALAPPDATA%\Programs\Ata de Frequencia`, cria o atalho no menu
  Iniciar e, se faltar (Windows 10 sem o Edge novo), instala o runtime do WebView2, usado para gerar o PDF. Esse
  passo baixa o WebView2 da internet; se falhar, o Setup avisa, e basta rodá-lo de novo com internet.
- **Atualizar:** rode o Setup da versão nova por cima. Não há atualização automática. Se o programa estiver aberto,
  o Setup pede para fechá-lo antes de continuar: feche pelo X, para o backup ao fechar rodar.
- **Os dados não mudam:** o banco, a sessão do backup e as cópias locais ficam em `%LOCALAPPDATA%\Frequencia`, fora da
  pasta do programa. Reinstalar, atualizar e até desinstalar não tocam nessa pasta.
- **PC novo:** instale e escolha "Restaurar de um backup" na primeira abertura.
