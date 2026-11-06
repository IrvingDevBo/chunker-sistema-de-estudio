// Change flujos-diarios-completos, tarea 6.5 (spec practice-card-selection, D4/D5): vista por tema con el mapa de
// tarjetas: grupos ordenados de más a menos falladas con su conteo, "La recuerdas" plegado pero elegible, marca y
// etiqueta por fila, leyenda, consejo y "¿Qué significan?". Ninguna fila muestra la respuesta.
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

const getPracticeStateByTopic = vi.fn()

vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: () => Promise.resolve([{ id: 's1', name: 'Materia', type: 'Estudio', color: null }]) },
}))
vi.mock('../../notes/services/notesService', () => ({ notesService: { getBySubject: () => Promise.resolve([]) } }))
vi.mock('../../topics/services/topicsService', () => ({
  topicsService: { getBySubject: () => Promise.resolve([{ id: 't1', subjectId: 's1', name: 'Chunking' }]) },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: {
    getPracticeState: vi.fn(() => Promise.resolve([])),
    getPracticeStateByTopic: (id: string) => getPracticeStateByTopic(id),
  },
}))

const fila = (id: string, level: string, extra: Record<string, unknown> = {}) => ({
  cardId: id, question: `Pregunta ${id}`, approved: false, failsSinceEdit: 0, reviewRequested: false, reported: false,
  level, hitsSinceEdit: 0, distinctHitDays: 0, lastHitAt: null, nextReview: null, answer: 'RESPUESTA-SECRETA', ...extra,
})

beforeEach(() => {
  // Desordenadas a propósito: el orden de los grupos NO es el de llegada.
  getPracticeStateByTopic.mockResolvedValue([
    fila('rec', 'Remembered'),
    fila('prog', 'InProgress'),
    fila('sin', 'Unpracticed'),
    fila('due', 'Due', { approved: true }),
    fila('f1a', 'Failed1', { failsSinceEdit: 1 }),
    fila('f1b', 'Failed1', { failsSinceEdit: 1 }),
    fila('f2', 'Failed2', { failsSinceEdit: 2 }),
    fila('f3', 'Failed3', { failsSinceEdit: 3 }),
  ])
})

async function abrirVistaPorTema(onConfirm = vi.fn()) {
  const { CardPicker } = await import('./CardPicker')
  render(<MemoryRouter><CardPicker onConfirm={onConfirm} /></MemoryRouter>)
  const user = userEvent.setup()
  await user.selectOptions(await screen.findByLabelText('Materia'), 's1')
  await user.selectOptions(await screen.findByLabelText('Tema'), 't1')
  await screen.findByText('Pregunta f3')
  return user
}

describe('CardPicker — mapa de tarjetas por tema', () => {
  it('los grupos aparecen de más a menos falladas, cada uno con su conteo', async () => {
    await abrirVistaPorTema()
    const grupos = screen.getAllByRole('heading', { level: 3 }).map((h) => h.textContent)
    expect(grupos).toEqual([
      'Fallada 3+ (1)', 'Fallada 2 (1)', 'Fallada 1 (2)', 'Toca repasar (1)', 'Sin practicar (1)', 'En camino (1)',
    ].concat([]))
  })

  it('"La recuerdas" empieza plegado y, al desplegarlo, sus tarjetas se pueden marcar', async () => {
    const onConfirm = vi.fn()
    const user = await abrirVistaPorTema(onConfirm)

    const resumen = screen.getByText('La recuerdas (1)')
    expect(screen.getByLabelText(/Pregunta rec/)).not.toBeVisible()
    await user.click(resumen)
    await user.click(screen.getByLabelText(/Pregunta rec/))
    await user.click(screen.getByRole('button', { name: /Empezar \(1 tarjeta\)/ }))

    expect(onConfirm).toHaveBeenCalledWith(['rec'])
  })

  it('cada fila muestra su marca y su etiqueta, y la marca explica su nivel al pasar el puntero', async () => {
    await abrirVistaPorTema()
    const f3 = screen.getByText('Pregunta f3').closest('li') as HTMLElement
    const marca = within(f3).getByText('!!!')
    expect(marca).toHaveAttribute('title', 'Fallaste 3 o más veces desde que la editaste. Puede estar mal formulada.')
    expect(within(f3).getByText('Fallada 3+')).toBeInTheDocument()

    const due = screen.getByText('Pregunta due').closest('li') as HTMLElement
    expect(within(due).getByText('~')).toHaveAttribute('title', 'Aprobada y le toca repasar hoy: el repaso espaciado te la pide.')
    expect(within(due).getByText('Toca repasar')).toBeInTheDocument()
  })

  it('muestra la leyenda y el consejo, y "¿Qué significan?" enlaza a Metodología', async () => {
    const user = await abrirVistaPorTema()
    expect(screen.getByText('Practicar es intentar recordar antes de ver. Empieza por las que fallas: releer lo que ya sabes se siente bien, pero no fija.')).toBeInTheDocument()
    const leyenda = screen.getByLabelText('Leyenda de niveles')
    for (const m of ['!!!', '!!', '!', '~', '?', '.', '+']) expect(within(leyenda).getAllByText(m).length).toBeGreaterThan(0)

    await user.click(screen.getByText('¿Qué significan?'))
    expect(screen.getByText(/Los niveles describen lo que pasó, no prometen lo que recordarás/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Ver en Metodología' })).toHaveAttribute('href', '/metodologia#estados-tarjeta')
  })

  it('ninguna fila muestra la respuesta de la tarjeta', async () => {
    await abrirVistaPorTema()
    expect(document.body.textContent).not.toContain('RESPUESTA-SECRETA')
  })
})
