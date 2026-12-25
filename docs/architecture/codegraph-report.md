# CodeGraph Report

**Solution:** Google-Like
**Generated:** 2026-12-25 16:07
**Commit:** d35ef075bf1c1e89dbf479c5e044a51b9877f1d1
**Nodes:** 529 | **Edges:** 1 094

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
| Google-Like-Blazor | 256 | 447 | 521 |
| Google-Like-Blazor.Test | 39 | 45 | 81 |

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