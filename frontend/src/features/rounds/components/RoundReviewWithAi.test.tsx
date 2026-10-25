// Tarea 6.5 (spec ai-tutor-review): al cerrar la práctica, la selección empieza con las falladas y las
// marcadas, se puede editar, copia el prompt de selección y monta CardUpdateImport (contexto selección).
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { RoundReviewWithAi } from './RoundReviewWithAi'
import type { RoundItem } from '../types'

const forSelection = vi.fn()
const copiar = vi.fn((_t: string) => Promise.resolve(true))
const repeat = vi.fn()

vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))
vi.mock('../../import/services/tutorReviewService', () => ({ tutorReviewService: { forSelection: (...a: unknown[]) => forSelection(...a) } }))
vi.mock('../services/roundsService', () => ({ roundsService: { repeat: (...a: unknown[]) => repeat(...a) } }))
// El importador falso expone un botón que dispara onApplied, para simular un import exitoso.
vi.mock('../../import/components/CardUpdateImport', () => ({
  CardUpdateImport: (p: { context: unknown; onApplied?: () => void }) => (
    <div data-testid="importador" data-context={JSON.stringify(p.context)}>
      <button onClick={() => p.onApplied?.()}>fake-import</button>
    </div>
  ),
}))

function item(partial: Partial<RoundItem> & { cardId: string; question: string }): RoundItem {
  return {
    answerId: partial.cardId + '-a', order: 0, cardId: partial.cardId, question: partial.question,
    answer: 'R', topicName: 'T', subjectName: 'S', subjectColor: null, myAnswer: null,
    result: null, metaphor: null, questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
    ...partial,
  }
}

beforeEach(() => {
  forSelection.mockReset()
  forSelection.mockResolvedValue({ prompt: 'PROMPT' })
  copiar.mockClear()
})

describe('RoundReviewWithAi (6.5)', () => {
  const items: RoundItem[] = [
    item({ cardId: 'c1', question: 'Fallada', result: 'Falle' }),
    item({ cardId: 'c2', question: 'Marcada', questionFlagged: true }),
    item({ cardId: 'c3', question: 'Normal', result: 'Saque' }),
  ]

  it('la selección empieza con las falladas y las marcadas', () => {
    render(<RoundReviewWithAi roundId="r1" items={items} />)
    const checks = screen.getAllByRole('checkbox') as HTMLInputElement[]
    expect(checks[0].checked).toBe(true)  // fallada
    expect(checks[1].checked).toBe(true)  // marcada
    expect(checks[2].checked).toBe(false) // normal
  })

  it('se puede editar la selección y copia solo lo elegido', async () => {
    const user = userEvent.setup()
    render(<RoundReviewWithAi roundId="r1" items={items} />)
    const checks = screen.getAllByRole('checkbox') as HTMLInputElement[]

    await user.click(checks[2]) // sumo la normal
    await user.click(checks[0]) // quito la fallada
    await user.click(screen.getByRole('button', { name: /Copiar para Revisar con IA/ }))

    expect(forSelection).toHaveBeenCalledTimes(1)
    const enviados = forSelection.mock.calls[0][0] as string[]
    expect(enviados.sort()).toEqual(['c2', 'c3'])
    expect(copiar).toHaveBeenCalledWith('PROMPT')
  })

  it('monta el importador con contexto de selección', () => {
    render(<RoundReviewWithAi roundId="r1" items={items} />)
    const imp = screen.getByTestId('importador')
    expect(JSON.parse(imp.getAttribute('data-context')!)).toEqual({ kind: 'selection' })
  })

  it('tras importar ofrece "Practicar de nuevo" con aviso que no bloquea (7.5)', async () => {
    repeat.mockResolvedValue({ id: 'r2', items: [] })
    const onPracticarDeNuevo = vi.fn()
    const user = userEvent.setup()
    render(<RoundReviewWithAi roundId="r1" items={items} onPracticarDeNuevo={onPracticarDeNuevo} />)

    // Antes de importar no está.
    expect(screen.queryByRole('button', { name: 'Practicar de nuevo' })).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'fake-import' }))

    expect(await screen.findByText(/mejor tras un descanso o mañana/i)).toBeInTheDocument()
    const boton = screen.getByRole('button', { name: 'Practicar de nuevo' })
    expect(boton).toBeEnabled() // el aviso no bloquea
    await user.click(boton)

    expect(repeat).toHaveBeenCalledWith('r1')
    expect(onPracticarDeNuevo).toHaveBeenCalled()
  })
})
