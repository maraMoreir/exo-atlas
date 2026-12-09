import { ApiError } from "../api/client";

export function ErrorPanel({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const offline = error instanceof ApiError && (error.status === 0 || error.status === 502 || error.status === 504 || error.status === 500);
  return (
    <div className="panel state-panel" role="alert">
      <h3>{offline ? "A API do ExoAtlas não respondeu" : "Algo deu errado nesta consulta"}</h3>
      <p>
        {offline
          ? "Confira se a API está rodando (dotnet run --project src/ExoAtlas.Api) e se o endereço em EXOATLAS_API_URL está certo."
          : error instanceof Error ? error.message : String(error)}
      </p>
      {onRetry && <button className="btn btn--ghost" onClick={onRetry}>Tentar de novo</button>}
    </div>
  );
}

export function Loading({ label = "Carregando dados" }: { label?: string }) {
  return (
    <div className="loading" role="status">
      <span className="loading-orbit" aria-hidden="true"><i /></span>
      {label}
    </div>
  );
}
