/**
 * CONCEPTO: Tipos TypeScript espejo de los DTOs del backend.
 * Estas interfaces replican el CONTRATO de la API (AuthResponseDto, etc.).
 * TypeScript no valida en runtime, pero en tiempo de desarrollo impide,
 * por ejemplo, leer `user.name` cuando el backend manda `nombre`.
 */
export interface AuthResponse {
  token: string
  userId: string
  email: string
  nombre: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  password: string
  nombre: string
}

/** Lo que la UI necesita recordar del usuario logueado (sin el token). */
export interface SessionUser {
  userId: string
  email: string
  nombre: string
}
