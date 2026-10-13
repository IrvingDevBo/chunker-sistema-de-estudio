import { useId, useState, type ReactNode } from 'react'

interface Props {
  /** Etiqueta corta del disparador (por defecto "¿por qué?"). */
  titulo?: string
  /** La explicación pedagógica que se despliega. */
  children: ReactNode
}

/**
 * CONCEPTO (Fase 5.1a): componente reutilizable "¿Por qué?".
 *
 * FUNDAMENTO PEDAGÓGICO (Learning How to Learn — proceso vs. producto, ficha 14
 * de la evaluación): la evaluación del sistema detectó que el usuario CUMPLE la
 * mecánica (descansa, recuerda de memoria, escribe una metáfora) pero muchas
 * veces SIN SABER POR QUÉ. Entender el *proceso* del aprendizaje —no solo
 * ejecutar los pasos— es en sí una meta del curso. Este componente materializa
 * eso: convierte cada mecánica muda en una micro-lección desplegable sobre el
 * principio neurocientífico que la sostiene.
 *
 * CONCEPTO TÉCNICO: acordeón accesible con estado LOCAL (useState) — no hay
 * estado global ni librería externa; es la herramienta más simple que cumple
 * (misma regla que guió elegir Context API sobre Redux). `useId` genera un id
 * estable para enlazar el botón con su panel vía aria-controls/aria-expanded,
 * de modo que lectores de pantalla anuncien "expandido/contraído".
 */
export function WhyBox({ titulo = '¿por qué?', children }: Props) {
  const [abierto, setAbierto] = useState(false)
  const panelId = useId()

  return (
    <span className="porque">
      <button
        type="button"
        className="porque-trigger"
        aria-expanded={abierto}
        aria-controls={panelId}
        onClick={() => setAbierto((v) => !v)}
      >
        <span className="porque-icono" aria-hidden="true">?</span> {titulo}
      </button>
      {abierto && (
        <span id={panelId} className="porque-panel" role="note">
          {children}
        </span>
      )}
    </span>
  )
}
