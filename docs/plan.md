# Sprout plan

Sprout is an app for shared todo lists. A list has a **type**, and the type owns an ordered set of **categories**. That order is the sort for every list of the type, so re-ordering categories once re-groups every list at once. A type also says whether its items have quantities, as groceries do.

This is a rebuild of [todo-app](https://github.com/fhazdev/todo-app) on a serverless AWS stack, with a native Android app added. The domain rules, API behaviour, tests, web screens and design are ported. Sign-in, migrations and hosting are replaced.

## Decisions

| Area | Decision |
|---|---|
| Repo | Public monorepo, MIT licence |
| API | .NET 10 REST API, minimal APIs, under `/api/v1` |
| Architecture | Vertical slices inside Clean Architecture, CQRS without MediatR |
| Data | Postgres, EF Core 10 code-first migrations |
| Sign-in | Google only, through Amazon Cognito |
| Access | Allowlist, enforced by the API |
| Web | React 19, TypeScript, Vite, Tailwind 4, TanStack Query, Biome |
| Android | Kotlin, Jetpack Compose, Room for offline reading |
| Hosting | AWS `us-west-2`, separate dev and prod accounts, Terraform |
| Database hosting | Neon: `production` branch, plus a schema-only `dev` branch |
| Domains | `sprout.franciscoherrera.me`, `sprout-dev.franciscoherrera.me` |
| Delivery | Every change goes through a pull request |
| Tests | xUnit, API integration tests on real Postgres, Vitest, Playwright |
| Code quality | SonarQube Cloud, free plan |
| Telemetry | CloudWatch Logs, daily totals in Postgres, report page for the app owner |

```
api/       .NET solution
web/       React app
mobile/    Android app
infra/     Terraform
docs/      this plan, setup guides, dependency list
design/    Organic design system and reference screens
```

## API architecture

Clean Architecture sets which project may depend on which. Vertical slices set how code is organised inside them: by use case, not by technical type.

```
api/
  src/
    Sprout.Domain/            entities and rules, no dependencies
    Sprout.Application/
      Abstractions/           ICommand, IQuery, handlers, IAppDbContext, ICurrentUser
      Decorators/             logging, validation
      Errors/                 not found, conflict, not approved
      Features/
        Items/
          AddItem/            command, handler, validator, response
          SetItemCompleted/
        Lists/
          GetList/            query, handler, response
    Sprout.Infrastructure/    EF Core, migrations, Cognito, settings from AWS
    Sprout.Api/
      Features/
        Items/AddItem.cs      one endpoint per use case
    Sprout.TelemetryJob/      runs the CollectTelemetry command once a day
  tests/
    Sprout.UnitTests/
    Sprout.IntegrationTests/  API and handlers on real Postgres
```

Dependencies point inwards: `Api -> Infrastructure -> Application -> Domain`. The telemetry job is a second program beside the API, with its own access to AWS. Endpoints stay in `Sprout.Api` so that Application never references ASP.NET Core. The folder names match, so a slice is easy to follow across the two projects.

### Commands and queries

CQRS here means separate models for writing and reading. It needs a few interfaces and no library, as described in [Stop Conflating CQRS and MediatR](https://milanjovanovic.tech/blog/stop-conflating-cqrs-and-mediatr).

```csharp
public interface ICommand;
public interface ICommand<TResult>;
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task Handle(TCommand command, CancellationToken ct = default);
}

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken ct = default);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken ct = default);
}
```

- **Commands** load domain entities, apply rules and save.
- **Queries** project straight to response models with no change tracking. They never return or modify entities.
- **Endpoints** inject the handler they need, so you can navigate from an endpoint directly to its code.
- **Handlers do not call other handlers.** Logic shared by slices moves to the domain or a small Application service.
- **Validation and logging** are decorators around the handlers. Logging wraps every handler, and validation wraps commands.
- **Registration is explicit,** using the built-in dependency injection. Each feature lists its handlers through small helpers such as `AddCommandHandler<TCommand, TResult, THandler>()`, which also apply the decorators. A test checks that no handler was missed.

## Sign-in and access

1. The app sends the user to Google through Cognito, using the authorization code flow with PKCE.
2. API Gateway checks the Cognito access token on each request. The API checks it again, so it is safe without the gateway.
3. The app calls `POST /api/v1/sign-in` when it starts. The first time, the API gets the person's email from Cognito's user info endpoint. It must be verified and on the allowlist before an account is created. No other endpoint creates accounts.
4. Anyone else gets a 403 with the code `not_approved`, and the app shows a "not approved" screen.

Allowlist rules:

- Approved emails live in an `approved_emails` table.
- The app owner's email comes from configuration and is never committed. The owner is always approved.
- When the app owner invites someone to a list, that person is approved automatically.
- Other people can only invite emails that are already approved.
- The API checks approval on every request, so removing someone takes effect immediately.

Removing an approval has no screen yet. It is a row deleted from `approved_emails` by hand.

**Deleting an account** (`DELETE /api/v1/account`) removes:

- The person's account, lists and types. People they shared those lists with lose them too.
- Their approval, and invitations still waiting for them. They need a new invitation to come back, so an app that is still signed in elsewhere cannot create the account again. The app owner is the exception.
- Their Cognito user, which holds their name and email. This goes first, because it can be repeated if the rest fails. It is skipped in local development, which shares dev's user pool.

Items they added to other people's lists stay, without their name. Backups are not changed.

Someone who signs in without being approved still gets a Cognito user, with their name and email. Deleting it is done by hand.

The Cognito user pool (milestone 3) must:

- Map Google's `email`, `email_verified` and `name` to the user pool. Without `email_verified`, everyone is refused.
- Allow the `openid`, `email` and `profile` scopes, and not `aws.cognito.signin.user.admin`, which would let people change their own details, such as their email.

Because the email must be verified, only the person who owns an invited address can accept the invitation.

Android signs in through a browser tab. See [Android](#android). After the sign-in test in milestone 3, this was chosen over Android's native account picker:

- The picker gives the app a Google ID token, and Cognito has no documented way to exchange one for user pool tokens. Sprout would have to issue, renew and revoke its own sessions.
- The web app would have to leave Cognito too. Each user has one linked sign-in ID, so two sign-in systems would keep locking each other out.
- People only sign in about every 90 days, so a smoother sign-in gains little.

To keep a later change of sign-in provider small:

- Users have their own Sprout ID. The Cognito ID is only a linked field.
- Cognito code stays in one place in each app.
- Cognito-only features, such as groups and triggers, are not used.

## Hosting

```mermaid
flowchart LR
    U[Web and Android] --> CF[CloudFront]
    CF -->|"/*"| S3[S3: web app]
    CF -->|"/api/*"| GW[API Gateway HTTP API]
    GW --> L[Lambda: .NET 10 API]
    L --> N[(Neon Postgres)]
    U -->|sign in| C[Cognito]
    C --> G[Google]
```

- **Accounts:** the existing AWS account manages an AWS Organization with two member accounts, `sprout-dev` and `sprout-prod`.
- **Tags:** every resource gets `Project=Sprout`, `Environment` and `ManagedBy=Terraform` from the provider's default tags. Log groups are created in Terraform so that they are tagged too.
- **Region:** everything runs in `us-west-2`, except CloudFront certificates, which AWS requires in `us-east-1`.
- **DNS:** stays on Cloudflare. Each environment needs one CNAME to CloudFront, set to DNS only, and one to validate its certificate.
- **Secrets:** held in SSM Parameter Store. The API reads its own when it starts. Terraform's state also holds the settings that Terraform reads: the Google client ID and secret, and the alert address. The state is in a private, encrypted bucket in each account.
- **Two Terraform folders:** `infra/bootstrap` is applied by hand, once per account. It holds the state bucket, GitHub's access and the certificate. `infra` is the environment, and is applied by deployments.
- **GitHub's access:** pull requests can only read dev, and not its users, logs or database passwords. They can read dev's Google client secret, because a Terraform plan needs it. Deployments cannot change their own access, or give a role more access than they have.
- **API code:** Terraform creates the function, and each deployment replaces its code.
- **No VPC:** Neon is reached over TLS, which avoids paying for a NAT gateway.
- **Page routing:** a CloudFront Function serves the web app's routes. CloudFront's custom error pages would replace the API's real 404s with the home page.

## Environments

| | Local | Dev | Prod |
|---|---|---|---|
| Web and API | Vite and `dotnet run` | AWS `sprout-dev` | AWS `sprout-prod` |
| Database | Postgres 18 in Docker | Neon `dev` | Neon `production` |
| Sign-in | Dev Cognito pool | Dev Cognito pool | Prod Cognito pool |
| Data | Sample lists | Sample lists | Real lists |

Locally and on dev, each new account starts with three sample lists. The API adds them at the first sign-in.

AWS accounts and Google sign-in follow [setup/aws.md](setup/aws.md). Neon is created by hand, following [setup/neon.md](setup/neon.md). Its Terraform provider is in beta, and a bad plan could replace the production database.

## Delivery

1. **Pull request:** build, all [tests](#testing), Biome, SonarQube and a Terraform plan for dev. GitHub does not block a merge when a check fails, so look before merging.
2. **Merge to `main`:** deploys to dev, then runs the [deploy check](#testing). SonarQube does not hold up a deployment. Only the newest commit on `main` can be deployed, so a slow run or an old approval cannot bring back an earlier version.
3. **Prod:** promotes the same build after manual approval in GitHub, then runs the same check.

Each deployment applies Terraform, then the database migrations, the API and the web app. The steps are in `.github/workflows/deploy.yml`.

- **Branch rules:** `main` rejects direct pushes, force pushes and deletion. No approving review is required, because GitHub does not let authors approve their own pull requests.
- **Prod's Terraform plan** can only be made after you approve, because pull requests cannot read prod. The deployment stops if the plan would delete or replace anything.
- **One build for both environments:** the web app loads its settings from a `config.json` file at runtime.
- **No stored keys:** GitHub Actions signs in to AWS and SonarQube Cloud with OIDC.
- **Migrations:** an EF migration bundle runs before each deploy. Every migration must also work with the previous API version, which is still serving traffic at that point.
- **Automated code review:** GitHub Copilot reviews each pull request once. Its comments are advice and do not block merging.

## Testing

| Tests | Covers | Tools |
|---|---|---|
| Unit | Domain rules and validators, with no database | xUnit |
| API integration | HTTP requests through the real API to a real Postgres | xUnit, WebApplicationFactory, Testcontainers |
| Web | Components and hooks | Vitest, Testing Library |
| Android | Reading the API's answers, plus Android lint. More arrives with the screens in milestone 5 | JUnit |
| End to end | Main journeys through the web app, API and Postgres | Playwright |
| Infrastructure | Settings that differ between dev and prod, and GitHub's access | `terraform test`, with a simulated AWS |

- **API integration tests** have their own project. They cover success, validation and permissions for every endpoint. The handler tests ported from todo-app run here too, because its in-memory database skips Postgres constraints and SQL.
- **End-to-end tests** live in `web/e2e/` and stay few, because they are the slowest. They run in Chrome at desktop and phone sizes, with a database of their own in the local Postgres.
- **Sign-in is replaced in tests.** Google blocks automated browsers, so tests use a stand-in that exists only in test code and is never deployed. Real Google sign-in is checked by hand on dev.
- **After each deploy,** a short check confirms that the new web app is served, the API is healthy, and a request without a token is refused. It also checks that the sign-in page leads to Google. Playwright does this in a job of its own, which cannot use AWS. Before that, the deployment checks that the API can use its database, which wakes Neon. None of this counts as a visit.
- **When a Playwright test fails,** CI keeps its trace and screenshots. Tests only use sample data.

Journeys covered end to end:

1. Create a list, add items and tick them off.
2. Re-order a type's categories and see every list of that type re-group.
3. Invite someone, who then sees the shared list.
4. See the "not approved" screen when the account is not on the allowlist.
5. Delete an account, and need a new invitation to come back.
6. Open the report page as the app owner, and be refused as anyone else.

## Telemetry

Every operation is logged, and the app owner gets a report page in the web app. The page is not in the Android app. The aim is to run it at no cost.

### What is recorded

| Source | Recorded |
|---|---|
| API Gateway | Status and duration of every request, including those rejected before they reach the API |
| API | Route, status, duration, cold start and client version of every request |
| Handlers | Name, duration and outcome of every command and query |
| Database | Name, duration and rows returned or changed for every query, plus time spent waiting for Neon to wake |
| Web app | Visits, page load times and errors |

- **Trace ID:** every API log line for a request shares one, so an error can be followed from the request to its queries. API Gateway cannot log it, so it logs a request ID that the API's request line repeats.
- **Query names:** come from the slice, such as `GetList.Items`. A test fails if a query has no name.
- **Rows scanned:** Postgres only reports this through `EXPLAIN ANALYZE`, which runs the query again. Every read is measured locally and in tests. In dev and prod, only reads slower than 200 ms and a 5% sample are measured. Writes are never run twice, so they only report rows changed. Time spent measuring is left out of the logged times.
- **App version:** the web and Android apps send it with every request, as `X-Sprout-Client: web/1.4.0` or `android/1.4.0`.
- **Visits:** one per browser session, and a new one after 30 minutes idle. A session cookie holds only the time of last activity. Signed-out visitors count too, so this endpoint is public. It does not use the database.
- **Page loads:** the web app sends how long each one took, unless the page was in the background.
- **Browser errors:** the web app sends the type of an error that nothing caught, and its place in Sprout's own files, such as `index-B1x2.js:12:345`. It never sends the message, which can repeat what someone typed. Errors from browser extensions are left out, and each page sends 5 at most.
- **Public endpoints:** anyone can send visits, page loads and browser errors, so API Gateway allows one of each a second for everyone together, with bursts of 5. The API refuses times over 10 minutes and anything that is not a place in a script, and counts unknown types of error together as `Other`. The figures can still be inflated by someone who tries.
- **Privacy:** item text, emails, tokens, IP addresses and query values are never logged. The privacy page explains what is recorded, so update it whenever that changes.

### Log lines

The API writes one JSON object per line. The daily job tells them apart by their fields.

| Line | Fields |
|---|---|
| Request | `Method`, `Route`, `Status`, `Ms`, and when they apply `Code` (why it was refused), `Client`, `GatewayRequestId` and `ColdStart` |
| Command or query | `Operation`, `Outcome` (`Ok` or the type of error), `Ms` |
| Database query | `Query`, `Rows`, `Ms`, and when measured `Scanned`, `Indexes` and `FullScans`. A failed one has `Error` in place of `Rows` |
| Read that could not be measured | `MeasuredQuery`, `MeasureError`. The query itself worked, and has its own line |
| Unexpected error | `Exception`, with the types and stack traces but not the messages, which can hold private text |
| Page load | `PageLoadMs` |
| Browser error | `BrowserError` (its type) and `Place` |
| Slow connection | `ConnectMs`, when connecting takes 100 ms or more. It usually means that Neon was asleep |

A visit is the request line for `POST /api/v1/visits`.

All of them have the trace ID in `@tr`. Lambda reports its own cold start times.

### How it works

```mermaid
flowchart LR
    A[API and web app] --> L[CloudWatch Logs]
    L --> J[Daily job: Lambda]
    N[Neon usage, AWS spend] --> J
    J --> P[(Totals in Postgres)]
    P --> R[Admin page]
```

- **Detail** stays in CloudWatch Logs for 30 days in prod and 7 in dev.
- **Totals** are saved by a daily job in `telemetry_*` tables: by day for good, and also by hour for 90 days. Each day is saved in one go, and the job fills in any days it missed while their logs are still kept.
- **Days are in the app owner's time zone,** `America/Phoenix`. The job runs at 02:00 there, and only adds up days that have ended. Don't change the time zone once prod has totals, because the saved days would overlap with new ones. AWS and Neon start their own months in UTC.
- **Errors:** the newest 100 server errors of each day are kept for 90 days, with their trace ID, endpoint and exception type. The rest is in the logs.
- **Requests that never reached the API,** such as rejected sign-ins and rate-limited requests, come from API Gateway's log.
- **App versions** are counted when an approved person opens the app. The public endpoints accept any version, so theirs are not counted.
- **Reading logs is free,** because the job reads whole lines and does not use CloudWatch's own queries, which charge for the data they search.
- **Usage figures** come from Neon's API and from the AWS budget for all costs. If one cannot be read, the totals are still saved, and then the job fails so that its alarm goes off.
- **The page reads only Postgres,** so opening it costs nothing. Reports run up to yesterday, except database and table sizes, which are live.
- **Percentiles** are worked out from duration ranges saved with each total, because daily percentiles cannot be combined. The ranges are in `TelemetryTotal.cs`, and must not change once prod has totals.
- **Daily, not hourly:** each run wakes Neon and uses its free compute hours. In dev, the job only runs on demand: see [setup/aws.md](setup/aws.md#9-run-the-telemetry-job-on-dev).

### Report page

Only the app owner can open it, at `/report`, and the API enforces this. It covers the last 7, 30 or 90 days that the daily job has added up. Visits have their own chart, which can go back further.

| Section | Reports |
|---|---|
| Traffic | Visits by hour, day, week, month and year. Top 10 most called endpoints |
| Speed | Top 10 slowest endpoints. p50, p95 and p99 response times. Cold starts, split into Lambda and Neon |
| Errors | Error rate over time. Top 10 failing endpoints. Recent errors with their trace ID |
| Queries | Top 10 by longest run, by total time, and by rows scanned per row returned. Queries per request |
| Database | Size and growth. Top 10 largest tables. Tables read without an index. Indexes that may be unused |
| Access | Rejected sign-ins and rate-limited requests, as counts |
| Clients | Browser errors, page load times and Android versions in use |
| Limits | Neon compute hours and storage. AWS spend this month in the prod account |

Neon clears Postgres statistics whenever it sleeps, so the index reports use the query plans from the measured reads. Treat an unused index as a hint, not proof.

The free limits that it compares usage with are in `GetReportHandler.cs`.

### Email alerts

| Alert | Sent by |
|---|---|
| 5 or more server errors in 5 minutes, prod only | CloudWatch alarm |
| The daily job failed, prod only | CloudWatch alarm |
| Neon reaches 80% or 100% of a free limit | Neon, built in |
| CloudWatch costs reach $2 a month in prod or $1 in dev | AWS Budgets |
| All AWS costs reach $5 a month in either account | AWS Budgets |

The alert address is saved in SSM and is never committed.

### Cost

Expected cost is $0 a month. The estimate assumes 10,000 requests a month at about 5 KB of logs each. In the API's tests, a request logs 2.3 KB on average.

| Item | Expected use | Free each month |
|---|---|---|
| CloudWatch Logs: written, stored and searched | About 0.5 GB | 5 GB |
| CloudWatch alarms | 2 | 10 |
| Alert emails through SNS | A few | 1,000 |
| Scheduled runs | About 30 | 14 million |
| AWS Budgets | 4 | Unlimited without actions |
| Neon compute for the daily job | Under 1 hour | 100 hours, shared with the app |

AWS shares these free amounts between all accounts in the organization, including the existing one.

If the CloudWatch budget alert arrives, review telemetry and decide what to keep. The first things to cut are the sample rate, how long detail is kept, and per-query logs.

Avoided because they can cost money: custom CloudWatch metrics, the Cost Explorer API, X-Ray, CloudWatch RUM and paid monitoring services.

## Android

- Application ID: `me.franciscoherrera.sprout`. It cannot change after the first Play upload. Dev builds add `.dev` and install alongside.
- Lists are cached for reading offline. Changes need a connection.
- The API client is generated from the OpenAPI document, as is the web app's.
- Sign-in opens a browser tab, because Cognito uses a redirect. It goes straight to Google, and does not show Android's native account picker.
- Android has its own Cognito app client, with a 90-day session. Cognito counts from the first sign-in, so people sign in again every 90 days.
- If a session cannot be refreshed because the phone is offline, the app keeps showing cached lists and does not sign the user out.
- Signing out also clears the cached lists.
- Release goes to the Play internal testing track. The rule requiring 12 testers for 14 days applies only to production release.

## Risks

| Risk | Plan |
|---|---|
| Slow first request, because Lambda and Neon both sleep when idle | Measure on dev first. Consider SnapStart, which costs extra on .NET |
| Dev and prod share Neon's free 100 compute hours a month | Refresh when the app gains focus, with no background polling |
| Neon's free plan only restores the last 6 hours and has no scheduled backups | Manual backups, following [setup/neon.md](setup/neon.md#7-back-up-production) |
| Unexpected AWS cost | Budget alerts in each account, one of them for CloudWatch alone, and API throttling |
| Reading Neon usage needs an API key that can also change the project | Only the daily job can read the key, from SSM. It cannot delete the project |
| Play Console identity checks can be slow | Register during milestone 1 |

## Milestones

Each milestone is delivered as one or more pull requests.

1. **Foundations:** repo layout, CI, SonarQube, branch rules, local Postgres.
   *Done when a pull request runs every check.*
2. **API:** domain, slices, EF migrations, allowlist and telemetry logging, running locally. Delivered as three pull requests: domain and database, then slices with sign-in and the allowlist, then telemetry.
   *Done when the integration tests pass against real Postgres, and every query logs its name, duration, and rows scanned and returned.*
3. **Dev environment:** AWS accounts, Terraform, Cognito, Neon, sample lists, log retention, budget alerts, and an Android sign-in test.
   Delivered as three pull requests: Terraform, then deployments with migrations and sample lists, then the sign-in test.
   The test is a bare Android app that only signs in through Cognito on dev, tried on a real phone.
   *Done when an approved Google account can load the sample lists from the dev API, and the choice between Cognito and the native picker is made.*
4. **Web app:** ported screens, Google sign-in, "not approved" screen, privacy page, account deletion, visit tracking, daily telemetry job, report page and Playwright tests.
   Delivered as seven pull requests: sign-in and the ported screens, then editing items and renaming lists and types, then Playwright, then the privacy page, account deletion and visit tracking, then the daily telemetry job, then page load times, browser errors and the report page, then prod.
   *Done when every Playwright journey passes, prod is live at `sprout.franciscoherrera.me`, a test alert has reached your inbox, the report page shows real data, and a manual backup has been restored once as a test.*
5. **Android app:** all screens, offline reading, Play internal testing.
   *Done when the app installs from the Play internal testing link.*

## Manual setup

These need account access or payment, so they cannot be automated:

- [x] Create the Neon project: [setup/neon.md](setup/neon.md)
- [ ] Register for Play Console: $25, plus ID and Android device checks
- [x] Install the .NET 10 SDK
- [x] Install Android Studio, which includes a JDK
- [ ] Open Android Studio once and finish its setup, which installs the Android SDK and asks you to accept Google's licences
- [x] Create the SonarQube Cloud organization from GitHub
- [x] In SonarQube Cloud, turn off automatic analysis and turn on secretless analysis for GitHub Actions
- [x] Create the AWS Organization and the two member accounts: [setup/aws.md](setup/aws.md)
- [x] Set up dev, including its Google OAuth client and DNS records: [setup/aws.md](setup/aws.md#2-choose-the-account)
- [x] Let GitHub deploy to dev: [setup/aws.md](setup/aws.md#8-let-github-deploy)
- [ ] Set up prod in the same way, in milestone 4
- [ ] Create a Neon API key for usage figures, and save it for dev and prod: [setup/neon.md](setup/neon.md#8-create-an-api-key-for-usage-figures)
- [ ] Confirm the alert emails from AWS. No alarm emails arrive until you accept the subscription
