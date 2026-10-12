/**
 * CONCEPTO: Web Audio API para las señales de transición (PRD §5.2).
 * En vez de cargar un archivo .mp3, se SINTETIZA un tono con un oscilador:
 * cero assets, cero red. AudioContext es la "mesa de mezclas" del navegador;
 * el oscilador genera la onda y el GainNode controla el volumen (con una
 * caída exponencial para que no haga "click" al cortar).
 * Nota: los navegadores exigen un gesto del usuario antes de reproducir
 * audio; como el ciclo siempre empieza con un click en "Empezar", el
 * contexto ya está desbloqueado cuando suenan las transiciones.
 */

let ctx: AudioContext | null = null

function getCtx(): AudioContext {
  ctx ??= new AudioContext()
  return ctx
}

/** Doble tono suave: señal de cambio de fase. */
export function beepTransicion(): void {
  try {
    const audio = getCtx()
    const t0 = audio.currentTime
    ;[0, 0.25].forEach((offset) => {
      const osc = audio.createOscillator()
      const gain = audio.createGain()
      osc.type = 'sine'
      osc.frequency.value = 880 // La5: agudo pero no estridente
      gain.gain.setValueAtTime(0.2, t0 + offset)
      gain.gain.exponentialRampToValueAtTime(0.001, t0 + offset + 0.18)
      osc.connect(gain).connect(audio.destination)
      osc.start(t0 + offset)
      osc.stop(t0 + offset + 0.2)
    })
  } catch {
    // Sin audio no se rompe nada: la señal visual siempre está.
  }
}
