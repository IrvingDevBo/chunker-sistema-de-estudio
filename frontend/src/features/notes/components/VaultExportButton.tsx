import { useState } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { formatDateTime } from '../../../shared/dates/dates'
import { notesService } from '../services/notesService'
import type { Note, VaultExportResult } from '../types'

interface Props {
  nota: Note
  /** Reemplaza la nota en la lista con su estado de exportación ya recalculado por el backend. */
  onCambio: (notaActualizada: Note) => void
}

/** Mensaje de feedback tras exportar, en lenguaje de Irving (no el valor técnico de la API). */
const MENSAJE_RESULTADO: Record<VaultExportResult, string> = {
  Escrito: 'Exportada al vault.',
  SinCambios: 'Sin cambios desde la última exportación; el vault ya la tiene.',
}

/**
 * Acción "Exportar al vault" de UNA nota (Puente al Second Brain, Fase 1).
 *
 * CONCEPTO: la UI muestra el ESTADO que calcula el backend (NuncaExportada / AlDia / ConCambios); no
 * lo deduce por su cuenta. POR QUÉ: la verdad sobre "¿el vault ya tiene la última versión?" es el
 * hash del backend. Si la UI la recalculara, podría mostrar "al día" cuando no lo está.
 *
 * Exportar NO es estudio: este componente no llama a rachas, estadísticas ni pomodoros. Solo deposita
 * el archivo y relee la lista para refrescar el estado real.
 */
export function VaultExportButton({ nota, onCambio }: Props) {
  const [exportando, setExportando] = useState(false)
  const [mensaje, setMensaje] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  // Si la lista no trajo estado (null), se trata como nunca exportada: exportar es seguro e idempotente.
  const estado = nota.vaultStatus ?? 'NuncaExportada'

  async function exportar() {
    setExportando(true)
    setError(null)
    setMensaje(null)
    try {
      const { resultado } = await notesService.exportToVault(nota.id)
      setMensaje(MENSAJE_RESULTADO[resultado])
      // La lista es la fuente del estado: volvemos a leerla para que el badge refleje el hash real.
      const lista = await notesService.getByTopic(nota.topicId)
      const refrescada = lista.find((n) => n.id === nota.id)
      if (refrescada) onCambio(refrescada)
    } catch (err) {
      // 409 (tarjetas sin aprobar) y 422 (falta la carpeta del vault) llegan con { mensaje }.
      setError(getApiErrorMessage(err))
    } finally {
      setExportando(false)
    }
  }

  return (
    <div className="vault-export">
      {estado === 'AlDia' && (
        <span className="muted">
          ✓ en el vault
          {nota.vaultExportedAt && ` (${formatDateTime(nota.vaultExportedAt)})`}
        </span>
      )}

      {estado === 'NuncaExportada' && (
        <button type="button" className="secundario pequeno" onClick={exportar} disabled={exportando}>
          Exportar al vault
        </button>
      )}

      {estado === 'ConCambios' && (
        <>
          <span className="muted">Cambios sin exportar · </span>
          <button type="button" className="secundario pequeno" onClick={exportar} disabled={exportando}>
            Reexportar
          </button>
        </>
      )}

      {mensaje && <span className="muted"> {mensaje}</span>}
      {error && <p className="error">{error}</p>}
    </div>
  )
}
