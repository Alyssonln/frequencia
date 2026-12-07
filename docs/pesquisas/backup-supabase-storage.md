# Pesquisa: backup de app desktop no Supabase Storage

Ticket: [#5](https://github.com/Alyssonln/frequencia/issues/5) (filho do mapa [#1](https://github.com/Alyssonln/frequencia/issues/1)).
Data da pesquisa: dezembro de 2026. Fontes: documentação oficial em supabase.com e repositórios oficiais no GitHub.

**Pergunta:** como um programa desktop do Empregador, sem backend próprio, envia e recupera arquivos de backup do banco local (provavelmente um arquivo SQLite) no Supabase Storage com segurança? Que SDKs existem para .NET e JS, que chave usar, quais são os limites do plano gratuito e como guardar e listar versões para restaurar?

Este documento só reúne fatos. A política de backup (frequência, retenção, quando restaurar) fica para o ticket de grilling.

---

## 1. SDKs e APIs

### .NET (C#)

- O pacote NuGet `Supabase` é o cliente unificado (`dotnet add package Supabase`). O Storage também é publicado como o pacote separado `Supabase.Storage`. O repositório [supabase/supabase-csharp](https://github.com/supabase/supabase-csharp) diz que é "The official C# client for Supabase, maintained by Supabase". O endereço antigo, `supabase-community/supabase-csharp`, leva a ele.
- Os pacotes têm como alvo **.NET Standard 2.1**. Isso cobre .NET Core 3.0+ e .NET 5+, MAUI, Xamarin e Unity. O README não cita WinForms nem WPF, mas os dois rodam em .NET 5+ e consomem .NET Standard 2.1. Isso é uma inferência, não uma afirmação da doc. Fonte: [README do supabase-csharp](https://github.com/supabase/supabase-csharp).
- Principais chamadas ([referência C#: upload](https://supabase.com/docs/reference/csharp/storage-from-upload), [download](https://supabase.com/docs/reference/csharp/storage-from-download)):
  - `supabase.Storage.From("bucket").Upload(caminhoLocal, "nome/remoto", new FileOptions { CacheControl = "3600", Upsert = false })`. Aceita um callback `onProgress`. Exige `insert` em `storage.objects`.
  - `supabase.Storage.From("bucket").Download("nome/remoto")` devolve bytes e também aceita callback de progresso. Exige `select` em `storage.objects`.
  - A navegação da referência C# também lista "List all files in a bucket", "List files (v2)", "Create signed upload URL" e "Upload to a signed URL".
- Não encontrei, na doc do C#, suporte documentado a **versionamento de objetos** (seção 4). A página de versionamento só mostra exemplos em JS.

### JavaScript/TypeScript (para Tauri ou Electron)

- `@supabase/supabase-js` com `supabase.storage.from(bucket)` ([referência JS](https://supabase.com/docs/reference/javascript/storage-from-upload)):
  - `upload(path, fileBody, { cacheControl, contentType, contentEncoding, upsert, metadata })`. O bucket precisa existir antes.
  - `list(path?, { limit (padrão 100), offset, sortBy, search })` devolve `name`, `id`, `created_at`, `updated_at`, `last_accessed_at` e `metadata` (o tamanho fica em `metadata.size`). Pastas vêm com `id === null`. Fonte: [list](https://supabase.com/docs/reference/javascript/storage-from-list).
  - `download(path, { versionId? })`, `createSignedUrl(path, expiresIn)`, `createSignedUploadUrl(path)` (a URL vale **2 horas**, segundo a [referência](https://supabase.com/docs/reference/javascript/storage-from-createsigneduploadurl)) e `uploadToSignedUrl`.
  - Versionamento: `listV2`, `info`, `move` com `sourceVersionId`, `updateBucket`, `updateBucketLifecycle`. Detalhes na seção 4.

### API HTTP / S3

- Os SDKs envolvem a Storage API REST. Um bucket privado também pode ser lido com `GET https://<projeto>.supabase.co/storage/v1/object/authenticated/<bucket>/<arquivo>` e o header `Authorization` do usuário ([Serving downloads](https://supabase.com/docs/guides/storage/serving/downloads)).
- Existe um endpoint compatível com S3. As **S3 access keys** "provide full access to all S3 operations across all buckets and bypass RLS policies" e são "meant to be used only on the server". Com um **session token** (o JWT do usuário), o acesso S3 respeita a RLS e pode ser usado pelo cliente ([S3 auth](https://supabase.com/docs/guides/storage/s3/authentication)). O S3 ainda **não** suporta versionamento.

### Tamanho de upload: padrão vs resumível

- Upload padrão: é "ideal for small files that are not larger than 6MB". Acima de 6 MB, a recomendação é o upload resumível (TUS) ([Standard uploads](https://supabase.com/docs/guides/storage/uploads/standard-uploads)). O arquivo SQLite da Ata de frequência de uma empresa pequena deve ficar bem abaixo disso, mas não medi.

---

## 2. Qual chave/autenticação usar num app instalado

Contexto: tudo o que vai dentro do instalador pode ser extraído. A doc diz que as chaves publicáveis não protegem contra engenharia reversa, inspeção de rede nem man-in-the-middle ([API keys](https://supabase.com/docs/guides/api/api-keys)).

| Opção | Como funciona | Risco com a chave embutida no app |
|---|---|---|
| **service_role / secret key (`sb_secret_...`)** | Ignora toda a RLS. "Service keys entirely bypass RLS policies, granting you unrestricted access to all Storage APIs" ([Access control](https://supabase.com/docs/guides/storage/security/access-control)). | **Proibido pela doc**: a chave nunca deve ir para "a shipped application". Pacotes desktop contam como aplicação distribuída. Quem extrair a chave ganha controle total do projeto (banco, storage e auth). O bloqueio por `User-Agent` só vale para navegadores. A única saída depois de um vazamento é rotacionar a chave. |
| **S3 access keys** | Acesso total a todos os buckets e ignoram a RLS. | Mesmo risco da service_role. A doc diz para usá-las só no servidor. |
| **anon / publishable key (`sb_publishable_...`) sem login, com policies para o role `anon`** | O app usa só a chave pública. As policies de `storage.objects` liberam o role `anon` num bucket ou pasta. | A chave é pública por design. O problema é a policy: qualquer pessoa que tiver a chave e a URL do projeto (ambas extraíveis do app) pode fazer tudo o que a policy permite ao `anon`. Se ela permitir select, qualquer um baixa os backups com os dados dos Funcionários. Se permitir insert ou update, qualquer um sobrescreve ou enche o bucket e gasta a cota. |
| **publishable key + login de um usuário dedicado (e-mail/senha no Supabase Auth)** | O app faz `signInWithPassword`, recebe um JWT com role `authenticated` e as policies filtram por `auth.uid()`, por exemplo a pasta igual ao id do usuário ou `owner_id = auth.jwt()->>'sub'`. | É o modelo que a doc recomenda para clientes. A chave embutida sozinha não dá acesso aos arquivos: também é preciso a senha (ou a sessão salva no PC). O risco passa a ser onde e como a sessão ou senha fica guardada no PC, e a necessidade de **desligar o cadastro público** (sign-up) para que ninguém crie outro usuário. Isso não foi verificado em detalhe nesta pesquisa. |
| **publishable key + login anônimo** | `signInAnonymously` dá o role `authenticated` com `is_anonymous = true` ([Anonymous sign-ins](https://supabase.com/docs/guides/auth/auth-anonymous)). | O usuário anônimo "loses access to their account when they sign out", ou ao trocar de dispositivo. Com isso o **restore num PC novo fica impossível**, o que contraria o objetivo. A doc também alerta para abuso e recomenda CAPTCHA. |
| **Signed upload URLs** | Uma URL que permite um upload sem outra autenticação por **2 h**. Policies não são checadas no upload por signed URL ([Access control](https://supabase.com/docs/guides/storage/security/access-control)). | A URL precisa ser **gerada por alguém com permissão**. A doc mostra isso "on the Server, for example with Edge Functions". Sem backend, o próprio app teria de gerá-la, e então já teria a permissão de que a URL deveria poupá-lo. Só faz sentido com uma Edge Function como mini-backend, que guarda a secret key do lado do servidor. |

Outros fatos de segurança:
- Sem policies, o Storage **não permite upload** em nenhum bucket: "By default Storage does not allow any uploads to buckets without RLS policies".
- `upsert` exige, além de `INSERT`, as permissões `SELECT` e `UPDATE`.
- Um bucket **público** dispensa policy para download pela URL pública. Um bucket de backup deve ser privado.
- Não dá para revogar uma signed URL específica. Ela só perde a validade se o objeto for apagado, movido ou renomeado, ou se a chave de assinatura for rotacionada ([Serving downloads](https://supabase.com/docs/guides/storage/serving/downloads)).
- Linha do tempo das chaves: as chaves legadas `anon` e `service_role` (JWTs `eyJ...`) convivem com as novas `sb_publishable_`/`sb_secret_`. A Supabase planeja **descontinuar as legadas no início de 2027** ([API keys](https://supabase.com/docs/guides/api/api-keys)). Um app novo deve nascer com a publishable key.

---

## 3. Limites do plano gratuito

Fontes: [Pricing](https://supabase.com/pricing), [File limits](https://supabase.com/docs/guides/storage/uploads/file-limits), [Pausing](https://supabase.com/docs/guides/platform/free-plan-pausing), [Billing FAQ](https://supabase.com/docs/guides/platform/billing-faq).

| Item | Free |
|---|---|
| Armazenamento de arquivos | **1 GB** |
| Tamanho máximo por arquivo | **50 MB**. O limite global "can't exceed 50 MB" no Free. Também dá para definir um limite por bucket, desde que não passe do global. |
| Egress | **5 GB** + 5 GB de egress em cache |
| Banco Postgres | 500 MB por projeto |
| Projetos ativos | 2 |
| Pausa | "Free projects are paused after 1 week of inactivity" |

**Pausa por inatividade:**
- O projeto é considerado inativo quando "does not receive sufficient user database activity over the past week". Poucas requisições diárias costumam bastar. A Supabase manda um e-mail cerca de uma semana antes da pausa.
- **Não ficou claro na doc** se chamadas apenas à Storage API contam como "atividade de banco". Elas consultam a tabela `storage.objects` por baixo, mas a doc não diz isso. Ponto a validar na prática.
- Enquanto o projeto está pausado, a API fica indisponível. Na prática, **o app não consegue fazer backup nem restore até alguém clicar em "Resume project"** no Dashboard.
- Depois de retomado, o projeto "will return to its previous state, including data and configurations".
- Janela de restauração: "You can restore a paused project for up to 1 year after it was paused". Uma regra antiga, de 2024, era de 90 dias. Passado esse prazo não dá mais para restaurar pelo Studio, mas ainda é possível **baixar o backup do banco e todos os objetos do Storage** pela Project Overview, até o projeto ser apagado ([Restore after pause](https://supabase.com/docs/guides/troubleshooting/restore-project-after-90-days-pause)).
- Projetos pagos (Pro) não são pausados.

**Estouro de cota no Free:** primeiro vem um aviso, depois um período de carência. Se o uso continuar acima do limite, aplica-se a Fair Use Policy, com medidas como pausar projetos, deixar o banco em modo somente leitura ou responder 402 às requisições da API. Essas medidas valem para todos os projetos da organização. Num segundo estouro não há nova carência. Não há cobrança no Free.

---

## 4. Como guardar e listar versões para restore

### Opção A: um nome de objeto por backup (sem versionamento)

- Cada backup vai para um caminho novo, por exemplo `backups/<id>/frequencia-2026-12-07T18-30-00Z.db`. Depois é só usar `list` (ordenado por `created_at` ou pelo nome) para escolher qual baixar.
- A própria doc recomenda subir para um caminho novo em vez de sobrescrever, porque a CDN demora para propagar mudanças e pode servir conteúdo antigo ([Standard uploads](https://supabase.com/docs/guides/storage/uploads/standard-uploads)).
- Por padrão, subir para um caminho que já existe retorna `400 Asset Already Exists`. Com `upsert: true` (ou o header `x-upsert: true`) o arquivo é sobrescrito, e aí exige `SELECT` e `UPDATE` nas policies.
- Funciona igual em C# e JS, e não depende de recurso em alpha.
- Para não estourar 1 GB, o app (ou alguém) precisa apagar os backups antigos. Apagar sem versionamento é permanente: "Deleting an object removes it permanently" ([Delete objects](https://supabase.com/docs/guides/storage/management/delete-objects)).

### Opção B: versionamento de objetos do bucket (alpha)

- Status: **"Object versioning is currently in public alpha"**. A doc não diz em quais planos está disponível ([Object versioning](https://supabase.com/docs/guides/storage/buckets/object-versioning)).
- Para ativar, use `createBucket`/`updateBucket` com `versioningStatus: 'ENABLED'`. Depois só é possível suspender (`SUSPENDED`), nunca voltar para `DISABLED`.
- Para listar as versões de um arquivo, use `listV2` com `exactMatch: true`, `noncurrentVersions: 'include'` e `deleteMarkers: 'include'`. Para baixar uma versão específica, passe `versionId` em `download`/`createSignedUrl`. Para restaurar, use `move` com `sourceVersionId`.
- Com versionamento, apagar um objeto só adiciona um delete marker e as versões antigas continuam recuperáveis.
- **Lifecycle policies** (também em alpha) expiram versões não correntes com `noncurrentDays` (mínimo 1) e `newerNoncurrentVersions` (mantém as N mais novas, de 1 a 100). Rodam cerca de uma vez por dia, e o que expira não volta ([Lifecycle](https://supabase.com/docs/guides/storage/buckets/lifecycle-policies)).
- Versões guardadas **contam na cota de armazenamento**.
- Limitações: só vale para buckets de arquivos. Não funciona via S3. Os exemplos são apenas em JS. Não encontrei suporte documentado no SDK C#.

---

## Pontos de atenção (para o ticket de política, sem decidir nada aqui)

1. **Nunca** embutir a secret/service_role key nem S3 access keys no instalador.
2. Com a publishable key, toda a segurança está nas policies de `storage.objects`. Uma policy aberta para `anon` expõe os dados dos Funcionários a quem extrair a chave do app.
3. Login anônimo não serve para restaurar num PC novo, porque a conta se perde junto com o PC.
4. Signed upload URLs pressupõem algo do lado do servidor (como uma Edge Function) para gerá-las.
5. Pausa após 1 semana sem atividade: o backup pode falhar sem ninguém perceber até o projeto ser retomado. O app precisa detectar e avisar o Empregador.
6. Limites relevantes: 50 MB por arquivo, 1 GB no total e 5 GB de egress por mês. A retenção precisa ser calculada sobre o tamanho real do arquivo SQLite.
7. Versionamento nativo está em alpha e documentado só para JS. Nomes únicos por backup funcionam em qualquer stack.
8. Copiar um arquivo SQLite aberto pode gerar um backup inconsistente. Não foi pesquisado aqui. Vale um ticket ou nota à parte sobre como gerar uma cópia consistente, por exemplo com a API de backup do SQLite ou `VACUUM INTO`.
9. Não verificado nesta pesquisa: como desligar o sign-up público, quanto tempo dura a sessão salva no PC e quais permissões exatas `createSignedUploadUrl` exige.
