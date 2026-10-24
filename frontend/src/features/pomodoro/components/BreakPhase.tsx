import { OffScreenIcon } from '../../../shared/icons'
import { formatearTiempo } from '../hooks/usePomodoroTimer'
import type { PomodoroState } from '../types'

interface Props {
  msRestantes: number
  estado: PomodoroState
}

/**
 * Fase 3: SIN PANTALLA (PRD §5.2) — el MODO DIFUSO (pilar 1 del curso).
 * No es un descanso decorativo: mientras "no haces nada", el cerebro
 * consolida lo que acabas de recordar. Por eso la pantalla entera se
 * oscurece: la única instrucción es apartar la vista.
 * Accesibilidad (PRD §10): contraste reducido a propósito (texto tenue
 * sobre negro para no emitir luz) y cuenta regresiva ENORME, legible desde
 * lejos — la idea es que puedas dejar el monitor y verla al pasar.
 *
 * Fase 7.4: en modo CRONÓMETRO la duración no es fija, la calcula la tabla
 * Flowtime según lo trabajado (foco + notas) y se explica en pantalla. Esta
 * fase sigue siendo cuenta ATRÁS en ambos modos: es la única donde el reloj
 * debe mandar, porque el objetivo es volver.
 */
export function BreakPhase({ msRestantes, estado }: Props) {
  const workedMin = Math.round(((estado.actualFocusSec ?? 0) + (estado.actualNotesSec ?? 0)) / 60)
  const esCronometro = estado.mode === 'Cronometro'

  return (
    <div className="overlay-descanso" role="timer" aria-label="Descanso sin pantalla">
      <p className="descanso-titulo"><OffScreenIcon className="icon" aria-hidden="true" /> Aparta la vista de la pantalla</p>
      <p className="descanso-timer">{formatearTiempo(msRestantes)}</p>

      {/* Fase 7.4: el porqué del número, no solo el número. */}
      {esCronometro && estado.breakMin !== undefined && (
        <p className="descanso-calculo">
          Trabajaste {workedMin} min → descanso de {estado.breakMin} min
        </p>
      )}

      {/* MICROTEXTO PEDAGÓGICO (Fase 5.1b) — modo difuso (ficha 1 de la
          evaluación). Decisión de UX: aquí el texto es ESTÁTICO y no el
          acordeón <WhyBox>, porque el objetivo de esta pantalla es que apartes
          la vista; un "clic para saber más" contradiría el modo difuso. El
          "no revises apuntes" es explícito: mirar el material aquí rompe la
          consolidación. Un paseo corto cuenta como difuso *y* ejercicio (ficha 16). */}
      <p className="descanso-texto">
        Camina, mira por la ventana, <strong>no revises apuntes</strong>.
        <br />
        Estás activando el <strong>modo difuso</strong>: tu cerebro conecta ideas
        <br />
        en segundo plano y consolida lo que acabas de aprender.
      </p>
    </div>
  )
}
