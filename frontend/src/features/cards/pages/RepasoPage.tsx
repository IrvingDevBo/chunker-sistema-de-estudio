import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { Metafora } from '../../../shared/components/Metafora'
import { TextoConCodigo } from '../../../shared/components/TextoConCodigo'
import { cardsService } from '../services/cardsService'
import type { Calificacion, DueCard } from '../types'

/**
 * Sesión de repaso espaciado (PRD §5.4). El flujo fuerza el RECUERDO ACTIVO:
 * primero SOLO la pregunta (intentas recordar de memoria), después revelas y
 * te autoevalúas con honestidad. La calificación va al backend, SM-2
 * recalcula el intervalo, y "otra vez" re-encola la tarjeta EN ESTA MISMA
 * sesión (fallaste → la vuelves a ver hoy hasta que salga).
 */
export function RepasoPage() {
  const [cola, setCola] = useState<DueCard[]>([])
  const [cargando, setCargando] = useState(true)
  const [revelada, setRevelada] = useState(false)
  const [hechas, setHechas] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  // Modo práctica deliberada (5.4a): prioriza lo que MÁS se falla.
  const [deliberada, setDeliberada] = useState(false)

  useEffect(() => {
    setCargando(true)
    const cargar = deliberada ? cardsService.getDeliberate() : cardsService.getDue()
    cargar
      .then(setCola)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setCargando(false))
  }, [deliberada])

  const actual = cola[0] ?? null

  async function calificar(calificacion: Calificacion) {
    if (!actual || enviando) return
    setError(null)
    setEnviando(true)
    try {
      await cardsService.review(actual.cardId, calificacion)
      setCola((prev) => {
        const resto = prev.slice(1)
        // "Otra vez" = fallo: la tarjeta vuelve al FINAL de la cola de hoy.
        return calificacion === 'otraVez' ? [...resto, prev[0]] : resto
      })
      if (calificacion !== 'otraVez') setHechas((n) => n + 1)
      setRevelada(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">
          🔁 Repaso · quedan {cola.length} {hechas > 0 && `· hechas ${hechas}`}
        </span>
      </header>

      <main className="content estrecho centrado">
        {/* Toggle práctica deliberada (5.4a): reordena la cola por lo más fallado. */}
        <label className="check toggle-deliberada">
          <input
            type="checkbox"
            checked={deliberada}
            onChange={(e) => {
              setDeliberada(e.target.checked)
              setRevelada(false)
              setHechas(0)
            }}
          />
          🎯 Práctica deliberada (primero lo que más fallas)
        </label>

        {cargando && <p className="muted centrado-texto">Cargando la cola de hoy…</p>}
        {error && <p className="error centrado-texto">{error}</p>}

        {!cargando && !actual && (
          <div className="card resumen">
            <h2>{hechas > 0 ? '🎉 Cola de hoy completada' : '✨ Nada que repasar hoy'}</h2>
            <p className="muted">
              {hechas > 0
                ? `Repasaste ${hechas} ${hechas === 1 ? 'tarjeta' : 'tarjetas'}. El espaciado hará el resto.`
                : 'Las tarjetas nuevas y las vencidas aparecerán aquí. Crea tarjetas desde la Biblioteca.'}
            </p>
            <div className="acciones-nota" style={{ justifyContent: 'center' }}>
              <Link to="/" className="boton-link">Volver al tablero</Link>
              <Link to="/biblioteca" className="boton-link secundario">📚 Biblioteca</Link>
            </div>
          </div>
        )}

        {actual && (
          <div className="card tarjeta-repaso">
            {/* Contexto del chunk: de qué pieza viene esta tarjeta. */}
            <p className="chip contexto-chip">
              <span
                className="subject-color"
                style={{ backgroundColor: actual.materiaColor ?? '#64748b' }}
              />
              {actual.materiaNombre} · {actual.temaNombre} · {actual.notaTitulo}
            </p>

            <p className="pregunta">{actual.pregunta}</p>

            {/* Señal anti-ilusión (5.4d): sugerencia suave, no bloquea. */}
            {actual.ilusionCompetencia && (
              <p className="aviso-ilusion">
                💡 Siempre te resulta "fácil" y nunca fallas. ¿La pregunta es demasiado sencilla?
                Considera reformularla más exigente — practicar solo lo fácil da ilusión de competencia.
              </p>
            )}

            {!revelada ? (
              <>
                <p className="muted centrado-texto">
                  Recuerda la respuesta de memoria antes de revelar.
                </p>
                <button onClick={() => setRevelada(true)}>Mostrar respuesta</button>
              </>
            ) : (
              <>
                {/* Fase 7.6: la respuesta puede traer bloques de código. */}
                <TextoConCodigo texto={actual.respuesta} className="respuesta" />
                {/* Fase 7.5: la metáfora aparece SOLO aquí (tras revelar) y
                    colapsada — verla antes sería una pista gratis. */}
                <Metafora texto={actual.metafora} />
                <p className="muted centrado-texto">¿Qué tal lo recordaste? Sé honesto: el algoritmo trabaja con tu respuesta.</p>
                <div className="botones-calificacion">
                  <button className="calif otra-vez" disabled={enviando} onClick={() => calificar('otraVez')}>
                    Otra vez
                  </button>
                  <button className="calif dificil" disabled={enviando} onClick={() => calificar('dificil')}>
                    Difícil
                  </button>
                  <button className="calif bien" disabled={enviando} onClick={() => calificar('bien')}>
                    Bien
                  </button>
                  <button className="calif facil" disabled={enviando} onClick={() => calificar('facil')}>
                    Fácil
                  </button>
                </div>
              </>
            )}
          </div>
        )}
      </main>
    </div>
  )
}
