import { useState } from 'react'
import { WhyBox } from '../../../shared/components/WhyBox'
import { formatearTranscurrido } from '../hooks/usePomodoroTimer'
import type { PomodoroState } from '../types'
import { DoneIcon, JournalIcon, NoteIcon, TeachIcon } from '../../../shared/icons'

/** Fase 12.1: el tope real del campo `Bitacora` (validado también en el backend). */
const MAX_BITACORA = 8000

interface Props {
  estado: PomodoroState
  onCrearNota: () => void
  /** Fase 12.1: cerrar la sesión como bitácora, sin crear ninguna nota. */
  onGuardarBitacora: (text: string) => void
}

/**
 * Fase intermedia FOCO → NOTAS (Fase 7.2).
 *
 * PROBLEMA QUE RESUELVE: antes, al agotarse el foco se entraba directo a la
 * fase de notas y su reloj EMPEZABA A CORRER aunque el usuario estuviera lejos
 * del teclado o ni se hubiera enterado del beep. Llegabas a escribir con la
 * mitad del tiempo gastada.
 *
 * Ahora el reloj de notas queda CONGELADO hasta que pulsas "Crear nota". Es el
 * mismo principio ya aplicado a la transición notas→descanso: el criterio
 * pedagógico manda sobre el cronómetro. La pantalla aprovecha para dar la
 * consigna (incluido el reto Feynman) ANTES de que empieces a escribir.
 */
export function EsperandoNotaPhase({ estado, onCrearNota, onGuardarBitacora }: Props) {
  // El área de texto no está desde el principio: la salida por defecto sigue
  // siendo crear la nota. La bitácora es la excepción, y se pide explícitamente.
  const [escribiendoBitacora, setEscribiendoBitacora] = useState(false)
  const [journal, setBitacora] = useState('')

  return (
    <div className="fase fase-esperando-nota">
      <p className="fase-etiqueta"><DoneIcon className="icon" aria-hidden="true" /> Foco terminado — {estado.subjectName} · {estado.topicName}</p>

      {estado.actualFocusSec !== undefined && (
        <p className="timer-grande" role="timer">
          {formatearTranscurrido(estado.actualFocusSec * 1000)}
        </p>
      )}
      <p className="muted">de foco real. El reloj de notas no corre todavía.</p>

      <div className="card instrucciones-nota">
        <p className="microtexto-pedagogico">
          🧠 Cuando pulses el botón, escribe <strong>de memoria</strong> lo que recuerdes,
          sin mirar el material.{' '}
          <WhyBox>
            Recuperar una idea desde tu propia mente (<strong>recuerdo activo</strong>) fortalece
            los enlaces neuronales mucho más que releer. Releer se siente productivo pero solo da
            <em> ilusión de competencia</em>: reconoces el texto sin poder reproducirlo.
          </WhyBox>
        </p>

        {/* Reto Feynman (D-27): la consigna vive en pantalla, no se persiste. */}
        <p className="prompt-feynman">
          <TeachIcon className="icon" aria-hidden="true" /> Reto Feynman: explícalo <strong>como si se lo enseñaras a alguien que no sabe
          nada</strong>. Si te trabas, ahí está el hueco que aún no dominas.
        </p>
      </div>

      {/* Fase 12.1: DOS salidas honestas para un foco terminado.
          Antes solo existía "Crear nota", así que un video procedimental (una
          instalación, una configuración) te dejaba elegir entre inventar una
          nota de estudio falsa o abandonar la sesión y perder el tiempo. */}
      {!escribiendoBitacora ? (
        <div className="salidas-foco">
          <button onClick={onCrearNota}>
            <NoteIcon className="icon" aria-hidden="true" /> Crear nota
            <span className="muted">Aprendí algo, lo recuerdo de memoria</span>
          </button>
          <button className="secundario" onClick={() => setEscribiendoBitacora(true)}>
            <JournalIcon className="icon" aria-hidden="true" /> Guardar en el registro
            <span className="muted">No fue estudio, registro lo que hice</span>
          </button>
        </div>
      ) : (
        <div className="card bitacora-estudio">
          <p className="microtexto-pedagogico">
            Pega aquí lo que hiciste o la guía que seguiste.{' '}
            <WhyBox title="¿por qué no crear una tarjeta de esto?">
              Un procedimiento no se aprende recordándolo de memoria: se consulta cuando
              hace falta y se aprende repitiéndolo. Convertirlo en tarjetas llenaría tu cola
              de repaso de pasos que en tres meses estarán desactualizados. Aun así el
              tiempo <strong>cuenta</strong>: lo dedicaste a avanzar en el curso.
            </WhyBox>
          </p>
          <textarea
            value={journal}
            onChange={(e) => setBitacora(e.target.value)}
            rows={10}
            maxLength={MAX_BITACORA}
            autoFocus
            placeholder="Pasos que seguí, comandos, configuración…"
          />
          <p className="muted">{journal.length} / {MAX_BITACORA}</p>
          <div className="acciones-nota">
            <button onClick={() => onGuardarBitacora(journal)} disabled={!journal.trim()}>
              <JournalIcon className="icon" aria-hidden="true" /> Guardar y descansar
            </button>
            <button className="secundario pequeno" onClick={() => setEscribiendoBitacora(false)}>
              Volver
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
