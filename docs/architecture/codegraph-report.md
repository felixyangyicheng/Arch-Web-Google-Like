# CodeGraph Report

**Solution:** Google-Like
**Generated:** 2026-12-25 17:08
**Commit:** 233067f42f75c1b33df91b534b7f89e9d2998a10
**Nodes:** 583 | **Edges:** 1 190

## Hub Types (highest connectivity)

| Type | In | Out | Total |
|------|---:|----:|------:|
| Task | 28 | 0 | 28 |
| Task | 23 | 0 | 23 |
| Task | 12 | 0 | 12 |
| CancellationToken | 10 | 0 | 10 |
| PgFileModel | 8 | 0 | 8 |
| IFileRepo | 7 | 1 | 8 |
| FileModel | 7 | 0 | 7 |
| PdfTextCache | 6 | 0 | 6 |
| Task | 5 | 0 | 5 |
| Task | 5 | 0 | 5 |

## Assemblies

| Assembly | Nodes | Internal Edges | Cross-boundary Edges |
|----------|------:|---------------:|--------------------:|
| Google-Like-Blazor | 260 | 461 | 548 |
| Google-Like-Blazor.Test | 49 | 57 | 124 |

## Domain Clusters

| Domain | Assemblies | Key Types | Cross-domain connections |
|--------|-----------|-----------|------------------------|
| Google-Like-Blazor | Google-Like-Blazor | PgFileModel, IFileRepo, FileModel | — |
| Google-Like-Blazor.Test | Google-Like-Blazor.Test | FakeFileRepo | — |

## Suggested Queries

```
codegraph query Task --depth 1 --mode focused
```
```
codegraph query Task --depth 2 --kind calls
```
```
codegraph query Task --depth 1 --mode focused
```
```
codegraph query Task --depth 2 --kind calls
```
```
codegraph query Task --depth 1 --mode focused
```
```
codegraph query Task --depth 2 --kind calls
```
```
codegraph list types --assembly Google-Like-Blazor
```
```
codegraph list types --assembly Google-Like-Blazor.Test
```