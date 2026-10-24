// Tests de validación del estado de pomodoro guardado en localStorage (tarea 1.1, ROJO).
// Concepto: el estado persistido puede venir de una versión anterior de la app, de un
// JSON corrupto o de una edición a mano. Estas funciones deciden si se restaura o se descarta.
// Por qué no hay React ni localStorage aquí: la lógica es pura, así se prueba sin navegador.
import { describe, it, expect } from 'vitest'
import { isValidSavedState, normalizeMode, parseSavedState } from './savedState'
import type { PomodoroState } from './types'

// Fixture: un ciclo completo con la forma actual de PomodoroState, en fase 'foco'.
// Por qué un helper y no un objeto global: cada test recibe una copia limpia y no
// comparte mutaciones entre casos.
function cicloValido(): PomodoroState {
  return {
    sessionId: 'sesion-test-1',
    subjectId: 'materia-test-1',
    subjectName: '[TEST] Materia',
    topicId: 'tema-test-1',
    topicName: '[TEST] Tema',
    focusMin: 25,
    notesMin: 5,
    offScreenMin: 3,
    sound: false,
    mode: 'Temporizador',
    phase: 'foco',
    phaseStartMs: Date.now(),
    completed: 0,
    notesSaved: 0,
    isWork: false,
  }
}

// Forma de la versión anterior: claves en español y sin `phase`.
// Por qué la fijamos: es lo que hay hoy en navegadores de usuarios que vienen de versiones viejas.
function cicloVersionAnterior(): unknown {
  return {
    sessionId: 'sesion-test-1',
    subjectId: 'materia-test-1',
    subjectNombre: '[TEST] Materia',
    topicId: 'tema-test-1',
    topicNombre: '[TEST] Tema',
    focoMin: 25,
    notasMin: 5,
    fueraMin: 3,
    sonido: false,
    modo: 'Temporizador',
    fase: 'foco',
    faseInicioMs: Date.now(),
    completados: 0,
    notasGuardadas: 0,
    esTrabajo: false,
  }
}

describe('isValidSavedState', () => {
  // Caso base: un ciclo con la forma actual y fase conocida debe restaurarse.
  it('acepta un ciclo con la forma actual y phase "foco"', () => {
    expect(isValidSavedState(cicloValido())).toBe(true)
  })

  // Una fase fuera del conjunto conocido no tiene significado para el reloj: se descarta.
  it('rechaza un ciclo con phase desconocida ("pausa")', () => {
    const estado = { ...cicloValido(), phase: 'pausa' }
    expect(isValidSavedState(estado)).toBe(false)
  })

  // Sin `phase` el ciclo no sabe en qué fase está; no se puede reconstruir, así que se descarta.
  // Por qué importa: si se aceptara, la pantalla de estudio quedaría vacía o en un estado roto.
  it('rechaza la forma de la versión anterior (claves en español, sin phase)', () => {
    expect(isValidSavedState(cicloVersionAnterior())).toBe(false)
  })

  // Valores que no son objeto no pueden ser un ciclo guardado.
  it('rechaza null, undefined, string y número', () => {
    expect(isValidSavedState(null)).toBe(false)
    expect(isValidSavedState(undefined)).toBe(false)
    expect(isValidSavedState('foco')).toBe(false)
    expect(isValidSavedState(42)).toBe(false)
  })
})

describe('parseSavedState', () => {
  // Sin clave guardada no hay ciclo que restaurar.
  it('devuelve null cuando raw es null', () => {
    expect(parseSavedState(null)).toBeNull()
  })

  // Un JSON corrupto no debe propagar una excepción a la pantalla: se trata como "sin estado".
  it('devuelve null cuando raw no es JSON parseable', () => {
    expect(parseSavedState('{roto')).toBeNull()
  })

  // JSON válido pero de la versión anterior: el parser también debe descartarlo.
  it('devuelve null cuando el JSON tiene la forma de la versión anterior', () => {
    expect(parseSavedState(JSON.stringify(cicloVersionAnterior()))).toBeNull()
  })

  // Camino feliz: un ciclo válido serializado vuelve como objeto con los mismos campos.
  // Por qué comparamos el objeto completo: detecta si el parser pierde o renombra campos.
  it('devuelve el ciclo con phase "foco" cuando el JSON es válido', () => {
    const original = cicloValido()
    const restaurado = parseSavedState(JSON.stringify(original))

    expect(restaurado).not.toBeNull()
    expect(restaurado?.phase).toBe('foco')
    expect(restaurado).toEqual(original)
  })
})

// Tarea 2.1 (ROJO): la modalidad guardada se normaliza antes de usarla en SetupForm.
// Por qué: el cast `as SessionMode` no valida nada; un valor basura pasaba al formulario.
describe('normalizeMode', () => {
  // Modalidad conocida: se devuelve tal cual.
  it('devuelve Cronometro cuando recibe Cronometro', () => {
    expect(normalizeMode('Cronometro')).toBe('Cronometro')
  })

  // Modalidad conocida: se devuelve tal cual.
  it('devuelve Temporizador cuando recibe Temporizador', () => {
    expect(normalizeMode('Temporizador')).toBe('Temporizador')
  })

  // Valores no reconocidos (incluye variantes de mayúscula) caen al default.
  // Por qué minúscula: 'cronometro' parece válido pero no coincide con la clave exacta.
  it('devuelve Temporizador cuando recibe un valor no reconocido', () => {
    expect(normalizeMode('Pomodoro')).toBe('Temporizador')
    expect(normalizeMode('cronometro')).toBe('Temporizador')
  })

  // Sin preferencia guardada (clave ausente) el default es Temporizador.
  it('devuelve Temporizador cuando recibe null', () => {
    expect(normalizeMode(null)).toBe('Temporizador')
  })

  // Cadena vacía no es una modalidad: se trata como ausente.
  it('devuelve Temporizador cuando recibe un string vacío', () => {
    expect(normalizeMode('')).toBe('Temporizador')
  })
})
