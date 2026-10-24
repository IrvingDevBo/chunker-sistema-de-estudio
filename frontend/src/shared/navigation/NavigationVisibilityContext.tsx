/* eslint-disable react-refresh/only-export-components */
import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'

// Visibilidad de la barra global (polish-ui-and-ux, D1).
// QUÉ: un contexto que dice si la barra de navegación se oculta, y un hook para que una
// página lo pida. POR QUÉ: durante el pomodoro (foco, notas, sin pantalla, cierre) la
// barra sería una distracción; y no se puede ocultar "por ruta" porque el formulario de
// preparación vive en la misma ruta (/estudiar) y SÍ debe mostrarla.

interface VisibilityValue {
  hidden: boolean
  setHidden: (hidden: boolean) => void
}

// Valor por defecto inerte: una página con el hook se puede renderizar suelta (en tests)
// sin envolverla en el provider.
const NavigationVisibilityContext = createContext<VisibilityValue>({ hidden: false, setHidden: () => {} })

export function NavigationVisibilityProvider({ children }: { children: ReactNode }) {
  const [hidden, setHidden] = useState(false)
  return (
    <NavigationVisibilityContext.Provider value={{ hidden, setHidden }}>
      {children}
    </NavigationVisibilityContext.Provider>
  )
}

export function useNavigationHidden(): boolean {
  return useContext(NavigationVisibilityContext).hidden
}

/**
 * Pide ocultar la barra mientras `hidden` sea true. Al desmontarse la página (o al
 * pasar a false) la libera, para que nunca quede oculta en otra pantalla.
 */
export function useHideAppNavigation(hidden: boolean): void {
  const { setHidden } = useContext(NavigationVisibilityContext)
  useEffect(() => {
    setHidden(hidden)
    return () => setHidden(false)
  }, [hidden, setHidden])
}
