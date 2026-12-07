# Pesquisa: stacks desktop C#/.NET × React empacotado

Ticket: [#3](https://github.com/Alyssonln/frequencia/issues/3) (filho do mapa [#1](https://github.com/Alyssonln/frequencia/issues/1)).
Data da pesquisa: 2026-12-07. Fontes primárias (documentação oficial, repositórios e páginas de pacote) consultadas nessa data.

**Escopo**: levantar fatos para comparar WPF, WinForms e Avalonia (C#/.NET) com Tauri, Electron e .NET + WebView2 hospedando React, para um programa usado pelo Empregador em um único PC Windows, offline, com grade mensal de Registros de dia, exportação de PDF mensal da Ata de frequência, banco local e backup enviado ao Supabase Storage.
**Não decide a stack** — isso fica para o ticket de decisão ([#4](https://github.com/Alyssonln/frequencia/issues/4)).

---

## 1. Plataforma base

| Item | Fato | Fonte |
|---|---|---|
| .NET LTS atual | .NET 10 (LTS), lançado em 11/11/2025, suporte até 14/11/2028. .NET 11 (STS) saiu em 10/11/2026, suporte também até 14/11/2028. .NET 8 saiu de suporte em 10/11/2026. | [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) |
| WPF | Só roda no Windows, mesmo no .NET moderno. Implementação para .NET é open source ([dotnet/wpf](https://github.com/dotnet/wpf)). Tem `DataGrid`, `Calendar`, `DatePicker` e data binding nativos. | [O que é WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/) |
| WinForms | Também só Windows, open source em [dotnet/winforms](https://github.com/dotnet/winforms), parte do .NET Desktop. (Não aprofundado nesta pesquisa.) | — |
| Avalonia | Framework MIT, roda em Windows, macOS, Linux, iOS, Android e WebAssembly. Itens pagos (por assento/ano): **Plus €299** (extensão Visual Studio, DevTools, Hot Reload, Parcel), **Pro €899** (TreeDataGrid, gráficos, PDF Viewer, editor rich text etc.). A extensão para VS Code é gratuita. | [README Avalonia](https://github.com/AvaloniaUI/Avalonia), [preços Avalonia](https://avaloniaui.net/pricing) |
| Tauri | Versão estável atual 2.13.0 (tauri e tauri-cli, publicada em 28/11). Backend em **Rust**; UI no WebView do sistema (WebView2 no Windows). Pré-requisitos no Windows: Microsoft C++ Build Tools ("Desktop development with C++"), Rust com toolchain MSVC e WebView2. | [releases Tauri](https://github.com/tauri-apps/tauri/releases), [pré-requisitos](https://v2.tauri.app/start/prerequisites/) |
| Electron | Nova versão major a cada 8 semanas; só as **3 últimas majors** têm suporte. Em dez/2026: 45 (estável desde 20/10/2026, EOL previsto 27/04/2027), 44 (EOL previsto 02/03/2027) e 43 (EOL previsto 05/01/2027). Embute Chromium + Node.js. | [timelines](https://www.electronjs.org/docs/latest/tutorial/electron-timelines), [schedule](https://releases.electronjs.org/schedule) |
| .NET + WebView2 | Controle `WebView2` para WPF e WinForms (pacote `Microsoft.Web.WebView2`, versão estável 1.0.4370.26 na data). A UI React roda dentro do WebView2; a lógica (banco, PDF, upload) fica em C#. | [API WebView2 .NET](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.printtopdfasync) |

## 2. Banco local (SQLite)

| Stack | Opção | Fatos | Fonte |
|---|---|---|---|
| WPF / WinForms / Avalonia / .NET+WebView2 | `Microsoft.Data.Sqlite` (ADO.NET, mantido pela Microsoft) ou EF Core SQLite (que é construído sobre ele) | Instala com `dotnet add package Microsoft.Data.Sqlite`. Mesma biblioteca para as quatro opções .NET. | [Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/) |
| Tauri | Plugin oficial `tauri-plugin-sql` (sqlx por baixo) | Suporta SQLite, MySQL e PostgreSQL (feature do Cargo). Caminho SQLite relativo ao diretório AppConfig. Migrations definidas **em Rust**; cada migration roda em transação. Escrita exige permissão explícita (`sql:allow-execute`) no arquivo de capabilities. Requer Rust 1.94+. | [Tauri SQL plugin](https://v2.tauri.app/plugin/sql/) |
| Electron | `node:sqlite` (embutido no Node) ou módulo nativo (ex.: better-sqlite3) | `node:sqlite` está em **Stability 1.2 – Release candidate** (desde Node v25.7.0); não é estável ainda. Módulos nativos precisam ser recompilados para o ABI do Electron (`@electron/rebuild`); o Electron Forge faz isso automaticamente. | [node:sqlite](https://nodejs.org/api/sqlite.html), [native modules](https://www.electronjs.org/docs/latest/tutorial/using-native-node-modules) |

## 3. Geração de PDF (relatório mensal)

| Biblioteca / API | Stack | Licença / condições | Fonte |
|---|---|---|---|
| **QuestPDF** (v2026.9.2, 12/11/2026; alvos .NET Standard 2.0, net6/8/10) | Todas as .NET | **Community License** gratuita para indivíduos e organizações com **receita bruta anual < US$ 1.000.000**, ONGs, academia e projetos open source OSI. Acima disso: **Professional US$ 1.999** (uma entidade, devs ilimitados) ou **Enterprise US$ 4.999**. Órgãos públicos e empresas de capital aberto pagam independentemente da receita. É licença *source-available*, **não MIT**. Se deixar de se qualificar: 90 dias para comprar ou parar de usar. Em projetos para cliente, vale a elegibilidade do **cliente** (aqui, a empresa do Empregador). | [Pricing](https://www.questpdf.com/pricing.html), [Community License](https://www.questpdf.com/license/community.html), [NuGet](https://www.nuget.org/packages/QuestPDF) |
| **PDFsharp / MigraDoc** (estável 6.5.0; 7.0.0-preview-2 de 13/10/2026) | Todas as .NET | A página NuGet da 6.5.0 mostra **AGPL-3.0-only**; o repositório diz "Open Source under AGPL and Commercial License". Versões antigas eram MIT — conferir a licença da versão exata antes de usar. | [NuGet PDFsharp](https://www.nuget.org/packages/PDFsharp), [GitHub empira/PDFsharp](https://github.com/empira/PDFsharp) |
| `CoreWebView2.PrintToPdfAsync(path, settings)` | .NET + WebView2 | Faz parte do SDK WebView2 (sem custo). Imprime a página HTML atual em PDF (orientação etc. via `CoreWebView2PrintSettings`). Uma operação por vez. Permite gerar o PDF a partir de uma página HTML/CSS (inclusive React). | [docs PrintToPdfAsync](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2.printtopdfasync) |
| `webContents.printToPDF(options)` | Electron | Nativo do Electron. Retorna `Promise<Buffer>`; opções `pageSize` (A4 etc.), `landscape`, margens, cabeçalho/rodapé com `pageNumber`/`totalPages`, `printBackground`. | [webContents](https://www.electronjs.org/docs/latest/api/web-contents#contentsprinttopdfoptions) |
| `@react-pdf/renderer` | Electron, Tauri, WebView2+React | **MIT**. Componentes React (`Document`, `Page`, `Text`, `View`) renderizados em PDF; funciona no navegador e no Node. | [diegomura/react-pdf](https://github.com/diegomura/react-pdf) |
| Tauri (API nativa) | Tauri | Não localizei na documentação do Tauri v2 uma API oficial de "print to PDF" equivalente às do Electron/WebView2. Caminhos possíveis: biblioteca JS (ex.: `@react-pdf/renderer`) ou crate Rust. **Não verificado a fundo.** | — |

## 4. Envio de arquivo ao Supabase Storage

| Stack | Cliente | Fatos | Fonte |
|---|---|---|---|
| Todas as .NET | NuGet `supabase` (pacote `Supabase.Storage` incluído) | O README do repositório se declara "o cliente C# **oficial** do Supabase, mantido pelo Supabase" (repo em `supabase-community`). Alvo .NET Standard 2.1. `Upload(caminhoLocal, nomeDestino, FileOptions { Upsert, CacheControl })`, com callback de progresso opcional. Compatibilidade garantida só com a versão mais recente de cada serviço Supabase. | [supabase-csharp](https://github.com/supabase-community/supabase-csharp), [referência C# upload](https://supabase.com/docs/reference/csharp/storage-from-upload), [instalação](https://supabase.com/docs/reference/csharp/installing) |
| Electron / Tauri / WebView2+React (lado JS) | `@supabase/supabase-js` | `supabase.storage.from('bucket').upload('caminho', arquivo)` retorna `{ data, error }`. | [Standard uploads](https://supabase.com/docs/guides/storage/uploads/standard-uploads) |
| Regras gerais do Storage | — | Upload padrão recomendado até **~6 MB**; acima disso usar upload resumível (TUS). Por padrão, enviar para um caminho existente falha com `400 Asset Already Exists`; para sobrescrever usar `upsert: true`. A doc recomenda evitar sobrescrita (cache de CDN) e preferir caminhos novos — relevante para nomear backups (ex.: com data). Permissão necessária na política: `insert` em `objects`. | [Standard uploads](https://supabase.com/docs/guides/storage/uploads/standard-uploads), [referência C#](https://supabase.com/docs/reference/csharp/storage-from-upload) |

## 5. Instalador / distribuição para um PC Windows

| Stack | Opções | Fatos | Fonte |
|---|---|---|---|
| WPF / WinForms / Avalonia | `dotnet publish` | **Self-contained**: leva o runtime .NET junto (PC não precisa ter .NET instalado), mas não recebe patches de segurança do runtime sem nova versão do app. **Framework-dependent**: pacote menor, exige runtime instalado. **Single-file**: um único executável, maior e com início um pouco mais lento. | [Publishing overview](https://learn.microsoft.com/en-us/dotnet/core/deploying/) |
| Qualquer (.NET, Rust, JS) | **Velopack** | Instalador + auto-update, **MIT**, escrito em Rust, suporta C#, C++, JS, Rust; gera pacotes delta. | [velopack/velopack](https://github.com/velopack/velopack) |
| Tauri | `tauri build` → MSI (WiX v3) ou NSIS (`-setup.exe`) | MSI só pode ser gerado no Windows (exige recurso VBSCRIPT). Modos do WebView2 no instalador: `downloadBootstrapper` (padrão, precisa internet, +0 MB), `embedBootstrapper` (~1,8 MB, precisa internet), `offlineInstaller` (~127 MB, sem internet), `fixedRuntime` (~180 MB). | [Windows installer](https://v2.tauri.app/distribute/windows-installer/) |
| Electron | Electron Forge (ferramenta principal na doc oficial) | Empacota e gera instaladores por SO; recompila módulos nativos automaticamente. Electron Builder e Hydraulic Conveyor são alternativas de terceiros, sem suporte oficial do projeto Electron. | [Forge overview](https://www.electronjs.org/docs/latest/tutorial/forge-overview) |
| .NET + WebView2 (e Tauri) | Runtime WebView2 | Windows 11 inclui o runtime Evergreen; "a grande maioria" dos Windows 10 já o tem, mas a Microsoft recomenda checar (registro ou API) e instalar se faltar. Instalação offline: **Evergreen Standalone Installer** embutido no instalador. Fixed Version: >250 MB e, no Windows 10, exige comandos `icacls` extras a partir da v120. | [WebView2 distribution](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution) |

## 6. Esforço de manutenção para dev solo

Fatos que afetam a manutenção (sem juízo final):

- **Linguagens/ferramentas envolvidas**:
  - WPF/WinForms/Avalonia: só C#/.NET (+ XAML no WPF/Avalonia).
  - .NET + WebView2: C# **e** React/TS, com uma ponte entre os dois (mensagens/host objects).
  - Tauri: React/TS **e Rust** (migrations do plugin SQL em Rust, toolchain MSVC + rustup). Rust não está entre as linguagens que o dev domina.
  - Electron: só JS/TS (Node + React).
- **Ritmo de atualização obrigatório**:
  - .NET 10 LTS suportado até 14/11/2028; trocar de LTS a cada ~2–3 anos.
  - Electron: major nova a cada 8 semanas e só 3 majors com suporte → uma versão do Electron fica sem patch em ~6 meses.
  - WebView2 Evergreen se atualiza sozinho pelo Windows/Edge Update (precisa de internet); a Microsoft recomenda fazer feature-detection de APIs novas, porque o runtime do cliente pode estar desatualizado se o PC ficar offline.
- **Custos de licença possíveis**: QuestPDF (grátis se a empresa do Empregador fatura < US$ 1 mi/ano); PDFsharp atual AGPL ou comercial; ferramentas pagas da Avalonia (Plus/Pro) são opcionais. WPF, WinForms, Tauri, Electron, WebView2 SDK, Microsoft.Data.Sqlite, supabase (C# e JS), @react-pdf/renderer e Velopack não têm custo de licença.

## Pontos de atenção

1. **"Offline" vs. backup no Supabase**: o upload exige internet em algum momento; vale definir se o PC tem conexão intermitente. Isso também afeta os instaladores que baixam o WebView2 (`downloadBootstrapper`) e as atualizações automáticas do WebView2 Evergreen.
2. **Licença do QuestPDF depende da receita da empresa do Empregador** (limite de US$ 1 mi/ano; vale a elegibilidade do cliente). Confirmar antes de adotar.
3. **PDFsharp não é mais MIT** na versão atual (NuGet mostra AGPL-3.0-only); não presumir licença permissiva.
4. **Tauri traz Rust** para o projeto (build tools, migrations), uma linguagem fora do repertório do dev.
5. **Electron exige upgrade frequente** para seguir recebendo correções (janela de suporte de ~6 meses por major); `node:sqlite` ainda não é estável.
6. **Grade mensal**: WPF tem `DataGrid` nativo; na Avalonia o TreeDataGrid é pago (Pro); nas stacks web a grade é HTML/CSS/React. (Não comparei a experiência de construir a grade em cada uma.)
7. **Versão do Windows do PC**: Windows 11 garante o WebView2; no Windows 10 a Microsoft recomenda checar e instalar se faltar.
8. **Nomes de backup**: o Storage rejeita sobrescrita por padrão e desaconselha `upsert` por causa do cache — favorece nomes de arquivo únicos (ex.: com data/hora).

## Lacunas desta pesquisa

- WinForms não foi aprofundado (assumido equivalente ao WPF em banco, PDF, Supabase e distribuição, por usar as mesmas bibliotecas .NET).
- Não foi verificado se o Tauri v2 tem API oficial de print-to-PDF.
- Não foram medidos tamanhos reais de instalador nem consumo de memória de cada stack.
