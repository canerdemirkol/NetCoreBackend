# NArchitecture NuGet Packages

This document describes all NuGet packages in the `NetCoreBackend.NArchitecture.*` family, their purpose, and their installation commands.

**Prefix:** All package names start with `NetCoreBackend.NArchitecture.`.  
**Version:** `1.0.0`  
**Target:** `net10.0`

---

## Table of Contents

1. [Exception Handling](#1-exception-handling)
2. [Logging](#2-logging)
3. [Persistence (Data Access)](#3-persistence)
4. [Security (JWT / Hashing / 2FA)](#4-security)
5. [Multi-Tenancy](#5-multi-tenancy)
6. [Application Layer (CQRS / MediatR)](#6-application-layer)
7. [Localization](#7-localization)
8. [Translation](#8-translation)
9. [Mailing](#9-mailing)
10. [Outbox Pattern](#10-outbox-pattern)
11. [Entity Change Log](#11-entity-change-log)
12. [Payments (preview)](#12-payments-preview)
13. [Real-time Signals](#13-real-time-signals)
14. [ElasticSearch](#14-elasticsearch)
15. [Typical Installation Scenarios](#15-typical-installation-scenarios)

---

## 1. Exception Handling

### `Core.CrossCuttingConcerns.Exception`

Domain exception types: `BusinessException`, `ValidationException`, `AuthorizationException` (401), `ForbiddenException` (403), `NotFoundException`, and the abstract `ExceptionHandler` infrastructure.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Exception
```

**When:** For throwing exceptions in the Application/Domain layer. It has no external dependencies.

---

### `Core.CrossCuttingConcerns.Exception.WebAPI`

Global exception middleware — returns error responses in RFC 7807 ProblemDetails format. Maps the exception type to an HTTP status code (400/401/404).

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Exception.WebAPI
```

**When:** In ASP.NET Core WebAPI projects. `UseExceptionHandling()` is added to `Program.cs`.

**Transitive dependencies:**
- `Core.CrossCuttingConcerns.Exception`
- `Core.CrossCuttingConcerns.Logging` (logging models)
- `Newtonsoft.Json`

---

## 2. Logging

The logging infrastructure is layered: abstraction → model → implementation.

### `Core.CrossCuttingConcerns.Logging.Abstraction`

The `ILogger` interface. The contract for all logging implementations.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.Abstraction
```

---

### `Core.CrossCuttingConcerns.Logging`

The `LogDetail`, `LogDetailWithException`, `LogParameter`, `FileLogConfiguration` models.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging
```

---

### `Core.CrossCuttingConcerns.Logging.SeriLog`

Serilog-based `ILogger` implementation. An abstract base class — extended to choose a sink.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.SeriLog
```

**Transitive dependencies:**
- `Core.CrossCuttingConcerns.Logging.Abstraction`
- `Core.CrossCuttingConcerns.Logging`
- `Serilog`

---

### `Core.CrossCuttingConcerns.Logging.Serilog.File`

Serilog **file sink** implementation. Daily rolling log, 50 MB limit, per-service folder structure.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.Serilog.File
```

**Transitive dependencies:**
- `Core.CrossCuttingConcerns.Logging.SeriLog`
- `Serilog.Sinks.File`

---

### `Core.CrossCuttingConcerns.Logging.DependencyInjection`

The `AddLogging(ILogger logger)` extension method — registers the chosen logger in the DI container as a singleton.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.DependencyInjection
```

---

## 3. Persistence

### `Core.Persistence`

EF Core repository pattern. `Entity<TId>`, `TenantEntity<TId>`, soft delete, dynamic filtering, bulk operations, stored procedure support.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence
```

**Transitive dependencies:**
- `Microsoft.EntityFrameworkCore`
- `Microsoft.EntityFrameworkCore.Relational`
- `System.Linq.Dynamic.Core`

**Note:** The provider (SQL Server, PostgreSQL, etc.) is installed separately — this package is provider-agnostic.

---

### `Core.Persistence.DependencyInjection`

The `AddDbMigrationApplier<TDbContext>()` extension method — applies migrations automatically at startup.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence.DependencyInjection
```

---

### `Core.Persistence.WebApi`

The `UseDbMigrationApplier()` middleware — automatically applies EF Core migrations on application startup.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence.WebApi
```

**When:** For startup migration control in a WebAPI project.

---

## 4. Security

### `Core.Security`

JWT generation/validation, PBKDF2 password hashing, Email/OTP 2FA, AES-256-GCM encryption, RefreshToken rotation, multi-tenant token claims, user-impersonation claim helpers (`ImpersonationClaimTypes`, enriched `CreateToken` overload — 3.1.0).

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Security
```

**Transitive dependencies:**
- `Core.Persistence`
- `Core.MultiTenancy`
- `Microsoft.IdentityModel.Tokens`
- `System.IdentityModel.Tokens.Jwt`
- `Otp.NET`

---

### `Core.Security.DependencyInjection`

`AddSecurityServices<TUserId, TOperationClaimId, TRefreshTokenId>()` — registers `JwtHelper`, `EmailAuthenticatorHelper`, and `OtpNetOtpAuthenticatorHelper` in the DI container.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Security.DependencyInjection
```

---

### `Core.Security.WebApi.Swagger`

Swashbuckle operation filter — adds a JWT Bearer token input to the Swagger UI (the lock icon).

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Security.WebApi.Swagger
```

**Transitive dependencies:**
- `Swashbuckle.AspNetCore.SwaggerGen`

---

## 5. Multi-Tenancy

### `Core.MultiTenancy`

Tenant resolution (JWT claim → `X-Tenant-ID` header → subdomain), `ITenantContext`, `TenantMiddleware`, SuperAdmin impersonation.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.MultiTenancy
```

**Transitive dependencies:**
- `Core.Persistence`

**When:** If the application has more than one tenant. `UseMultiTenancy()` is added to the pipeline after `UseAuthentication()`.

---

## 6. Application Layer

### `Core.Application`

CQRS pipeline behaviors: `AuthorizationBehavior`, `RequestValidationBehavior` (FluentValidation), `CachingBehavior`, `LoggingBehavior`, `TransactionScopeBehavior`, `PerformanceBehavior`, `TenantValidationBehavior`, `FeatureRequirementBehavior` (3.2.0: `IFeatureRequest` + app-provided `IFeatureChecker`).

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Application
```

**Transitive dependencies:**
- `Core.Security`
- `Core.MultiTenancy`
- `Core.CrossCuttingConcerns.Exception`
- `Core.CrossCuttingConcerns.Logging`
- `MediatR`
- `FluentValidation`
- `FluentValidation.DependencyInjectionExtensions`

**When:** When using MediatR in the Application layer — all cross-cutting behaviors come with this package.

---

## 7. Localization

### `Core.Localization.Abstraction`

The `ILocalizationService` interface. The contract for all localization implementations.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Abstraction
```

---

### `Core.Localization.Resource.Yaml`

YAML file-based localization. `Features/*/Resources/Locales/*.{culture}.yaml` pattern, lazy-loading, `en` fallback.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Resource.Yaml
```

**Transitive dependencies:**
- `YamlDotNet`

---

### `Core.Localization.Resource.Yaml.DependencyInjection`

`AddYamlResourceLocalization()` — registers YAML localization as a scoped `ILocalizationService`.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Resource.Yaml.DependencyInjection
```

---

### `Core.Localization.Translation`

Dynamic translation-based localization. Real-time translation via `ITranslationService` instead of static YAML.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Translation
```

**Transitive dependencies:**
- `Core.Localization.Abstraction`
- `Core.Translation.Abstraction`

---

### `Core.Localization.WebApi`

`LocalizationMiddleware` — reads the `Accept-Language` header and sets `ILocalizationService.AcceptLocales`. Must run after `UseMultiTenancy()`.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.WebApi
```

---

## 8. Translation

### `Core.Translation.Abstraction`

The `ITranslationService` interface: `TranslateAsync(text, to, from="en")`.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Translation.Abstraction
```

---

### `Core.Translation.AmazonTranslate`

AWS Translate implementation. 75+ language support, BCP 47 language codes.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Translation.AmazonTranslate
```

**Transitive dependencies:**
- `AWSSDK.Translate`

---

### `Core.Translation.AmazonTranslate.DependencyInjection`

`AddAmazonTranslation(AmazonTranslateConfiguration)` — registers AWS Translate as a transient `ITranslationService`.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Translation.AmazonTranslate.DependencyInjection
```

---

## 9. Mailing

### `Core.Mailing`

The `IMailService` abstraction and `Mail` model. Subject, HTML body, to/cc/bcc, attachment, DKIM, SMTP configuration.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Mailing
```

**Transitive dependencies:**
- `MimeKit`

---

### `Core.Mailing.MailKit`

MailKit SMTP implementation. DKIM signing, CRLF injection protection, per-send connection.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Mailing.MailKit
```

**Transitive dependencies:**
- `Core.Mailing`
- `MailKit`

---

## 10. Outbox Pattern

### `Core.Outbox`

Transactional Outbox pattern — the domain event and DB write are atomic. Exponential backoff retry, poison-pill handling, multi-tenant support.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Outbox
```

**Transitive dependencies:**
- `Core.Persistence`
- `Microsoft.EntityFrameworkCore.Relational`

---

### `Core.Outbox.DependencyInjection`

`AddOutbox<TDbContext>(opt)` — registers `IOutboxStore`, `OutboxOptions`, and `OutboxPublisherWorker` (background service).

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Outbox.DependencyInjection
```

**Note:** The `IOutboxPublisher` implementation (RabbitMQ, Kafka, etc.) is written and registered separately.

---

## 11. Entity Change Log

### `Core.EntityChanges`

Who changed which configured record, how, with the old and new value of each allow-listed property; written in the same `SaveChanges` as the change. Per-entity configuration classes (`IEntityChangeConfiguration<T>`) with `Track` / `Mask`; no "all properties" option. The consumer keeps the migration, the visibility filter, the append-only guard and the actor.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.EntityChanges
```

**Transitive dependencies:**
- `Core.Persistence`
- `Microsoft.EntityFrameworkCore.Relational`

---

## 12. Payments (preview)

`1.0.0-preview.N` until each provider is verified in its sandbox. See `PAYMENTS.md`.

### `Core.Payments`

Provider contract (`IPaymentProvider`: start, verify a notification, query, cancel, refund), `Money` and `VatSplit`, order status rules
(`PaymentOrderTransitions`), masking (`PaymentDataMasker`), the payment transaction log model (`PaymentLogEntry`, `IPaymentLogWriter`) and
`PaymentLoggingHandler`, which logs every provider HTTP call before sending and after the answer (`AddPaymentLogging()` on the provider's
`HttpClient`). The consumer stores the log (append-only), the orders and the merchant accounts.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Payments --prerelease
```

**Transitive dependencies:**
- `Microsoft.Extensions.Http`

### `Core.Payments.Simulator`

A payment provider for development and tests (hosted form and server notification flows, real signatures, magic card endings, a control
surface). `AddPaymentSimulator` throws in Production.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Payments.Simulator --prerelease
```

**Transitive dependencies:**
- `Core.Payments`
- `Microsoft.Extensions.Hosting.Abstractions`

---

## 13. Real-time Signals

### `Core.Realtime`

`IRealtimeUserNotifier.SignalUsersAsync(userIds, signal)`: tells signed-in users that something changed. A signal has a name and no
data; clients read what changed through their normal, authorized requests. No ASP.NET Core dependency, so an application layer can send.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Realtime
```

### `Core.Realtime.SignalR`

SignalR implementation: `RealtimeHub` (server to client only, signed-in users only), `AddRealtimeSignals()` (returns the SignalR builder
for a backplane), `MapRealtimeHub(path)` (closes a connection when its token expires) and `RealtimeAccessToken.TryReadFromQuery` for
JwtBearer's `OnMessageReceived` (query token on the hub path only). See its README for keeping the token out of logs and the reverse
proxy settings.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Realtime.SignalR
```

**Transitive dependencies:**
- `Core.Realtime`
- `Microsoft.AspNetCore.App` (framework reference)

---

## 14. ElasticSearch

### `Core.ElasticSearch`

Index management, CRUD, and search operations (field-based, simple query string) via the `IElasticSearch` interface.

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.ElasticSearch
```

**Transitive dependencies:**
- `Elastic.Clients.Elasticsearch`

---

## 15. Typical Installation Scenarios

### Minimal WebAPI (Exception + Logging + Persistence + Security + MultiTenancy)

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Exception.WebAPI
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.Serilog.File
dotnet add package NetCoreBackend.NArchitecture.Core.CrossCuttingConcerns.Logging.DependencyInjection
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence.DependencyInjection
dotnet add package NetCoreBackend.NArchitecture.Core.Persistence.WebApi
dotnet add package NetCoreBackend.NArchitecture.Core.MultiTenancy
dotnet add package NetCoreBackend.NArchitecture.Core.Security
dotnet add package NetCoreBackend.NArchitecture.Core.Security.DependencyInjection
dotnet add package NetCoreBackend.NArchitecture.Core.Security.WebApi.Swagger
```

---

### Adding the CQRS Application Layer

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Application
```

`Core.Application` pulls in `Core.Security` and `Core.MultiTenancy`, so there is no need to add them separately.

---

### Adding YAML Localization

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Resource.Yaml.DependencyInjection
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.WebApi
```

---

### Adding Outbox + RabbitMQ/Kafka

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Outbox.DependencyInjection
# Then write and register your own IOutboxPublisher implementation.
```

---

### Adding the entity change log

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.EntityChanges
# Then: ConfigureEntityChanges() in OnModelCreating, one IEntityChangeConfiguration<T> per entity,
# and EntityChangeModel.Collect(...) in your SaveChangesAsync (see the package README).
```

---

### Sending email

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Mailing.MailKit
```

---

### Dynamic translation with AWS Translate

```bash
dotnet add package NetCoreBackend.NArchitecture.Core.Translation.AmazonTranslate.DependencyInjection
dotnet add package NetCoreBackend.NArchitecture.Core.Localization.Translation
```

---

## Package Dependency Summary

```
Core.Application
  └── Core.Security
        └── Core.Persistence
        └── Core.MultiTenancy
              └── Core.Persistence
  └── Core.MultiTenancy
  └── Core.CrossCuttingConcerns.Exception
  └── Core.CrossCuttingConcerns.Logging

Core.CrossCuttingConcerns.Exception.WebAPI
  └── Core.CrossCuttingConcerns.Exception
  └── Core.CrossCuttingConcerns.Logging

Core.CrossCuttingConcerns.Logging.Serilog.File
  └── Core.CrossCuttingConcerns.Logging.SeriLog
        └── Core.CrossCuttingConcerns.Logging.Abstraction
        └── Core.CrossCuttingConcerns.Logging

Core.Outbox.DependencyInjection
  └── Core.Outbox
        └── Core.Persistence

Core.EntityChanges
  └── Core.Persistence

Core.Payments.Simulator
  └── Core.Payments

Core.Localization.Resource.Yaml.DependencyInjection
  └── Core.Localization.Resource.Yaml
        └── Core.Localization.Abstraction

Core.Translation.AmazonTranslate.DependencyInjection
  └── Core.Translation.AmazonTranslate
        └── Core.Translation.Abstraction

Core.Mailing.MailKit
  └── Core.Mailing

Core.Realtime.SignalR
  └── Core.Realtime

Core.Security.DependencyInjection
  └── Core.Security

Core.Persistence.DependencyInjection / Core.Persistence.WebApi
  └── Core.Persistence
```
