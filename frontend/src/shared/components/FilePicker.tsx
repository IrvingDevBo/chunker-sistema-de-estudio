// Selector de archivos con el estilo de la app (unify-design-system-across-app, D3; spec
// visual-theme "El selector de archivos usa un control propio").
//
// QUÉ: oculta el <input type="file"> nativo y muestra un botón secundario + el nombre del archivo
// (o "N archivos"). Entrega {name, content}[] ya leídos, para que quien lo usa no toque el File.
// POR QUÉ: el "Elegir archivos / Ningún archivo seleccionado" del navegador salía gris y plano,
// sin relación con el resto de la app. El input sigue siendo el nativo: abre el selector del
// sistema y admite varios archivos igual que antes.
import { useRef, useState, type ChangeEvent } from 'react'
import { AttachIcon } from '../icons'

type Props = {
  accept?: string
  multiple?: boolean
  onFiles: (files: { name: string; content: string }[]) => void
  idleLabel?: string
}

const SIN_ARCHIVO = 'Ningún archivo seleccionado'

export function FilePicker({ accept, multiple, onFiles, idleLabel }: Props) {
  const ref = useRef<HTMLInputElement>(null)
  const [nombre, setNombre] = useState(SIN_ARCHIVO)

  async function leer(e: ChangeEvent<HTMLInputElement>) {
    const files = Array.from(e.target.files ?? [])
    setNombre(files.length === 0 ? SIN_ARCHIVO : files.length === 1 ? files[0].name : `${files.length} archivos`)
    onFiles(await Promise.all(files.map(async (f) => ({ name: f.name, content: await f.text() }))))
  }

  return (
    <span className="file-picker">
      <input ref={ref} type="file" accept={accept} multiple={multiple} onChange={leer} hidden />
      <button type="button" className="secundario" onClick={() => ref.current?.click()}>
        <AttachIcon className="icon" aria-hidden="true" />{' '}
        {idleLabel ?? (multiple ? 'Elegir archivos…' : 'Elegir archivo…')}
      </button>
      <span className="file-picker-nombre muted">{nombre}</span>
    </span>
  )
}
