import { useRef, useState } from "react";
import type { Media } from "../api/types";

const TOPIC_LABELS: Record<string, string> = {
  kepler: "Kepler", k2: "Missão K2", tess: "TESS", jwst: "James Webb", hubble: "Hubble", spitzer: "Spitzer",
  illustration: "Ilustração", "habitable-zone": "Zona habitável",
};

export function MediaGallery({ media }: { media: Media[] }) {
  const dlg = useRef<HTMLDialogElement>(null);
  const [open, setOpen] = useState<Media | null>(null);
  const items = media.filter((m) => m.previewUrl);
  if (items.length === 0)
    return (
      <div className="panel state-panel">
        <h3>Nenhuma imagem da NASA ligada a este planeta ainda</h3>
        <p>As imagens chegam pelo worker de importação. Rode-o com acesso à internet para buscar fotos das missões que observaram este mundo.</p>
      </div>
    );
  const show = (m: Media) => { setOpen(m); dlg.current?.showModal(); };
  return (
    <>
      <ul className="gallery">
        {items.map((m, i) => (
          <li key={m.nasaId} className={i === 0 ? "gallery-lead" : ""}>
            <button onClick={() => show(m)} aria-label={`Ampliar: ${m.title}`}>
              <img src={m.previewUrl!} alt="" loading="lazy" />
              <span className="gallery-cap">
                <em>{TOPIC_LABELS[m.topic] ?? m.topic}</em>
                {m.title}
              </span>
            </button>
          </li>
        ))}
      </ul>
      <dialog ref={dlg} className="lightbox" onClose={() => setOpen(null)} onClick={(e) => e.target === dlg.current && dlg.current.close()}>
        {open && (
          <figure>
            <img src={open.previewUrl!} alt={open.title} />
            <figcaption>
              <h3>{open.title}</h3>
              {open.description && <p>{open.description.length > 420 ? open.description.slice(0, 420) + "…" : open.description}</p>}
              <p className="lightbox-meta">
                {[open.center, open.dateCreated && new Date(open.dateCreated).getFullYear()].filter(Boolean).join(", ")}
                {" "}<a href={open.detailsUrl} target="_blank" rel="noreferrer">Ver na NASA</a>
              </p>
            </figcaption>
            <button className="lightbox-x" onClick={() => dlg.current?.close()} aria-label="Fechar">×</button>
          </figure>
        )}
      </dialog>
    </>
  );
}
