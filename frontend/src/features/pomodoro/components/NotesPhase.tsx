import { DictateIcon, OffScreenIcon, StopIcon, TeachIcon, WriteIcon } from '../../../shared/icons'
import { FocusSignal } from '../../../shared/focus/FocusSignal'
import { useState, type FormEvent } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { WhyBox } from '../../../shared/components/WhyBox'
import { useSpeechToText } from '../../notes/hooks/useSpeechToText'
import { notesService } from '../../notes/services/notesService'
import { formatearTranscurrido } from '../hooks/usePomodoroTimer'
import type { PomodoroState } from '../types'

interface Props {
  estado: PomodoroState
  /** Fase 7.3: las notas ahora se CRONOMETRAN hacia arriba, no hacia abajo. */
  msTranscurridos: number
  onNotaGuardada: (noteId?: string) => void
  onDescansar: () => void
}

/**
 * Fase 2: NOTAS (PRD §5.2-5.3) — el corazón pedagógico del sistema.
 * Aquí ocurre el RECUERDO ACTIVO (pilar 2): escribes/dictas DE MEMORIA lo
 * que acabas de estudiar, sin mirar el material. Releer produce "ilusión de
 * competencia"; recordar produce aprendizaje.
 *
 * Decisión de UX deliberada: cuando el tiempo se cumple NO se avanza solo ni
 * se borra nada — se avisa y se deja guardar. Perder una nota dictada por
 * cumplir el reloj al segundo traicionaría el propósito de la fase (el
 * criterio pedagógico manda sobre el cronómetro).
 */
