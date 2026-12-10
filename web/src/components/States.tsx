import { useEffect, useState } from "react";
import { ApiError, apiIsRemote } from "../api/client";

const OFFLINE_STATUSES = [0, 500, 502, 504];
const WAKE_HINT = "O servidor gratuito dorme quando ninguém usa e leva até um minuto para acordar. Já já os dados aparecem.";

export function ErrorPanel({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const offline = error instanceof ApiError && OFFLINE_STATUSES.includes(error.status);
  return (
    <div className="panel state-panel" role="alert">
      <h3>{offline ? "A API do ExoAtlas não respondeu" : "Algo deu errado nesta consulta"}</h3>
      <p>
        {offline
          ? apiIsRemote
            ? "Ela pode estar acordando: o servidor gratuito dorme quando ninguém usa. Espere alguns segundos e tente de novo."
            : "Confira se a API está rodando (dotnet run --project src/ExoAtlas.Api) e se o endereço em EXOATLAS_API_URL está certo."
          : error instanceof Error ? error.message : String(error)}
      </p>
      {onRetry && <button className="btn btn--ghost" onClick={onRetry}>Tentar de novo</button>}
    </div>
  );
}

export function Loading({ label = "Carregando dados" }: { label?: string }) {
  const slow = useSlow(4000);
  return (
    <div className="loading" role="status">
      <span className="loading-orbit" aria-hidden="true"><i /></span>
      {label}
      {slow && apiIsRemote && <small className="loading-hint">{WAKE_HINT}</small>}
    </div>
  );
}

function useSlow(delayMs: number) {
  const [slow, setSlow] = useState(false);
  useEffect(() => {
    const timeout = setTimeout(() => setSlow(true), delayMs);
    return () => clearTimeout(timeout);
  }, [delayMs]);
  return slow;
}
