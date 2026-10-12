import axios from 'axios'

/**
 * CONCEPTO: Servicio centralizado de API con axios + INTERCEPTORES.
 * Toda la app habla con el backend a través de ESTA única instancia:
 * la URL base y los headers se configuran una sola vez (DRY).
 *
 * Un interceptor es un "middleware del cliente": una función que se ejecuta
 * antes de cada request (o después de cada response) sin que los servicios
 * que llaman a la API tengan que acordarse de nada.
 *
 * RUTA RELATIVA "/api" (decisión de alcance D-31): antes la URL estaba
 * hardcodeada a http://localhost:5225/api. Ahora es RELATIVA al origen que
 * sirve la web, para que el MISMO código funcione en los dos modos:
 *  - Desarrollo: Vite (:5173) sirve la web y su PROXY reenvía /api → :5225
 *    (ver vite.config.ts). Como el navegador pide a su propio origen, además
 *    desaparece el CORS en este modo.
 *  - Producción local (modo "siempre encendido", sub-fase 5.6): el backend
 *    sirve la web compilada, así que /api es el mismo origen y puerto.
 * `import.meta.env.VITE_API_URL` permite sobreescribirla por entorno si algún
 * día se necesita apuntar a otro host; por defecto queda relativa.
 */
export const axiosClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? '/api',
})

const TOKEN_KEY = 'chunker_token'

export const tokenStorage = {
  get: () => localStorage.getItem(TOKEN_KEY),
  set: (token: string) => localStorage.setItem(TOKEN_KEY, token),
  clear: () => localStorage.removeItem(TOKEN_KEY),
}

// Interceptor de REQUEST: adjunta el JWT automáticamente en el header
// "Authorization: Bearer <token>". Gracias a esto, ningún servicio de
// feature (subjects, notes...) necesita saber que existe la autenticación.
axiosClient.interceptors.request.use((config) => {
  const token = tokenStorage.get()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// Interceptor de RESPONSE: si el backend responde 401 (token vencido o
// inválido) se limpia la sesión y se manda al login. Es el equivalente
// cliente del middleware de excepciones del backend: manejo GLOBAL en un
// solo lugar, en vez de repetir "catch 401" en cada pantalla.
axiosClient.interceptors.response.use(
  (response) => response,
  (error) => {
    const isAuthCall = String(error.config?.url ?? '').includes('/auth/')
    if (error.response?.status === 401 && !isAuthCall) {
      tokenStorage.clear()
      localStorage.removeItem('chunker_user')
      window.location.href = '/login'
    }
    return Promise.reject(error)
  },
)

/** Extrae el mensaje de error del formato uniforme del backend ({ mensaje, errores }). */
export function getApiErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error) && error.response?.data) {
    const data = error.response.data as {
      mensaje?: string
      errores?: Record<string, string[]>
    }
    if (data.errores) {
      // Errores de validación por campo → una línea por mensaje.
      return Object.values(data.errores).flat().join(' ')
    }
    if (data.mensaje) return data.mensaje
  }
  return 'No se pudo conectar con el servidor. ¿Está corriendo el backend?'
}
