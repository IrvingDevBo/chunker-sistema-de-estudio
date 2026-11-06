import { EstimateIcon, FocusIcon, HardFirstIcon, OffScreenIcon, PendingIcon, ProjectIcon, StopwatchIcon, TimerIcon, WriteIcon } from '../../../shared/icons'
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { studyService } from '../../study/services/studyService'
import type { SessionMode } from '../types'
import { normalizeMode } from '../savedState'
import type { HardStartTopic } from '../../study/types'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'
import { actionItemsService } from '../../actionItems/services/actionItemsService'
import type { ActionItem } from '../../actionItems/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { vocabulario } from '../../subjects/types'

interface Props {
  onEmpezar: (datos: {
    subjectId: string
    subjectName: string
    topicId: string
    topicName: string
    focusMin: number
    notesMin: number
    offScreenMin: number
    sound: boolean
    mode: SessionMode
    // Fase 8.2: apertura del bloque (solo se llenan si la materia es Trabajo).
    isWork: boolean
    goal?: string
    estimatedMin?: number
  }) => Promise<void>
  /** Tarea 1.4 (navegacion-por-materia): materia ya elegida al llegar desde su tarjeta. */
  subjectIdInicial?: string
  /** quitar-fricciones-diarias: tema prellenado desde un enlace; se aplica UNA vez, si es de la materia. */
  topicIdInitial?: string
}

/** Preferencia de modo: se recuerda el último usado (Fase 7.1). */
const MODO_KEY = 'chunker_modo_sesion'

/** Valor centinela de la opción "+ Crear tema nuevo…" del selector de tema (no es un id real). */
const NEW_TOPIC = '__new__'

/**
 * Paso 1 del flujo (PRD §6): elegir Materia + Tema y arrancar.
 * La UI está pensada desde "proceso, no producto" (técnica 8): el objetivo
 * del formulario es que EMPEZAR cueste lo mínimo — un select, un tema y un
 * botón. Los temas se pueden crear aquí mismo para no salir del flujo.
 */
