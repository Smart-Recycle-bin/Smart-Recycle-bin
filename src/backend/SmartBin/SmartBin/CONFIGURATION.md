# SmartBin Backend Configuration Guide

Never commit secrets, connection strings with credentials, SMTP passwords, JWT keys, OTP keys, Firebase credentials, or object-storage credentials into `appsettings.json`, `appsettings.Development.json`, or any tracked file.

Use `.env.example` (or `appsettings.Example.json`) as a non-secret schema reference.

## Local Development (`.env` or .NET User Secrets)

All backend secrets are centralized in a gitignored `.env` file (recommended at `src/backend/SmartBin/SmartBin/.env`, copied from `.env.example` at the repository root). `DotEnvLoader` loads `.env` before ASP.NET Core configuration initializes, without overwriting existing OS environment variables, and maps environment variable names directly to the existing `IConfiguration` paths.

| Env Variable (`.env`) | Existing Configuration Path | Required? | Purpose |
|---|---|---|---|
| `DATABASE_CONNECTION_STRING` | `ConnectionStrings:DefaultConnection` | Required | SQL Server connection string |
| `JWT_SECRET` | `Jwt:Key` | Required | HMAC-SHA256 signing key (min 32 UTF-8 bytes) |
| `JWT_ISSUER` | `Jwt:Issuer` | Default in `appsettings.json` | JWT issuer claim |
| `JWT_AUDIENCE` | `Jwt:Audience` | Default in `appsettings.json` | JWT audience claim |
| `JWT_EXPIRES_IN_MINUTES` | `Jwt:ExpiresInMinutes` | Default `15` | Access token lifetime in minutes |
| `JWT_REFRESH_TOKEN_EXPIRES_IN_DAYS` | `Jwt:RefreshTokenExpiresInDays` | Default `30` | Refresh token lifetime in days |
| `OTP_HASH_KEY` | `Otp:HashKey` | Required outside Development / for OTP flows | HMAC key for OTP hashing (min 32 chars) |
| `SMTP_HOST` | `EmailSettings:Host` | Required for email flows | SMTP host |
| `SMTP_PORT` | `EmailSettings:Port` | Default `587` | SMTP port |
| `SMTP_SENDER_EMAIL` | `EmailSettings:SenderEmail` | Required for email flows | SMTP sender email |
| `SMTP_PASSWORD` | `EmailSettings:Password` | Required for email flows | SMTP password / app password |
| `CLOUDFLARE_R2_ACCOUNT_ID` | `CloudflareR2:AccountId` | Required outside Development / for uploads | Cloudflare R2 account ID |
| `CLOUDFLARE_R2_ACCESS_KEY_ID` | `CloudflareR2:AccessKeyId` | Required outside Development / for uploads | Cloudflare R2 access key ID (32 chars) |
| `CLOUDFLARE_R2_SECRET_ACCESS_KEY` | `CloudflareR2:SecretAccessKey` | Required outside Development / for uploads | Cloudflare R2 secret access key |
| `CLOUDFLARE_R2_BUCKET_NAME` | `CloudflareR2:BucketName` | Required outside Development / for uploads | Cloudflare R2 bucket name |
| `CLOUDFLARE_R2_PUBLIC_BASE_URL` | `CloudflareR2:PublicBaseUrl` | Required outside Development / for uploads | Public `https://` base URL for stored objects |
| `FIREBASE_SERVICE_ACCOUNT_PATH` | `Firebase:ServiceAccountPath` | Required | Path to Firebase Admin SDK JSON file |
| `DEVICE_INGESTION_API_KEY` | `DeviceIngestion:ApiKey` | Optional | Expected `X-Device-Key` for IoT ingestion |
| `CORS_ALLOWED_ORIGINS` | `Cors:AllowedOrigins` | Required in Production for browser clients | Explicit `http://` or `https://` origins |
| `ML_MODEL_PATH` | `MLModel:ModelPath` | Optional | Custom path to `.mlnet` classification model |

## Production / Deployed Environments (Environment Variables)

In Staging or Production, supply secrets directly via your container orchestrator, secret manager, or host environment variables—no `.env` file is required. Both the flat names above (e.g., `JWT_SECRET`, `DATABASE_CONNECTION_STRING`) and ASP.NET Core's `__` hierarchy names (e.g., `Jwt__Key`, `ConnectionStrings__DefaultConnection`) are supported, with explicit OS `__` keys and CLI arguments taking top precedence.

## Startup & Development Demo Login

- **Identity roles (`USER_CITIZEN`, `OPS_COLLECTOR`, `SYS_ADMIN`)** are initialized idempotently at startup in all environments.
- **Development demo users and sample records** run **only** when `ASPNETCORE_ENVIRONMENT=Development`.
- **Development-only Admin demo login** (seeded by `DataSeeder.SeedDevelopmentDataAsync` in `Development` only, never in `Staging` or `Production`):
  - Email: `admin@ecobin.com`
  - Local dev password: defined in `Context/Seeding/AdminDemoDataSeeder.cs` (`Admin123!`) — for local Development verification only; never reuse in deployed environments.
