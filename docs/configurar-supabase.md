# Configurar o Supabase para o backup

Feito uma única vez, pelo dev, no plano gratuito. Nada aqui é credencial: a senha do usuário de backup
só é digitada no programa, em "Configurar backup", e nunca vai para o repositório nem para este arquivo.

**Nunca** copie para o programa, para o `supabase.json` ou para o repositório a *secret key* (`sb_secret_...`),
a `service_role` ou chaves S3. O programa só precisa da **publishable key** (`sb_publishable_...`).

## 1. Criar o projeto

1. Em [supabase.com/dashboard](https://supabase.com/dashboard), **New project**.
2. Nome: `frequencia`. Região: **South America (São Paulo)** (`sa-east-1`).
3. Defina uma senha do banco (guarde no seu gerenciador de senhas; o programa não usa).
4. Plano **Free**. Aguarde o projeto ficar pronto.

## 2. Desligar o cadastro público

**Authentication → Sign In / Providers** (ou **Authentication → Settings**, conforme a versão do painel):
desligue **Allow new users to sign up** e salve. Assim ninguém cria outro usuário com a publishable key.

## 3. Criar o usuário de backup

**Authentication → Users → Add user → Create new user**:

- e-mail: um e-mail seu dedicado ao backup (ex.: `backup.frequencia@...`);
- senha forte (guarde no gerenciador de senhas; é ela que vai em "Configurar backup");
- marque **Auto Confirm User**.

## 4. Criar o bucket privado e as policies

**SQL Editor → New query**, cole e rode (**Run**):

```sql
-- Bucket privado: nada é público, tudo passa pelas policies abaixo.
insert into storage.buckets (id, name, public)
values ('backups', 'backups', false);

-- O usuário de backup só enxerga, envia e apaga arquivos na própria pasta: <id do usuário>/...
-- Sem policy de update: o programa nunca sobrescreve um backup.
create policy "backup: ler a propria pasta"
on storage.objects for select to authenticated
using (bucket_id = 'backups' and (storage.foldername(name))[1] = (select auth.uid()::text));

create policy "backup: enviar na propria pasta"
on storage.objects for insert to authenticated
with check (bucket_id = 'backups' and (storage.foldername(name))[1] = (select auth.uid()::text));

create policy "backup: apagar da propria pasta"
on storage.objects for delete to authenticated
using (bucket_id = 'backups' and (storage.foldername(name))[1] = (select auth.uid()::text));
```

Confira em **Storage**: o bucket `backups` aparece como privado, e em **Storage → Policies** as três policies.

## 5. Preencher o `supabase.json`

Copie `src/Frequencia.App/supabase.exemplo.json` para `src/Frequencia.App/supabase.json` (fica fora do git) e preencha:

- `Url`: **Project Settings → Data API → Project URL** (`https://<ref>.supabase.co`);
- `ChavePublicavel`: **Project Settings → API Keys → Publishable key** (`sb_publishable_...`);
- `Bucket`: `backups`.

O build copia o `supabase.json` para junto do `.exe`.

## 6. Verificar no programa

1. Abra o programa → **Configurar backup** → e-mail e senha do usuário do passo 3 → **Entrar**.
2. **Fazer backup agora**: o rodapé passa a mostrar "Último backup: <data e hora>".
3. No painel, **Storage → backups** mostra uma pasta com o id do usuário e o arquivo `frequencia-AAAA-MM-DD_HH-mm-ss.db`.

## O que foi configurado (para o PR)

- Projeto Free `frequencia` em `ca-central-1` (Canadá; o passo 1 sugere São Paulo, mas qualquer região serve), cadastro público desligado (conferido: `disable_signup: true`).
- Usuário dedicado de backup (e-mail/senha), confirmado manualmente.
- Bucket privado `backups`.
- Policies em `storage.objects` para `authenticated`: select, insert e delete só na pasta `auth.uid()`; sem update.
- Verificado em 07/12/2026: login em "Configurar backup", "Fazer backup agora" com o rodapé atualizado e o arquivo na pasta do usuário em Storage → backups.