export function SetupForm({ onEmpezar, subjectIdInicial, topicIdInitial }: Props) {
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [topics, setTopics] = useState<Topic[]>([])
  const [subjectId, setSubjectId] = useState(subjectIdInicial ?? '')
  const [topicId, setTopicId] = useState('')
  const [nuevoTema, setNuevoTema] = useState('')
  // D13: crear tema es una OPCIÓN del selector, no un campo siempre visible que compite con él.
  const [creandoTema, setCreandoTema] = useState(false)
  const [focusMin, setFocusMin] = useState(25)
  const [notesMin, setNotesMin] = useState(5)
  const [offScreenMin, setOffScreenMin] = useState(3)
  const [sound, setSonido] = useState(true)
  // Fase 7.1: modo de cronometraje, con el último usado preseleccionado.
  // normalizeMode valida lo guardado: un valor basura cae en 'Temporizador' sin cast.
  const [mode, setMode] = useState<SessionMode>(() => normalizeMode(localStorage.getItem(MODO_KEY)))
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)
  // Hard-start (5.4b): temas más difíciles para "empezar por lo difícil".
  const [hardStart, setHardStart] = useState<HardStartTopic[]>([])
  const [temaPendiente, setTemaPendiente] = useState<string | null>(null)
  // Fase 8.2: apertura del bloque de trabajo.
  const [goal, setObjetivo] = useState('')
  const [estimatedMin, setEstimatedMin] = useState(50)
  const [actionItems, setActionItems] = useState<ActionItem[]>([])

  // La materia elegida decide el vocabulario y el flujo (Fase 8.1).
  const materia = subjects.find((s) => s.id === subjectId) ?? null
  const isWork = materia?.type === 'Trabajo'
  const voc = vocabulario(materia?.type ?? 'Estudio')

  // Los pendientes ABIERTOS de la tarea son la semilla del objetivo: se cargan
  // al elegir tema y solo importan en modo trabajo.
  useEffect(() => {
    setActionItems([])
    if (!topicId || !isWork) return
    actionItemsService
      .getByTopic(topicId, true)
      .then(setActionItems)
      .catch(() => setActionItems([]))
  }, [topicId, isWork])

  useEffect(() => {
    subjectsService
      .getAll()
      .then(setSubjects)
      .catch((err) => setError(getApiErrorMessage(err)))
    // Solo temas CON dificultad marcada tienen sentido para hard-start.
    studyService
      .getHardStart()
      .then((t) => setHardStart(t.filter((x) => x.difficulty != null).slice(0, 3)))
      .catch(() => setHardStart([]))
  }, [])

  // Al cambiar de materia se recargan SUS temas (efecto dependiente SOLO de
  // subjectId: si incluyera temaPendiente, resetear ese pendiente re-dispararía
  // el efecto y limpiaría el topicId recién fijado — bug real de esta fase).
  // G6 (design D13): "vigente" descarta la respuesta si la materia cambió mientras volaba: la
  // lista de temas de la materia anterior no debe pisar la actual.
  useEffect(() => {
    setTopics([])
    setTopicId('')
    setCreandoTema(false)
    if (!subjectId) return
    let vigente = true
    topicsService
      .getBySubject(subjectId)
      .then((temas) => {
        if (vigente) setTopics(temas)
      })
      .catch((err) => {
        if (vigente) setError(getApiErrorMessage(err))
      })
    return () => {
      vigente = false
    }
  }, [subjectId])

  // Aplica el tema pendiente (clic en hard-start) UNA vez que sus temas
  // cargaron. Efecto separado: se dispara al cambiar `topics`, no al recargar
  // la lista de temas.
  useEffect(() => {
    if (temaPendiente && topics.some((t) => t.id === temaPendiente)) {
      setTopicId(temaPendiente)
      setTemaPendiente(null)
    }
  }, [topics, temaPendiente])

  // Tema prellenado desde un enlace: se aplica UNA sola vez, cuando llegan los temas de la
  // materia. Si no pertenece a ella se descarta sin error (el tema queda vacío) y el usuario
  // después puede cambiarlo libremente.
  const topicInicialPendiente = useRef(topicIdInitial)
  useEffect(() => {
    const pendiente = topicInicialPendiente.current
    if (!pendiente || topics.length === 0) return
    topicInicialPendiente.current = undefined
    if (topics.some((t) => t.id === pendiente)) setTopicId(pendiente)
  }, [topics])

  /** Clic en un tema difícil: preselecciona materia + tema en el formulario. */
  function elegirHardStart(t: HardStartTopic) {
    setTemaPendiente(t.topicId)
    setSubjectId(t.subjectId)
  }

  async function crearTema() {
    if (!subjectId || !nuevoTema.trim()) return
    setError(null)
    try {
      const topic = await topicsService.create(subjectId, { name: nuevoTema.trim() })
      setTopics((prev) => [...prev, topic].sort((a, b) => a.name.localeCompare(b.name)))
      setTopicId(topic.id) // el tema recién creado queda seleccionado
      setNuevoTema('')
      setCreandoTema(false) // vuelve al selector con el tema nuevo elegido
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!subjectId || !topicId) {
      setError(`Elige ${voc.subject.toLowerCase()} y ${voc.topic.toLowerCase()} para empezar.`)
      return
    }
    // Fase 8.2: en trabajo, sin objetivo declarado no se arranca (el backend
    // también lo exige: la regla no vive solo en la UI).
    if (isWork && !goal.trim()) {
      setError('Declara qué vas a terminar en este bloque.')
      return
    }
    setError(null)
    setCargando(true)
    localStorage.setItem(MODO_KEY, mode) // recordar la preferencia
    try {
      await onEmpezar({
        subjectId,
        subjectName: subjects.find((s) => s.id === subjectId)?.name ?? '',
        topicId,
        topicName: topics.find((t) => t.id === topicId)?.name ?? '',
        focusMin,
        notesMin,
        offScreenMin,
        sound,
        mode,
        isWork,
        goal: isWork ? goal.trim() : undefined,
        estimatedMin: isWork ? estimatedMin : undefined,
      })
    } catch (err) {
      setError(getApiErrorMessage(err))
      setCargando(false)
    }
  }

  return (
    <form className="card setup-card" onSubmit={handleSubmit}>
      <h2>{isWork ? <><ProjectIcon className="icon" aria-hidden="true" /> Nuevo bloque de trabajo</> : <>🍅 Nueva sesión de estudio</>}</h2>
      <p className="muted">
        {isWork
          ? 'Un bloque = un objetivo concreto. Declararlo antes es lo que evita la deriva.'
          : 'Regla de los 2 minutos: no pienses en la meta, solo pon el timer y empieza.'}
      </p>

      {/* MODO DE CRONOMETRAJE (Fase 7.1). Los dos conviven a propósito: el
          temporizador es la herramienta anti-procrastinación (los 25 min son
          para ARRANCAR); el cronómetro es para cuando ya hay tracción. */}
      <div className="modo-sesion">
        <button
          type="button"
          className={`modo-opcion ${mode === 'Temporizador' ? '' : 'secundario'}`}
          aria-pressed={mode === 'Temporizador'}
          onClick={() => setMode('Temporizador')}
        >
          <TimerIcon className="icon" aria-hidden="true" /> Temporizador
          <span className="muted">Ciclo fijo {focusMin}/{notesMin}/{offScreenMin}</span>
        </button>
        <button
          type="button"
          className={`modo-opcion ${mode === 'Cronometro' ? '' : 'secundario'}`}
          aria-pressed={mode === 'Cronometro'}
          onClick={() => setMode('Cronometro')}
        >
          <StopwatchIcon className="icon" aria-hidden="true" /> Cronómetro
          <span className="muted">Foco libre (Flowtime)</span>
        </button>
      </div>
      <p className="microtexto-pedagogico">
        {mode === 'Temporizador'
          ? 'El foco termina solo a los ' + focusMin + ' min.'
          : 'Tú decides cuándo cortar el foco; el descanso se calcula según lo trabajado.'}{' '}
        <WhyBox>
          Los 25 minutos existen para <strong>arrancar</strong>: vencen la procrastinación cuando
          cuesta empezar. Pero si ya entraste en <strong>flow</strong>, cortar en seco es
          contraproducente — ahí sirve el cronómetro, que acumula menos fatiga en tareas largas
          y te da un descanso proporcional a lo que trabajaste.
        </WhyBox>
      </p>

      {/* Hard-start (5.4b): empezar por lo difícil deja que el modo difuso
          trabaje lo duro en segundo plano. Solo aparece si hay temas con
          dificultad marcada. */}
      {hardStart.length > 0 && (
        <div className="hard-start">
          <p className="muted etiqueta-seccion"><HardFirstIcon className="icon" aria-hidden="true" /> Empezar por lo difícil:</p>
          <div className="hard-start-botones">
            {hardStart.map((t) => (
              // D13 (QUÉ): el atajo se marca derivando de topicId === t.topicId, SIN estado propio.
              // POR QUÉ: así se desmarca solo si el tema cambia por cualquier otro medio (selector,
              // cambio de materia) y nunca queda un atajo "elegido" que contradiga el formulario.
              <button
                key={t.topicId}
                type="button"
                className={topicId === t.topicId ? '' : 'secundario'}
                aria-pressed={topicId === t.topicId}
                onClick={() => elegirHardStart(t)}
                title={`${t.subjectName} · dificultad ${t.difficulty}`}
              >
                {t.topicName} {'★'.repeat(t.difficulty ?? 0)}{' '}
                <span className="muted">· {t.subjectName}</span>
              </button>
            ))}
          </div>
        </div>
      )}

      <label>
        {voc.subject} *
        <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)} required>
          <option value="">— elige una materia o proyecto —</option>
          {subjects.map((s) => (
            <option key={s.id} value={s.id}>
              {s.type === 'Trabajo' ? '💼 ' : '📚 '}{s.name}
            </option>
          ))}
        </select>
      </label>
      {subjects.length === 0 && (
        <p className="muted">No tienes materias aún: créalas en el tablero.</p>
      )}

      <label>
        {voc.topic} *
        <select
          value={creandoTema ? NEW_TOPIC : topicId}
          onChange={(e) => {
            // La opción centinela abre la creación y limpia el tema (desmarca el atajo).
            if (e.target.value === NEW_TOPIC) {
              setCreandoTema(true)
              setTopicId('')
            } else {
              setCreandoTema(false)
              setTopicId(e.target.value)
            }
          }}
          disabled={!subjectId}
          required
        >
          <option value="">— elige {isWork ? 'una tarea' : 'un tema'} —</option>
          {topics.map((t) => (
            <option key={t.id} value={t.id}>
              {t.name}
            </option>
          ))}
          <option value={NEW_TOPIC}>+ Crear {isWork ? 'tarea nueva' : 'tema nuevo'}…</option>
        </select>
      </label>

      {creandoTema && (
      <div className="inline-create">
        <input
          value={nuevoTema}
          onChange={(e) => setNuevoTema(e.target.value)}
          placeholder={isWork ? 'Nombre de la tarea nueva' : 'Nombre del tema nuevo'}
          disabled={!subjectId}
          maxLength={100}
        />
        <button type="button" className="secundario" onClick={crearTema} disabled={!subjectId || !nuevoTema.trim()}>
          {/* Patrón de CierrePhase: el texto deshabilitado dice QUÉ falta, en vez de un
              "Crear" fijo que no explica por qué no se puede apretar. */}
          {!subjectId
            ? `Elige ${voc.subject.toLowerCase()} para crear`
            : !nuevoTema.trim()
              ? 'Escribe un nombre para crear'
              : `Crear ${voc.topic.toLowerCase()}`}
        </button>
      </div>
      )}

      {/* APERTURA del bloque de trabajo (Fase 8.2). Declarar el objetivo antes
          de empezar es una "intención de implementación": convierte "voy a
          avanzar en el proyecto" (deriva garantizada) en algo con final
          reconocible. La estimación no es una promesa: es la hipótesis que
          luego se contrasta con el tiempo real en /metricas. */}
      {isWork && (
        <div className="apertura-trabajo">
          {actionItems.length > 0 && (
            <>
              <p className="muted etiqueta-seccion">
                <PendingIcon className="icon" aria-hidden="true" /> Quedó abierto de la última vez:
              </p>
              <ul className="lista-pendientes">
                {actionItems.map((p) => (
                  <li key={p.id}>
                    <button
                      type="button"
                      className="link-como-boton"
                      title="Usar como objetivo de este bloque"
                      onClick={() => setObjetivo(p.text)}
                    >
                      {p.text}
                    </button>
                  </li>
                ))}
              </ul>
            </>
          )}

          <label>
            <FocusIcon className="icon" aria-hidden="true" /> ¿Qué vas a terminar en este bloque? *
            <input
              value={goal}
              onChange={(e) => setObjetivo(e.target.value)}
              placeholder="Ej. dejar el endpoint de pagos devolviendo 200 con datos reales"
              maxLength={300}
            />
          </label>
          <p className="microtexto-pedagogico">
            Un objetivo con final reconocible, no "avanzar".{' '}
            {/* Fase 8.5: el "por qué" corto vive aquí y remite a la página de
                metodología, donde está el razonamiento completo del modo trabajo. */}
            <WhyBox title="¿por qué objetivo y estimación?">
              Declarar de antemano <strong>qué</strong> vas a terminar convierte una intención
              vaga en un compromiso verificable: al cerrar podrás responder sí o no. Sin ese
              corte, el bloque se difumina y "estuve ocupado" pasa por "avancé". La estimación
              no es una promesa: es la hipótesis que luego contrastas con el tiempo real, y
              ese contraste es lo que va corrigiendo tu criterio.{' '}
              <Link to="/metodologia#trabajo">Leer más sobre el modo trabajo →</Link>
            </WhyBox>
          </p>

          <label>
            <EstimateIcon className="icon" aria-hidden="true" /> ¿Cuántos minutos crees que tomará?
            <input
              type="number"
              min={1}
              max={480}
              value={estimatedMin}
              onChange={(e) => setEstimatedMin(Number(e.target.value))}
            />
          </label>
        </div>
      )}

      <fieldset className="duraciones">
        <legend className="muted">
          {mode === 'Temporizador'
            ? 'Duración de las fases (minutos)'
            : 'En cronómetro el foco y las notas no tienen duración fija'}
        </legend>
        {/* En CRONÓMETRO el foco y las notas se miden, no se planean; y el
            descanso lo calcula la tabla Flowtime. Solo queda como respaldo el
            "sin pantalla" por si no se pudiera calcular. */}
        {mode === 'Temporizador' && (
          <>
            <label>
              <FocusIcon className="icon" aria-hidden="true" /> Foco (minutos)
              <input type="number" min={1} max={120} value={focusMin}
                onChange={(e) => setFocusMin(Number(e.target.value))} />
            </label>
            <label>
              <WriteIcon className="icon" aria-hidden="true" /> Notas (minutos)
              <input type="number" min={1} max={120} value={notesMin}
                onChange={(e) => setNotesMin(Number(e.target.value))} />
            </label>
          </>
        )}
        <label>
          <OffScreenIcon className="icon" aria-hidden="true" /> Sin pantalla (minutos)
          <input type="number" min={1} max={120} value={offScreenMin}
            onChange={(e) => setOffScreenMin(Number(e.target.value))} />
        </label>
      </fieldset>

      <label className="check">
        <input type="checkbox" checked={sound} onChange={(e) => setSonido(e.target.checked)} />
        Sonido al cambiar de fase
      </label>

      {error && <p className="error">{error}</p>}

      <button
        type="submit"
        disabled={cargando || !subjectId || !topicId || (isWork && !goal.trim())}
      >
        {/* Mismo patrón que CierrePhase: en vez de un texto fijo mientras falta
            algo, se dice explícitamente QUÉ falta completar para poder empezar. */}
        {cargando
          ? 'Empezando…'
          : !subjectId
            ? `Elige ${voc.subject.toLowerCase()} para empezar`
            : !topicId
              ? `Elige ${voc.topic.toLowerCase()} para empezar`
              : isWork && !goal.trim()
                ? 'Declara el objetivo para empezar'
                : isWork
                  ? <><ProjectIcon className="icon" aria-hidden="true" /> {`Empezar bloque${mode === 'Temporizador' ? ` de ${focusMin} min` : ' (cronómetro)'}`}</>
                  : mode === 'Temporizador'
                    ? `Empezar foco de ${focusMin} min`
                    : <><StopwatchIcon className="icon" aria-hidden="true" /> Empezar cronómetro</>}
      </button>
    </form>
  )
}
