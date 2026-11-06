import { CardsIcon, ClosureIcon, CompletedIcon, ConstancyIcon, DoneIcon, EmergencyIcon, FocusIcon, MasteredIcon, MetricsIcon, NotAchievedIcon, NoteIcon, PlanTomorrowIcon, ProjectIcon, WarningIcon } from '../../../shared/icons'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { useHideAppNavigation } from '../../../shared/navigation/NavigationVisibilityContext'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { BreakPhase } from '../components/BreakPhase'
import { CierrePhase } from '../components/CierrePhase'
import { EsperandoNotaPhase } from '../components/EsperandoNotaPhase'
import { FocusPhase } from '../components/FocusPhase'
import { NotesPhase } from '../components/NotesPhase'
import { PausedPhase } from '../components/PausedPhase'
import { PendingClosurePhase } from '../components/PendingClosurePhase'
import { SetupForm } from '../components/SetupForm'
import { FinalScreen } from '../../../shared/components/FinalScreen'
import type { PomodoroSession, SessionMode } from '../types'
import { statsService } from '../../stats/services/statsService'
import { usePomodoroTimer } from '../hooks/usePomodoroTimer'
import { useTabIndicator } from '../hooks/useTabIndicator'
import { pomodoroService } from '../services/pomodoroService'
import { beepTransicion } from '../utils/beep'
import { completeCycle } from '../utils/completeCycle'
import { isKnownPhase } from '../savedState'
import { evaluarPendienteServidor, evaluarReanudacion } from '../pendingFlow'

/**
 * CONCEPTO (Fase 5.2c): recompensa AMPLIADA del hábito.
 * El curso dice que un hábito bueno necesita recompensa (ficha 13); hoy solo
 * existía la racha. Al cerrar un ciclo se muestra un mensaje de logro calculado
 * desde los datos que /stats YA devuelve (sin backend nuevo): reconoce la
 * constancia (racha) y el esfuerzo del día.
 */
function mensajeLogro(racha: number, pomodorosHoy: number): ReactNode {
  if (racha >= 7) return <><MasteredIcon className="icon" aria-hidden="true" /> ¡{racha} días seguidos! Tu hábito de estudio ya es sólido.</>
  if (racha >= 3) return <>🔥 Racha de {racha} días. No rompas la cadena.</>
  if (pomodorosHoy >= 4) return <><ConstancyIcon className="icon" aria-hidden="true" /> {pomodorosHoy} pomodoros hoy: eso es constancia, no heroísmo.</>
  return <><DoneIcon className="icon" aria-hidden="true" /> Ciclo cerrado. El hábito se construye repitiendo, no con sesiones épicas.</>
}

/**
 * Orquestador del ciclo de estudio (PRD §6). La página decide QUÉ fase
 * renderizar y maneja las transiciones automáticas; la mecánica del tiempo
 * vive en usePomodoroTimer y cada fase es su propio componente.
 *
 * Transiciones (Fase 7):
 *  - foco → esperandoNota: automática al agotarse el tiempo (temporizador) o
 *    MANUAL con "Terminar foco" (cronómetro). El reloj de notas NO corre aún.
 *  - esperandoNota → notas: MANUAL, al pulsar "Crear nota".
 *  - notas → sinPantalla: MANUAL (guardar/descansar) — nunca se descarta
 *    trabajo por timeout. En cronómetro aquí se pide al backend el descanso
 *    calculado (tabla Flowtime) antes de entrar.
 *  - sinPantalla → terminado: al agotarse; ahí se marca el ciclo completo
 *    en el backend (con las duraciones reales) y se pregunta "¿otro pomodoro?".
 */
