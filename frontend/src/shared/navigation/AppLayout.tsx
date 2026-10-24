import { Outlet } from 'react-router-dom'
import { AppNavigation } from './AppNavigation'
import { NavigationVisibilityProvider, useNavigationHidden } from './NavigationVisibilityContext'

// Layout de las páginas autenticadas (polish-ui-and-ux, D1).
// QUÉ: ruta de layout que dibuja la barra común y, debajo, la página hija (<Outlet />).
// POR QUÉ: antes cada página dibujaba su propia cabecera (16 copias); una sola barra
// da navegación consistente y deja a las páginas solo su contenido.
function LayoutBody() {
  const hidden = useNavigationHidden()
  return (
    <div className="app-layout">
      {!hidden && <AppNavigation />}
      <Outlet />
    </div>
  )
}

export function AppLayout() {
  return (
    <NavigationVisibilityProvider>
      <LayoutBody />
    </NavigationVisibilityProvider>
  )
}
