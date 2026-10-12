import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { BreakPhase } from '../components/BreakPhase'
import { CierrePhase } from '../components/CierrePhase'
import { EsperandoNotaPhase } from '../components/EsperandoNotaPhase'
import { FocusPhase } from '../components/FocusPhase'
import { NotesPhase } from '../components/NotesPhase'
import { SetupForm } from '../components/SetupForm'
import type { ModoSesion } from '../types'
import { statsService } from '../../stats/services/statsService'
import { usePomodoroTimer } from '../hooks/usePomodoroTimer'
import { pomodoroService } from '../services/pomodoroService'
import { beepTransicion } from '../utils/beep'

/**
 * CONCEPTO (Fase 5.2c): recompensa AMPLIADA del hábito.
 * El curso dice que un hábito bueno necesita recompensa (ficha 13); hoy solo
 * existía la racha. Al cerrar un ciclo se muestra un mensaje de logro calculado
 * desde los datos que /stats YA devuelve (sin backend nuevo): reconoce la
 * constancia (racha) y el esfuerzo del día.
 */
function mensajeLogro(racha: number, pomodorosHoy: number): string {
  if (racha >= 7) return `🏆 ¡${racha} días seguidos! Tu hábito de estudio ya es sólido.`
  if (racha >= 3) return `🔥 Racha de ${racha} días. No rompas la cadena.`
  if (pomodorosHoy >= 4) return `💪 ${pomodorosHoy} pomodoros hoy: eso es constancia, no heroísmo.`
  return '✅ Ciclo cerrado. El hábito se construye repitiendo, no con sesiones épicas.'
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
export function EstudiarPage() {
  const navigate = useNavigate()
  const timer = usePomodoroTimer()
  const { estado, faseTerminada } = timer
  const [error, setError] = useState<string | null>(null)

  // Recompensa ampliada (5.2c): al llegar a "terminado" se leen los stats para
  // felicitar según la racha/pomodoros del día.
  const [logro, setLogro] = useState<string | null>(null)
  const faseActual = estado?.fase
  useEffect(() => {
    if (faseActual !== 'terminado') return
    statsService
      .get()
      .then((s) => setLogro(mensajeLogro(s.rachaDias, s.pomodorosHoy)))
      .catch(() => setLogro(null))
  }, [faseActual])

  // Guarda para efectos que deben correr UNA vez por transición (StrictMode
  // monta doble en dev y el intervalo repinta cada 500 ms: sin esta marca,
  // el beep y el POST /complete se dispararían repetidos).
  const transicionHechaRef = useRef<string | null>(null)

  useEffect(() => {
    if (!estado || !faseTerminada) return
    const marca = `${estado.sessionId}:${estado.fase}`
    if (transicionHechaRef.current === marca) return
    transicionHechaRef.current = marca

    if (estado.sonido) beepTransicion()

    if (estado.fase === 'foco') {
      // Fase 7.2: ya NO se entra directo a notas. Se para en "esperandoNota"
      // para que el reloj de notas no corra sin que te hayas enterado.
      timer.terminarFoco()
    } else if (estado.fase === 'sinPantalla') {
      // Ciclo completo de verdad: foco + notas + descanso. Registrarlo en el
      // backend ANTES de ofrecer otro (si falla, se avisa pero no se bloquea).
      // Fase 7.3: se mandan las duraciones REALES medidas.
      pomodoroService
        .complete(estado.sessionId, {
          focoRealSeg: estado.focoRealSeg,
          notasRealSeg: estado.notasRealSeg,
          // Fase 8.2: el cierre se capturó en la fase 'cierre' y viaja aquí,
          // cuando el ciclo está completo de verdad.
          logrado: estado.logrado,
          bitacora: estado.bitacora,
        })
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
    if (estado.sonido) beepTransicion()

    if (estado.modo === 'Cronometro') {
      const notasSeg = Math.max(0, Math.round((Date.now() - estado.faseInicioMs) / 1000))
      const trabajadoSeg = (estado.focoRealSeg ?? 0) + notasSeg
      try {
        const { descansoMin } = await pomodoroService.getDescanso(trabajadoSeg)
        timer.irASinPantalla(descansoMin)
        return
      } catch (err) {
        setError(getApiErrorMessage(err))
      }
    }
    timer.irASinPantalla()
  }

  async function empezar(datos: {
    subjectId: string
    subjectNombre: string
    topicId: string
    topicNombre: string
    focoMin: number
    notasMin: number
    sinPantallaMin: number
    sonido: boolean
    modo: ModoSesion
    esTrabajo: boolean
    objetivo?: string
    estimadoMin?: number
  }) {
    const esCronometro = datos.modo === 'Cronometro'
    const sesion = await pomodoroService.start({
      subjectId: datos.subjectId,
      topicId: datos.topicId,
      // Fase 8.2: la apertura del bloque de trabajo (el backend la exige si la
      // materia es de tipo Trabajo).
      objetivo: datos.objetivo,
      estimadoMin: datos.estimadoMin,
      // En cronómetro no hay duración PLANEADA de foco/notas: se guarda 0 para
      // no mentir en el histórico (lo real se mide y se manda al completar).
      faseFocoMin: esCronometro ? 0 : datos.focoMin,
      faseNotasMin: esCronometro ? 0 : datos.notasMin,
      faseSinPantallaMin: datos.sinPantallaMin,
      modo: datos.modo,
    })
    timer.iniciar({ ...datos, sessionId: sesion.id })
  }

  async function otroPomodoro() {
    if (!estado) return
    setError(null)
    try {
      const esCronometro = estado.modo === 'Cronometro'
      const sesion = await pomodoroService.start({
        subjectId: estado.subjectId,
        topicId: estado.topicId,
        faseFocoMin: esCronometro ? 0 : estado.focoMin,
        faseNotasMin: esCronometro ? 0 : estado.notasMin,
        faseSinPantallaMin: estado.sinPantallaMin,
        modo: estado.modo,
        // En trabajo, "otro bloque" reutiliza el objetivo anterior como punto de
        // partida (el backend lo exige) — el cierre dirá si esta vez se logró.
        objetivo: estado.esTrabajo ? estado.objetivo : undefined,
        estimadoMin: estado.esTrabajo ? estado.estimadoMin : undefined,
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

  // --- Render por fase ---

  if (!estado) {
    return (
      <div className="page">
        <header className="topbar">
          <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        </header>
        <main className="content estrecho">
          <SetupForm onEmpezar={empezar} />
        </main>
      </div>
    )
  }

  if (estado.fase === 'sinPantalla') {
    return <BreakPhase msRestantes={timer.msRestantes} estado={estado} />
  }

  if (estado.fase === 'terminado') {
    return (
      <div className="page">
        <main className="content estrecho centrado">
          <div className="card resumen">
            <h2>{estado.esTrabajo ? '🏁 Bloque completado' : '🎉 Pomodoro completado'}</h2>
            {estado.esTrabajo ? (
              <>
                <p className="racha">
                  💼 × {estado.completados} {estado.completados === 1 ? 'bloque' : 'bloques'} ·{' '}
                  {estado.logrado ? '✅ objetivo logrado' : '⭕ objetivo a medias'}
                </p>
                {estado.objetivo && <p className="objetivo-bloque">🎯 {estado.objetivo}</p>}
              </>
            ) : (
              <p className="racha">
                🍅 × {estado.completados} esta sesión · ✍️ {estado.notasGuardadas}{' '}
                {estado.notasGuardadas === 1 ? 'nota guardada' : 'notas guardadas'}
              </p>
            )}
            {/* Recompensa ampliada del hábito (Fase 5.2c), calculada desde /stats. */}
            {logro && <p className="logro-recompensa">{logro}</p>}
            <p className="muted">
              {estado.subjectNombre} · {estado.topicNombre}. El hábito se construye
              cerrando ciclos, no con sesiones heroicas.
            </p>
            {error && <p className="error">{error}</p>}
            <div className="acciones-nota">
              <button onClick={otroPomodoro}>
                {estado.esTrabajo ? '💼 Otro bloque' : '🍅 Otro pomodoro'}
              </button>
              <button className="ghost" onClick={terminarSesion}>
                Terminar por hoy
              </button>
            </div>
            {/* Fase 8.4: al cerrar un bloque de trabajo, el sitio natural para
                mirar es el contraste estimado-vs-real del proyecto. */}
            {estado.esTrabajo && (
              <p className="muted">
                <Link to={`/metricas?subject=${estado.subjectId}`} onClick={() => timer.salir()}>
                  📊 Ver estimado vs. real del proyecto
                </Link>
              </p>
            )}
            {/* Invitación al planner nocturno (Fase 5.3): el mejor momento para
                planear mañana es al cerrar el estudio de hoy. */}
            <p className="muted">
              ¿Cierras por hoy?{' '}
              <Link to="/planificar" onClick={() => timer.salir()}>
                🌙 Planifica qué estudiarás mañana
              </Link>
            </p>
          </div>
        </main>
      </div>
    )
  }

  return (
    <div className="page">
      <main className="content estrecho centrado">
        {error && <p className="error">{error}</p>}
        {estado.fase === 'foco' && (
          <FocusPhase
            estado={estado}
            msRestantes={timer.msRestantes}
            msTranscurridos={timer.msTranscurridos}
            onCancelar={terminarSesion}
            onTerminarFoco={() => {
              if (estado.sonido) beepTransicion()
              timer.terminarFoco()
            }}
          />
        )}

        {/* Fase 7.2: el reloj de notas espera a que tú lo arranques. */}
        {estado.fase === 'esperandoNota' && (
          <EsperandoNotaPhase
            estado={estado}
            onCrearNota={timer.crearNota}
            onGuardarBitacora={(texto) => {
              // Fase 12.1: se guarda en el estado local y se pasa al descanso.
              // El POST /complete sigue siendo UNO solo, al final del ciclo:
              // completar aquí daría 409 al terminar el descanso.
              timer.registrarBitacora(texto)
              pasarADescanso()
            }}
          />
        )}

        {/* Fase 8.2: cierre del bloque de trabajo (el equivalente a las notas). */}
        {estado.fase === 'cierre' && (
          <CierrePhase
            estado={estado}
            onCerrar={(logrado, bitacora) => {
              timer.registrarCierre(logrado, bitacora)
              pasarADescanso()
            }}
          />
        )}

        {estado.fase === 'notas' && (
          <NotesPhase
            estado={estado}
            msTranscurridos={timer.msTranscurridos}
            onNotaGuardada={() => {
              timer.marcarNotaGuardada()
              pasarADescanso()
            }}
            onDescansar={pasarADescanso}
          />
        )}
      </main>
    </div>
  )
}
