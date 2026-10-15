import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../services/subjectsService'
import type { Subject } from '../types'

/**
 * Pantalla de detalle de una MATERIA (tarea 3.1, navegacion-por-materia).
 * Se llega desde el nombre de la tarjeta del tablero. "Empezar a estudiar" ya lleva
 * la materia elegida al setup: usa el mismo parámetro `subject` que la tarjeta.
 * Los accesos a Repasar/Rondas/Bancos/Biblioteca/Videos/Métricas llegan en 3.2 y las
 * estadísticas en 3.3. Los proyectos tienen su propia pantalla (tarea 4.1).
 */
export function SubjectPage() {
  const { id } = useParams<{ id: string }>()
  const [materia, setMateria] = useState<Subject | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState<string | null>(null)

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

        {materia && materia.type === 'Trabajo' && (
          <section className="card">
            <p className="muted">
              Esto es un proyecto: su pantalla propia llega en una tarea posterior. Mientras, se
              gestiona desde el tablero.
            </p>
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
