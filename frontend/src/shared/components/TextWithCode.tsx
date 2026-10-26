import { Fragment, useState, type ReactNode } from 'react'

/**
 * CONCEPTO (Fase 7.6): render de texto con BLOQUES DE CÓDIGO, sin librerías.
 *
 * Desde que `Card.Respuesta` admite 8000 caracteres (D-47) las respuestas
 * técnicas traen código; leerlas en un párrafo corrido es ilegible. Este
 * componente parte el texto por fences ``` y muestra el código en un cuadro
 * monoespaciado con scroll horizontal.
 *
 * DECISIÓN: sin highlight.js ni Prism. No hay resaltado por lenguaje, solo
 * formato legible — es la herramienta más simple que cumple (mismo criterio
 * que D-28: toast sin librería, y Context API sobre Redux). Añadir 30 kB y una
 * dependencia para colorear palabras no se justifica en una app personal.
 *
 * SEGURIDAD: el texto se renderiza como TEXTO (nodos de React), nunca con
 * dangerouslySetInnerHTML. El contenido lo escribe el usuario (o lo pega desde
 * Claude): interpretarlo como HTML sería una inyección esperando a pasar.
 */

interface Props {
  texto: string
  /** Clase del contenedor (para reutilizar los estilos de .respuesta, etc.). */
  className?: string
}

/** Un trozo del texto: prosa o bloque de código con lenguaje opcional. */
type Bloque =
  | { tipo: 'texto'; contenido: string }
  | { tipo: 'codigo'; contenido: string; lenguaje: string | null }

/** Parte el texto por fences ```lang … ```. Exportada para poder probarla sola. */
export function partirEnBloques(texto: string): Bloque[] {
  const bloques: Bloque[] = []
  // [\s\S] en vez de . para que el bloque pueda abarcar varias líneas.
  const fence = /```([a-zA-Z0-9+#-]*)\r?\n?([\s\S]*?)```/g
  let ultimo = 0
  let m: RegExpExecArray | null

  while ((m = fence.exec(texto)) !== null) {
    if (m.index > ultimo) {
      bloques.push({ tipo: 'texto', contenido: texto.slice(ultimo, m.index) })
    }
    bloques.push({
      tipo: 'codigo',
      lenguaje: m[1] ? m[1] : null,
      contenido: m[2].replace(/\s+$/, ''),
    })
    ultimo = m.index + m[0].length
  }
  // Cola: si hay un fence sin cerrar, el resto queda como texto normal (no se
  // pierde nada ni se rompe el render).
  if (ultimo < texto.length) {
    bloques.push({ tipo: 'texto', contenido: texto.slice(ultimo) })
  }
  return bloques
}

/** Dentro de la prosa, `code` inline entre backticks simples. */
function conCodigoInline(texto: string): ReactNode[] {
  return texto.split(/(`[^`\n]+`)/g).map((parte, i) =>
    parte.startsWith('`') && parte.endsWith('`') && parte.length > 2 ? (
      <code key={i} className="codigo-inline">{parte.slice(1, -1)}</code>
    ) : (
      <Fragment key={i}>{parte}</Fragment>
    ),
  )
}

/**
 * CONCEPTO (note-rich-content, 4.2): botón "Copiar" por bloque de código.
 *
 * POR QUÉ: el usuario copia el código para pegarlo en otra herramienta (sobre
 * todo Mermaid, que se dibuja fuera de Chunker). El botón recibe SOLO el
 * contenido del bloque ya partido, así que nunca copia los ``` ni la etiqueta.
 *
 * CONCEPTO: API async del portapapeles (navigator.clipboard.writeText devuelve
 * una Promise). Va en try/catch porque el navegador puede bloquearlo (permisos,
 * contexto no seguro como http en LAN) y un fallo aquí no debe romper el render.
 */
function BotonCopiar({ texto }: { texto: string }) {
  const [estado, setEstado] = useState<'inicial' | 'copiado' | 'error'>('inicial')

  async function copiar() {
    try {
      await navigator.clipboard.writeText(texto)
      setEstado('copiado')
    } catch {
      // POR QUÉ estado de error discreto y no alert: el usuario sigue leyendo la
      // nota; solo necesita saber que el copiado no funcionó.
      setEstado('error')
    }
  }

  return (
    // type="button": sin esto, dentro de un formulario el botón enviaría el form.
    <button type="button" className="secundario pequeno bloque-codigo-copiar" onClick={copiar}>
      {estado === 'copiado' ? 'Copiado' : estado === 'error' ? 'No se pudo copiar' : 'Copiar'}
    </button>
  )
}

export function TextWithCode({ texto, className }: Props) {
  if (!texto) return null
  const bloques = partirEnBloques(texto)

  return (
    <div className={className}>
      {bloques.map((b, i) =>
        b.tipo === 'codigo' ? (
          <pre key={i} className="bloque-codigo">
            {b.lenguaje && <span className="bloque-codigo-lang">{b.lenguaje}</span>}
            <BotonCopiar texto={b.contenido} />
            <code>{b.contenido}</code>
          </pre>
        ) : (
          // whiteSpace: pre-wrap conserva los saltos de línea del usuario sin
          // necesidad de convertirlos a <br>.
          <span key={i} className="texto-plano">{conCodigoInline(b.contenido)}</span>
        ),
      )}
    </div>
  )
}
