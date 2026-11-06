import { useEffect } from 'react'

/** Título e ícono de la pestaña por fase. NUNCA llevan el tiempo (D15): un contador en la pestaña invita a mirarla. */
const INDICADORES: Record<string, { titulo: string; icono: string }> = {
  foco: { titulo: 'Foco · Chunker', icono: '/favicon-focus.svg' },
  pausado: { titulo: 'En pausa · Chunker', icono: '/favicon-paused.svg' },
}

function enlaceDeIcono(): HTMLLinkElement {
  let link = document.querySelector<HTMLLinkElement>('link[rel~="icon"]')
  if (!link) {
    link = document.createElement('link')
    link.rel = 'icon'
    document.head.appendChild(link)
  }
  return link
}

/**
 * QUÉ: mientras corre el foco, la pestaña lo dice ("Foco · Chunker" con un ícono propio); en pausa, "En pausa · Chunker"
 * con un ícono atenuado. Sin tiempo en el título y sin parpadeo. Al salir del foco/pausa (terminado, otra fase) o al
 * desmontar, vuelve el título y el ícono originales.
 * POR QUÉ (D15, flujos-diarios-completos): con otra pestaña al frente, saber que hay un foco abierto (o pausado) evita
 * olvidarlo y también evita abrir un segundo bloque encima. Solo cambia texto e ícono: nada que distraiga.
 */
export function useTabIndicator(fase: string | null | undefined) {
  useEffect(() => {
    const indicador = fase ? INDICADORES[fase] : undefined
    if (!indicador) return

    const link = enlaceDeIcono()
    const tituloOriginal = document.title
    const iconoOriginal = link.getAttribute('href')
    document.title = indicador.titulo
    link.setAttribute('href', indicador.icono)

    return () => {
      document.title = tituloOriginal
      if (iconoOriginal === null) link.removeAttribute('href')
      else link.setAttribute('href', iconoOriginal)
    }
  }, [fase])
}
