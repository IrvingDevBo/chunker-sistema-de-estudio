import { topicClosureLabel } from '../utils/closure'

/**
 * Conteo por tema "N notas · M sin cerrar". Texto quieto (muted), sin barra ni %.
 * Reutilizable (SubjectPage y el modal informativo del hub). Sin notas: no pinta nada.
 */
export function TopicClosureCount({ notes }: { notes: { cards: number }[] }) {
  const label = topicClosureLabel(notes)
  if (!label) return null
  return <span className="muted conteo-tema">{label}</span>
}
