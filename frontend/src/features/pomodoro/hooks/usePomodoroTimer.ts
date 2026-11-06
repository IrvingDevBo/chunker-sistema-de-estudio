import { useCallback, useEffect, useState } from 'react'
import type { PomodoroState, Phase } from '../types'
import { parseSavedState } from '../savedState'

/**
 * CONCEPTO: Timer robusto basado en TIMESTAMPS, no en contadores (PRD §8).
 *
 * El enfoque ingenuo — restar 1 cada segundo con setInterval — falla:
 * los navegadores "duermen" los intervalos de pestañas en segundo plano,
 * así que al volver, el contador iría atrasado. Aquí la fuente de verdad es
 * `faseInicioMs` (el instante en que empezó la fase): el tiempo se CALCULA
 * contra ese timestamp. El setInterval solo refresca la pantalla; si se pierde
 * media hora de ticks, el cálculo sigue exacto. Esto vale igual para la cuenta
 * ATRÁS y para la cuenta ADELANTE del cronómetro (Fase 7).
 *
 * Además el estado completo se persiste en localStorage: un F5 accidental en
 * el minuto 20 de foco NO pierde el pomodoro (el timestamp sigue corriendo).
 *
 * CONCEPTO: Máquina de estados. Desde la Fase 8 hay DOS ramas, según el tipo
 * de la materia (mismo timer, distinto cierre):
 *   Estudio (Fase 7):  foco → esperandoNota → notas  → sinPantalla → terminado
 *   Trabajo (Fase 8):  foco → cierre                 → sinPantalla → terminado
 * El hook solo expone transiciones válidas. `esperandoNota` existe para que el
 * reloj de notas no corra sin que te hayas dado cuenta de que el foco acabó;
 * `cierre` es su equivalente en trabajo (¿logré el objetivo? + bitácora +
 * pendientes) y tampoco tiene reloj: espera al usuario.
 *
 * QUÉ FASE CUENTA HACIA DÓNDE (Fase 7.1/7.3/7.4):
 *  - foco: atrás en Temporizador; ADELANTE en Cronómetro (no termina solo).
 *  - esperandoNota / cierre: sin reloj (congelados hasta que el usuario actúa).
 *  - notas: ADELANTE en ambos modos — mide cuánto tomó de verdad; nunca corta.
 *  - sinPantalla: ATRÁS siempre. Es la única fase donde el reloj debe mandar,
 *    porque el objetivo es VOLVER.
 */

const STORAGE_KEY = 'chunker_pomodoro'
/** Clave del ciclo guardado, para quien necesita leerlo fuera del hook (el tablero, D8). */
export const POMODORO_STORAGE_KEY = STORAGE_KEY

function readSavedState(): PomodoroState | null {
  const raw = localStorage.getItem(STORAGE_KEY)
  const estado = parseSavedState(raw)
  // Compatibilidad con ciclos ya guardados: un estado de versión anterior NO se
  // rellena con defaults. Si no tiene la forma actual se descarta y se borra la clave,
  // así la app arranca limpia en vez de leer un ciclo roto en cada recarga.
  if (estado === null && raw !== null) localStorage.removeItem(STORAGE_KEY)
  return estado
}

/** ¿Esta fase es cuenta ATRÁS? (si no, es cronómetro ascendente o sin reloj). */
export function esCuentaAtras(estado: PomodoroState): boolean {
  if (estado.phase === 'sinPantalla') return true
  if (estado.phase === 'foco') return estado.mode === 'Temporizador'
  return false // esperandoNota, notas, cierre, terminado
}

/** Duración de la fase actual, solo para las de cuenta atrás. */
export function duracionFaseMs(estado: PomodoroState): number {
  if (estado.phase === 'sinPantalla') {
    // En cronómetro manda el descanso calculado (tabla Flowtime del backend);
    // si por lo que sea no llegó, se cae al valor configurado.
    const min = estado.mode === 'Cronometro'
      ? estado.breakMin ?? estado.offScreenMin
      : estado.offScreenMin
    return min * 60_000
  }
  if (estado.phase === 'foco' && estado.mode === 'Temporizador') {
    return estado.focusMin * 60_000
  }
  return 0
}

