import { axiosClient } from '../../../shared/api/axiosClient'
import type { AuthResponse, LoginRequest, RegisterRequest } from '../types'

/**
 * Servicio de la feature "auth": encapsula QUÉ endpoints existen y qué
 * devuelven. Los componentes nunca llaman a axios directamente — si mañana
 * cambia una ruta del backend, se toca solo este archivo.
 */
export const authService = {
  login: async (data: LoginRequest): Promise<AuthResponse> => {
    const res = await axiosClient.post<AuthResponse>('/auth/login', data)
    return res.data
  },

  register: async (data: RegisterRequest): Promise<AuthResponse> => {
    const res = await axiosClient.post<AuthResponse>('/auth/register', data)
    return res.data
  },
}
