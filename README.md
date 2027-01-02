# Sprout

Shared todo lists, where a list has a **type** and the type owns an ordered set of
**categories**. Re-order the categories once and every list of that type re-groups.

> Status: in progress. The API and the web app run on dev and prod, and an Android app can sign in to them as a test. See the [plan](docs/plan.md).

Sprout uses the same visual design as [todo-app](https://github.com/fhazdev/todo-app):
the **Organic** design system. The app is mobile-first, laid out for a 412 × 892
Android viewport, and sits in a centred column of that width on a desktop browser.

---

## Design

Everything the design needs is in [`design/`](design/):

| File | What it is |
|---|---|
| `design/organic-system.css` | The Organic design system stylesheet, the source of truth for tokens |
| `design/tailwind-theme.css` | The same tokens as a Tailwind v4 `@theme`, ready to drop in as `src/index.css` |
| `design/_ds/` | The design system bundle |
| `design/reference-screens/` | Screens from todo-app, as reference for look and feel |

### Core tokens

| Token | Value | Use |
|---|---|---|
| `ground` | `#f5ead8` | Page background |
| `surface` | `#ebddc5` | Cards, headers, tab bar, inputs |
| `ink` | `#201e1d` | Text |
| `accent` | `#c67139` | Primary buttons, active tab, links |
| `accent-600` / `accent-700` | `#b2622d` / `#8c491a` | Hover / pressed |
| `accent-2` (moss) | `#7a8a5e` | Second accent |
| `divider` | `rgba(32,30,29,.16)` | Borders and rules |

### Type

- **Headings:** Caprasimo
- **Body:** Figtree 400 / 600 / 700

```html
<link rel="preconnect" href="https://fonts.googleapis.com" />
<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
<link
  rel="stylesheet"
  href="https://fonts.googleapis.com/css2?family=Caprasimo:wght@400&family=Figtree:wght@400;600;700&display=swap"
/>
```

### Shape and spacing

- Buttons and inputs are full pills (`radius 999px`), min-height 52px for buttons (44px for small ones), 50px for inputs.
- Cards use `radius 26px`, sheets `32px`.
- Spacing steps are multiples of 4.4px (`s1` to `s8`).
- Touch targets are at least 44px.

---

## Stack

| | |
|---|---|
| API | .NET 10, EF Core, vertical slices with Clean Architecture |
| Web | React 19, TypeScript, Vite, Tailwind 4 |
| Android | Kotlin, Jetpack Compose |
| Sign-in | Google, through Amazon Cognito |
| Hosting | AWS Lambda and CloudFront, managed with Terraform |
| Database | Neon Postgres |

The reasons are in the [plan](docs/plan.md), and the full list is in
[dependencies](docs/dependencies.md).

## Getting started

You need the .NET 10 SDK, Node 24 and Docker.

```powershell
docker compose up -d                          # Postgres on port 5434
dotnet tool restore                           # first time only
cd api; dotnet ef database update --project src/Sprout.Infrastructure --startup-project src/Sprout.Api; cd ..
dotnet run --project api/src/Sprout.Api       # API on http://localhost:5080
npm --prefix web install                      # first time only
npm --prefix web run dev                      # web app on http://localhost:5173
```

The web app passes `/api` requests to the API, so open <http://localhost:5173>.

Signing in uses dev's Google sign-in, but the lists come from your own database. To be let in, start the API with your own Google address:

```powershell
$env:Access__OwnerEmail = "you@example.com"; dotnet run --project api/src/Sprout.Api
```

### Telemetry job

This adds up dev's logs and saves the totals in your local database. It needs access to the dev AWS account: see [aws.md](docs/setup/aws.md). The first two lines lend your AWS sign-in to this terminal, for as long as that sign-in lasts.

```powershell
$env:AWS_REGION = "us-west-2"
aws configure export-credentials --profile sprout-dev --format powershell | Invoke-Expression
dotnet run --project api/src/Sprout.TelemetryJob
```

### Android

The Android app is only a sign-in test so far. It signs in with Google and shows your lists from dev.

1. Open Android Studio and finish its setup, including the Android 17 SDK.
2. Open the `mobile` folder in it.
3. On your phone, turn on **Developer options**, then **USB debugging**. Connect it with a cable and allow this computer.
4. Choose your phone at the top of Android Studio, and click **Run**.

### Checks

```powershell
cd api; dotnet format; dotnet test            # Docker must be running
cd web; npm run format; npm run build; npm test
cd web; npm run test:e2e                      # Docker must be running, and Chrome installed
cd mobile; ./gradlew assembleDebug testDebugUnitTest lintDebug
cd infra; terraform fmt -recursive; terraform init -backend=false; terraform validate; terraform test
cd infra/bootstrap; terraform init -backend=false; terraform validate; terraform test
```

GitHub Actions runs the same checks and SonarQube on every pull request.

The end-to-end tests in `web/e2e/` start the web app, the API and an empty database by themselves, on other ports than local development. Google blocks automated browsers, so a stand-in replaces sign-in. If one fails, open its trace with the `npx playwright show-trace` command it prints.

### Changing the API

The web app's types come from `api/openapi.json`. After changing an endpoint, update both:

```powershell
cd api; dotnet test                           # updates openapi.json, and fails once if it changed
cd web; npm run api-types
```

### Changing the database

Change the entities or their mapping, then create a migration and check what it does:

```powershell
cd api
dotnet ef migrations add <Name> --project src/Sprout.Infrastructure --startup-project src/Sprout.Api
```

The integration tests fail if a migration is missing.

## Layout

```
api/         .NET API and its tests
web/         React app
mobile/      Android app
infra/       Terraform
design/      Organic design system and reference screens
docs/        Plan, setup guides and dependency list
```

## Contributing

Every change goes through a pull request. Nothing is pushed directly to `main`.

## Licence

[MIT](LICENSE)
