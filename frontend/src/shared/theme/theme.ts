// Lógica pura del tema claro/oscuro.
// QUÉ: decide el tema inicial (preferencia guardada > preferencia del sistema).
// POR QUÉ: función pura y sin DOM = testeable; y es la MISMA regla que replica el
// script anti-flash de index.html (si cambia una, cambiar la otra).

export type Theme = 'light' | 'dark'

/** Clave de localStorage. Debe coincidir con la del script inline de index.html. */
export const THEME_STORAGE_KEY = 'chunker-theme'

function isTheme(value: string | null): value is Theme {
  return value === 'light' || value === 'dark'
}

/** Elección explícita guardada gana; sin ella (o inválida) manda el sistema operativo. */
export function resolveInitialTheme(stored: string | null, systemPrefersLight: boolean): Theme {
  if (isTheme(stored)) return stored
  return systemPrefersLight ? 'light' : 'dark'
}
