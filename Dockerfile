# DotDojo — container images (docs/guide/deployer.md).
#
#   docker build -t dotdojo-web .
#   docker run --rm -e ConnectionStrings__Database=… dotdojo-web migrate-database   before each start
#   docker run --rm -e ConnectionStrings__Database=… dotdojo-web import-questions content/questions
#   docker run -d -p 8080:8080 -e ConnectionStrings__Database=… dotdojo-web
#
# One image for the site, its migrations and the import: they always belong to the same version of the code.
# Secrets never enter an image: the connection string comes from the environment at run time
# (ConnectionStrings__Database).

ARG DOTNET_VERSION=10.0

# --- Build: publish the host in Release (WebAssembly of widget A trimmed, static files precompressed).
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
# The analyzer settings (.editorconfig) and the SDK version (global.json) are part of the build.
COPY .editorconfig global.json Directory.Build.props Directory.Packages.props DotDojo.slnx dotnet-tools.json ./
COPY src/ src/
# Linux only: the native files of other platforms stay out of the image.
RUN dotnet publish src/API/DotDojo.Api -c Release --runtime linux-x64 --self-contained false -o /app/publish

# --- Web: the published host and the question bank, for the import-questions verb.
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS web
WORKDIR /app
COPY --from=build /app/publish ./
COPY content/questions/ ./content/questions/
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    # Behind the reverse proxy: the client address (rate limit) and the scheme (links) come from X-Forwarded-*.
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    # Logs as compact JSON on stdout, for the log collector.
    Serilog__WriteTo__0__Args__formatter="Serilog.Formatting.Compact.RenderedCompactJsonFormatter, Serilog.Formatting.Compact"
# The Data Protection keys (antiforgery, Blazor circuits) live here: mount a volume on it so that they survive a
# restart. Created now, owned by the app user, so that the volume Docker initialises from it is writable.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R "$APP_UID:$APP_UID" /home/app/.aspnet
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "DotDojo.Api.dll"]
