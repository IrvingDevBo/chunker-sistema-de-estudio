import { useCallback, useEffect, useRef, useState } from 'react'

/**
 * CONCEPTO: Web Speech API (SpeechRecognition) encapsulada en un custom hook.
 * El navegador convierte voz → texto sin backend propio. Detalles importantes:
 *
 * - Es una API con prefijo: Chrome/Edge la exponen como webkitSpeechRecognition.
 * - No todos los navegadores la soportan (Firefox no): el hook expone
 *   `soportado` y la UI ofrece SIEMPRE escritura manual como fallback (PRD §5.3).
 * - PRIVACIDAD (PRD §10): en Chrome el audio se procesa en servidores de
 *   Google. La UI lo advierte junto al botón del micrófono.
 * - `continuous: true` sigue escuchando frases sucesivas; `interimResults`
 *   entrega hipótesis parciales (grises) antes del texto definitivo.
 *
 * El texto FINAL se entrega por callback (onTextoFinal) y el componente decide
 * cómo insertarlo (aquí: se agrega al cuerpo de la nota, editable después).
 */

// La API aún no está en los tipos estándar de TypeScript: se declara la
// superficie mínima que usamos (duck typing controlado).
interface RecognitionResultEvent {
  resultIndex: number
  results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }>
}

interface RecognitionErrorEvent {
  error: string
}

interface Recognition {
  lang: string
  continuous: boolean
  interimResults: boolean
  onresult: ((e: RecognitionResultEvent) => void) | null
  onerror: ((e: RecognitionErrorEvent) => void) | null
  onend: (() => void) | null
  start: () => void
  stop: () => void
}

type RecognitionCtor = new () => Recognition

function getRecognitionCtor(): RecognitionCtor | null {
  const w = window as unknown as Record<string, unknown>
  return (w.SpeechRecognition as RecognitionCtor) ??
         (w.webkitSpeechRecognition as RecognitionCtor) ??
         null
}

const MENSAJES_ERROR: Record<string, string> = {
  'not-allowed': 'Permiso de micrófono denegado. Actívalo en el navegador o escribe la nota.',
  'no-speech': 'No se detectó voz. Intenta de nuevo.',
  'audio-capture': 'No se encontró micrófono.',
  network: 'El reconocimiento necesita conexión (el navegador procesa el audio en la nube).',
}

export function useSpeechToText(onTextoFinal: (texto: string) => void) {
  const [escuchando, setEscuchando] = useState(false)
  const [interim, setInterim] = useState('')
  const [error, setError] = useState<string | null>(null)

  const recognitionRef = useRef<Recognition | null>(null)

  // El callback vive en un ref para que el reconocedor (creado una vez)
  // siempre invoque la versión más reciente sin re-crearse (evita el clásico
  // bug de "stale closure" en listeners de larga vida).
  const onTextoFinalRef = useRef(onTextoFinal)
  onTextoFinalRef.current = onTextoFinal

  const soportado = getRecognitionCtor() !== null

  const detener = useCallback(() => {
    recognitionRef.current?.stop()
    // onend hará el resto (setEscuchando(false), limpiar interim)
  }, [])

  const iniciar = useCallback(() => {
    const Ctor = getRecognitionCtor()
    if (!Ctor) return

    setError(null)
    const rec = new Ctor()
    // Dictado en español (PRD §10): se respeta la variante regional del
    // navegador si es española; si no, español neutro/latino.
    rec.lang = navigator.language.startsWith('es') ? navigator.language : 'es-MX'
    rec.continuous = true
    rec.interimResults = true

    rec.onresult = (e) => {
      let interimActual = ''
      // resultIndex evita reprocesar resultados ya entregados.
      for (let i = e.resultIndex; i < e.results.length; i++) {
        const r = e.results[i]
        if (r.isFinal) {
          onTextoFinalRef.current(r[0].transcript.trim())
        } else {
          interimActual += r[0].transcript
        }
      }
      setInterim(interimActual)
    }

    rec.onerror = (e) => {
      setError(MENSAJES_ERROR[e.error] ?? `Error de dictado: ${e.error}`)
      setEscuchando(false)
    }

    rec.onend = () => {
      setEscuchando(false)
      setInterim('')
    }

    recognitionRef.current = rec
    rec.start()
    setEscuchando(true)
  }, [])

  // Al desmontar el componente (p. ej. pasar a la fase sin pantalla),
  // apagar el micrófono: nunca dejar un reconocedor escuchando huérfano.
  useEffect(() => () => recognitionRef.current?.stop(), [])

  return { soportado, escuchando, interim, error, iniciar, detener }
}
