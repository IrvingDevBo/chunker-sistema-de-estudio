import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import { videosService } from '../../videos/services/videosService'
import type { NotaSinTarjetas } from '../../study/types'
import type { Subject } from '../types'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'

interface Props {
  subject: Subject
  /** Notas sin tarjetas de ESTA materia (el hub ya las tiene cargadas; no se vuelve a pedir). */
  notesWithoutCards: NotaSinTarjetas[]
  onClose: () => void
}

const plural = (n: number, uno: string, varios: string) => `${n} ${n === 1 ? uno : varios}`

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
    let vigente = true
    statsService.get()
      .then((s) => vigente && setPomodoros(s.bySubject.find((x) => x.subject === subject.name)?.pomodoros ?? 0))
      .catch(() => undefined)
    metricsService.get(subject.id).then((m) => vigente && setMetrics(m)).catch(() => undefined)
    videosService.getAll(subject.id).then((v) => vigente && setVideos(v.length)).catch(() => undefined)
    return () => {
      vigente = false
    }
  }, [subject.id, subject.name])

  // Escape cierra (accesibilidad por teclado, además del clic afuera).
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [onClose])

  const sinCerrarPorTema: Record<string, number> = {}
  for (const n of notesWithoutCards) sinCerrarPorTema[n.topicId] = (sinCerrarPorTema[n.topicId] ?? 0) + 1

  const fecha = (iso: string) => new Date(iso).toLocaleDateString('es-AR', { timeZone: 'UTC' })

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
            <p className="peek-pendiente">🔁 {subject.reviewsDue} para repasar hoy</p>
          ) : subject.nextReview ? (
            <p>próximo repaso: {fecha(subject.nextReview)}</p>
          ) : null}
          {notesWithoutCards.length > 0 && (
            <p className="peek-pendiente">📝 {plural(notesWithoutCards.length, 'nota sin tarjetas', 'notas sin tarjetas')}</p>
          )}
          {subject.lastActivity ? (
            <p>
              Última vez: {fecha(subject.lastActivity)}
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
                const sinCerrar = sinCerrarPorTema[t.topicId] ?? 0
                return (
                  <li key={t.topicId}>
                    {t.name} <span className="muted">· {plural(t.blocks, 'bloque', 'bloques')}</span>
                    {sinCerrar > 0 && <span className="chip chip-quieto"> {sinCerrar} sin cerrar</span>}
                  </li>
                )
              })}
            </ul>
          </div>
        )}

        <p className="muted peek-contexto">
          🍅 {pomodoros === null ? '—' : plural(pomodoros, 'pomodoro', 'pomodoros')} ·{' '}
          {metrics ? plural(metrics.totalBlocks, 'bloque', 'bloques') : '—'} ·{' '}
          {metrics ? `${metrics.totalActualMin} min de foco` : '—'} ·{' '}
          {videos === null ? '—' : plural(videos, 'video', 'videos')}
        </p>

        <div className="peek-acciones">
          <Link to={`/materia/${subject.id}`} className="boton-link peek-entrar">
            Entrar a la materia →
          </Link>
          <button type="button" className="ghost pequeno" onClick={onClose}>
            Cerrar
          </button>
        </div>
      </div>
    </div>
  )
}
