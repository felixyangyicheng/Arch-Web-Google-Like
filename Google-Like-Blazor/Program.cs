using Google_Like_Blazor.Data;

using Microsoft.AspNetCore.ResponseCompression;
using Serilog;

namespace Google_Like_Blazor;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.Configure<ConnectionStringModel>(
            builder.Configuration.GetSection("MongoDatabase"));
        builder.Services.Configure<PgConnectionModel>(
            builder.Configuration.GetSection("PostgresDatabase"));

        // One MongoClient (= one connection pool) shared process-wide; scoped services reuse it.
        var mongoSettings = builder.Configuration.GetSection("MongoDatabase").Get<ConnectionStringModel>()
            ?? throw new InvalidOperationException("Missing MongoDatabase configuration section");
        builder.Services.AddSingleton(new MongoClient(mongoSettings.ConnectionString));

        builder.Services.AddControllers();
        // ProblemDetails responses for the exception handler middleware (required by UseExceptionHandler()).
        builder.Services.AddProblemDetails();
        // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddFileReaderService();
        builder.Services.AddMemoryCache();
        builder.Services.AddScoped<MemoryStorageUtility>();
        builder.Services.AddSingleton<MemoryCacheConfig>();
        builder.Services.AddSingleton<PdfTextCache>();
        builder.Services.AddScoped<RepositoryCache>();

        // Blazor Web App (.NET 8+ model) — replaces classic AddRazorPages + AddServerSideBlazor.
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();

        // MongoDB repository
        builder.Services.AddScoped<IFileRepo, FileService>();
        // PostgreSQL repository (coexists alongside MongoDB)
        builder.Services.AddScoped<IPgFileRepo, PgFileService>();
        // GridFS — registered but not currently wired into upload/download flow
        builder.Services.AddScoped<IGridSfRepo, GridSfService>();
        builder.Host.UseSerilog((ctx, lc) =>
            lc.WriteTo.Console().ReadFrom.Configuration(ctx.Configuration));
        builder.Services.AddResponseCompression(opts =>
        {
            opts.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
                  new[] { "application/octet-stream" });
        });
        builder.Services.AddHealthChecks()
            .AddCheck<MongoPingHealthCheck>("mongodb")
            .AddCheck<PostgresHealthCheck>("postgres");
        builder.Services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomLeft;
            config.SnackbarConfiguration.PreventDuplicates = false;
            config.SnackbarConfiguration.NewestOnTop = false;
            config.SnackbarConfiguration.ShowCloseIcon = true;
            config.SnackbarConfiguration.VisibleStateDuration = 2000;
            config.SnackbarConfiguration.HideTransitionDuration = 500;
            config.SnackbarConfiguration.ShowTransitionDuration = 500;
            config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
        });
        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler();
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        // Swagger was exposed in every environment; keep it dev-only.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
            });
        }

        app.UseResponseCompression();
        app.UseHttpsRedirection();

        app.UseStaticFiles();
        app.UseAntiforgery();

        app.MapControllers();
        // Health check endpoint (used by Caddy health_uri /health) — now pings MongoDB + PostgreSQL.
        app.MapHealthChecks("/health");
        // Blazor Web App routing: App.razor is the document root; all components interactive via SignalR.
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.Run();
    }
}
