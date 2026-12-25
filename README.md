# Arch-Web-Google-Like

Projet Mii M2 Architecture Web — Full-text PDF search engine built with Blazor Server.

## Quick Start

```bash
docker compose up -d
# → MongoDB on :27017, PostgreSQL on :5432, Caddy LB on :3000
#   (the app runs as 3 replicas of one image, only reachable through Caddy)
```

Upload PDF/DOC files via the **/upload** page (click G icon → Upload), then search across their text content on the home page.

---

## Architecture

```
Browser (SignalR)
    │
    ▼
Blazor Web App (.NET 11 GA, Interactive Server)
├── Pages/Index.razor       — Search UI + performance benchmarking
├── Components/UploadGeneric — Drag & drop file upload
├── Controllers/FileController — REST file download (/api/file/{id})
├── Services/FileService.cs  — MongoDB full-text search engine
├── Services/PgFileService.cs — PostgreSQL 18 full-text search engine
├── Utils/WordTextExtractor — .docx (Open XML SDK, MIT) + legacy .doc (b2xtranslator, BSD-3)
├── /health — real health checks (Mongo ping + PG SELECT 1) for Caddy
└── Caching: PdfTextCache (MemoryCache, byte-bounded) + RepositoryCache
    │
    ▼
Databases (dual-backend)
├── MongoDB    (collection: "files")  — byte[] documents + GridFS (planned)
└── PostgreSQL (table: "files")       — tsvector + GIN + pg_trgm full-text engine
```

