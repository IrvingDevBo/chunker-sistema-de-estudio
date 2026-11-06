import { FocusSignal } from '../../../shared/focus/FocusSignal'
import { DoneIcon, FocusIcon, TipIcon } from '../../../shared/icons'
import { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { Metaphor } from '../../../shared/components/Metaphor'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import { formatDate } from '../../../shared/dates/dates'
import { cardsService } from '../services/cardsService'
import type { Grade, DueCard, ScheduleSnapshot } from '../types'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'
import { useReviewShortcuts } from '../useReviewShortcuts'
import { ReviewEmptyScreen, ReviewFinalScreen } from '../components/ReviewEndScreens'
import { useHideAppNavigation } from '../../../shared/navigation/NavigationVisibilityContext'

/**
 * QUÉ: texto del intervalo previsto (D4): 0 -> "hoy", 1 -> "1 día", N -> "N días".
 * POR QUÉ: el servidor manda días enteros; la UI solo los nombra en español natural.
 */
function formatInterval(days: number): string {
  if (days <= 0) return 'hoy'
  return days === 1 ? '1 día' : `${days} días`
}

/** D1: nombre visible de cada calificación, para el aviso "Calificada «Bien»". */
const GRADE_LABEL: Record<Grade, string> = {
  otraVez: 'Otra vez',
  dificil: 'Difícil',
  bien: 'Bien',
  facil: 'Fácil',
}

/** D1: tiempo que se ofrece "Deshacer" (el servidor admite hasta 60 s; la UI es más estricta). */
const DESHACER_MS = 5000

/** D1: lo necesario para deshacer la última calificación. */
interface UltimaCalificacion {
  card: DueCard
  grade: Grade
  reviewLogId: string
  previous: ScheduleSnapshot
}

/**
 * Sesión de repaso espaciado (PRD §5.4). El flujo fuerza el RECUERDO ACTIVO:
 * primero SOLO la pregunta (intentas recordar de memoria), después revelas y
 * te autoevalúas con honestidad. La calificación va al backend, SM-2
 * recalcula el intervalo, y "otra vez" re-encola la tarjeta EN ESTA MISMA
 * sesión (fallaste → la vuelves a ver hoy hasta que salga).
 */
export function ReviewPage() {
  // D4 (ui-hub-repaso-y-mezclas): lanzar una mezcla o "Repasar esta materia"
  // reusa ESTA pantalla, pasando qué materias entran por query param — no es
  // otra mecánica, solo qué subconjunto baraja el backend.
  const [searchParams] = useSearchParams()
  const subjectIds = useMemo(() => {
    const raw = searchParams.get('subjects')
    return raw ? raw.split(',').filter(Boolean) : undefined
  }, [searchParams])

  // Cierre guiado de ronda: `?topics=` acota a los temas de la ronda recién cerrada.
  const topicIds = useMemo(() => {
    const raw = searchParams.get('topics')
    return raw ? raw.split(',').filter(Boolean) : undefined
  }, [searchParams])

  // D6: el tablero lanza el repaso con `?limit=20` (tope de la tanda). Un valor no numérico o <= 0 se ignora.
  const limit = useMemo(() => {
    const n = Number(searchParams.get('limit'))
    return Number.isInteger(n) && n > 0 ? n : undefined
  }, [searchParams])

  const [cola, setCola] = useState<DueCard[]>([])
  const [cargando, setCargando] = useState(true)
  const [revelada, setRevelada] = useState(false)
  const [hechas, setHechas] = useState(0)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  // 7.6: tras calificar, se muestra CUÁNDO vuelve esa tarjeta (el backend ya
  // devuelve la agenda nueva en CardDto.NextReview). Se limpia al revelar la siguiente.
  const [proximoRepaso, setProximoRepaso] = useState<string | null>(null)
  // Modo práctica deliberada (5.4a): prioriza lo que MÁS se falla.
  // Nota: no admite filtro por materia (el endpoint /reviews/deliberate es
  // global); fuera de alcance de este change, queda igual que antes.
  const [deliberada, setDeliberada] = useState(false)
  // A2e (spec ai-tutor-review): tarjetas marcadas "revisar" en esta sesión. Marcar NO cambia la
  // calificación ni la agenda; solo deja la marca para el lazo de tutor.
  const [marcadas, setMarcadas] = useState<Set<string>>(new Set())
  // D7: tarjetas que recibieron "Otra vez" (una entrada por evento) para decirlo en la pantalla final y para
  // "Revisar con IA". Deshacer un "Otra vez" quita su evento.
  const [otraVezEventos, setOtraVezEventos] = useState<string[]>([])
  // D1: la última calificación, ofrecida para deshacer durante DESHACER_MS.
  const [ultima, setUltima] = useState<UltimaCalificacion | null>(null)

  useEffect(() => {
    if (!ultima) return
    const t = setTimeout(() => setUltima(null), DESHACER_MS)
    return () => clearTimeout(t)
  }, [ultima])

  useEffect(() => {
    setCargando(true)
    const cargar = deliberada
      ? cardsService.getDeliberate()
      : limit !== undefined
        ? cardsService.getDue(subjectIds, topicIds, undefined, limit)
        : (topicIds ? cardsService.getDue(subjectIds, topicIds) : cardsService.getDue(subjectIds))
    cargar
      .then(setCola)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setCargando(false))
  }, [deliberada, subjectIds, topicIds, limit])

  const actual = cola[0] ?? null
  // Progreso dentro de la tarjeta: hechas + la actual, sobre hechas + lo que queda.
  // "Otra vez" reencola la tarjeta (no suma a hechas), así que el total no cambia.
  const totalSesion = hechas + cola.length

  // Ocultar la barra en sesión (polish-header-and-vocabulary, D5). QUÉ: mientras hay una tarjeta
  // en curso (cola cargada y no terminada) la barra global no se muestra. POR QUÉ: es recuperación
  // activa, y los enlaces de la barra son una puerta de distracción; al elegir o terminar vuelve.
  useHideAppNavigation(!cargando && actual != null)

  async function rate(grade: Grade) {
    if (!actual || enviando) return
    setError(null)
    setEnviando(true)
    try {
      const actualizada = await cardsService.review(actual.cardId, grade)
      if (grade === 'otraVez') setOtraVezEventos((prev) => [...prev, actual.cardId])
      setCola((prev) => {
        const resto = prev.slice(1)
        // "Otra vez" = fallo: la tarjeta vuelve al FINAL de la cola de hoy.
        return grade === 'otraVez' ? [...resto, prev[0]] : resto
      })
      if (grade !== 'otraVez') {
        setHechas((n) => n + 1)
        // Muestra cuándo vuelve: "otra vez" no se anuncia porque reaparece HOY.
        setProximoRepaso(actualizada.nextReview)
      }
      setRevelada(false)
      setUltima(
        actualizada.reviewLogId && actualizada.previousSchedule
          ? { card: actual, grade, reviewLogId: actualizada.reviewLogId, previous: actualizada.previousSchedule }
          : null,
      )
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setEnviando(false)
    }
  }

  // D1: deshacer. Devuelve la MISMA tarjeta al frente, sin revelar, y retrocede el progreso. Con "Otra vez" la
  // tarjeta se había reencolado al final: se quita esa copia para no dejarla duplicada.
  async function deshacer() {
    if (!ultima) return
    const { card, grade, reviewLogId, previous } = ultima
    setError(null)
    setUltima(null)
    try {
      await cardsService.undoReview(card.cardId, { reviewLogId, previous })
      setCola((prev) => [card, ...prev.filter((c) => c.cardId !== card.cardId)])
      if (grade !== 'otraVez') setHechas((n) => Math.max(0, n - 1))
      else {
        setOtraVezEventos((prev) => {
          const i = prev.lastIndexOf(card.cardId)
          return i < 0 ? prev : [...prev.slice(0, i), ...prev.slice(i + 1)]
        })
      }
      setProximoRepaso(null)
      setRevelada(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  // B1 (spec subject-pause): en una sesión GLOBAL (sin filtros), al terminar la cuota del regreso se
  // ofrece seguir con las de mañana (la tanda siguiente de las materias en regreso).
  const esGlobal = !subjectIds && !topicIds
  async function seguirConManana() {
    setError(null)
    try {
      const siguientes = await cardsService.getDue(undefined, undefined, true)
      setCola(siguientes)
      setRevelada(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function marcarRevisar() {
    if (!actual) return
    try {
      await cardsService.setReviewRequest(actual.cardId, true)
      setMarcadas((prev) => new Set(prev).add(actual.cardId))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  // Atajos de teclado (D5): mismas acciones que los botones, solo con la tarjeta a la vista.
  useReviewShortcuts({
    revealed: revelada,
    onReveal: () => { if (actual) setRevelada(true) },
    onGrade: (grade) => { void rate(grade) },
  })

  return (
    <div className="page">

      <main className="content width-reading centrado">
        {/* TEXTO DE ENTRADA (spec study-phases): qué trae esta fase y quién elige. */}
        <p className="muted centrado-texto intro-fase">
          Aquí vuelven <strong>solo las tarjetas que aprobaste</strong>, cuando el sistema calcula que
          toca repasarlas. Tú no eliges cuáles ni cuándo: lo decide el espaciado. Las tarjetas que
          siguen en práctica no aparecen hasta que apruebes su tema.
        </p>

        {/* 7.6: confirmación del próximo repaso de la tarjeta recién calificada. */}
        {proximoRepaso && (
          <p className="muted centrado-texto" role="status">
            <DoneIcon className="icon" aria-hidden="true" /> Vuelve el {formatDate(proximoRepaso)}
          </p>
        )}

        {/* D1: aviso para deshacer la última calificación (5 s). */}
        {ultima && (
          <p className="muted centrado-texto" role="status">
            Calificada «{GRADE_LABEL[ultima.grade]}»{' '}
            <button type="button" className="boton-link secundario pequeno" onClick={deshacer}>
              Deshacer
            </button>
          </p>
        )}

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
          <FocusIcon className="icon" aria-hidden="true" /> Práctica deliberada (primero lo que más fallas)
        </label>

        {cargando && <p className="muted centrado-texto">Cargando la cola de hoy…</p>}
        {error && <p className="error centrado-texto">{error}</p>}

        {/* D7: pantalla final común. Con tarjetas repasadas, el resumen y la acción principal; sin ninguna,
            cuándo vence la próxima. */}
        {!cargando && !actual && (
          hechas > 0 ? (
            <ReviewFinalScreen
              hechas={hechas}
              conOtraVez={new Set(otraVezEventos).size}
              aRevisar={[...new Set([...otraVezEventos, ...marcadas])]}
              puedeAdelantar={esGlobal}
              onAdelantar={seguirConManana}
            />
          ) : (
            <ReviewEmptyScreen />
          )
        )}

        {actual && (
          <div className="card tarjeta-repaso">
            {/* Señal de enfoque: solo mientras se recupera; se va al revelar. */}
            {!revelada && <FocusSignal />}
            {/* Progreso dentro de la tarjeta: ahí es donde está la atención. */}
            <p className="muted progreso-tarjeta">{hechas + 1} de {totalSesion}</p>
            {/* Contexto del chunk: de qué pieza viene esta tarjeta. */}
            <p className="chip contexto-chip subject-tint" style={subjectColorStyle(actual.subjectColor)}>
              {actual.subjectName} · {actual.topicName} · {actual.noteTitle}
            </p>

            <p className="pregunta">{actual.question}</p>

            {/* Señal anti-ilusión (5.4d): sugerencia suave, no bloquea. */}
            {actual.competenceIllusion && (
              <p className="aviso-ilusion">
                <TipIcon className="icon" aria-hidden="true" /> Siempre te resulta "fácil" y nunca fallas. ¿La pregunta es demasiado sencilla?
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
                <TextWithCode texto={actual.answer} className="respuesta" />
                {/* Fase 7.5: la metáfora aparece SOLO aquí (tras revelar) y
                    colapsada — verla antes sería una pista gratis. */}
                <Metaphor texto={actual.metaphor} />
                <p className="muted centrado-texto">¿Qué tal lo recordaste? Sé honesto: el algoritmo trabaja con tu respuesta.</p>
                {/* A2e (spec ai-tutor-review): marcar para revisar aparece TRAS revelar y NO cambia la
                    calificación ni la agenda; solo deja la marca para revisarla luego con la IA. */}
                <div className="marcar-revisar centrado-texto">
                  {marcadas.has(actual.cardId) ? (
                    <span className="muted"><DoneIcon className="icon" aria-hidden="true" /> Marcada para revisar</span>
                  ) : (
                    <button type="button" className="secundario pequeno" onClick={marcarRevisar}>
                      Marcar para revisar
                    </button>
                  )}
                </div>
                <div className="botones-calificacion">
                  <button className="calif otra-vez" disabled={enviando} onClick={() => rate('otraVez')}>
                    Otra vez
                    {actual.intervalPreview && <span className="calif-intervalo">{formatInterval(actual.intervalPreview.again)}</span>}
                    <kbd>1</kbd>
                  </button>
                  <button className="calif dificil" disabled={enviando} onClick={() => rate('dificil')}>
                    Difícil
                    {actual.intervalPreview && <span className="calif-intervalo">{formatInterval(actual.intervalPreview.hard)}</span>}
                    <kbd>2</kbd>
                  </button>
                  <button className="calif bien" disabled={enviando} onClick={() => rate('bien')}>
                    Bien
                    {actual.intervalPreview && <span className="calif-intervalo">{formatInterval(actual.intervalPreview.good)}</span>}
                    <kbd>3</kbd>
                  </button>
                  <button className="calif facil" disabled={enviando} onClick={() => rate('facil')}>
                    Fácil
                    {actual.intervalPreview && <span className="calif-intervalo">{formatInterval(actual.intervalPreview.easy)}</span>}
                    <kbd>4</kbd>
                  </button>
                </div>
              </>
            )}
          </div>
        )}

        {/* Salida propia (D5): sin barra, la sesión necesita una puerta visible. Lo ya calificado
            se guardó al calificar (rate), así que salir a mitad no pierde nada. */}
        {/* F3 (spec visual-theme): salida TERCIARIA, chica y centrada bajo la tarjeta. */}
        {actual && (
          <div className="salida-sesion">
            <Link to="/" className="boton-link ghost pequeno">Salir de la sesión</Link>
          </div>
        )}
      </main>
    </div>
  )
}
