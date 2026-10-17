import { SUBJECT_PRESETS } from './subjectColor'

// Selector de color de materia: solo los 7 presets Okabe-Ito.
// QUÉ: grupo de botones con aria-pressed (sin hex libre).
// POR QUÉ: restringir a una paleta segura para daltonismo garantiza identidades
// distinguibles y con buen contraste; un color libre podía ser ilegible o
// parecerse a un color de estado.
export function SubjectColorPicker({
  value,
  onChange,
}: {
  value: string
  onChange: (hex: string) => void
}) {
  return (
    <div className="color-presets-wrapper">
      {/* Rótulo VISIBLE: antes solo existía el aria-label del grupo, legible
          por lector de pantalla pero invisible en la UI. Se deja el aria-label
          igual como refuerzo (describe el grupo completo, no solo esta etiqueta). */}
      <span className="color-presets-label">Color</span>
      <div className="color-presets" role="group" aria-label="Color de la materia">
        {SUBJECT_PRESETS.map((p) => (
          <button
            key={p.hex}
            type="button"
            className="color-preset"
            style={{ backgroundColor: p.hex }}
            aria-label={p.name}
            aria-pressed={value.toLowerCase() === p.hex.toLowerCase()}
            title={p.name}
            onClick={() => onChange(p.hex)}
          />
        ))}
      </div>
    </div>
  )
}
