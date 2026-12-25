# 项目架构图（Google-Like / Blazor Web App on .NET 11）

> 本文档由 [.NET CodeGraph 0.8.0](https://www.nuget.org/packages/CodeGraph)（Roslyn 语义图，
> `dotnet tool install -g CodeGraph`）在 **v2.2.0（Word 抽取，H 步骤）** 收尾后重新生成的图数据汇编而成。
> 交互式 3D 依赖图见 [architecture/codegraph.html](architecture/codegraph.html)（浏览器打开），
> 工具原始报告见 [architecture/codegraph-report.md](architecture/codegraph-report.md)。
>
> ⚠️ 注意区分：PyPI 上的 `codegraph`（Python, v1.2.0）**不支持 C#**，对本项目输出空图；
> .NET 版 `CodeGraph`（dotnet global tool）才是本项目使用的工具。

## 1. 运行时架构

```mermaid
flowchart TB
    Browser["浏览器 (SignalR WebSocket)"]
    subgraph Docker["Docker Compose 网络"]
        Caddy["gl-caddy :80 → 宿主 :3000<br/>round_robin + health_uri /health"]
        subgraph Apps["gl-blzapp ×3 副本 (.NET 11 GA / Blazor Web App, :8080)"]
            Routes["App.razor (document root)<br/>Routes.razor (Router, InteractiveServer)"]
            Index["Pages/Index.razor<br/>防抖300ms + 流式搜索"]
            Upload["Components/UploadGenericFile<br/>/upload"]
            Api["Controllers/FileController<br/>/api/file/{id} ETag缓存"]
            Health["/health (MapHealthChecks)"]
            FS["FileService<br/>(MongoDB 5种搜索策略)"]
            PGS["PgFileService<br/>(PG tsvector 全文检索)"]
            GFS["GridSfService (GridFS, 计划中)"]
            PC["PdfTextCache<br/>(字节加权 MemoryCache)"]
            RC["RepositoryCache (5min TTL)"]
            MongoSingle["MongoClient (进程级单例池)"]
            Serilog["Serilog → Console + File + Seq"]
        end
        Mongo[("gl-mongo<br/>mongo:8")]
        PG[("gl-postgres<br/>postgres:16 + pg_trgm/tsvector")]
        Seq["Seq (可选 :5341)"]
    end
    Browser <-->|SignalR / HTTP| Caddy
    Caddy --> Apps
    Routes --> Index & Upload
    Index --> RC & FS
    Upload --> FS & GFS & PC
    Api --> FS
    RC --> FS
    FS & PGS --> PC
    FS & GFS --> MongoSingle --> Mongo
    PGS --> PG
    Health -.->|ping / SELECT 1| Mongo & PG
    Apps --> Serilog -.-> Seq
```

## 2. 静态类型依赖（CodeGraph：589 节点 / 1190 边）

边统计：Calls 389 · Contains 285 · DependsOn 194 · References 186 · Inherits 7 · Covers 12

```mermaid
graph LR
    subgraph UI
        Index["Pages/Index"]
        Upload["UploadGenericFile"]
        SBI["SearchBarItem"]
        Ctrl["FileController"]
    end
    subgraph Services
        IFileRepo{{"IFileRepo"}}
        IPg{{"IPgFileRepo"}}
        IGrid{{"IGridSfRepo"}}
        FileService
        PgFileService
        GridSfService
        RepoCache["RepositoryCache"]
    end
    subgraph Utils
        PdfTextCache
        MemCfg["MemoryCacheConfig"]
        MemStore["MemoryStorageUtility"]
        Highlighter["SearchHighlighter (新增)"]
        HC["HealthChecks (新增)"]
    end
    subgraph Data
        FileModel
        PgFileModel
        FileViewModel
    end
    Index --> RepoCache & IFileRepo & MemStore
    Upload --> IFileRepo & IGrid & PdfTextCache
    Ctrl --> IFileRepo
    RepoCache --> IFileRepo & MemCfg
    IFileRepo -.实现.- FileService
    IPg -.实现.- PgFileService
    IGrid -.实现.- GridSfService
    FileService & PgFileService --> Highlighter & PdfTextCache & FileModel & FileViewModel
    PgFileService --> PgFileModel
```

## 3. 关键枢纽与影响半径（`codegraph impact`）

| 类型 | 直接消费方（Layer 1） | 说明 |
|---|---|---|
| `IFileRepo` | Index、FileController、UploadGenericFile、RepositoryCache、FileService | 改接口 = 4 个 UI/缓存消费方 + 实现同时受影响 |
| `PdfTextCache` | FileService、PgFileService、UploadGenericFile | 缓存失效逻辑（Update/Remove）需三处一致 |
| `WordTextExtractor` | FileService、PgFileService、UploadGenericFile（经 TryExtractPages） | .docx→OpenXml、.doc→b2xtranslator；返回值即 PdfTextCache 的"单页" |
| `MongoClient` | FileService、GridSfService、MongoPingHealthCheck | 已是进程级单例，DI 注册在 Program.cs |
| `SearchHighlighter` | FileService、PgFileService | Mongo/PG 共用高亮，回归测试在 Test 项目 |

## 4. 再生成

```bash
dotnet tool install -g CodeGraph   # 一次性
codegraph index --solution Google-Like.sln
codegraph report --output docs/architecture/codegraph-report.md
codegraph view --output docs/architecture/codegraph.html --no-open
codegraph impact IFileRepo --depth 2   # 查询任意类型影响半径
```
