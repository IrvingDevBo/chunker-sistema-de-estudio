// Spec ui-language (change polish-header-and-vocabulary, tarea 5.1): "Registro" en vez de "bitácora".
// QUÉ cubre: los textos visibles del cierre de foco, del cierre de trabajo y del cierre pendiente.
// POR QUÉ: un concepto, un nombre. Las props/rutas/datos (`Bitacora`, `/bitacora`) no cambian.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { PomodoroSession, PomodoroState } from '../types'

vi.mock('../../actionItems/services/actionItemsService', () => ({
  actionItemsService: { getByTopic: () => Promise.resolve([]), create: vi.fn() },
}))
vi.mock('../services/pomodoroService', () => ({
  pomodoroService: { getPendiente: vi.fn(() => Promise.resolve(null)) },
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getById: () => Promise.resolve({ id: 'sub1', name: '[TEST] Materia', type: 'Trabajo' }) },
}))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([{ id: 'top1', name: '[TEST] Tema' }]) },
}))

const estado: PomodoroState = {
  sessionId: 's1', subjectId: 'sub1', subjectName: '[TEST] Materia', topicId: 'top1', topicName: '[TEST] Tema',
  focusMin: 25, notesMin: 5, offScreenMin: 5, sound: false, mode: 'Temporizador',
  phase: 'esperandoNota', phaseStartMs: Date.now(), completed: 0, notesSaved: 0, isWork: false,
}

describe('vocabulario: Registro en el cierre de sesión', () => {
  it('EsperandoNotaPhase ofrece "Guardar en el registro" y nunca dice "bitácora"', async () => {
    const { EsperandoNotaPhase } = await import('./EsperandoNotaPhase')
    const { container } = render(
      <MemoryRouter><EsperandoNotaPhase estado={estado} onCrearNota={() => {}} onGuardarBitacora={() => {}} /></MemoryRouter>,
    )
    expect(screen.getByRole('button', { name: /Guardar en el registro/ })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: /Guardar en el registro/ }))
    expect(container.textContent).not.toMatch(/bit[aá]cora/i)
  })

  it('CierrePhase pide "Registro (opcional)", dice "sin pendientes abiertos" y no usa el vocabulario viejo', async () => {
    const { CierrePhase } = await import('./CierrePhase')
    const { container } = render(<CierrePhase estado={{ ...estado, isWork: true }} onCerrar={() => {}} />)
    expect(screen.getByText(/Registro \(opcional\)/)).toBeInTheDocument()
    expect(await screen.findByText(/sin pendientes abiertos/)).toBeInTheDocument()
    expect(container.textContent).not.toMatch(/bit[aá]cora|cabos? sueltos?/i)
  })

  it('PendingClosurePhase de trabajo habla de "registro", no de "bitácora"', async () => {
    const { PendingClosurePhase } = await import('./PendingClosurePhase')
    const pendiente = { id: 's1', subjectId: 'sub1', topicId: 'top1' } as PomodoroSession
    const { container } = render(
      <MemoryRouter><PendingClosurePhase pendiente={pendiente} onResuelto={() => {}} /></MemoryRouter>,
    )
    expect(await screen.findByText(/\+ registro/)).toBeInTheDocument()
    expect(container.textContent).not.toMatch(/bit[aá]cora/i)
  })
})