export function NotesPhase({ estado, msTranscurridos, onNotaGuardada, onDescansar }: Props) {
  const [titulo, setTitulo] = useState('')
  const [cuerpo, setCuerpo] = useState('')
  const [metafora, setMetafora] = useState('')
  const [dificultad, setDificultad] = useState<number | ''>('')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  // Confirmación in-app de "descansar sin guardar" (reemplaza window.confirm).
  const [confirmandoDescarte, setConfirmandoDescarte] = useState(false)

  // El dictado AGREGA al cuerpo (no lo reemplaza): puedes alternar entre
  // hablar y teclear. El texto dictado queda editable como cualquier otro.
  const dictado = useSpeechToText((textoFinal) =>
    setCuerpo((prev) => (prev ? `${prev} ${textoFinal}` : textoFinal)),
  )

  const hayBorrador = titulo.trim() !== '' || cuerpo.trim() !== ''

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      if (dictado.escuchando) dictado.detener()
      const nota = await notesService.create({
        topicId: estado.topicId,
        title: titulo.trim(),
        body: cuerpo.trim(),
        metaphor: metafora.trim() || null,
        difficulty: dificultad === '' ? null : dificultad,
        // Origen de pomodoro (change note-pomodoro-origin): esta es la ÚNICA vía de creación que
        // nace dentro de un pomodoro, así que es la única que manda el sessionId.
        pomodoroSessionId: estado.sessionId,
      })
      onNotaGuardada(nota?.id) // suma al contador, recuerda la nota y pasa al descanso
    } catch (err) {
      setError(getApiErrorMessage(err))
      setGuardando(false)
    }
  }

  function descansarSinNota() {
    if (!hayBorrador) {
      salirSinNota()
      return
    }
    setConfirmandoDescarte(true)
  }

  function salirSinNota() {
    if (dictado.escuchando) dictado.detener()
    onDescansar()
  }

  return (
    <div className="fase fase-notas">
      {/* Señal de enfoque: escribir la nota es recuperación activa. NotesPhase solo
          se monta en la fase de notas, así desaparece sola al salir. */}
      <FocusSignal />
      <div className="fase-notas-cabecera">
        <p className="fase-etiqueta"><WriteIcon className="icon" aria-hidden="true" /> NOTAS — ¿qué recuerdas de lo que estudiaste?</p>
        {/* Fase 7.3: cronómetro ascendente en AMBOS modos — mide cuánto tomó de
            verdad escribir la nota y nunca corta. En temporizador se muestra el
            "sugerido" solo como referencia suave, sin alarma ni bloqueo. */}
        <span className="chip" role="timer">
          {formatearTranscurrido(msTranscurridos)}
          {estado.mode === 'Temporizador' && (
            <span className="muted"> · sugerido: {estado.notesMin} min</span>
          )}
        </span>
      </div>

      {/* MICROTEXTO PEDAGÓGICO (Fase 5.1b) — recuerdo activo (ficha 4 de la
          evaluación). Hace explícito el POR QUÉ de esta phase: recuperar desde
          la memoria fija el aprendizaje; releer solo da ilusión de competencia. */}
      <p className="microtexto-pedagogico">
        🧠 Sin mirar el material, di en voz alta lo que recuerdas.{' '}
        <WhyBox>
          Recuperar una idea desde tu propia mente (<strong>recuerdo activo</strong>) fortalece
          los enlaces neuronales mucho más que releer o subrayar. Releer se siente productivo
          pero solo da <em>ilusión de competencia</em>: reconoces el texto sin poder reproducirlo.
        </WhyBox>
      </p>

      {/* PROMPT FEYNMAN (Fase 5.1c, variante mínima D-27) — enseñar a otros
          (ficha 17). Solo es una consigna en pantalla: el usuario la responde
          de viva voz o dentro del cuerpo de la nota existente. Sin campo nuevo
          en Note, sin migración (persistirlo se decidirá tras uso real). */}
      <p className="prompt-feynman">
        <TeachIcon className="icon" aria-hidden="true" /> Reto Feynman: explica este tema <strong>como si se lo enseñaras a alguien que no
        sabe nada</strong>. Si te trabas al explicarlo, ahí está el hueco que aún no dominas.
      </p>

      <form className="form-nota" onSubmit={guardar}>
        <label>
          Título de la nota *
          <input
            value={titulo}
            onChange={(e) => setTitulo(e.target.value)}
            placeholder="Una idea por nota, con nombre propio"
            maxLength={200}
            required
          />
        </label>

        <label>
          Lo que recuerdas (de memoria, sin mirar el material) *
          <textarea
            value={cuerpo}
            onChange={(e) => setCuerpo(e.target.value)}
            placeholder={
              dictado.soportado
                ? 'Dicta con el micrófono o escribe aquí…'
                : 'Tu navegador no soporta dictado: escribe aquí…'
            }
            rows={6}
            required
          />
        </label>

        {/* Texto provisional del dictado (hipótesis del navegador, en gris). */}
        {dictado.interim && <p className="interim"><DictateIcon className="icon" aria-hidden="true" /> {dictado.interim}…</p>}

        <div className="fila-dictado">
          {dictado.soportado ? (
            <button
              type="button"
              className={dictado.escuchando ? 'mic activo' : 'mic'}
              onClick={dictado.escuchando ? dictado.detener : dictado.iniciar}
            >
              {dictado.escuchando ? <><StopIcon className="icon" aria-hidden="true" /> Detener dictado</> : <><DictateIcon className="icon" aria-hidden="true" /> Dictar por voz</>}
            </button>
          ) : (
            <span className="muted">El dictado no está disponible en este navegador.</span>
          )}
          <span className="muted privacidad">
            El audio lo procesa el proveedor del navegador (p. ej. Google en Chrome).
          </span>
        </div>
        {dictado.error && <p className="error">{dictado.error}</p>}

        <label>
          Metáfora o analogía (opcional — pega la idea a algo que ya conoces)
          <input
            value={metafora}
            onChange={(e) => setMetafora(e.target.value)}
            placeholder='Ej. "useEffect es como un portero de turno…"'
            maxLength={500}
          />
        </label>

        <label>
          Dificultad percibida (opcional)
          <select
            value={dificultad}
            onChange={(e) => setDificultad(e.target.value === '' ? '' : Number(e.target.value))}
          >
            <option value="">— sin marcar —</option>
            {[1, 2, 3, 4, 5].map((n) => (
              <option key={n} value={n}>
                {'★'.repeat(n)} ({n})
              </option>
            ))}
          </select>
        </label>

        {error && <p className="error">{error}</p>}

        <div className="acciones-nota">
          {/* Mismo patrón que CierrePhase y SetupForm: el texto deshabilitado
              dice QUÉ falta (escribir algo) en vez de un "Guardar" fijo. */}
          <button type="submit" disabled={guardando || !hayBorrador}>
            {guardando
              ? 'Guardando…'
              : hayBorrador
                ? <>Guardar nota y descansar <OffScreenIcon className="icon" aria-hidden="true" /></>
                : 'Escribe la nota para guardar'}
          </button>
          <button type="button" className="secundario" onClick={descansarSinNota}>
            Descansar sin nota
          </button>
        </div>
      </form>

      {confirmandoDescarte && (
        <ConfirmDialog
          message="Hay texto sin guardar. ¿Descansar sin guardar la nota?"
          confirmLabel="Descansar sin guardar"
          cancelLabel="Seguir escribiendo"
          onConfirm={salirSinNota}
          onClose={() => setConfirmandoDescarte(false)}
        />
      )}
    </div>
  )
}
