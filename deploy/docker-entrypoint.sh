#!/bin/sh
# Starts the ExoAtlas API. If the image was built without data (NASA unreachable during the build),
# runs one import first so the API never starts empty.
set -e
DB=/app/data/exoatlas.db
if [ ! -s "$DB" ]; then
  echo "No database in the image: importing from NASA before starting the API..."
  dotnet /app/worker/ExoAtlas.Worker.dll --once || echo "Import failed; starting the API anyway."
fi
export ASPNETCORE_HTTP_PORTS="${PORT:-8080}"
exec dotnet /app/api/ExoAtlas.Api.dll
