# .NET 11 GA images (was 11.0-preview-alpine).
# Layer order: restore first so code-only changes reuse the cached dependency layer.
FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS build
WORKDIR /src
COPY Google-Like-Blazor.csproj ./Google-Like-Blazor/
RUN dotnet restore ./Google-Like-Blazor/Google-Like-Blazor.csproj
COPY . ./Google-Like-Blazor/
RUN dotnet publish ./Google-Like-Blazor/Google-Like-Blazor.csproj -c Release -o /app/published-app

FROM mcr.microsoft.com/dotnet/aspnet:11.0-alpine AS runtime
WORKDIR /app
EXPOSE 8080
# Runtime listens on 8080; Caddy proxies gl-blzapp:8080 (DOTNET_URLS was wrong: the
# runtime reads ASPNETCORE_URLS, not DOTNET_URLS).
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/published-app /app
ENTRYPOINT ["dotnet", "/app/Google-Like-Blazor.dll"]
