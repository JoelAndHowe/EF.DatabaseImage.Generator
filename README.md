# NhsWales.DatabaseImage.Generator

A provider-agnostic toolkit for generating **containerised database images** from an Entity Framework Core model — including optional seed data and export tooling.

This library allows you to:

* Create a database schema directly from an EF Core `DbContext` (no migrations required)
* Seed test or reference data
* Export schema and/or data
* Build reproducible Docker database images
* Support multiple providers (currently Postgres and Oracle)
* Package seed data and extensions as reusable NuGets

---

## 🚀 Features

* **EF Model → Schema** using `EnsureCreated`
* **Optional multi-stage seeding pipeline**
* **Schema + Data export**

  * Postgres → SQL via `pg_dump`
  * Oracle → Data Pump (`.dmp`)
* **Docker image generation**
* **Provider plug-in architecture**
* **Config-driven execution**
* **Reusable seeder packages**

---

## 🏗️ Architecture

```
src/
 ├─ NhsWales.DbImageBuilder.Abstractions
 │   └─ Contracts, options, enums
 │
 ├─ NhsWales.DbImageBuilder.Core
 │   └─ Pipeline orchestration, Docker tooling, resolvers
 │
 ├─ NhsWales.DbImageBuilder.EfCore
 │   └─ EF schema creation helpers
 │
 ├─ NhsWales.DbImageBuilder.Providers.Postgres
 │   └─ Postgres container + export + image tooling
 │
 ├─ NhsWales.DbImageBuilder.Providers.Oracle
 │   └─ Oracle container + export + image tooling
 │
 └─ NhsWales.DbImageBuilder.Tooling.Cli
     └─ Composition root / execution host
```

Providers are fully pluggable — Core never references Postgres or Oracle directly.

---

## ⚙️ Configuration

Example `appsettings.json`:

```json
{
  "DbImage": {
    "Provider": "Postgres",
    "OutputDirectory": "out",
    "ContainerName": "nhswales-db-temp",

    "FinalImageName": "nhswales/appdb:seeded",

    "KeepTemporaryContainers": false,
    "RecreateDatabase": true,

    "Host": "localhost",
    "Port": 5432,
    "Username": "postgres",
    "Password": "postgres",
    "DbName": "appdb",

    "ExportSchemaSql": true,
    "ExportData": true,

    "ReadinessTimeout": "00:03:00",
    "ReadinessPollInterval": "00:00:02"
  }
}
```

---

## 🧩 Dependency Injection Setup

```csharp
services.AddDbImageGenerator<MyDbContext>(configuration);

services.AddDbImagePostgresProvider();
services.AddDbImageOracleProvider();

// Optional seeders
services.AddMyApiSeeders();
```

Execution:

```csharp
var generator =
    host.Services.GetRequiredService<IDbImageGenerator<MyDbContext>>();

await generator.GenerateAsync();
```

---

## 🌱 Seeding Data

Seeders are modular and support multiple implementations.

### Seeder contract

```csharp
public interface IDataSeeder<TContext>
    where TContext : DbContext
{
    Task SeedAsync(TContext db, CancellationToken ct = default);
}
```

### Example seeder

```csharp
public sealed class UsersSeeder : IDataSeeder<MyDbContext>
{
    public async Task SeedAsync(MyDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        db.Users.Add(new User { Email = "alice@example.com" });
        await db.SaveChangesAsync(ct);
    }
}
```

Register:

```csharp
services.AddSingleton<IDataSeeder<MyDbContext>, UsersSeeder>();
```

Multiple seeders are executed in sequence.

---

## 📦 Seeder Packages

Seeders can live in separate NuGet packages:

```
NhsWales.MyApi.Database.Seeding
```

Expose an extension:

```csharp
services.AddMyApiSeeders();
```

They will automatically run when the matching `DbContext` generator executes.

---

## 🗄️ Schema Creation

Schema is created directly from the EF model:

```csharp
await db.Database.EnsureCreatedAsync();
```

No migrations are required.

---

## 📤 Exporting Schema & Data

### Postgres

| Type   | Tool                    | Output |
| ------ | ----------------------- | ------ |
| Schema | `pg_dump --schema-only` | `.sql` |
| Data   | `pg_dump --data-only`   | `.sql` |

Files output to:

```
out/
 ├─ schema.postgres.sql
 └─ data.postgres.sql
```

---

### Oracle

| Type   | Tool                  | Output |
| ------ | --------------------- | ------ |
| Schema | `expdp METADATA_ONLY` | `.dmp` |
| Data   | `expdp DATA_ONLY`     | `.dmp` |

Files output to:

```
out/
 ├─ schema.oracle.dmp
 └─ data.oracle.dmp
```

---

## 🐳 Building Database Images

Images are built from exported artifacts.

### Postgres

Dockerfile generated:

```dockerfile
FROM postgres:16

COPY schema.postgres.sql /docker-entrypoint-initdb.d/001_schema.sql
COPY data.postgres.sql   /docker-entrypoint-initdb.d/002_data.sql
```

Build:

```bash
docker build -t nhswales/appdb:seeded out/
```

---

### Oracle

Uses Data Pump import scripts:

```dockerfile
FROM gvenzl/oracle-free:latest

COPY full.oracle.dmp /opt/oracle/dpdump/
COPY 010_import.sh /container-entrypoint-initdb.d/
```

---

## 🔄 Execution Pipeline

```
Preflight checks
   ↓
Pull DB image
   ↓
Run container
   ↓
Wait for readiness
   ↓
Create schema
   ↓
Seed data
   ↓
Export schema/data
   ↓
Build final image
   ↓
Cleanup temp container
```

---

## 🧪 Testing / Specs

Tests live under:

```
specs/test/
```

Allowing integration tests against generated containers.

---

## 🛠️ Requirements

* .NET 8+
* Docker Engine running
* Oracle images may require elevated permissions
* Postgres tooling available inside container

---

## 🔐 Security Notes

* Avoid committing production credentials in config
* Seeders should only insert non-sensitive data
* Exported dumps may contain PII — handle accordingly

---
