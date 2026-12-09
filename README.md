# Ata de frequência

Programa desktop para Windows com que uma pequena empresa controla a frequência dos seus Funcionários, dia a dia:
quem trabalhou, folgou, faltou, apresentou atestado, estava de férias ou em feriado. Gera o relatório do mês e a
ficha de cada Funcionário em PDF e guarda backups automáticos na nuvem.

Feito para ser usado numa empresa real. É um **controle interno**, não um registro de ponto com valor legal:
registra o dia, não a jornada em horas.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![WPF](https://img.shields.io/badge/UI-WPF-0C54C2)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core%2010-003B57)
![Supabase](https://img.shields.io/badge/backup-Supabase%20Storage-3ECF8E)
![Testes](https://img.shields.io/badge/testes-81%20(xUnit)-2EA44F)

## O que ele faz

- **Tela do dia:** uma linha por Funcionário ativo, um clique para marcar o Tipo de dia (Trabalhado, Folga, Falta,
  Atestado, Férias, Feriado), com Dia extra e Observação.
- **Dias em aberto:** todo dia útil sem marcação vira uma pendência visível até ser resolvida.
- **Grade do mês:** o mês inteiro em cores, com seleção múltipla (arrastar, Ctrl+clique) e marcação em lote
  ("todos trabalharam", "Feriado para todos", "Férias por período").
- **PDF:** Relatório mensal (A4 paisagem: grade, resumo e Observações) e Ficha do funcionário (A4 retrato, com
  linhas de assinatura), de um Funcionário ou de todos.
- **Backup:** automático ao fechar, com nova tentativa se falhar, retenção (30 recentes + 1 por mês por 12 meses) e
  aviso depois de 3 dias sem backup, com o motivo provável.
- **Restauração:** num computador novo, ou pelas Configurações, guardando antes uma cópia local dos dados atuais.
- **Instalador:** um Setup.exe que não exige .NET instalado e atualiza por cima mantendo os dados.

## Stack

| Camada | Tecnologia |
|---|---|
| Linguagem e plataforma | C# 14, .NET 10 |
| Interface | WPF |
| Dados | SQLite com Entity Framework Core 10 (migrations aplicadas ao abrir) |
| PDF | HTML/CSS impresso pelo WebView2 (`PrintToPdfAsync`) |
| Backup | Supabase Storage, cliente C# oficial, sessão protegida por DPAPI |
| Testes | xUnit, SQLite real, armazenamento falso em memória, relógio controlado |
| Instalador | Inno Setup 6, publicação self-contained |

## Arquitetura

```mermaid
flowchart LR
    subgraph App["Frequencia.App (WPF)"]
        Telas["Telas"]
        Impressora["Impressora de PDF<br/>(WebView2)"]
        Supabase["Adaptador Supabase<br/>+ sessão DPAPI"]
    end
    subgraph Nucleo["Frequencia.Nucleo (sem WPF)"]
        Ata["Ata: Funcionários, Registros de dia,<br/>Lotes, Grade, Relatórios (HTML)"]
        Backups["Backups e Restauração"]
        Porta["IArmazenamentoDeBackup"]
        Relogio["IRelogio"]
    end
    Telas --> Ata
    Telas --> Backups
    Impressora -. "imprime o HTML" .-> Ata
    Backups --> Porta
    Supabase -- "implementa" --> Porta
    Ata --> SQLite[("SQLite")]
```

- **O núcleo concentra as regras** (Dia em aberto, períodos de Admissão e Desligamento, totais, retenção, HTML dos
  relatórios) e não conhece WPF. As telas só traduzem cliques em chamadas a ele.
- **O backup é uma porta com adaptador:** o núcleo fala com uma interface de quatro operações (enviar, listar,
  baixar, apagar). O Supabase é só uma implementação; nos testes entra uma falsa, em memória.
- **O tempo é injetado** (`IRelogio`): as regras de Dia em aberto e do aviso de backup são determinísticas nos testes.

## Decisões técnicas

| Decisão | Por quê |
|---|---|
| PDF a partir de HTML impresso pelo WebView2 | Layout com CSS de impressão (`@page`, "Página X de Y") e cores fiéis; QuestPDF foi descartado pela licença. |
| Cópia do banco com `VACUUM INTO` | Copiar o arquivo de um SQLite aberto pode gerar um backup inconsistente. |
| Publishable key + usuário dedicado + RLS | Nada secreto vai no instalador. O acesso depende da senha (ou da sessão salva) e de policies que prendem o usuário à própria pasta; o cadastro público fica desligado. |
| Sessão protegida por DPAPI, fora do banco | Só a conta do Windows que entrou consegue ler; restaurar um backup nunca traz credenciais. |
| Pendência marcada no início de cada envio | Um backup interrompido (programa fechado no meio) é refeito na abertura seguinte. |
| Restauração com checkpoint do WAL | Um `-wal` esquecido por um travamento seria aplicado sobre o banco restaurado; achado num teste manual e coberto por teste. |
| Inno Setup, sem atualização automática | Um único Setup.exe por usuário, sem administrador; atualizar é rodar a versão nova, que preserva os dados. |

## Como foi construído

O projeto seguiu um processo explícito, registrado nas [issues](https://github.com/Alyssonln/frequencia/issues?q=is%3Aissue):

1. **Descoberta:** um [mapa](https://github.com/Alyssonln/frequencia/issues/1) das decisões em aberto, fechadas uma a
   uma: escopo, duas pesquisas (stacks desktop e backup no Supabase), escolha da stack, política de backup e dois
   protótipos descartáveis (grade mensal e layout do PDF).
2. **Linguagem do domínio:** um [glossário](GLOSSARY.md) com os termos do Empregador (Registro de dia, Dia em aberto,
   Dia extra…), usados igualmente no código, nas telas e nos testes.
3. **Spec e tickets:** a [spec do MVP](https://github.com/Alyssonln/frequencia/issues/9) virou 12 tickets verticais,
   cada um entregando algo usável.
4. **Cada ticket:** TDD nas regras do núcleo, revisão de código em dois eixos (padrões e aderência à spec) e
   verificação manual das telas, inclusive contra o Supabase real.

## Testes

81 casos de teste (xUnit) sobre o núcleo, pelas mesmas operações que as telas usam:

- **SQLite real** num arquivo temporário por teste, com as migrations aplicadas.
- **Relógio fixo** controlado pelo teste.
- **Armazenamento falso em memória** para backup, retenção ao longo de meses simulados, nova tentativa e
  restauração.
- **O HTML dos relatórios** conferido pelo conteúdo: páginas, linhas por Funcionário, totais, Observações.

As telas WPF, a impressão do PDF, o adaptador do Supabase e o instalador são verificados à mão a cada entrega; por
isso essas camadas são finas.

## Rodar o projeto

Precisa do SDK do .NET 10, no Windows.

```powershell
dotnet build
dotnet test
dotnet run --project src/Frequencia.App
```

O backup precisa de um projeto no Supabase e do `src/Frequencia.App/supabase.json`, que fica **fora do git**: copie
o `supabase.exemplo.json` e siga o [docs/configurar-supabase.md](docs/configurar-supabase.md). Sem ele o programa
funciona normalmente, só sem backup.

## Gerar o instalador

Precisa do [Inno Setup 6](https://jrsoftware.org/isinfo.php), uma vez:

```powershell
winget install JRSoftware.InnoSetup
```

Depois, na raiz do repositório:

```powershell
.\scripts\gerar-instalador.ps1
```

O Setup sai em `artifacts\Setup-AtaDeFrequencia-<versão>.exe`. O script publica o programa self-contained (o
computador não precisa ter .NET), baixa o instalador do WebView2 da Microsoft conferindo a assinatura, e leva junto o
`supabase.json` (sem ele, o script para: um Setup sem ele apagaria o de uma instalação existente, e o backup
pararia). A versão do Setup é a `<Version>` de `src/Frequencia.App/Frequencia.App.csproj`.

> O Setup leva o endereço do projeto e a publishable key: **não publique o Setup** (por exemplo, em Releases).

Por que Inno Setup: gera um único Setup.exe, instala por usuário sem pedir administrador, não traz atualização
automática (o projeto não quer) e permite instalar o WebView2 só quando ele falta.

## Instalar e atualizar

O passo a passo completo, do Setup ao primeiro backup, está em
[docs/instalar-no-computador.md](docs/instalar-no-computador.md). Em resumo:

- **Instalar:** rode o Setup. Ele instala em `%LOCALAPPDATA%\Programs\Ata de Frequencia`, cria o atalho no menu
  Iniciar e, se faltar, instala o WebView2 (baixando da internet; se falhar, o Setup avisa).
- **Atualizar:** rode o Setup da versão nova. Se o programa estiver aberto, o Setup pede para fechá-lo pelo X, para
  o backup ao fechar rodar.
- **Os dados não mudam:** o banco, a sessão do backup e as cópias locais ficam em `%LOCALAPPDATA%\Frequencia`, fora
  da pasta do programa. Reinstalar, atualizar e desinstalar não tocam nessa pasta.

## Estrutura

```
src/Frequencia.Nucleo/        regras, persistência (EF Core + SQLite), relatórios em HTML, backup e restauração
src/Frequencia.App/           telas WPF, impressão em PDF (WebView2), adaptador do Supabase
tests/Frequencia.Nucleo.Testes/  testes do núcleo
installer/                    script do Inno Setup
scripts/                      geração do instalador
docs/                         configuração do Supabase e instalação
GLOSSARY.md                   linguagem do domínio
```

## Segurança e privacidade

- Nenhuma credencial no repositório: o `supabase.json` (endereço do projeto e publishable key) é local e ignorado pelo
  git; o programa nunca usa a secret key, a `service_role` ou chaves S3.
- A senha do usuário de backup não é guardada; a sessão fica cifrada pelo Windows (DPAPI) para a conta que entrou.
- Os dados dos Funcionários ficam no computador da empresa e no bucket privado; nenhum dado real está neste
  repositório. Os nomes nos testes e protótipos são fictícios.

## English summary

A Windows desktop app (C# / .NET 10 / WPF) that a small business uses to track employee attendance day by day,
export monthly reports to PDF, and back up its SQLite database to Supabase Storage. Highlights: a WPF-free core with
the business rules, a ports-and-adapters backup (fake in-memory storage in tests), 81 xUnit tests against real
SQLite with an injected clock, PDF printing from HTML via WebView2, secret-free distribution (publishable key,
dedicated user, row-level security, DPAPI-protected session) and a self-contained Inno Setup installer. Built
through an explicit process (domain glossary, research, prototypes, spec, 12 vertical tickets, TDD and two-axis code
review), all visible in the issues.

## Autor

Alysson Nunes · [LinkedIn](https://www.linkedin.com/in/alysson-nunes) · [GitHub](https://github.com/Alyssonln)
