import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

/** Una acción de la pantalla final: con `to` es un enlace (y `onClick` corre al pulsarlo); solo con `onClick`, un botón. */
export type FinalAction = { label: ReactNode; to?: string; onClick?: () => void; small?: boolean; disabled?: boolean }

interface Props {
  icon?: ReactNode
  title: string
  summary: ReactNode
  /** La ÚNICA acción con estilo principal. */
  primary: FinalAction
  /** Acciones secundarias, debajo de la principal. "Volver al tablero" se agrega siempre al final. */
  secondary?: FinalAction[]
  /** Contenido propio de cada pantalla (avisos, guía de IA…), entre el resumen y las acciones. */
  children?: ReactNode
  /** Se ejecuta al pulsar "Volver al tablero" (p. ej. para limpiar el ciclo guardado). */
  onBack?: () => void
  /** Nombre accesible de la región; por defecto, el título. */
  ariaLabel?: string
}

function Accion({ accion, principal }: { accion: FinalAction; principal: boolean }) {
  const clase = ['boton-link', principal ? '' : 'secundario', accion.small ? 'pequeno' : ''].filter(Boolean).join(' ')
  if (accion.to) return <Link to={accion.to} className={clase} onClick={accion.onClick}>{accion.label}</Link>
  return <button type="button" className={clase} onClick={accion.onClick} disabled={accion.disabled}>{accion.label}</button>
}

/**
 * QUÉ: pantalla final común del pomodoro, la ronda y el repaso (D7, flujos-diarios-completos): título, resumen,
 * contenido propio, UNA acción principal, las secundarias debajo y "Volver al tablero" siempre al final.
 * POR QUÉ: tres finales distintos obligaban a leer cada uno para saber qué sigue; una estructura única deja claro
 * cuál es el siguiente paso y que salir siempre está al alcance.
 */
export function FinalScreen({ icon, title, summary, primary, secondary = [], children, onBack, ariaLabel }: Props) {
  return (
    <section className="card resumen final-screen" aria-label={ariaLabel ?? title}>
      <h2>{icon}{icon ? ' ' : ''}{title}</h2>
      <div className="muted">{summary}</div>
      {children}
      <div className="acciones-nota final-acciones" style={{ justifyContent: 'center' }}>
        <Accion accion={primary} principal />
        {secondary.map((a, i) => <Accion key={i} accion={a} principal={false} />)}
        <Accion accion={{ label: 'Volver al tablero', to: '/', onClick: onBack }} principal={false} />
      </div>
    </section>
  )
}
