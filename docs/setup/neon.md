# Set up Neon

This creates one Neon project with two branches:

| Branch | Used by | Contains |
|---|---|---|
| `production` | Prod | Real data |
| `dev` | Dev | The same tables, but no data. New accounts start with sample lists |

Each branch gets two database roles. `sprout_owner` runs migrations, and `sprout_app` is the limited role the API uses.

Everything here works on Neon's free plan. Have a password manager open, because you will save four connection strings.

## 1. Create the project

1. In the [Neon Console](https://console.neon.tech), click **New Project**.
2. Enter these settings:
   - **Project name:** `sprout`
   - **Region:** AWS US West 2 (Oregon), the same region as the API
   - **Postgres version:** 18, under **Postgres database**
3. Leave the other services off, including **Neon Auth**. Sprout uses Cognito.
4. Click **Create project**.
5. Open **Branches** and check that the default branch is called `production`. Rename it if not.

## 2. Create the owner role and database

On the `production` branch:

1. Under **Postgres database**, open **Roles** and click **Add role**. Name it `sprout_owner`.
2. Save the password, which is shown only once.
3. Open **Databases** and click **Add database**. Name it `sprout`, and choose `sprout_owner` as the owner.

## 3. Create the dev branch

Do this before adding any real data.

1. Open **Branches** and click **New branch**.
2. Choose `production` as the **Parent branch**, and name the new branch `dev`.
3. Select **Schema only**. The other options copy production data.
4. **Uncheck "Automatically delete branch after".** It is on by default, and would permanently delete the branch and its data after one day. Dev would then stop working.
5. Click **Create**, then open the branch and check that it shows no expiry date.
6. On the `dev` branch, check that the `sprout_owner` role and `sprout` database exist. If either is missing, repeat step 2 there.
7. Under **Roles**, choose **Reset password** for `sprout_owner`, so that dev and prod have different passwords. Save the new one.

## 4. Create the app role on both branches

Do this once on `production` and once on `dev`.

1. Open the **SQL Editor**. Select the branch, the `sprout` database and the `sprout_owner` role.
2. Replace the placeholder with a long random password, then run:

   ```sql
   CREATE ROLE sprout_app WITH LOGIN PASSWORD 'replace-with-a-long-random-password';

   GRANT CONNECT ON DATABASE sprout TO sprout_app;
   GRANT USAGE ON SCHEMA public TO sprout_app;

   -- Tables that already exist
   GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO sprout_app;
   GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO sprout_app;

   -- Tables that future migrations create
   ALTER DEFAULT PRIVILEGES FOR ROLE sprout_owner IN SCHEMA public
     GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO sprout_app;
   ALTER DEFAULT PRIVILEGES FOR ROLE sprout_owner IN SCHEMA public
     GRANT USAGE, SELECT ON SEQUENCES TO sprout_app;
   ```

3. Under **Roles**, choose **Reset password** for `sprout_app` and save the new password. This replaces the one you typed into the editor.

## 5. Save the connection strings

Click **Connect** on each branch and choose the `sprout` database. Use the **Connection pooling** toggle to get the right host:

| Save as | Branch | Role | Connection pooling |
|---|---|---|---|
| Prod app | `production` | `sprout_app` | On |
| Prod migrations | `production` | `sprout_owner` | Off |
| Dev app | `dev` | `sprout_app` | On |
| Dev migrations | `dev` | `sprout_owner` | Off |

Pooled hosts contain `-pooler`. Migrations need the direct host, because they can fail through the pooler.

Neon shows a `postgresql://` URL, but .NET needs this format:

```
Host=<host>;Database=sprout;Username=<role>;Password=<password>;SSL Mode=VerifyFull;Channel Binding=Require
```

Keep the four strings in your password manager. The app and migrations read them from AWS, where [aws.md](aws.md#6-save-the-settings) saves them. Never commit them, because this repo is public.

## 6. Check it works

In the SQL Editor, run this on each branch:

```sql
SELECT rolname FROM pg_roles WHERE rolname LIKE 'sprout_%';
```

It should list `sprout_app` and `sprout_owner`. There are no tables yet, because the first migration creates them.

## 7. Back up production

Backups are manual. Neon's free plan can only restore the last 6 hours, so data lost before that is gone unless you have a backup.

Back up before any migration that changes or removes data, and about once a month.

**Before a migration:** in the Neon Console, open **Backup & Restore** on the `production` branch and click **Create snapshot**. The free plan keeps one manual snapshot, so delete the old one first.

**To keep a copy outside Neon:** with Docker running, open a terminal in a private folder outside this repo. When asked, paste the **Prod migrations** connection, in the `postgresql://` format Neon shows. What you paste is hidden, and is not kept in your command history.

```powershell
$env:SPROUT_DB = Read-Host "Prod migrations" -MaskInput
$file = "sprout-$(Get-Date -Format yyyy-MM-dd).dump"
docker run --rm -e SPROUT_DB -v "${PWD}:/backup" postgres:18 sh -c "pg_dump -Fc -d `"`$SPROUT_DB`" -f /backup/$file"
```

The file contains real data, so never commit it. `.gitignore` blocks `*.dump` files as a safety net.

### Test a backup

This restores the file into a temporary database on your computer. Prod is not touched. Use the same terminal, or set `$file` to the backup's name.

```powershell
docker run -d --rm --name sprout-restore -e POSTGRES_PASSWORD=restore -v "${PWD}:/backup" postgres:18
Start-Sleep 10 # Postgres takes a few seconds to start
docker exec sprout-restore createdb -U postgres sprout
docker exec sprout-restore pg_restore -U postgres -d sprout --no-owner --no-acl --exit-on-error "/backup/$file"
docker exec sprout-restore psql -U postgres -d sprout -c "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM todo_lists) AS lists, (SELECT count(*) FROM todo_items) AS items"
docker stop sprout-restore # also deletes the temporary database
```

It worked if there are no errors, and the same `SELECT` gives the same numbers in Neon's SQL Editor on `production`.

### Restore production from a file

**This replaces everything in prod with what is in the file.** For something that went wrong in the last 6 hours, use **Backup & Restore** in Neon instead. Otherwise, create a snapshot first, set `$env:SPROUT_DB` and `$file` as above, then run:

```powershell
docker run --rm -e SPROUT_DB -v "${PWD}:/backup" postgres:18 sh -c "pg_restore --clean --if-exists --no-owner --no-acl --single-transaction -d `"`$SPROUT_DB`" /backup/$file"
```

If anything fails, nothing is changed. Don't do this if a migration has run since the file was made, because the tables would no longer match. Restore the file into a temporary database as above, and copy across what you need.

## 8. Create an API key for usage figures

The daily telemetry job uses the key to save compute hours and storage. Without it, the job skips those two figures.

1. In the Neon Console, open the organization's **Settings**, then **API keys**.
2. Click **Create new**, select **Project-scoped** and choose `sprout`. Don't use a personal or organization key, because those can reach every project.
3. Save it in your password manager. It is shown only once.
4. Copy the **Project ID** from the project's **Settings**, under **General**.
5. Save both in AWS, once for dev and once for prod. Use the `Save-SproutSetting` function from [aws.md](aws.md#6-save-the-settings), one line at a time:

   ```powershell
   Save-SproutSetting "telemetry/Neon/ProjectId"
   Save-SproutSetting "telemetry/Neon/ApiKey"
   ```

The key cannot delete the project, but it can change what is inside it, so treat it like a database password. Only the telemetry job can read it.

## If the dev branch is deleted

The dev site shows an error when you sign in. The API's logs show `28P01` (wrong password), even though the saved connection string has not changed. The data is lost, but you can rebuild the rest:

1. Check under **Branches** that `dev` is really gone.
2. Repeat [step 3](#3-create-the-dev-branch), and step 4 on `dev` only. If step 4 says that `sprout_app` already exists, leave out the `CREATE ROLE` line and run the rest.
3. Save the two new `dev` connection strings from step 5 in AWS, over the old ones: [aws.md](aws.md#6-save-the-settings). Paste them without quotes. Check that both hosts belong to `dev`, because the next deployment creates tables wherever the migrations string points.
4. In GitHub, rerun the latest **CI** run on `main`. It creates the tables, and checks that the API can use them.

## Good to know

- **Neon emails you** when the project reaches 80% and 100% of a free plan limit.
- **Schema changes reach both branches through migrations.** Don't rely on `dev` picking up changes made on `production`.
- **Never restore `dev` from `production`.** A restore copies the data as well as the tables.
- **Free plan limits are shared by both branches:** 100 compute hours a month and 1 GB of storage. If the compute hours run out, both databases stop until the next month.
- **Databases sleep after 5 minutes idle,** so the first request after a break is slower. This can't be turned off on the free plan.

Neon docs: [schema-only branches](https://neon.com/docs/guides/branching-schema-only), [roles](https://neon.com/docs/manage/roles), [plan limits](https://neon.com/docs/introduction/plans), [API keys](https://neon.com/docs/manage/api-keys)
