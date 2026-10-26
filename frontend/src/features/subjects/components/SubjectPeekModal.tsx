import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import { videosService } from '../../videos/services/videosService'
import type { NotaSinTarjetas } from '../../study/types'
import type { Subject } from '../types'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'
import { formatDate } from '../../../shared/dates/dates'
import { NoteIcon, ReviewIcon } from '../../../shared/icons'

interface Props {
  subject: Subject
  /** Notas sin tarjetas de ESTA materia (el hub ya las tiene cargadas; no se vuelve a pedir). */
  notesWithoutCards: NotaSinTarjetas[]
  onClose: () => void
}

const pluralize = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`

/**
 * QUÉ: modal informativo "peek" de una materia (ui-hub-jerarquia-y-cierre-guiado, 4.2).
 * Solo lectura: resalta lo de retomar (repasos, notas sin tarjeta, última vez + último
 * tema), desglose por tema como CONTEO y contexto calmo. Una única puerta de salida.
 * POR QUÉ: el hub queda calmo y el detalle es on-demand; sin accesos accionables (eso es
 * la página de la materia) ni barras/% (métricas de logro = ilusión de competencia, LHTL).
 * Cada fuente de datos tolera su fallo por separado (muestra "—" y sigue).
 */
export function SubjectPeekModal({ subject, notesWithoutCards, onClose }: Props) {
  const [pomodoros, setPomodoros] = useState<number | null>(null)
  const [metrics, setMetrics] = useState<Metrics | null>(null)
  const [videos, setVideos] = useState<number | null>(null)

  useEffect(() => {
    let active = true
    statsService.get()
      .then((s) => active && setPomodoros(s.bySubject.find((x) => x.subject === subject.name)?.pomodoros ?? 0))
      .catch(() => undefined)
    metricsService.get(subject.id).then((m) => active && setMetrics(m)).catch(() => undefined)
    videosService.getAll(subject.id).then((v) => active && setVideos(v.length)).catch(() => undefined)
    return () => {
      active = false
    }
  }, [subject.id, subject.name])

  // Escape cierra (accesibilidad por teclado, además del clic afuera).
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  const unclosedByTopic: Record<string, number> = {}
  for (const n of notesWithoutCards) unclosedByTopic[n.topicId] = (unclosedByTopic[n.topicId] ?? 0) + 1


  return (
    <div className="peek-backdrop" data-testid="peek-backdrop" onClick={onClose}>
      <div
        className="peek-modal subject-tint"
        style={subjectColorStyle(subject.color)}
        role="dialog"
        aria-modal="true"
        aria-label={`Detalle de ${subject.name}`}
        onClick={(e) => e.stopPropagation()}
      >
        <h2>{subject.name}</h2>

        <div className="peek-retomar">
          <p className="muted"><strong>Para retomar</strong></p>
          {subject.reviewsDue > 0 ? (
            <p className="peek-pendiente"><ReviewIcon className="icon" aria-hidden="true" /> {subject.reviewsDue} para repasar hoy</p>
          ) : subject.nextReview ? (
            <p>próximo repaso: {formatDate(subject.nextReview)}</p>
          ) : null}
          {notesWithoutCards.length > 0 && (
            <p className="peek-pendiente"><NoteIcon className="icon" aria-hidden="true" /> {pluralize(notesWithoutCards.length, 'nota sin tarjetas', 'notas sin tarjetas')}</p>
          )}
          {subject.lastActivity ? (
            <p>
              Última vez: {formatDate(subject.lastActivity)}
              {subject.lastTopicName && <> · Último tema: {subject.lastTopicName}</>}
            </p>
          ) : (
            <p className="muted">Todavía sin sesiones.</p>
          )}
        </div>

        {metrics && metrics.topics.length > 0 && (
          <div>
            <p className="muted"><strong>Por tema</strong></p>
            <ul className="peek-temas">
              {metrics.topics.map((t) => {
                const unclosed = unclosedByTopic[t.topicId] ?? 0
                return (
                  <li key={t.topicId}>
                    {t.name} <span className="muted">· {pluralize(t.blocks, 'bloque', 'bloques')}</span>
                    {unclosed > 0 && <span className="chip chip-quieto"> {unclosed} sin cerrar</span>}
                  </li>
                )
              })}
            </ul>
          </div>
        )}

        <p className="muted peek-contexto">
          🍅 {pomodoros === null ? '—' : pluralize(pomodoros, 'pomodoro', 'pomodoros')} ·{' '}
          {metrics ? pluralize(metrics.totalBlocks, 'bloque', 'bloques') : '—'} ·{' '}
          {metrics ? `${metrics.totalActualMin} min de foco` : '—'} ·{' '}
          {videos === null ? '—' : pluralize(videos, 'video', 'videos')}
        </p>

        <div className="peek-acciones">
          <Link to={`/materia/${subject.id}`} className="boton-link peek-entrar">
            Entrar a la materia →
          </Link>
          <button type="button" className="secundario pequeno" onClick={onClose}>
            Cerrar
          </button>
        </div>
      </div>
    </div>
  )
}