export function usePomodoroTimer() {
  const [estado, setEstado] = useState<PomodoroState | null>(readSavedState)
  const [ahora, setAhora] = useState(() => Date.now())

  // El intervalo SOLO repinta (setAhora): el tiempo real vive en los timestamps.
  // `esperandoNota` no tiene reloj, pero repintar es inofensivo y evita casos
  // borde al volver de un F5.
  useEffect(() => {
    if (!estado || estado.phase === 'terminado') return
    const id = setInterval(() => setAhora(Date.now()), 500)
    return () => clearInterval(id)
  }, [estado])

  const persistir = useCallback((nuevo: PomodoroState | null) => {
    if (nuevo) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
    } else {
      localStorage.removeItem(STORAGE_KEY)
    }
    setEstado(nuevo)
  }, [])

  const iniciar = useCallback(
    (config: Omit<PomodoroState, 'phase' | 'phaseStartMs' | 'completed' | 'notesSaved'>) => {
      persistir({
        ...config,
        phase: 'foco',
        phaseStartMs: Date.now(),
        completed: 0,
        notesSaved: 0,
      })
    },
    [persistir],
  )

  /** Transición genérica interna: cambia de fase y reinicia el cronómetro de fase. */
  const cambiarFase = useCallback(
    (phase: Phase, extra?: Partial<PomodoroState>) => {
      setEstado((actual) => {
        if (!actual) return actual
        const nuevo = { ...actual, ...extra, phase, phaseStartMs: Date.now() }
        localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
        return nuevo
      })
    },
    [],
  )

  /**
   * Fase 7.2/7.3: cierra el FOCO (por tiempo en temporizador, o a mano en
   * cronómetro) y pasa a la pantalla de "Crear nota". El tiempo real se calcula
   * DENTRO del updater contra el timestamp guardado: así es exacto aunque el
   * render venga con retraso o la pestaña estuviera dormida.
   */
  const terminarFoco = useCallback(() => {
    setEstado((actual) => {
      if (!actual) return actual
      const actualFocusSec = Math.max(0, Math.round((Date.now() - actual.phaseStartMs) / 1000))
      const nuevo: PomodoroState = {
        ...actual,
        actualFocusSec,
        // Fase 8: en trabajo el foco desemboca en el CIERRE (bitácora), no en
        // la nota de memoria. Misma idea, distinto contenido.
        phase: actual.isWork ? 'cierre' : 'esperandoNota',
        phaseStartMs: Date.now(),
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /** Fase 7.2: el usuario pulsa "Crear nota" → recién ahí arranca el reloj de notas. */
  const crearNota = useCallback(() => cambiarFase('notas'), [cambiarFase])

  /**
   * Tarea 3.9: pausa SUAVE del foco (reanudable), distinta de cancelar.
   * Se guarda cuánto foco real pasó ANTES de pausar — igual que `terminarFoco`
   * calcula `actualFocusSec` — para que `reanudar` pueda retomar el reloj sin
   * perder ni duplicar esos segundos. Solo tiene sentido pausar un foco en
   * curso; en cualquier otra fase no hace nada.
   */
  const pausar = useCallback(() => {
    setEstado((actual) => {
      if (!actual || actual.phase !== 'foco') return actual
      const focoAcumuladoSec = Math.max(0, Math.round((Date.now() - actual.phaseStartMs) / 1000))
      const nuevo: PomodoroState = {
        ...actual,
        focoAcumuladoSec,
        phase: 'pausado',
        phaseStartMs: Date.now(),
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /**
   * Tarea 3.9: vuelve de `pausado` a `foco` dentro del límite del servidor.
   * `phaseStartMs` se retrocede por el foco YA acumulado antes de pausar: así
   * `msRestantes`/`msTranscurridos` (que se calculan restando desde
   * `phaseStartMs`) siguen contando desde donde se habían quedado.
   * Si el servidor ya pasó el ciclo a PendienteDeCierre (venció el límite de
   * pausa), quien llama NO debe invocar esto: debe ir directo a resolver el
   * pendiente (ver `evaluarReanudacion` en pendingFlow.ts).
   */
  const reanudar = useCallback(() => {
    setEstado((actual) => {
      if (!actual || actual.phase !== 'pausado') return actual
      const acumuladoMs = (actual.focoAcumuladoSec ?? 0) * 1000
      const nuevo: PomodoroState = {
        ...actual,
        phase: 'foco',
        phaseStartMs: Date.now() - acumuladoMs,
        focoAcumuladoSec: undefined,
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /**
   * Fase 7.3/7.4: cierra las NOTAS y entra al descanso. `descansoMin` lo trae
   * quien llama (lo pide al backend en modo cronómetro); si no viene, se usa la
   * duración configurada.
   */
  const irASinPantalla = useCallback((breakMin?: number) => {
    setEstado((actual) => {
      if (!actual) return actual
      const actualNotesSec = Math.max(0, Math.round((Date.now() - actual.phaseStartMs) / 1000))
      const nuevo: PomodoroState = {
        ...actual,
        actualNotesSec,
        breakMin: breakMin ?? actual.breakMin,
        phase: 'sinPantalla',
        phaseStartMs: Date.now(),
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /**
   * Fase 8.2: guarda el cierre del bloque de trabajo en el estado local. NO lo
   * manda al backend todavía: el POST /complete ocurre al final del descanso
   * (cuando el ciclo está completo de verdad), así que se conserva aquí.
   */
  const registrarCierre = useCallback((achieved: boolean, journal: string) => {
    setEstado((actual) => {
      if (!actual) return actual
      const nuevo: PomodoroState = { ...actual, achieved, journal: journal.trim() || undefined }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /**
   * Fase 12.1: cierra una sesión de ESTUDIO como bitácora — el material resultó
   * procedimental y no hay nada que memorizar.
   *
   * Igual que `registrarCierre`, guarda el texto en el estado local y NO llama al
   * backend: el POST /complete sigue ocurriendo una sola vez, al final del
   * descanso. Completar aquí daría un 409 ("esta sesión ya fue completada")
   * cuando el ciclo llegara a su fin.
   *
   * NO toca `logrado`: ese campo es del modo Trabajo y debe quedar null, que es
   * lo que permite distinguir los dos tipos de bitácora sin una etiqueta nueva.
   */
  const registrarBitacora = useCallback((journal: string) => {
    setEstado((actual) => {
      if (!actual) return actual
      const nuevo: PomodoroState = { ...actual, journal: journal.trim() || undefined }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  // QUÉ: además del contador, recuerda el id de la nota recién escrita. POR QUÉ: el cierre
  // guiado necesita llevar a ESA nota para crear sus tarjetas (el paso que cierra el ciclo).
  const marcarNotaGuardada = useCallback((noteId?: string) => {
    setEstado((actual) => {
      if (!actual) return actual
      const nuevo = { ...actual, notesSaved: actual.notesSaved + 1, lastNoteId: noteId ?? actual.lastNoteId }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /** Fin del ciclo completo: suma el pomodoro y muestra "¿otro?". */
  const terminarCiclo = useCallback(() => {
    setEstado((actual) => {
      if (!actual) return actual
      const nuevo: PomodoroState = {
        ...actual,
        phase: 'terminado',
        phaseStartMs: Date.now(),
        completed: actual.completed + 1,
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(nuevo))
      return nuevo
    })
  }, [])

  /** Nuevo pomodoro con la misma materia/tema (nueva sesión en el backend). */
  const otroPomodoro = useCallback(
    (nuevoSessionId: string) =>
      cambiarFase('foco', {
        sessionId: nuevoSessionId,
        // Los tiempos del ciclo anterior no deben arrastrarse al nuevo.
        actualFocusSec: undefined,
        actualNotesSec: undefined,
        breakMin: undefined,
        // Fase 8: el CIERRE del bloque anterior no debe arrastrarse (cada
        // bloque se juzga solo). El objetivo y la estimación SÍ se conservan:
        // la sesión nueva se creó con ellos en el backend, así que el estado
        // local debe coincidir. Para declarar otro objetivo, "Terminar por hoy"
        // y volver a abrir.
        achieved: undefined,
        journal: undefined,
        // La nota del pomodoro anterior no es "la nota recién escrita" del nuevo.
        lastNoteId: undefined,
      }),
    [cambiarFase],
  )

  /** Abandona (cancelar a medias) o cierra la sesión de estudio. */
  const salir = useCallback(() => persistir(null), [persistir])

  const msTranscurridos = estado ? Math.max(0, ahora - estado.phaseStartMs) : 0

  const msRestantes = estado && esCuentaAtras(estado)
    ? Math.max(0, duracionFaseMs(estado) - msTranscurridos)
    : 0

  // Derivado, no almacenado: si recargas 10 minutos tarde, esto ya es true.
  // Solo aplica a fases de cuenta atrás: el cronómetro nunca "termina solo".
  const faseTerminada = estado !== null && esCuentaAtras(estado) && msRestantes <= 0

  return {
    estado,
    msRestantes,
    msTranscurridos,
    faseTerminada,
    iniciar,
    terminarFoco,
    pausar,
    reanudar,
    crearNota,
    registrarCierre,
    registrarBitacora,
    irASinPantalla,
    marcarNotaGuardada,
    terminarCiclo,
    otroPomodoro,
    salir,
  }
}

/** mm:ss para pantalla (los ms se redondean hacia arriba: 0:00 = de verdad 0). */
export function formatearTiempo(ms: number): string {
  const totalSegundos = Math.ceil(ms / 1000)
  const m = Math.floor(totalSegundos / 60)
  const s = totalSegundos % 60
  return `${m}:${s.toString().padStart(2, '0')}`
}

/** mm:ss para cuentas ASCENDENTES (redondeo hacia abajo: arranca en 0:00). */
export function formatearTranscurrido(ms: number): string {
  const totalSegundos = Math.floor(ms / 1000)
  const m = Math.floor(totalSegundos / 60)
  const s = totalSegundos % 60
  return `${m}:${s.toString().padStart(2, '0')}`
}
