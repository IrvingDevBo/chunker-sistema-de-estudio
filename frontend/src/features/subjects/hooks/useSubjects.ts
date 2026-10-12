import { useCallback, useEffect, useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../services/subjectsService'
import type { CreateSubject, Subject } from '../types'

/**
 * CONCEPTO: Custom hook de datos.
 * Encapsula TODA la lógica de estado de la lista de materias (carga, error,
 * alta, baja) para que la página sea puro render. Es la pieza reutilizable:
 * cualquier componente que necesite materias hace useSubjects() y listo.
 */
export function useSubjects() {
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const reload = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      setSubjects(await subjectsService.getAll())
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setLoading(false)
    }
  }, [])

  // CONCEPTO: useEffect con array de dependencias.
  // Se ejecuta tras el primer render (montaje) y cada vez que cambie una
  // dependencia. "reload" es estable gracias a useCallback, así que en la
  // práctica corre una sola vez al montar: la carga inicial.
  useEffect(() => {
    void reload()
  }, [reload])

  const create = useCallback(async (data: CreateSubject) => {
    const nuevo = await subjectsService.create(data)
    // Actualización local optimista simple: se agrega el creado y se reordena
    // igual que el backend (por nombre) sin otro round-trip.
    setSubjects((prev) =>
      [...prev, nuevo].sort((a, b) => a.nombre.localeCompare(b.nombre)),
    )
  }, [])

  const remove = useCallback(async (id: string) => {
    await subjectsService.remove(id)
    setSubjects((prev) => prev.filter((s) => s.id !== id))
  }, [])

  return { subjects, loading, error, reload, create, remove }
}
