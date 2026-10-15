import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../services/subjectsService'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import type { Metrics } from '../../metrics/types'
import type { Subject } from '../types'

/**
 * Pantalla de detalle de una MATERIA (3.1–3.3) o de un PROYECTO (4.1–4.2), según su
 * tipo (navegacion-por-materia). Se llega desde el nombre de la tarjeta del tablero.
 * "Empezar" lleva la materia/proyecto elegido al setup con el parámetro `subject`.
 */
export function SubjectPage() {
  const { id } = useParams<{ id: string }>()
  const [materia, setMateria] = useState<Subject | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Tarea 3.3: estadísticas INFORMATIVAS de la materia (no de producto, LHTL ficha 14).
  // Pomodoros vienen de /stats (relación por nombre, igual que las tarjetas) y el
  // estimado vs. real de /metricas/{id}. Cada una tolera su fallo por separado.
  const [pomodoros, setPomodoros] = useState<number | null>(null)
  const [metricas, setMetricas] = useState<Metrics | null>(null)
  const materiaId = materia?.id
  const materiaNombre = materia?.name
  useEffect(() => {
    if (!materiaId || !materiaNombre) return
    let vigente = true
    statsService
      .get()
      .then((s) => {
        if (vigente) setPomodoros(s.bySubject.find((x) => x.subject === materiaNombre)?.pomodoros ?? 0)
      })
      .catch(() => {
        if (vigente) setPomodoros(null)
      })
    metricsService
      .get(materiaId)
      .then((m) => {
        if (vigente) setMetricas(m)
      })
      .catch(() => {
        if (vigente) setMetricas(null)
      })
    return () => {
      vigente = false
    }
  }, [materiaId, materiaNombre])

  const resumenTiempo = (m: Metrics | null): string => {
    if (!m) return '—'
    if (m.totalEstimatedMin === 0) return `${m.totalActualMin} min de foco (sin estimar)`
    return `${m.totalActualMin} min de foco, de ${m.totalEstimatedMin} estimados`
  }

  useEffect(() => {
    if (!id) return
    let vigente = true
    setCargando(true)
    setError(null)
    subjectsService
      .getById(id)
      .then((s) => {
        if (vigente) setMateria(s)
      })
      .catch((err) => {
        if (vigente) setError(getApiErrorMessage(err))
      })
      .finally(() => {
        if (vigente) setCargando(false)
      })
    return () => {
      vigente = false
    }
  }, [id])

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">
          ← Tablero
        </Link>
      </header>

      <main className="content">
        {cargando && <p className="muted">Cargando…</p>}
        {error && <p className="error">{error}</p>}

        {/* Tarea 4.1 (navegacion-por-materia): pantalla de PROYECTO. Mismo modelo que una
            materia (Subject con type Trabajo); cambia el flujo: el bloque exige objetivo
            y tiempo estimado, como ya hace el setup de trabajo. */}
        {materia && materia.type === 'Trabajo' && (
          <section className="card">
            <h2>💼 {materia.name}</h2>
            {materia.description && <p className="muted">{materia.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${materia.id}`} className="boton-link">
                💼 Empezar bloque
              </Link>
            </div>
            <p className="muted">El bloque pide un objetivo y un tiempo estimado antes de empezar.</p>

            {/* Tarea 4.2: bitácora y pendientes viven en Biblioteca (la bitácora por
                proyecto y los pendientes por tarea), así que se agrupan en un acceso. */}
            <div className="materia-accesos">
              <p className="muted">
                <strong>En este proyecto</strong>
              </p>
              <div className="cta-botones">
                <Link to={`/biblioteca?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📋 Bitácora y pendientes
                </Link>
                <Link to={`/metricas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
              </div>
            </div>
          </section>
        )}

        {materia && materia.type !== 'Trabajo' && (
          <section className="card">
            <h2>
              <span
                className="subject-color"
                style={{ backgroundColor: materia.color ?? '#64748b' }}
              />{' '}
              {materia.name}
            </h2>
            {materia.description && <p className="muted">{materia.description}</p>}
            <div className="cta-botones">
              <Link to={`/estudiar?subject=${materia.id}`} className="boton-link">
                🍅 Empezar a estudiar
              </Link>
            </div>

            {/* Tarea 3.3: informativo. Sin métricas de producto (ni "temas dominados"
                ni "% completado"): solo tiempo y bloques de foco reales. */}
            <div className="materia-estadisticas">
              <p className="muted">
                <strong>Estadísticas</strong> <span>(informativas)</span>
              </p>
              <p>🍅 {pomodoros === null ? '—' : pomodoros} pomodoros completados</p>
              <p>⏱ {resumenTiempo(metricas)}</p>
              {metricas && <p className="muted">{metricas.totalBlocks} bloques de foco</p>}
            </div>

            {/* Tarea 3.2: lo que vive dentro de la materia. Cada acceso abre en su
                contexto (?subject=). Repasar y Videos por materia dependen de backend
                (ver BACKLOG): se muestran deshabilitados, con su motivo, en vez de
                llevar a una pantalla global que parezca la de la materia. */}
            <div className="materia-accesos">
              <p className="muted">
                <strong>En esta materia</strong>
              </p>
              <div className="cta-botones">
                <button
                  type="button"
                  className="boton-link secundario pequeno"
                  disabled
                  title="Repaso por materia: pendiente de backend (ver BACKLOG)"
                >
                  🔁 Repasar esta materia
                </button>
                <Link to={`/rondas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  🎤 Rondas
                </Link>
                <Link to={`/bancos?subject=${materia.id}`} className="boton-link secundario pequeno">
                  🏦 Bancos
                </Link>
                <Link to={`/biblioteca?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📚 Biblioteca
                </Link>
                <Link to={`/metricas?subject=${materia.id}`} className="boton-link secundario pequeno">
                  📊 Métricas
                </Link>
                <button
                  type="button"
                  className="boton-link secundario pequeno"
                  disabled
                  title="Videos por materia: pendiente de backend (ver BACKLOG)"
                >
                  🎬 Videos
                </button>
              </div>
              <p className="muted">
                Repasar y Videos por materia llegan con el backend pendiente (ver BACKLOG).
              </p>
            </div>
          </section>
        )}
      </main>
    </div>
  )
}
