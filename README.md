# BashOrg

An ASP.NET Core recreation of the classic Bash.org quote database. Browse recovered IRC quotes, vote them up or down, submit new ones, and manage news and moderation from a deliberately old-looking QDB interface.

---

## What It Does

BashOrg keeps the original feel of the old quote database while using a modern backend:

- ASP.NET Core Razor Pages frontend with intentionally aged markup and styling
- PostgreSQL persistence for quotes, votes, news, moderation state, and seed imports
- First-start import of recovered Bash.org quotes from normalized JSONL seed files
- Ranking, latest, browse, random, search, quote submission, voting, and flagging flows
- Admin tools for news, pending quotes, flagged quotes, and removed quotes

## Seeded Archive

The recovered quote archive is stored under `BashOrg.Web/Data/Seed`.

- `manifest.json` describes the seed version, source hash, chunk list, and audit notes
- `quotes/*.jsonl` stores compact records with `n`, `s`, and `t` keys
- The importer writes one row to `seed_imports` after a completed import
- Numeric quote ID gaps are expected and are not treated as missing records
- Known damaged records remain documented in the manifest instead of being silently invented

Current bundled archive status:

| Item | Value |
|------|------:|
| Imported quotes | 21094 |
| Seed chunks | 97 |
| Max known quote id | 966506 |
| Import mode | Once per seed version and hash |

## Configuration

No production secrets are committed. Configure the application through environment variables or your deployment secret store.

| Setting | Required | Description |
|---------|:--------:|-------------|
| `ConnectionStrings__Default` | Yes | PostgreSQL connection string |
| `Admin__Password` | Yes | Admin login password; production requires at least 16 characters |
| `AllowedHosts` | Yes in production | Semicolon-separated public host names |
| `Database__AutoMigrate` | No | `true` by default; creates schema and runs seed import |
| `DataProtection__KeysPath` | Recommended | Persistent key-ring path for auth cookies |

Example local PowerShell session:

```powershell
$env:BASHORG_POSTGRES_PASSWORD = "use-a-local-dev-password"
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=bashorg;Username=bashorg;Password=use-a-local-dev-password"
$env:Admin__Password = "use-a-long-local-admin-password"
```

## Run Locally

Start PostgreSQL with Docker:

```powershell
docker compose up -d
```

Run the web app:

```powershell
dotnet run --project BashOrg.Web --urls http://localhost:5230
```

Open the site:

[http://localhost:5230](http://localhost:5230)

## Verify

Build and test the project:

```powershell
dotnet build BashOrg.Web\BashOrg.Web.csproj
dotnet test BashOrg.Tests\BashOrg.Tests.csproj
```

Check the PostgreSQL import result:

```sql
SELECT count(*) FROM quotes;
SELECT imported_count FROM seed_imports ORDER BY imported_at_utc DESC LIMIT 1;
```

Both values should be `21094` after the bundled seed has imported.

## Production Checklist

- [x] Raw source dump and transformation tooling are not part of the runtime project
- [x] Seed files use normalized JSONL instead of the original wrapper format
- [x] Build and automated tests pass
- [x] Default production secrets are not committed
- [ ] Set `ConnectionStrings__Default` from a secret store
- [ ] Set a strong `Admin__Password`
- [ ] Set explicit `AllowedHosts`
- [ ] Use a persistent protected `DataProtection__KeysPath`
- [ ] Run PostgreSQL with UTF-8 encoding
- [ ] Use least-privilege database credentials after initial schema setup

## Notes

The frontend is intentionally not modernized. Tables, small fonts, simple links, and the rough QDB layout are part of the preservation goal.

> The mission is recovery: keep the long-lost quotes searchable, rankable, and manageable without rewriting the old web into something it never was.

---

*Recovered quotes import automatically on first startup. New submissions and news stay dynamic in PostgreSQL.*

## Is this AI-generated? Why?

Yes. This project was built with substantial AI assistance.

The goal was practical: recover the long-dead Bash.org experience as a runnable, inspectable website with a real database, importable quote archive, and old-school frontend. Since the project was mostly preservation work rather than novel product design, I used AI to accelerate the implementation while keeping the scope and direction human-led.

The result should be judged like any other project: by whether it runs, preserves the source material responsibly, keeps the implementation understandable, and avoids pretending to be more than it is.