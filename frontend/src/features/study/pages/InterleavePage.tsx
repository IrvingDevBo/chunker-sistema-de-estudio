import { FocusSignal } from '../../../shared/focus/FocusSignal'
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useHideAppNavigation } from '../../../shared/navigation/NavigationVisibilityContext'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { Metaphor } from '../../../shared/components/Metaphor'
import { WhyBox } from '../../../shared/components/WhyBox'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import type { DueCard } from '../../cards/types'
import { studyService } from '../services/studyService'
import type { HardStartTopic, InterleavedSession } from '../types'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'
import { InterleaveIcon, SuggestRandomIcon } from '../../../shared/icons'

const MAX_TEMAS = 3

/**
 * Sesión INTERCALADA (PRD Fase 5.4c). A diferencia del repaso espaciado (que
 * baraja la cola), aquí eliges 2–3 temas relacionados y el sistema ALTERNA sus
 * tarjetas a propósito. El curso enseña que mezclar temas construye
 * flexibilidad y transferencia (ficha 7) y combate la fijación (Einstellung).
 * Es una herramienta DISTINTA del repaso: aquí no se califica ni se agenda —
 * es práctica de "elegir qué estrategia usar", no de espaciado.
 */
export function InterleavePage() {
  const [topics, setTopics] = useState<HardStartTopic[]>([])
  const [seleccion, setSeleccion] = useState<string[]>([])
  const [sesion, setSesion] = useState<InterleavedSession | null>(null)
  const [idx, setIdx] = useState(0)
  const [revelada, setRevelada] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  useEffect(() => {
    studyService
      .getHardStart()
      .then((t) => setTopics(t.filter((x) => x.notes > 0)))
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [])

  function alternarTema(id: string) {
    setSeleccion((prev) => {
      if (prev.includes(id)) return prev.filter((x) => x !== id)
      if (prev.length >= MAX_TEMAS) return prev
      return [...prev, id]
    })
  }

  async function empezar(auto: boolean) {
    setError(null)
    setCargando(true)
    try {
      const s = await studyService.getInterleaved(auto ? [] : seleccion)
      if (s.cards.length === 0) {
        setError('Esos temas no tienen tarjetas. Crea tarjetas en la Biblioteca o elige otros.')
        return
      }
      setSesion(s)
      setIdx(0)
      setRevelada(false)
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setCargando(false)
    }
  }

  const cardActual: DueCard | null = sesion?.cards[idx] ?? null

  // Ocultar la barra en sesión (polish-header-and-vocabulary, D5). QUÉ: mientras la sesión existe
  // y no terminó, la barra global no se muestra. POR QUÉ: es práctica de recuperación y la barra
  // distrae; al elegir temas o al terminar vuelve. Va antes del return condicional (reglas de hooks).
  useHideAppNavigation(sesion != null && cardActual != null)

  // --- Vista de sesión activa ---
  if (sesion && cardActual) {
    return (
      <div className="page">
        <main className="content width-form centrado">
          <p className="chip contexto-chip intercalando-chip">
            <InterleaveIcon className="icon" aria-hidden="true" /> Intercalando: {sesion.topics.join(' · ')}
          </p>
          <div className="card tarjeta-repaso">
            {/* Progreso dentro de la tarjeta (app-navigation): sin cabecera propia, el "n de N" vive aquí. */}
            <p className="muted progreso-tarjeta">{idx + 1} de {sesion.cards.length}</p>
            {/* Señal de enfoque: solo mientras se recupera; se va al revelar. */}
            {!revelada && <FocusSignal />}
            <p className="chip contexto-chip subject-tint" style={subjectColorStyle(cardActual.subjectColor)}>
              {cardActual.subjectName} · {cardActual.topicName}
            </p>
            <p className="pregunta">{cardActual.question}</p>
            {!revelada ? (
              <button onClick={() => setRevelada(true)}>Mostrar respuesta</button>
            ) : (
              <>
                <TextWithCode texto={cardActual.answer} className="respuesta" />
                <Metaphor texto={cardActual.metaphor} />
                <button
                  onClick={() => {
                    if (idx + 1 >= sesion.cards.length) {
                      setSesion(null) // fin de la sesión
                    } else {
                      setIdx((n) => n + 1)
                      setRevelada(false)
                    }
                  }}
                >
                  {idx + 1 >= sesion.cards.length ? 'Terminar' : 'Siguiente ▶'}
                </button>
              </>
            )}
          </div>
          {/* Salida propia (D5): sin barra, la sesión necesita una puerta visible al tablero. */}
          {/* F3 (spec visual-theme): salida TERCIARIA, chica y centrada bajo la tarjeta. */}
          <div className="salida-sesion">
            <Link to="/" className="boton-link ghost pequeno">Salir de la sesión</Link>
          </div>
        </main>
      </div>
    )
  }

  // --- Vista de configuración ---
  return (
    <div className="page">
      <main className="content width-form">
        <section className="card">
          <h2><InterleaveIcon className="icon" aria-hidden="true" /> Sesión intercalada</h2>
          <p className="microtexto-pedagogico">
            Elige 2–3 temas para mezclarlos en una misma sesión.{' '}
            <WhyBox>
              Estudiar temas mezclados (<strong>interleaving</strong>) es más incómodo que
              hacerlos en bloques, pero te enseña a <strong>elegir qué estrategia</strong> usar,
              no solo a ejecutarla. Construye flexibilidad y transferencia, y evita quedarte
              fijado en un solo enfoque.
            </WhyBox>
          </p>

          <ul className="lista-temas-intercalar">
            {topics.map((t) => (
              <li key={t.topicId}>
                <label className="check">
                  <input
                    type="checkbox"
                    checked={seleccion.includes(t.topicId)}
                    disabled={!seleccion.includes(t.topicId) && seleccion.length >= MAX_TEMAS}
                    onChange={() => alternarTema(t.topicId)}
                  />
                  {t.subjectName} · <strong>{t.topicName}</strong>{' '}
                  <span className="muted">({t.notes} {t.notes === 1 ? 'nota' : 'notas'})</span>
                </label>
              </li>
            ))}
          </ul>
          {topics.length === 0 && <p className="muted">Aún no hay temas con notas. Crea notas y tarjetas primero.</p>}

          {error && <p className="error">{error}</p>}

          <div className="acciones-nota">
            <button onClick={() => empezar(false)} disabled={cargando || seleccion.length < 2}>
              {cargando ? 'Cargando…' : `Intercalar ${seleccion.length} temas`}
            </button>
            <button className="secundario" onClick={() => empezar(true)} disabled={cargando}>
              <SuggestRandomIcon className="icon" aria-hidden="true" /> Sugerir automáticamente
            </button>
          </div>
        </section>
      </main>
    </div>
  )
}
