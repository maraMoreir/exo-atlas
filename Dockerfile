# ExoAtlas API image (also used by Render's free plan, see render.yaml).
# The NASA catalog is imported while the image is built, so the container starts with data and
# answers right after waking up. If the import fails during the build, the container imports on startup.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ExoAtlas.slnx ./
COPY src/ExoAtlas.Domain/ExoAtlas.Domain.csproj src/ExoAtlas.Domain/
COPY src/ExoAtlas.Infrastructure/ExoAtlas.Infrastructure.csproj src/ExoAtlas.Infrastructure/
COPY src/ExoAtlas.Api/ExoAtlas.Api.csproj src/ExoAtlas.Api/
COPY src/ExoAtlas.Worker/ExoAtlas.Worker.csproj src/ExoAtlas.Worker/
COPY src/ExoAtlas.Migrations.Sqlite/ExoAtlas.Migrations.Sqlite.csproj src/ExoAtlas.Migrations.Sqlite/
COPY src/ExoAtlas.Migrations.Postgres/ExoAtlas.Migrations.Postgres.csproj src/ExoAtlas.Migrations.Postgres/
RUN dotnet restore src/ExoAtlas.Api/ExoAtlas.Api.csproj && dotnet restore src/ExoAtlas.Worker/ExoAtlas.Worker.csproj
COPY src/ src/
RUN dotnet publish src/ExoAtlas.Api -c Release --no-restore -o /out/api \
 && dotnet publish src/ExoAtlas.Worker -c Release --no-restore -o /out/worker

# Import step: busting the cache with a different IMPORT_STAMP (e.g. a date) forces a fresh download.
FROM build AS data
ARG IMPORT_STAMP=0
ENV ConnectionStrings__ExoAtlas="Data Source=/data/exoatlas.db"
RUN mkdir -p /data && echo "import $IMPORT_STAMP" \
 && (dotnet /out/worker/ExoAtlas.Worker.dll --once \
     || (echo "Import failed during build; the container will import on startup." && rm -f /data/*)) \
 && ls -la /data

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /out/api ./api
COPY --from=build /out/worker ./worker
COPY --from=data /data ./data
COPY deploy/docker-entrypoint.sh ./docker-entrypoint.sh
ENV ConnectionStrings__ExoAtlas="Data Source=/app/data/exoatlas.db" \
    ASPNETCORE_ENVIRONMENT=Production \
    PORT=8080
RUN chmod +x ./docker-entrypoint.sh && chown -R app:app /app/data
USER app
EXPOSE 8080
ENTRYPOINT ["./docker-entrypoint.sh"]