export function StudyPage() {
  const navigate = useNavigate()
  // Tarea 1.4: `/estudiar?subject=<id>` llega desde la tarjeta de una materia y
  // deja la materia ya elegida en el setup (sin volver a seleccionarla).
  // `&topic=<id>` (desde el plan de hoy) deja también el tema; el pomodoro NO arranca solo.
  const [searchParams] = useSearchParams()
  const subjectIdInicial = searchParams.get('subject') ?? undefined
  const topicIdInitial = searchParams.get('topic') ?? undefined
  const timer = usePomodoroTimer()
  const { estado, faseTerminada } = timer
  const [error, setError] = useState<string | null>(null)

  // Tarea 3.9 (design.md D5): el localStorage es caché SUBORDINADA al servidor.
  // Antes de confiar en el estado local (o de dejar ver el setup) se consulta
  // /pendiente; `cargandoPendiente` evita un parpadeo del setup/estado local
  // mientras llega esa respuesta.
  const [cargandoPendiente, setCargandoPendiente] = useState(true)
  const [pendiente, setPendiente] = useState<PomodoroSession | null>(null)
  // Caso límite (D5): el servidor tiene un EnCurso/Pausado que NO coincide con
  // el sessionId local (otro dispositivo, o se perdió el localStorage). No hay
  // fase ni timestamps locales para reconstruir ese ciclo con precisión, así
  // que no se deja arrancar nada nuevo hasta terminarlo.
  const [conflicto, setConflicto] = useState<PomodoroSession | null>(null)

  // Navegación global (app-navigation, D1). QUÉ: oculta la barra mientras hay un pomodoro en
  // curso (foco, notas, sin pantalla, cierre, pausa) y la devuelve al preparar, cancelar o
  // terminar. POR QUÉ: la barra es una puerta de distracción y no debe verse en el foco ni en
  // el modo difuso; el formulario de preparación comparte la ruta, por eso se decide por estado.
  useHideAppNavigation(
    // Un cierre pendiente (ciclo cortado por emergencia o pausa vencida) no tiene estado local
    // pero sigue siendo parte del ciclo en curso: también oculta la barra. `conflicto` NO: es una
    // pantalla de decisión previa a retomar (otro dispositivo) y debe poder salirse de ella.
    // Fase desconocida (polish-header-and-vocabulary, D5): solo oculta si la fase es una del ciclo
    // y no es 'terminado'. POR QUÉ: con una fase que no se reconoce, la pantalla cae al formulario
    // de preparación; ocultar la barra ahí dejaría al usuario sin salida.
    pendiente != null || (estado != null && isKnownPhase(estado.phase) && estado.phase !== 'terminado'),
  )

  useEffect(() => {
    let activo = true
    pomodoroService
      .getPendiente()
      .then((servidor) => {
        if (!activo) return
        // `estado` se lee del valor con el que montó el hook (localStorage al
        // cargar la página): es justo lo que hay que cotejar contra el servidor.
        const resultado = evaluarPendienteServidor(servidor, estado?.sessionId)
        if (resultado.tipo === 'pendienteDeCierre') setPendiente(resultado.sesion)
        else if (resultado.tipo === 'conflicto') setConflicto(resultado.sesion)
      })
      .catch((err) => activo && setError(getApiErrorMessage(err)))
      .finally(() => activo && setCargandoPendiente(false))
    return () => {
      activo = false
    }
    // Solo al montar: es la foto del servidor al ENTRAR a /estudiar, no algo
    // que deba repetirse en cada cambio de fase local.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  /** Tarea 3.9: termina el ciclo en conflicto (otro dispositivo) para poder empezar de nuevo. */
  async function terminarConflicto() {
    if (!conflicto) return
    setError(null)
    try {
      const actualizado = await pomodoroService.terminate(conflicto.id)
      timer.salir() // por si quedaba algo local inválido
      setConflicto(null)
      setPendiente(actualizado) // ya quedó PendienteDeCierre: se resuelve con la pantalla normal
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  // Recompensa ampliada (5.2c): al llegar a "terminado" se leen los stats para
  // felicitar según la racha/pomodoros del día.
  const [logro, setLogro] = useState<ReactNode>(null)
  const faseActual = estado?.phase
  useEffect(() => {
    if (faseActual !== 'terminado') return
    statsService
      .get()
      .then((s) => setLogro(mensajeLogro(s.streakDays, s.pomodorosToday)))
      .catch(() => setLogro(null))
  }, [faseActual])

  // Guarda para efectos que deben correr UNA vez por transición (StrictMode
  // monta doble en dev y el intervalo repinta cada 500 ms: sin esta marca,
  // el beep y el POST /complete se dispararían repetidos).
  const transicionHechaRef = useRef<string | null>(null)

  useEffect(() => {
    if (!estado || !faseTerminada) return
    const marca = `${estado.sessionId}:${estado.phase}`
    if (transicionHechaRef.current === marca) return
    transicionHechaRef.current = marca

    if (estado.sound) beepTransicion()

    if (estado.phase === 'foco') {
      // Fase 7.2: ya NO se entra directo a notas. Se para en "esperandoNota"
      // para que el reloj de notas no corra sin que te hayas enterado.
      timer.terminarFoco()
    } else if (estado.phase === 'sinPantalla') {
      // Ciclo completo de verdad: foco + notas + descanso. Registrarlo en el
      // backend ANTES de ofrecer otro (si falla, se avisa pero no se bloquea).
      // Fase 7.3: se mandan las duraciones REALES medidas.
      completeCycle(estado)
        .catch((err) => setError(getApiErrorMessage(err)))
      timer.terminarCiclo()
    }
    // En 'notas'/'esperandoNota' no hay transición automática: son manuales.
  }, [estado, faseTerminada, timer])

  /**
   * Fase 7.3/7.4: cierra las notas y entra al descanso. En modo cronómetro
   * pregunta al backend cuánto descanso toca (tabla Flowtime) — no se duplica
   * la tabla aquí. Si la consulta falla, se cae a la duración configurada.
   */
  async function pasarADescanso() {
    if (!estado) return
    if (estado.sound) beepTransicion()

    if (estado.mode === 'Cronometro') {
      const notasSeg = Math.max(0, Math.round((Date.now() - estado.phaseStartMs) / 1000))
      const workedSec = (estado.actualFocusSec ?? 0) + notasSeg
      try {
        const { breakMin } = await pomodoroService.getDescanso(workedSec)
        timer.irASinPantalla(breakMin)
        return
      } catch (err) {
        setError(getApiErrorMessage(err))
      }
    }
    timer.irASinPantalla()
  }

  async function empezar(datos: {
    subjectId: string
    subjectName: string
    topicId: string
    topicName: string
    focusMin: number
    notesMin: number
    offScreenMin: number
    sound: boolean
    mode: SessionMode
    isWork: boolean
    goal?: string
    estimatedMin?: number
  }) {
    const esCronometro = datos.mode === 'Cronometro'
    const sesion = await pomodoroService.start({
      subjectId: datos.subjectId,
      topicId: datos.topicId,
      // Fase 8.2: la apertura del bloque de trabajo (el backend la exige si la
      // materia es de tipo Trabajo).
      goal: datos.goal,
      estimatedMin: datos.estimatedMin,
      // En cronómetro no hay duración PLANEADA de foco/notas: se guarda 0 para
      // no mentir en el histórico (lo real se mide y se manda al completar).
      focusPhaseMin: esCronometro ? 0 : datos.focusMin,
      notesPhaseMin: esCronometro ? 0 : datos.notesMin,
      offScreenPhaseMin: datos.offScreenMin,
      mode: datos.mode,
    })
    timer.iniciar({ ...datos, sessionId: sesion.id })
  }

  async function otroPomodoro() {
    if (!estado) return
    setError(null)
    try {
      const esCronometro = estado.mode === 'Cronometro'
      const sesion = await pomodoroService.start({
        subjectId: estado.subjectId,
        topicId: estado.topicId,
        focusPhaseMin: esCronometro ? 0 : estado.focusMin,
        notesPhaseMin: esCronometro ? 0 : estado.notesMin,
        offScreenPhaseMin: estado.offScreenMin,
        mode: estado.mode,
        // En trabajo, "otro bloque" reutiliza el objetivo anterior como punto de
        // partida (el backend lo exige) — el cierre dirá si esta vez se logró.
        goal: estado.isWork ? estado.goal : undefined,
        estimatedMin: estado.isWork ? estado.estimatedMin : undefined,
      })
      timer.otroPomodoro(sesion.id)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  function terminarSesion() {
    timer.salir()
    navigate('/')
  }

  /**
   * G4: cancelar el foco lo cierra en el SERVIDOR (Cancelado) ANTES de limpiar el estado
   * local. Si el servidor falla, se avisa y el estado guardado se conserva: sin la
   * confirmación del servidor, borrarlo dejaría una sesión viva que nadie puede cerrar.
   */
  async function cancelarFoco() {
    if (!estado) return terminarSesion()
    setError(null)
    try {
      await pomodoroService.cancel(estado.sessionId)
      timer.salir()
      navigate('/')
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /** Tarea 3.9: pausa SUAVE y reanudable del foco. */
  async function pausar() {
    if (!estado) return
    setError(null)
    try {
      await pomodoroService.pause(estado.sessionId)
      timer.pausar()
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  // D9 (spec pomodoro, "Atrás" pausa el pomodoro): durante el FOCO, "Atrás" del navegador pausa el bloque como el botón
  // "Pausar", en vez de sacarte de la página y dejar el ciclo colgado. Se logra con una entrada centinela en el
  // historial: al pulsar "Atrás" se consume la centinela (la URL no cambia) y se pausa. Los botones propios
  // (Interrumpir, Cancelar, Pausar) no tocan el historial, así que no disparan esto. La centinela que quede es inocua.
  // D15: la pestaña dice que hay un foco en marcha (o en pausa), sin tiempo.
  useTabIndicator(estado?.phase)
  const enFoco = estado?.phase === 'foco'
  const pausarRef = useRef(pausar)
  pausarRef.current = pausar
  const pausandoRef = useRef(false)
  useEffect(() => {
    if (!enFoco) return
    const empujarCentinela = () =>
      window.history.pushState({ ...(window.history.state ?? {}), chunkerGuard: true }, '')
    empujarCentinela()
    const alAtras = () => {
      empujarCentinela()
      if (pausandoRef.current) return
      pausandoRef.current = true
      void pausarRef.current().finally(() => { pausandoRef.current = false })
    }
    window.addEventListener('popstate', alAtras)
    return () => window.removeEventListener('popstate', alAtras)
  }, [enFoco])

  /**
   * Tarea 3.9: salida de EMERGENCIA desde el foco. El ciclo local termina YA
   * (no es reanudable) y se muestra la pantalla de pendiente directamente con
   * el DTO que devuelve el backend, en vez de navegar y confiar en que el
   * remount vuelva a consultar /pendiente — es el camino más simple y no
   * depende de que React Router remonte la página.
   */
  async function terminarEmergencia() {
    if (!estado) return
    setError(null)
    try {
      const actualizado = await pomodoroService.terminate(estado.sessionId)
      timer.salir()
      setPendiente(actualizado)
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /**
   * Tarea 3.9: reanudar desde `pausado`. `evaluarReanudacion` decide, según lo
   * que responda el servidor, si el timer local puede retomar la cuenta o si
   * hay que ir directo a resolver un pendiente (venció el límite de pausa).
   */
  async function reanudar() {
    if (!estado) return
    setError(null)
    try {
      const actualizado = await pomodoroService.resume(estado.sessionId)
      if (evaluarReanudacion(actualizado) === 'reanudado') {
        timer.reanudar()
      } else {
        timer.salir()
        setPendiente(actualizado)
      }
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  // --- Render por fase ---

  // CONCEPTO (Fase 3.1, fallback de render): una pantalla nunca debe quedar en blanco.
  // La página se extrae en una función local para usarla en dos casos: sin estado y
  // fase desconocida. POR QUÉ: así no se duplica el JSX del formulario de inicio.
  const renderSetup = () => (
    <div className="page">
      <main className="content width-form">
        <SetupForm onEmpezar={empezar} subjectIdInicial={subjectIdInicial} topicIdInitial={topicIdInitial} />
      </main>
    </div>
  )

  // Tarea 3.9 (D5): el servidor manda. Estas tres ramas van ANTES de mirar el
  // estado local: un PendienteDeCierre o un conflicto de otro dispositivo
  // bloquean cualquier otra pantalla hasta resolverse.
  if (cargandoPendiente) return null

  if (pendiente) {
    return (
      <PendingClosurePhase
        pendiente={pendiente}
        onResuelto={() => {
          // D20: al resolver el pendiente, el estado guardado de ESA sesión ya no sirve (el servidor la cerró). Sin esto
          // reaparecía "PAUSADO · Reanudar" de una sesión cerrada. Si lo guardado es de otra sesión, no se toca.
          if (estado?.sessionId === pendiente.id) timer.salir()
          setPendiente(null)
        }}
      />
    )
  }

  if (conflicto) {
    return (
      <div className="page">
        <main className="content width-form centrado">
          <div className="fase fase-conflicto">
            <p className="fase-etiqueta"><WarningIcon className="icon" aria-hidden="true" /> Hay un pomodoro en curso en otro dispositivo</p>
            <p className="muted">
              No se puede reconstruir su reloj desde aquí con precisión. Termínalo para poder
              empezar uno nuevo; el foco que ya hiciste no se pierde.
            </p>
            {error && <p className="error">{error}</p>}
            <button onClick={terminarConflicto}><EmergencyIcon className="icon" aria-hidden="true" /> Terminar esa sesión y empezar de nuevo</button>
          </div>
        </main>
      </div>
    )
  }

  if (!estado) return renderSetup()

  if (estado.phase === 'sinPantalla') {
    return <BreakPhase msRestantes={timer.msRestantes} estado={estado} />
  }

  if (estado.phase === 'terminado') {
    return (
      <div className="page">
        <main className="content width-form centrado">
          <FinalScreen
            icon={estado.isWork ? <ClosureIcon className="icon" aria-hidden="true" /> : <CompletedIcon className="icon" aria-hidden="true" />}
            title={estado.isWork ? 'Bloque completado' : 'Pomodoro completado'}
            summary={
              <>
                {estado.isWork ? (
                  <>
                    <span className="racha">
                      <ProjectIcon className="icon" aria-hidden="true" /> × {estado.completed} {estado.completed === 1 ? 'bloque' : 'bloques'} ·{' '}
                      {estado.achieved ? <><DoneIcon className="icon" aria-hidden="true" /> objetivo logrado</> : <><NotAchievedIcon className="icon" aria-hidden="true" /> objetivo a medias</>}
                    </span>
                    {estado.goal && <span className="objetivo-bloque"><br /><FocusIcon className="icon" aria-hidden="true" /> {estado.goal}</span>}
                  </>
                ) : (
                  <span className="racha">
                    🍅 × {estado.completed} esta sesión · <NoteIcon className="icon" aria-hidden="true" /> {estado.notesSaved}{' '}
                    {estado.notesSaved === 1 ? 'nota guardada' : 'notas guardadas'}
                  </span>
                )}
                {/* Recompensa ampliada del hábito (Fase 5.2c), calculada desde /stats. */}
                {logro && <><br /><span className="logro-recompensa">{logro}</span></>}
                <br />
                {estado.subjectName} · {estado.topicName}. El hábito se construye cerrando ciclos, no con sesiones heroicas.
              </>
            }
            // A4 (se conserva): estudio con nota → crear las tarjetas de esa nota; si no, otro pomodoro / otro bloque.
            // CIERRE GUIADO (LHTL: recuperación activa): la nota sin tarjetas no entra a repaso, así que se ofrece
            // en el momento natural, sin forzar (abajo siguen "otro pomodoro" y "terminar").
            primary={
              !estado.isWork && estado.lastNoteId
                ? {
                    label: <><CardsIcon className="icon" aria-hidden="true" /> Crear las tarjetas de esta nota</>,
                    // D10 (C5): `returnTo` permite volver a esta pantalla final desde la nota, y el enlace YA NO limpia el
                    // ciclo guardado (así /estudiar restaura el estado `terminado`). "Otro pomodoro" y "Terminar por hoy"
                    // siguen limpiándolo.
                    to: `/biblioteca?subject=${estado.subjectId}&topic=${estado.topicId}&note=${estado.lastNoteId}&returnTo=%2Festudiar`,
                  }
                : {
                    label: estado.isWork ? <><ProjectIcon className="icon" aria-hidden="true" /> Otro bloque</> : <>🍅 Otro pomodoro</>,
                    onClick: otroPomodoro,
                  }
            }
            secondary={[
              ...(!estado.isWork && estado.lastNoteId
                ? [{ label: <>🍅 Otro pomodoro</>, onClick: otroPomodoro }]
                : []),
              { label: 'Terminar por hoy', onClick: terminarSesion },
              // Fase 8.4: al cerrar un bloque de trabajo, el sitio natural para mirar es el contraste
              // estimado-vs-real del proyecto.
              ...(estado.isWork
                ? [{
                    label: <><MetricsIcon className="icon" aria-hidden="true" /> Ver estimado vs. real del proyecto</>,
                    to: `/metricas?subject=${estado.subjectId}`,
                    onClick: () => timer.salir(),
                    small: true,
                  }]
                : []),
              // Invitación al planner nocturno (Fase 5.3): el mejor momento para planear mañana es al cerrar el
              // estudio de hoy.
              {
                label: <><PlanTomorrowIcon className="icon" aria-hidden="true" /> Planifica qué estudiarás mañana</>,
                to: '/planificar',
                onClick: () => timer.salir(),
                small: true,
              },
            ]}
            onBack={() => timer.salir()}
          >
            {error && <p className="error">{error}</p>}
          </FinalScreen>
        </main>
      </div>
    )
  }

  // CONCEPTO (Fase 3.1): fallback de render para fase desconocida. Si `phase` no es una
  // de las ramas de abajo, el <main> quedaría vacío (pantalla en blanco sin salida).
  // POR QUÉ SetupForm: el usuario puede arrancar una sesión nueva; empezar() reemplaza
  // el estado corrupto con el nuevo ciclo.
  if (!isKnownPhase(estado.phase)) return renderSetup()

  return (
    <div className="page">
      <main className="content width-form centrado">
        {error && <p className="error">{error}</p>}
        {estado.phase === 'foco' && (
          <FocusPhase
            estado={estado}
            msRestantes={timer.msRestantes}
            msTranscurridos={timer.msTranscurridos}
            onCancelar={cancelarFoco}
            onTerminarFoco={() => {
              if (estado.sound) beepTransicion()
              timer.terminarFoco()
            }}
            onPausar={pausar}
            onTerminarEmergencia={terminarEmergencia}
          />
        )}

        {/* Tarea 3.9: reloj detenido, a la espera de "Reanudar". */}
        {estado.phase === 'pausado' && (
          <PausedPhase estado={estado} onReanudar={reanudar} />
        )}

        {/* Fase 7.2: el reloj de notas espera a que tú lo arranques. */}
        {estado.phase === 'esperandoNota' && (
          <EsperandoNotaPhase
            estado={estado}
            onCrearNota={timer.crearNota}
            onGuardarBitacora={(text) => {
              // Fase 12.1: se guarda en el estado local y se pasa al descanso.
              // El POST /complete sigue siendo UNO solo, al final del ciclo:
              // completar aquí daría 409 al terminar el descanso.
              timer.registrarBitacora(text)
              pasarADescanso()
            }}
          />
        )}

        {/* Fase 8.2: cierre del bloque de trabajo (el equivalente a las notas). */}
        {estado.phase === 'cierre' && (
          <CierrePhase
            estado={estado}
            onCerrar={(achieved, journal) => {
              timer.registrarCierre(achieved, journal)
              pasarADescanso()
            }}
          />
        )}

        {estado.phase === 'notas' && (
          <NotesPhase
            estado={estado}
            msTranscurridos={timer.msTranscurridos}
            onNotaGuardada={(noteId) => {
              timer.marcarNotaGuardada(noteId)
              pasarADescanso()
            }}
            onDescansar={pasarADescanso}
          />
        )}
      </main>
    </div>
  )
}
