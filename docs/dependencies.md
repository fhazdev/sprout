# External dependencies

Everything Sprout relies on that is not in this repo. Update this list in the same pull request that adds or removes a dependency. Versions live in the package manifests.

Some of these are planned in [plan.md](plan.md) and not installed yet.

## Services

| Service | Used for |
|---|---|
| AWS | Hosting: CloudFront, S3, API Gateway, Lambda, Cognito, SSM, Certificate Manager, CloudWatch, SNS, EventBridge Scheduler, Budgets |
| Neon | Postgres for dev and prod |
| Google Cloud | OAuth client for Google sign-in |
| Google Play Console | Android internal testing |
| Google Fonts | Caprasimo and Figtree |
| Cloudflare | DNS for `franciscoherrera.me` |
| GitHub | Code, pull requests, Actions, Copilot code review |
| SonarQube Cloud | Code quality checks |

## API

| Package | Used for |
|---|---|
| EF Core, Npgsql, dotnet-ef | Database access and migrations |
| FluentValidation | Command validation |
| Serilog | Structured logging |
| ASP.NET Core JwtBearer | Checks Cognito access tokens |
| ASP.NET Core OpenApi | API document, used to generate the clients |
| Scalar | API reference page in development |
| Amazon.Lambda.AspNetCoreServer.Hosting | Running ASP.NET Core on Lambda |
| Amazon.Lambda.RuntimeSupport, Microsoft.Extensions.Hosting | Running the daily telemetry job on Lambda |
| AWS SDK for .NET (SSM) | Reading settings from Parameter Store |
| AWS SDK for .NET (Cognito) | Deleting someone's sign-in with their account |
| AWS SDK for .NET (CloudWatch Logs, Budgets) | Daily telemetry job |
| xUnit, Shouldly, NSubstitute | Tests |
| Microsoft.Testing.Extensions.CodeCoverage | Test coverage |
| ASP.NET Core Mvc.Testing, Testcontainers | API integration tests on real Postgres |

## Web

| Package | Used for |
|---|---|
| React, React Router | UI and routing |
| TanStack Query | Server data and caching |
| Tailwind CSS | Styling |
| AWS Amplify (Auth only) | Cognito sign-in |
| openapi-typescript | API types. It needs TypeScript 5, so it has its own folder, `web/api-types` |
| Vite, TypeScript, Biome | Build, types, linting |
| Vitest, Testing Library, jsdom | Component tests |
| Playwright | End-to-end tests |

## Android

| Package | Used for |
|---|---|
| Jetpack Compose, Activity, Lifecycle, Navigation | UI |
| Room | Offline cache |
| AWS Amplify (Auth only) | Cognito sign-in |
| OpenAPI Generator | API client |
| Kotlin coroutines | Waiting for the network and sign-in |
| Desugar JDK Libs | Newer Java features on older phones, which Amplify needs |
| JUnit, org.json | Tests |

## Tooling

| Tool | Used for |
|---|---|
| Terraform, with its AWS and Archive providers | AWS infrastructure |
| AWS CLI | Deployments, and setting up AWS by hand |
| PowerShell 7 | Setting up AWS by hand |
| Docker | Local Postgres and tests |
| Google Chrome | End-to-end tests |
| Android SDK, JDK, Gradle and its Android plugin | Building the Android app |
| dotnet-sonarscanner | Sends results to SonarQube Cloud from CI |
| GitHub Actions from GitHub, AWS, HashiCorp and SonarSource | Steps in CI and deployments |