📐 Dependency graphs (runtime + static type graph + interactive 3D): [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

### Search Strategies

| Strategy | Method | Description |
|----------|--------|-------------|
| **PG tsvector** | `SearchInContent` (PG) | PostgreSQL full-text engine — `websearch_to_tsquery` + `ts_rank` + GIN index |
| Sequential | `SearchInContent` (Mongo) | Single-threaded, baseline |
| Parallel.ForEachAsync | `SearchInContentParelle` | Parallel across files |
| Nested Parallel | `SearchInContentParelleDeep2` | Parallel across files + pages |
| Task.WhenAll | `SearchInContentTask` | Async-native with Task.WhenAll |
| **IAsyncEnumerable** | `SearchInContentAsyncEnum` | Streaming results (yield return) |

### Performance Optimizations

| Optimization | What it does | Impact |
|---|---|---|
| **PdfTextCache** | MemoryCache stores extracted PDF text per file ID | 🔥 Repeat searches skip PdfPig entirely |
| **Upload pre-warming** | PDF text extracted & cached at upload time | 🔥 First search on new files is instant |
| **PG tsvector engine** | PostgreSQL full-text search with GIN index | 🔥 Server-side ranked search, no full-table scan |
| **Search debounce (300ms)** | Waits 300ms of inactivity before searching | Saves wasted searches while typing |
| **CancellationToken** | New search cancels in-flight search | No stale results, saves CPU |
| **ETag + Cache-Control** | FileController returns 304 for unchanged files | Browser caches PDFs, fewer downloads |
| **MERGE upsert** | Single SQL statement for insert-or-update | Fewer round-trips than read-then-write |
| **pg_trgm GIN index** | Accelerates ILIKE filename searches | Fast filename filtering |

---

## Changelog

### v2.2.0 — Word content is now searchable (2026-12)

- **Problem**: uploads accepted `.pdf, .doc`, but text extraction was PDF-only —
  a `.doc` was findable by *filename* only (this is also why the old
  `FreeSpire.Doc` reference was dead code; see v2.1.0/step A).
- **New `Utils/WordTextExtractor`** (header-sniffing, never throws to callers):
  - `.docx` (zip "PK" header) → **DocumentFormat.OpenXml 3.5.1** (MIT);
    paragraphs *and* table cells become search text.
  - legacy `.doc` (OLE `D0 CF 11 E0` header) → **GHSoftware.WordDocTextExtractor
    1.0.4** (b2xtranslator port, BSD-3) — NPOI 2.x dropped its HWPF module, so it
    is not usable for this; extractor is file-based, payload is buffered to a
    short-lived temp file.
  - Both return a single "page" so the existing page-based highlight pipeline,
    `PdfTextCache` and PG `ExtractedText`/tsvector columns work unchanged.
- Wired into all extraction points: upload pre-warm (`UploadGenericFile`),
  Mongo search (`FileService.GetPagesText` + type filter now
  `pdf || word`), PG write path (`ExtractAndCacheText`), PG highlight fallback
  and PG filename search (`Type ILIKE '%word%'` included).
- Tests: 13 new cases incl. a real-world `sample.docx` produced by python-docx
  (30/30 total pass); app smoke test unaffected.

### v2.1.1 — zero warnings + MudBlazor 9 (2026-12)

- **G1 · warning sweep (60 → 0)**: all non-nullable members initialized
  (CS8618/CS8625), dead fields removed (CS0169/CS0414), JS interop guarded
  with `JSDisconnectedException`/`ObjectDisposedException` try/catch (BL0016),
  redundant `StateHasChanged` in ErrorBoundary retry removed (BL0012).
- **G2 · MudBlazor 8.3 → 9.17.0**: final deferred GA bump; compiles clean,
  runtime smoke (`/`, `/upload`, `_content/MudBlazor/*` assets) all 200 with
  zero component-parameter exceptions.
- **G3 · regression guard**: `TreatWarningsAsErrors` on both projects — the
  CI pipeline now fails on any new warning.
- Architecture graphs regenerated ([docs/ARCHITECTURE.md](docs/ARCHITECTURE.md),
  534 nodes / 1093 edges).

### v2.1.0 — .NET 11 GA actually builds + modernized (2026-12)

The "v2.0.0 .NET 11" upgrade had never compiled: restore failed (phantom
`MongoDB.Driver.GridFS 3.2.1`) and 6 latent compile errors hid behind it.
Fixed step-by-step, one commit per step (A–F):

- **A · dependencies**: dropped GridFS 3.x (merged into MongoDB.Driver), NU1510
  `Caching.Memory`, unused+preview `AspNetCore.OpenApi` (high-severity
  Microsoft.OpenApi GHSA-v5pm-xwqc-g5wc) and unused `FreeSpire.Doc`; removed
  `LangVersion=preview` (GA SDK 11.0.100); bumped Swashbuckle 11.0.1,
  MongoDB.Driver 3.14.2, Npgsql 11.0.0, Serilog.AspNetCore 11.0.1, PdfPig 0.1.16…
  All NU1102/NU1510/NU1603/NU19xx warnings cleared.
- **B · compile errors**: `System.Text` global using, MVC/Components `Route`
  ambiguity, `SearchBarItem` duplicate `@oninput` (kept per-keystroke debounce),
  `IPgFileRepo` streaming signature, `Icons.Sharp` → `Icons.Material`.
- **C · tests + dead code**: recreated `Google-Like-Blazor.Test` (sln referenced
  it since it was deleted) — 17 xunit tests for cache/evolution/highlighting;
  purged FileListComponent, FileLibrary, WeatherForecast*, CacheService,
  MyRedisCache (+ Redis/Blazored packages).
- **D · .NET 11 modernization**: classic `/_Host` ServerSideBlazor → **Blazor
  Web App** (`MapRazorComponents<App>` + InteractiveServer); `MongoClient`
  singleton (was per-scope); Swagger dev-only; `/health` now pings Mongo+PG;
  response compression actually enabled (middleware was missing); PDF cache
  bounded by **bytes**; sentence `Regex` compiled once per search with
  `NonBacktracking`, shared via new `SearchHighlighter`; FileController ETag
  cached; PG schema DDL moved out of the constructor (was blocking DI and
  crashing when PG briefly down); fixed `MudDialogProvider DisableBackdropClick`
  runtime crash left from the MudBlazor 6→8 jump.
- **E · logging**: added `Serilog.Sinks.File` + `Serilog.Sinks.Seq` — appsettings
  configured both sinks but only Console was shipped, so file/Seq logging was
  silently dead.
- **F · DevOps**: Dockerfile → .NET 11 GA images + layer caching + Release +
  correct `ASPNETCORE_URLS`; compose: pinned mongo:8/caddy:2, mongo healthcheck
  + volume, single `gl-blzapp` service with `replicas: 3` (was 3× identical
  builds + legacy `links`); Caddy → `reverse_proxy gl-blzapp:8080`; real CI
  (restore/build/test on every push, docker push on release) replacing the
  fully-commented workflow.
- **Tooling**: PyPI `codegraph` does **not** parse C# (empty graph). Installed
  the Roslyn-based .NET `CodeGraph` global tool (v0.8.0); it indexes this
  solution (529 nodes / 1094 edges) and generates the graphs in
  [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) + interactive
  [codegraph.html](docs/architecture/codegraph.html).

### v2.0.0 — .NET 11 + PostgreSQL 18 + Full-text Engine (2025-06)

#### 🚀 .NET 11 Preview 5 Upgrade
- **Target framework**: `net10.0` → **`net11.0`** with `<LangVersion>preview</LangVersion>`
- **NuGet packages** all bumped to latest:
  - MongoDB.Driver 2.25.0 → **3.2.1**
  - MudBlazor 6.19.1 → **8.3.0**
  - Serilog 3.1.1 → **4.2.0**
  - Swashbuckle 6.6.1 → **7.2.0**
  - PdfPig 0.1.8 → **0.1.9**
  - Added **Npgsql 9.0.2** for PostgreSQL support
- **Dockerfile**: SDK/runtime from `7.0-alpine` → **`11.0-preview-alpine`**

#### 🐘 PostgreSQL 18 Full-Text Search Engine
- **New files**: `PgFileModel.cs`, `PgConnectionModel.cs`, `IPgFileRepo.cs`, `PgFileService.cs`
- **Raw Npgsql ADO.NET** — no ORM overhead, full control over PG 18 features
- **`tsvector` full-text index** — `GENERATED ALWAYS AS (to_tsvector('french', ExtractedText || ' ' || FileName)) STORED` with GIN index
- **`websearch_to_tsquery` + `ts_rank`** — Google-style search syntax, server-side ranked results, no full-table scan
- **`MERGE` upsert** — single SQL statement replaces read-then-create-or-update (PG 15+)
- **`pg_trgm` extension** — GIN `gin_trgm_ops` index accelerates all `ILIKE` filename queries
- **`extracted_text` column** — PDF text pre-extracted via PdfPig at upload time, stored for instant tsvector indexing
- **Auto-schema bootstrap** — extensions, table, and all 3 indexes created on service startup
- **Both backends coexist** — MongoDB via `IFileRepo`, PostgreSQL via `IPgFileRepo`

#### ⚡ UX & Performance Optimizations
- **PDF text caching** (`PdfTextCache`): extracted page texts cached in `MemoryCache` keyed by file ID — repeat searches skip PdfPig entirely
- **Pre-warm at upload**: PDF text extracted & cached immediately after upload — first search on new files is instant
- **PG server-side search**: tsvector + GIN index means PostgreSQL filters and ranks natively — no C# full-table scan
- **Search debounce (300ms)**: main search bar waits 300ms of inactivity before firing, reducing wasted searches
- **CancellationToken propagation**: typing a new search term cancels any in-flight search, preventing stale results
- **Empty state UI**: "No results found" alert instead of blank page when search returns nothing
- **Search bar labels**: main search vs performance benchmarks clearly separated with `MudAlert` labels
- **Relative embed URLs**: PDF embed uses `api/file/{id}` instead of hardcoded `localhost:3000` / `localhost:7104`
- **ETag + Cache-Control**: FileController returns SHA256 ETag + `Cache-Control: max-age=3600` + `304 Not Modified` — browser caches PDFs for 1 hour
- **Caddy round-robin**: `lb_policy first` → `round_robin` with health checks across 3 replicas

#### ⚡ .NET 11 New Features Applied
- **`IAsyncEnumerable<T>` streaming search** — implemented `SearchInContentAsyncEnum` with `yield return` + `CancellationToken` on both backends
- **`[EnumeratorCancellation]`** attribute for proper cancellation propagation

#### 🐛 Bug Fixes (round 1)
- **`Parallel.ForEach` async void** → **`Parallel.ForEachAsync`** — old pattern silently swallowed exceptions and had undefined behavior
- **`FileController.GetOne`** — removed `.Result` blocking, added `await` + null-check (404) + ETag + Cache-Control
- **`CreateAsync` / `UpdateAsync`** — replaced `IsCompletedSuccessfully` anti-pattern with proper `await` + result inspection
- **`FileService` secondary constructor** — now properly injects `PdfTextCache` (was null → NRE on search)
- **`Regex.Escape`** — search keywords are now escaped before regex building (was injecting raw user input into regex)

#### 🐛 Bug Fixes (round 2 — UX-critical)
- **Missing `/health` endpoint** — Caddy was checking a non-existent route; added `MapGet("/health", ...)` returning healthy + timestamp
- **SearchBarItem `@onchange` → `@oninput`** — search only fired on blur (click away). Now fires on every keystroke so the 300ms debounce actually works
- **`OnParametersSetAsync` ran on every render** — Blazor calls this on every parameter/state change. Added `_initialized` guard so initial search only runs once
- **`MemoryStream` in FileController** — replaced `new MemoryStream(db.Content)` with `File(db.Content, mime)` directly returning byte[] — avoids copying entire file to managed heap
- **`ErrorBoundary`** — search results wrapped in `<ErrorBoundary>` so a rendering exception shows a "Retry" button instead of a blank page
- **Streaming search wired to UI** — main search `InputChanged` now uses `await foreach` + `SearchInContentAsyncEnum` so results appear incrementally as they're found, not all at once

#### 🧹 Code Quality
- **GlobalUsing.cs**: removed 11 unused/implicit imports
- **Index.razor**: removed ~100 lines of commented-out MudTable code, added empty/no-results states
- **WeatherForecastService**: removed non-existent service registration from `Program.cs`
- **FileService.cs**: extracted shared helpers `SearchPage()` / `Matches()` / `ToViewModel()` / `GetPagesText()` — DRY across all 5 strategies
- **PgFileService.cs**: complete rewrite leveraging PG 18 features — `tsvector`, `MERGE`, `pg_trgm`, `websearch_to_tsquery`
- **RepositoryCache**: unified TTL to 5 minutes (was inconsistent 10s vs 6min), removed unused Redis dependency
- **MemoryStorageUtility**: added eviction at 50 entries (was unbounded Dictionary growth)
- **Dead code marked** with `🏷️ PLANNED` comments: `CacheService.cs`, `ICacheService.cs`, `GridSfService.cs`
- **appsettings.json**: added `DatabaseProvider` switch and `PostgresDatabase` config block

#### 🐳 DevOps
- Docker Compose: PostgreSQL 16-alpine with healthcheck + persistent `pgdata` volume
- Caddy: `lb_policy round_robin` with `health_uri /health` across 3 replicas
- FileController: ETag + Cache-Control headers for CDN/browser caching

---

## Configuration

Edit `appsettings.json`:

```json
{
  "MongoDatabase": {
    "ConnectionString": "mongodb://root:123456@gl-mongo:27017",
    "DatabaseName": "google-like",
    "ThreedCollectionName": "files"
  },
  "PostgresDatabase": {
    "ConnectionString": "Host=gl-postgres;Port=5432;Database=google_like;Username=postgres;Password=postgres123",
    "DatabaseName": "google_like",
    "TableName": "files"
  },
  "DatabaseProvider": "MongoDB"
}
```

---

## Pour intégrer les fichiers dans la BDD

- Cliquer sur l'icône "G" puis cliquer sur **Upload** (ou aller sur `/upload`)
- Cliquer sur **Parcourir**
- Sélectionner le/les documents (sélection multiple possible) puis faire **Ouvrir**
- Attendre les popups vertes de validation en bas à gauche
