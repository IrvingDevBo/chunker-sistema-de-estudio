// Pasada independiente (modo B): bordes del modal peek (fallo de fuentes, cierres, estados vacíos).
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'
import { statsService } from '../../stats/services/statsService'
import { metricsService } from '../../metrics/services/metricsService'
import { videosService } from '../../videos/services/videosService'
import { SubjectPeekModal } from './SubjectPeekModal'

vi.mock('../../stats/services/statsService', () => ({ statsService: { get: vi.fn() } }))
vi.mock('../../metrics/services/metricsService', () => ({ metricsService: { get: vi.fn() } }))
vi.mock('../../videos/services/videosService', () => ({ videosService: { getAll: vi.fn() } }))

const materia: Subject = {
  id: 'm1', name: '[TEST] Mat', description: null, color: null, createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio', reviewsDue: 0, nextReview: null, reviewUrgency: 'opcional',
}

function abrir(subject: Subject = materia, notas: never[] | { id: string; title: string; subjectName: string; topicName: string; topicId: string; subjectId: string; daysSinceCreation: number }[] = [], onClose = vi.fn()) {
  render(
    <MemoryRouter>
      <SubjectPeekModal subject={subject} notesWithoutCards={notas as never} onClose={onClose} />
    </MemoryRouter>,
  )
  return onClose
}

beforeEach(() => {
  vi.mocked(statsService.get).mockReset()
  vi.mocked(metricsService.get).mockReset()
  vi.mocked(videosService.getAll).mockReset()
})

