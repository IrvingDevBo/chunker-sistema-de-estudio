// Tarea 4.1 (ROJO): modal informativo (peek) de materia. Solo lectura.
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn().mockResolvedValue({ bySubject: [{ subject: '[TEST] Mat', color: null, pomodoros: 7 }] }) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: {
    get: vi.fn().mockResolvedValue({
      subjectId: 'm1', subjectName: '[TEST] Mat', type: 'Estudio', totalEstimatedMin: 0, totalActualMin: 120,
      totalBlocks: 5, totalAchieved: 0,
      topics: [
        { topicId: 't1', name: 'Tema Uno', estimatedMin: null, actualMin: 60, blocks: 3, achieved: 0 },
        { topicId: 't2', name: 'Tema Dos', estimatedMin: null, actualMin: 60, blocks: 2, achieved: 0 },
      ],
    }),
  },
}))
vi.mock('../../videos/services/videosService', () => ({
  videosService: { getAll: vi.fn().mockResolvedValue([{ id: 'v1' }, { id: 'v2' }]) },
}))

const materia: Subject = {
  id: 'm1', name: '[TEST] Mat', description: null, color: '#7c3aed', createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 3, nextReview: '2026-12-25T00:00:00Z', reviewUrgency: 'vencido',
  lastActivity: '2026-10-10T10:00:00Z', lastTopicId: 't1', lastTopicName: 'Tema Uno',
}
const notas = [
  { id: 'n1', title: 'N1', subjectName: 'x', topicName: 'Tema Uno', topicId: 't1', subjectId: 'm1', daysSinceCreation: 1 },
  { id: 'n2', title: 'N2', subjectName: 'x', topicName: 'Tema Uno', topicId: 't1', subjectId: 'm1', daysSinceCreation: 2 },
]

async function abrir(onClose = vi.fn()) {
  const { SubjectPeekModal } = await import('./SubjectPeekModal')
  render(
    <MemoryRouter>
      <SubjectPeekModal subject={materia} notesWithoutCards={notas} onClose={onClose} />
    </MemoryRouter>,
  )
  return onClose
}

describe('SubjectPeekModal', () => {
  it('resalta lo de retomar: repasos vencidos, notas sin tarjeta, última vez y último tema', async () => {
    await abrir()
    const dialog = screen.getByRole('dialog')
    expect(dialog).toHaveTextContent('[TEST] Mat')
    expect(dialog).toHaveTextContent('3 para repasar hoy')
    expect(dialog).toHaveTextContent('2 notas sin tarjetas')
    expect(dialog).toHaveTextContent(/Último tema: Tema Uno/)
    expect(dialog).toHaveTextContent(/Última vez/)
  })

  it('muestra desglose por tema como conteo y contexto calmo (pomodoros, bloques, videos)', async () => {
    await abrir()
    expect(await screen.findByText(/7 pomodoros/)).toBeInTheDocument()
    await waitFor(() => expect(screen.getByRole('dialog')).toHaveTextContent('5 bloques'))
    expect(screen.getByRole('dialog')).toHaveTextContent('2 videos')
    expect(screen.getByRole('dialog')).toHaveTextContent('Tema Dos')
    expect(screen.getByRole('dialog')).toHaveTextContent('2 sin cerrar')
  })

  it('no tiene accesos accionables ni barras/porcentajes; una única puerta "Entrar a la materia"', async () => {
    await abrir()
    await screen.findByText(/7 pomodoros/)
    const dialog = screen.getByRole('dialog')
    expect(dialog).not.toHaveTextContent(/repasar\b(?! hoy)|rondas|bancos|biblioteca|métricas|eliminar/i)
    expect(dialog.querySelector('progress, [role="progressbar"]')).toBeNull()
    expect(dialog).not.toHaveTextContent('%')
    const puerta = screen.getByRole('link', { name: /Entrar a la materia/ })
    expect(puerta).toHaveAttribute('href', '/materia/m1')
    expect(screen.getAllByRole('link')).toHaveLength(1)
  })

  it('cierra con Escape y con clic en el fondo', async () => {
    const onClose = await abrir()
    const user = userEvent.setup()
    await user.keyboard('{Escape}')
    expect(onClose).toHaveBeenCalledTimes(1)
    await user.click(screen.getByTestId('peek-backdrop'))
    expect(onClose).toHaveBeenCalledTimes(2)
  })
})
