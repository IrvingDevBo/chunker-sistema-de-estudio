/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useMemo, useState, type ReactNode } from 'react'
import { tokenStorage } from '../../../shared/api/axiosClient'
import { authService } from '../services/authService'
import type { LoginRequest, RegisterRequest, SessionUser } from '../types'

/**
 * CONCEPTO: Context API de React para el estado de SESIÓN.
 *
 * Decisión de manejo de estado (justificada, como piden las especificaciones):
 * se eligió Context API y NO Zustand/Redux porque en esta fase el único
 * estado realmente GLOBAL es la sesión (usuario + token), que cambia poco
 * (login/logout). El resto del estado es local de cada pantalla. Regla
 * práctica: la herramienta más simple que cumpla el requisito. Si en fases
 * futuras aparece estado global de alta frecuencia (el timer Pomodoro
 * corriendo mientras navegas), se reevaluará Zustand y quedará registrado.
 */

const USER_KEY = 'chunker_user'

interface AuthContextValue {
  user: SessionUser | null
  isAuthenticated: boolean
  login: (data: LoginRequest) => Promise<void>
  register: (data: RegisterRequest) => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

function readStoredUser(): SessionUser | null {
  // La sesión sobrevive a un F5 porque token y usuario se guardan en
  // localStorage; al montar la app se restauran desde ahí.
  const raw = localStorage.getItem(USER_KEY)
  if (!raw || !tokenStorage.get()) return null
  try {
    return JSON.parse(raw) as SessionUser
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  // Lazy initializer de useState: readStoredUser se ejecuta UNA vez al
  // montar, no en cada render.
  const [user, setUser] = useState<SessionUser | null>(readStoredUser)

  const applySession = useCallback((token: string, sessionUser: SessionUser) => {
    tokenStorage.set(token)
    localStorage.setItem(USER_KEY, JSON.stringify(sessionUser))
    setUser(sessionUser)
  }, [])

  const login = useCallback(
    async (data: LoginRequest) => {
      const res = await authService.login(data)
      applySession(res.token, { userId: res.userId, email: res.email, nombre: res.nombre })
    },
    [applySession],
  )

  const register = useCallback(
    async (data: RegisterRequest) => {
      const res = await authService.register(data)
      applySession(res.token, { userId: res.userId, email: res.email, nombre: res.nombre })
    },
    [applySession],
  )

  const logout = useCallback(() => {
    tokenStorage.clear()
    localStorage.removeItem(USER_KEY)
    setUser(null)
  }, [])

  // useMemo: el objeto del contexto solo se recrea si cambia la sesión;
  // evita re-renders innecesarios de todos los consumidores.
  const value = useMemo<AuthContextValue>(
    () => ({ user, isAuthenticated: user !== null, login, register, logout }),
    [user, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