describe('SubjectPeekModal — bordes', () => {
  it('si las TRES fuentes fallan muestra "—" en el contexto y el modal sigue usable', async () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir()
    const ctx = screen.getByText(/🍅/)
    await waitFor(() => expect(statsService.get).toHaveBeenCalled())
    expect(ctx).toHaveTextContent('🍅 — · — · — · —')
    expect(screen.getByRole('link', { name: /Entrar a la materia/ })).toBeInTheDocument()
    expect(screen.queryByText('Por tema')).not.toBeInTheDocument()
  })

  it('si fallan solo las métricas, pomodoros y videos se muestran y bloques/minutos quedan en "—"', async () => {
    vi.mocked(statsService.get).mockResolvedValue({ bySubject: [{ subject: '[TEST] Mat', pomodoros: 4 }] } as never)
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockResolvedValue([] as never)
    abrir()
    await waitFor(() => expect(screen.getByRole('dialog')).toHaveTextContent('4 pomodoros'))
    expect(screen.getByRole('dialog')).toHaveTextContent('0 videos')
    expect(screen.getByText(/🍅/)).toHaveTextContent('4 pomodoros · — · — · 0 videos')
  })

  it('materia ausente de las estadísticas cuenta 0 pomodoros (singular/plural correctos con 1)', async () => {
    vi.mocked(statsService.get).mockResolvedValue({ bySubject: [{ subject: 'otra', pomodoros: 9 }] } as never)
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockResolvedValue([{ id: 'v' }] as never)
    abrir()
    await waitFor(() => expect(screen.getByRole('dialog')).toHaveTextContent('0 pomodoros'))
    expect(screen.getByRole('dialog')).toHaveTextContent('1 video')
    expect(screen.getByRole('dialog')).not.toHaveTextContent('1 videos')
  })

  it('sin actividad: "Todavía sin sesiones" y sin "Último tema"', () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir()
    expect(screen.getByRole('dialog')).toHaveTextContent('Todavía sin sesiones')
    expect(screen.getByRole('dialog')).not.toHaveTextContent(/Último tema|Última vez/)
  })

  it('con lastActivity pero sin lastTopicName muestra solo la fecha', () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir({ ...materia, lastActivity: '2026-10-10T10:00:00Z', lastTopicName: null })
    expect(screen.getByRole('dialog')).toHaveTextContent(/Última vez/)
    expect(screen.getByRole('dialog')).not.toHaveTextContent(/Último tema/)
  })

  it('sin repasos vencidos muestra el próximo repaso; sin ninguno no muestra línea de repaso', () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir({ ...materia, nextReview: '2026-12-25T00:00:00Z' })
    expect(screen.getByRole('dialog')).toHaveTextContent(/próximo repaso: /)
    expect(screen.getByRole('dialog')).not.toHaveTextContent('para repasar hoy')
  })

  it('sin materia con repasos ni próximo repaso, no hay línea de repaso ni "sin tarjetas" (cero notas)', () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir()
    const d = screen.getByRole('dialog')
    expect(d).not.toHaveTextContent(/repasar hoy|próximo repaso|sin tarjetas/)
  })

  it('una sola nota sin tarjetas usa el singular', () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir(materia, [{ id: 'n1', title: 'N', subjectName: 'x', topicName: 't', topicId: 't1', subjectId: 'm1', daysSinceCreation: 1 }])
    expect(screen.getByRole('dialog')).toHaveTextContent('1 nota sin tarjetas')
    expect(screen.getByRole('dialog')).not.toHaveTextContent('1 notas')
  })

  it('tema con métricas pero sin notas sin cerrar no muestra chip; el que sí tiene, lo muestra', async () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockResolvedValue({
      totalBlocks: 1, totalActualMin: 10,
      topics: [
        { topicId: 't1', name: 'Uno', blocks: 1 },
        { topicId: 't2', name: 'Dos', blocks: 0 },
      ],
    } as never)
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    abrir(materia, [{ id: 'n1', title: 'N', subjectName: 'x', topicName: 'Uno', topicId: 't1', subjectId: 'm1', daysSinceCreation: 1 }])
    const dos = (await screen.findByText(/Dos/)).closest('li')!
    expect(dos).not.toHaveTextContent('sin cerrar')
    expect(screen.getByText(/Uno/).closest('li')).toHaveTextContent('1 sin cerrar')
    expect(dos).toHaveTextContent('0 bloques')
  })

  it('un clic DENTRO del diálogo no lo cierra; "Cerrar" y el fondo sí', async () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    const user = userEvent.setup()
    const onClose = abrir()
    await user.click(screen.getByRole('dialog'))
    expect(onClose).not.toHaveBeenCalled()
    await user.click(screen.getByRole('button', { name: 'Cerrar' }))
    expect(onClose).toHaveBeenCalledTimes(1)
    await user.click(screen.getByTestId('peek-backdrop'))
    expect(onClose).toHaveBeenCalledTimes(2)
  })

  it('otras teclas no cierran; tras desmontar, Escape ya no llama a onClose', async () => {
    vi.mocked(statsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(metricsService.get).mockRejectedValue(new Error('x'))
    vi.mocked(videosService.getAll).mockRejectedValue(new Error('x'))
    const user = userEvent.setup()
    const onClose = vi.fn()
    const { unmount } = render(
      <MemoryRouter>
        <SubjectPeekModal subject={materia} notesWithoutCards={[]} onClose={onClose} />
      </MemoryRouter>,
    )
    await user.keyboard('a{Enter}{Tab}')
    expect(onClose).not.toHaveBeenCalled()
    unmount()
    await user.keyboard('{Escape}')
    expect(onClose).not.toHaveBeenCalled()
  })

  it('nunca muestra barras ni porcentajes, ni con datos completos', async () => {
    vi.mocked(statsService.get).mockResolvedValue({ bySubject: [{ subject: '[TEST] Mat', pomodoros: 3 }] } as never)
    vi.mocked(metricsService.get).mockResolvedValue({
      totalBlocks: 2, totalActualMin: 50,
      topics: [{ topicId: 't1', name: 'Uno', blocks: 2, achieved: 1, estimatedMin: 10, actualMin: 50 }],
    } as never)
    vi.mocked(videosService.getAll).mockResolvedValue([] as never)
    abrir()
    await screen.findByText(/3 pomodoros/)
    const d = screen.getByRole('dialog')
    expect(d.querySelector('progress, [role="progressbar"], meter')).toBeNull()
    expect(d).not.toHaveTextContent('%')
  })
})
