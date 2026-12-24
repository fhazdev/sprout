# Set up Neon

This creates one Neon project with two branches:

| Branch | Used by | Contains |
|---|---|---|
| `production` | Prod | Real data |
| `dev` | Dev | The same tables, filled with sample data |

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
4. **Uncheck "Automatically delete branch after".** It is on by default and would delete the branch after one day.
5. Click **Create**.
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

Keep the four strings in your password manager. They move to AWS SSM Parameter Store in milestone 3. Never commit them, because this repo is public.

## 6. Check it works

In the SQL Editor, run this on each branch:

```sql
SELECT rolname FROM pg_roles WHERE rolname LIKE 'sprout_%';
```

It should list `sprout_app` and `sprout_owner`. There are no tables yet, because the first migration creates them.

## Good to know

- **Schema changes reach both branches through migrations.** Don't rely on `dev` picking up changes made on `production`.
- **Never restore `dev` from `production`.** A restore copies the data as well as the tables.
- **Free plan limits are shared by both branches:** 100 compute hours a month and 1 GB of storage. If the compute hours run out, both databases stop until the next month.
- **Databases sleep after 5 minutes idle,** so the first request after a break is slower. This can't be turned off on the free plan.
- **Restores only go back 6 hours.** Sprout's own nightly backup covers anything older, once milestone 4 is done.

Neon docs: [schema-only branches](https://neon.com/docs/guides/branching-schema-only), [roles](https://neon.com/docs/manage/roles), [plan limits](https://neon.com/docs/introduction/plans)
