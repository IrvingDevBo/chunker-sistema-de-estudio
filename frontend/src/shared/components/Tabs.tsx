import { useRef, type KeyboardEvent, type ReactNode } from 'react'
import { panelId, tabId } from './tabIds'

// QUÉ: componente de pestañas con el patrón WAI-ARIA (tablist / tab / tabpanel), roving
// tabindex y teclado (flechas circulares, Home/End, activación automática).
// POR QUÉ (change polish-header-and-vocabulary, D14): Materias/Proyectos son pestañas que
// cambian el contenido de una tarjeta, no botones de estado. Con este patrón el lector de
// pantalla anuncia cuál está seleccionada y Tab entra solo a la activa (menos paradas de
// teclado, menos carga cognitiva). Reutilizable: el panel lo pinta quien lo usa.

export interface TabItem {
  id: string
  label: ReactNode
  /** Conteo opcional que se muestra tras la etiqueta ("Materias · 3"). */
  count?: number
}

interface TabsProps {
  /** Nombre accesible del grupo de pestañas (aria-label del tablist). */
  label: string
  /** Prefijo estable para ids; permite que el consumidor enlace su tabpanel. */
  idPrefix: string
  tabs: TabItem[]
  selectedId: string
  onSelect: (id: string) => void
}

export function Tabs({ label, idPrefix, tabs, selectedId, onSelect }: TabsProps) {
  const refs = useRef<Record<string, HTMLButtonElement | null>>({})

  // QUÉ: mover foco y selección a la pestaña `index`. POR QUÉ: activación automática del
  // patrón WAI-ARIA; como el contenido ya está en memoria, cambiar es barato y evita un
  // segundo paso (Enter) para ver el resultado.
  function goTo(index: number) {
    const target = tabs[index]
    onSelect(target.id)
    refs.current[target.id]?.focus()
  }

  function onKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    // Si selectedId no existe, la primera pestaña hace de punto de partida (igual que en tabIndex).
    const found = tabs.findIndex((t) => t.id === selectedId)
    const current = found === -1 ? 0 : found
    let next: number | null = null
    // Flechas circulares: del final se vuelve al principio y viceversa.
    if (e.key === 'ArrowRight') next = (current + 1) % tabs.length
    else if (e.key === 'ArrowLeft') next = (current - 1 + tabs.length) % tabs.length
    else if (e.key === 'Home') next = 0
    else if (e.key === 'End') next = tabs.length - 1
    if (next === null) return
    e.preventDefault()
    goTo(next)
  }

  return (
    <div className="tabs" role="tablist" aria-label={label} onKeyDown={onKeyDown}>
      {tabs.map((t, i) => {
        const selected = t.id === selectedId
        // QUÉ: con selectedId inexistente la primera es la tabulable. POR QUÉ: si ninguna tuviera
        // tabIndex 0, Tab no podría entrar al grupo (aria-selected no cambia: ninguna seleccionada).
        const tabbable = selected || (i === 0 && !tabs.some((x) => x.id === selectedId))
        return (
          <button
            key={t.id}
            ref={(el) => {
              refs.current[t.id] = el
            }}
            type="button"
            role="tab"
            id={tabId(idPrefix, t.id)}
            aria-selected={selected}
            aria-controls={panelId(idPrefix)}
            // Roving tabindex: solo la activa entra en el orden de Tab.
            tabIndex={tabbable ? 0 : -1}
            onClick={() => onSelect(t.id)}
          >
            {t.label}
            {t.count !== undefined && <> · {t.count}</>}
          </button>
        )
      })}
    </div>
  )
}
