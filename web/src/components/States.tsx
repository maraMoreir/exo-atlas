import { useEffect, useState } from "react";
import { ApiError, apiIsRemote } from "../api/client";

const WAKE_HINT = "O servidor gratuito dorme quando ninguém usa e leva até um minuto para acordar. Já já os dados aparecem.";

export function ErrorPanel({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const offline = error instanceof ApiError && (error.status === 0 || error.status === 502 || error.status === 504 || error.status === 500);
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

function useSlow(ms: number) {
  const [slow, setSlow] = useState(false);
  useEffect(() => {
    const t = setTimeout(() => setSlow(true), ms);
    return () => clearTimeout(t);
  }, [ms]);
  return slow;
}
