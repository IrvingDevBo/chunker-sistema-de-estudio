// Caracterización de ImportIntoSubject (pulidos-grupo-2-subjects, renombres 3.1).
// Nace en VERDE: fija el comportamiento existente de los bordes del panel de importar.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ImportIntoSubject } from './ImportIntoSubject'

const importCourseMock = vi.fn()
vi.mock('../../import/services/importService', () => ({
  importService: { importCourse: (...args: unknown[]) => importCourseMock(...args) },
}))

const ACCEPTED = {
  subjectName: '[TEST] Álgebra', subjectReused: true, topicsCreated: 1,
  notesCreated: 1, cardsCreated: 1, rejectionReason: null, accepted: true,
}
const REJECTED = {
  subjectName: '', subjectReused: false, topicsCreated: 0, notesCreated: 0,
  cardsCreated: 0, rejectionReason: 'Formato inválido.', accepted: false,
}

beforeEach(() => {
  importCourseMock.mockReset()
})

async function openPanel() {
  const user = userEvent.setup()
  render(<ImportIntoSubject subjectId="materia-1" />)
  await user.click(screen.getByRole('button', { name: /Importar notas y tarjetas/ }))
  return user
}

describe('ImportIntoSubject — bordes (caracterización)', () => {
  it('[TEST] sin contenido ni archivo muestra el aviso y no llama al servicio', async () => {
    const user = await openPanel()
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(screen.getByText('Pega el contenido o elige un archivo .md.')).toBeInTheDocument()
    expect(importCourseMock).not.toHaveBeenCalled()
  })

  it('[TEST] solo espacios cuenta como sin contenido', async () => {
    const user = await openPanel()
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('   \n  ')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(screen.getByText('Pega el contenido o elige un archivo .md.')).toBeInTheDocument()
    expect(importCourseMock).not.toHaveBeenCalled()
  })

  it('[TEST] error de red muestra el mensaje genérico, no muestra resumen y no avisa onImported', async () => {
    const onImported = vi.fn()
    importCourseMock.mockRejectedValueOnce(new Error('network error'))
    render(<ImportIntoSubject subjectId="materia-1" onImported={onImported} />)
    const user = userEvent.setup()
    await user.click(screen.getByRole('button', { name: /Importar notas y tarjetas/ }))
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('contenido')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByText(/no se pudo conectar con el servidor/i)).toBeInTheDocument()
    expect(screen.queryByText(/No se creó nada/)).not.toBeInTheDocument()
    expect(onImported).not.toHaveBeenCalled()
  })

  it('[TEST] importación rechazada (accepted: false) no dispara onImported', async () => {
    const onImported = vi.fn()
    importCourseMock.mockResolvedValueOnce(REJECTED)
    render(<ImportIntoSubject subjectId="materia-1" onImported={onImported} />)
    const user = userEvent.setup()
    await user.click(screen.getByRole('button', { name: /Importar notas y tarjetas/ }))
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('basura')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByText('Formato inválido.')).toBeInTheDocument()
    expect(onImported).not.toHaveBeenCalled()
  })

  it('[TEST] importación aceptada dispara onImported una vez', async () => {
    const onImported = vi.fn()
    importCourseMock.mockResolvedValueOnce(ACCEPTED)
    render(<ImportIntoSubject subjectId="materia-1" onImported={onImported} />)
    const user = userEvent.setup()
    await user.click(screen.getByRole('button', { name: /Importar notas y tarjetas/ }))
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('contenido')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(await screen.findByText(/1 tema\(s\)/)).toBeInTheDocument()
    expect(onImported).toHaveBeenCalledTimes(1)
  })

  it('[TEST] mientras importa el botón dice "Importando…" y queda deshabilitado', async () => {
    importCourseMock.mockReturnValueOnce(new Promise(() => undefined))
    const user = await openPanel()
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('contenido')
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    const actionButton = await screen.findByRole('button', { name: 'Importando…' })
    expect(actionButton).toBeDisabled()
  })

  it('[TEST] con archivo adjunto el textarea se deshabilita, se importa el CONTENIDO del archivo y "quitar" lo libera', async () => {
    importCourseMock.mockResolvedValueOnce(ACCEPTED)
    const user = await openPanel()
    const textarea = screen.getByLabelText(/Pega el contenido/)
    await user.click(textarea)
    await user.paste('texto ignorado')

    const file = new File(['## Tema: archivo\n'], 'notas.md', { type: 'text/markdown' })
    await user.upload(document.querySelector<HTMLInputElement>('input[type="file"]')!, file)

    expect(await screen.findByText(/Archivo listo: notas\.md/)).toBeInTheDocument()
    expect(screen.getByLabelText(/Pega el contenido/)).toBeDisabled()

    await user.click(screen.getByRole('button', { name: 'quitar' }))
    expect(screen.queryByText(/Archivo listo/)).not.toBeInTheDocument()
    expect(screen.getByLabelText(/Pega el contenido/)).toBeEnabled()
  })

  it('[TEST] el archivo adjunto tiene prioridad sobre el texto pegado al importar', async () => {
    importCourseMock.mockResolvedValueOnce(ACCEPTED)
    const user = await openPanel()
    await user.click(screen.getByLabelText(/Pega el contenido/))
    await user.paste('texto ignorado')
    await user.upload(
      document.querySelector<HTMLInputElement>('input[type="file"]')!,
      new File(['## Tema: archivo\n'], 'notas.md', { type: 'text/markdown' }),
    )
    await user.click(screen.getByRole('button', { name: 'Importar' }))

    expect(importCourseMock).toHaveBeenCalledWith('## Tema: archivo\n', 'materia-1')
  })
})
