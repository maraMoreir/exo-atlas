import { useRef, useState } from "react";
import type { Media } from "../api/types";

const TOPIC_LABELS: Record<string, string> = {
  kepler: "Kepler", k2: "Missão K2", tess: "TESS", jwst: "James Webb", hubble: "Hubble", spitzer: "Spitzer",
  illustration: "Ilustração", "habitable-zone": "Zona habitável",
};
const MAX_DESCRIPTION_LENGTH = 420;

function shorten(text: string) {
  return text.length > MAX_DESCRIPTION_LENGTH ? text.slice(0, MAX_DESCRIPTION_LENGTH) + "…" : text;
}

export function MediaGallery({ media }: { media: Media[] }) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const [openImage, setOpenImage] = useState<Media | null>(null);
  const images = media.filter((image) => image.previewUrl);

  if (images.length === 0)
    return (
      <div className="panel state-panel">
        <h3>Nenhuma imagem da NASA ligada a este planeta ainda</h3>
        <p>As imagens chegam pelo worker de importação. Rode-o com acesso à internet para buscar fotos das missões que observaram este mundo.</p>
      </div>
    );

  const showImage = (image: Media) => {
    setOpenImage(image);
    dialogRef.current?.showModal();
  };
  const closeDialog = () => dialogRef.current?.close();

  return (
    <>
      <ul className="gallery">
        {images.map((image, position) => (
          <li key={image.nasaId} className={position === 0 ? "gallery-lead" : ""}>
            <button onClick={() => showImage(image)} aria-label={`Ampliar: ${image.title}`}>
              <img src={image.previewUrl!} alt="" loading="lazy" />
              <span className="gallery-cap">
                <em>{TOPIC_LABELS[image.topic] ?? image.topic}</em>
                {image.title}
              </span>
            </button>
          </li>
        ))}
      </ul>
      <dialog
        ref={dialogRef}
        className="lightbox"
        onClose={() => setOpenImage(null)}
        onClick={(event) => { if (event.target === dialogRef.current) closeDialog(); }}
      >
        {openImage && (
          <figure>
            <img src={openImage.previewUrl!} alt={openImage.title} />
            <figcaption>
              <h3>{openImage.title}</h3>
              {openImage.description && <p>{shorten(openImage.description)}</p>}
              <p className="lightbox-meta">
                {[openImage.center, openImage.dateCreated && new Date(openImage.dateCreated).getFullYear()].filter(Boolean).join(", ")}
                {" "}<a href={openImage.detailsUrl} target="_blank" rel="noreferrer">Ver na NASA</a>
              </p>
            </figcaption>
            <button className="lightbox-x" onClick={closeDialog} aria-label="Fechar">×</button>
          </figure>
        )}
      </dialog>
    </>
  );
}
