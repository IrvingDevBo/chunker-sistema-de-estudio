import { useContext } from 'react'
import { AuthContext } from '../context/AuthContext'

/**
 * CONCEPTO: Custom hook.
 * Envuelve useContext con dos ventajas: (1) los componentes escriben
 * `useAuth()` sin importar el Context ni saber que existe, y (2) si alguien
 * lo usa fuera del <AuthProvider>, falla temprano con un mensaje claro en
 * vez de un críptico "cannot read property of null".
 */
export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) {
    throw new Error('useAuth debe usarse dentro de <AuthProvider>')
  }
  return ctx
}
