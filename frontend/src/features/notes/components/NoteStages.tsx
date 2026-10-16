import { noteStages } from '../utils/closure'

/**
 * Pipeline de cierre POR NOTA en etapas (estudiada · nota · tarjetas).
 * CONCEPTO: estado como etapas, NUNCA barra ni %. POR QUÉ: señala qué falta
 * cerrar (tarjetas pendientes) sin convertirlo en un puntaje a "llenar".
 * Reutilizable: el modal informativo del hub puede importarlo tal cual.
 */
export function NoteStages({ note }: { note: { cards: number } }) {
  return (
    <ol className="nota-etapas" aria-label="Estado de cierre de la nota">
      {noteStages(note).map((e) => (
        <li key={e.key} className={e.done ? 'etapa-hecha' : 'etapa-pendiente'}>
          {e.done ? '✓ ' : '○ '}
          {e.label}
        </li>
      ))}
    </ol>
  )
}
