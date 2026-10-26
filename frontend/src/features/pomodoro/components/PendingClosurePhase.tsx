import { useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../../subjects/services/subjectsService'
import { topicsService } from '../../topics/services/topicsService'
import { pomodoroService } from '../services/pomodoroService'
import type { PomodoroSession, PomodoroState } from '../types'
import { CierrePhase } from './CierrePhase'
import { NotesPhase } from './NotesPhase'
import { ClosureIcon, JournalIcon, NoteIcon, WarningIcon } from '../../../shared/icons'

interface Props {
  pendiente: PomodoroSession
  /** El pendiente quedó resuelto (con nota o sin ella): vuelve al setup. */
  onResuelto: () => void
}

/**
 * CONCEPTO (Requirement "Resolución obligatoria", tarea 3.9): pantalla de
 * RECUPERACIÓN para un ciclo `PendienteDeCierre` (vino de "Terminar/emergencia"
 * o de que venció el límite de pausa). El backend bloquea empezar un pomodoro
 * nuevo mientras exista un pendiente sin resolver (409 en POST /pomodoros);
 * esta es la ÚNICA pantalla desde la que se puede destrabar esa situación.
 *
 * POR QUÉ no reconstruye el timer: el foco real de ese ciclo ya quedó fijado
 * en el backend (no sigue corriendo nada); lo que falta es CERRARLO, con nota
 * (mismo recuerdo activo que el cierre normal) o sin ella (incompleto). Es un
 * flujo de recuperación: prioriza ser correcto sobre ser idéntico al cierre
 * feliz.
 */
export function PendingClosurePhase({ pendiente, onResuelto }: Props) {
  const [subjectName, setSubjectName] = useState<string | null>(null)
  const [topicName, setTopicName] = useState<string | null>(null)
  // Un pendiente de una materia de TRABAJO se cierra con bitácora (CierrePhase),
  // no con nota (NotesPhase) — es el mismo criterio que ya separa esos dos
  // flujos en el ciclo feliz (ver StudyPage). null mientras no se sabe todavía.
  const [isWork, setIsWork] = useState<boolean | null>(null)
  const [creandoNota, setCreandoNota] = useState(false)
  const [cerrandoSinNota, setCerrandoSinNota] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // El DTO del backend no trae los NOMBRES de materia/tema (solo los ids) ni
  // el tipo de la materia: se piden aparte, solo para mostrar un mensaje más
  // claro y para elegir nota vs. bitácora. Si fallan, se cae a un texto
  // genérico y al flujo de nota (Estudio) — no bloquea la resolución.
  useEffect(() => {
    let activo = true
    subjectsService
      .getById(pendiente.subjectId)
      .then((s) => {
        if (!activo) return
        setSubjectName(s.name)
        setIsWork(s.type === 'Trabajo')
      })
      .catch(() => activo && setIsWork(false))
    topicsService
      .getBySubject(pendiente.subjectId)
      .then((temas) => {
        const tema = temas.find((t) => t.id === pendiente.topicId)
        if (activo && tema) setTopicName(tema.name)
      })
      .catch(() => {})
    return () => {
      activo = false
    }
  }, [pendiente.subjectId, pendiente.topicId])

  async function cerrarSinNota() {
    setError(null)
    setCerrandoSinNota(true)
    try {
      await pomodoroService.closeWithoutNote(pendiente.id)
      onResuelto()
    } catch (err) {
      setError(getApiErrorMessage(err))
      setCerrandoSinNota(false)
    }
  }

  async function completarConNota() {
    setError(null)
    try {
      // Mismo endpoint que el cierre normal: ahora también acepta resolver
      // un PendienteDeCierre (no solo completar desde EnCurso).
      await pomodoroService.complete(pendiente.id, {})
      onResuelto()
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  /** Cierre de un bloque de TRABAJO pendiente: logrado + bitácora, mismo criterio que el ciclo feliz. */
  async function completarConBitacora(achieved: boolean, journal: string) {
    setError(null)
    try {
      await pomodoroService.complete(pendiente.id, { achieved, journal })
      onResuelto()
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  if (creandoNota) {
    // Estado reconstruido MÍNIMO a partir del DTO del servidor, solo para que
    // NotesPhase/CierrePhase tengan lo que necesitan renderizar. No es un
    // ciclo "vivo": no se persiste en localStorage ni alimenta ningún reloj.
    const estadoReconstruido: PomodoroState = {
      sessionId: pendiente.id,
      subjectId: pendiente.subjectId,
      subjectName: subjectName ?? 'esta materia',
      topicId: pendiente.topicId,
      topicName: topicName ?? 'este tema',
      focusMin: pendiente.focusPhaseMin,
      notesMin: pendiente.notesPhaseMin,
      offScreenMin: pendiente.offScreenPhaseMin,
      sound: false,
      mode: pendiente.mode === 'Cronometro' ? 'Cronometro' : 'Temporizador',
      phase: isWork ? 'cierre' : 'notas',
      phaseStartMs: Date.now(),
      completed: 0,
      notesSaved: 0,
      isWork: isWork ?? false,
      goal: pendiente.goal ?? undefined,
      estimatedMin: pendiente.estimatedMin ?? undefined,
      actualFocusSec: pendiente.actualFocusSec ?? undefined,
    }
    return (
      <div className="page">
        <main className="content width-form centrado">
          {error && <p className="error">{error}</p>}
          {isWork ? (
            <CierrePhase estado={estadoReconstruido} onCerrar={completarConBitacora} />
          ) : (
            <NotesPhase
              estado={estadoReconstruido}
              msTranscurridos={0}
              onNotaGuardada={completarConNota}
              onDescansar={cerrarSinNota}
            />
          )}
        </main>
      </div>
    )
  }

  return (
    <div className="page">
      <main className="content width-form centrado">
        <div className="fase fase-pendiente">
          <p className="fase-etiqueta"><WarningIcon className="icon" aria-hidden="true" /> Pomodoro sin cerrar</p>
          <p>
            Tienes un pomodoro sin cerrar de {subjectName ?? 'una materia'} ·{' '}
            {topicName ?? 'un tema'}. Hay que resolverlo antes de empezar otro.
          </p>
          {error && <p className="error">{error}</p>}
          <div className="salidas-foco">
            {isWork ? (
              <button onClick={() => setCreandoNota(true)}>
                <ClosureIcon className="icon" aria-hidden="true" /> Cerrar el bloque
                <span className="muted">¿Lograste el objetivo? + registro</span>
              </button>
            ) : (
              <button onClick={() => setCreandoNota(true)}>
                <NoteIcon className="icon" aria-hidden="true" /> Crear la nota
                <span className="muted">Aprendí algo, lo recuerdo de memoria</span>
              </button>
            )}
            <button className="secundario" onClick={cerrarSinNota} disabled={cerrandoSinNota}>
              <JournalIcon className="icon" aria-hidden="true" /> Cerrar sin nota
              <span className="muted">Queda incompleto</span>
            </button>
          </div>
        </div>
      </main>
    </div>
  )
}
