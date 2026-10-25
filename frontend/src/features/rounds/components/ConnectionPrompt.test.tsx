// Tarea 8.4 (spec connection-questions): "Crear preguntas de conexión con IA" copia el prompt según la
// selección (conexión con temas, búsqueda profunda sin ellos) y monta CardUpdateImport con contexto conexión.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ConnectionPrompt } from './ConnectionPrompt'

const connectionPrompt = vi.fn()
const copiar = vi.fn((_t: string) => Promise.resolve(true))

vi.mock('../../../shared/utils/clipboard', () => ({ copiarAlPortapapeles: (t: string) => copiar(t) }))
vi.mock('../../import/services/tutorReviewService', () => ({ tutorReviewService: { connectionPrompt: (...a: unknown[]) => connectionPrompt(...a) } }))
vi.mock('../../import/components/CardUpdateImport', () => ({ CardUpdateImport: (p: { context: unknown }) => <div data-testid="importador" data-context={JSON.stringify(p.context)} /> }))

beforeEach(() => {
  connectionPrompt.mockReset()
  connectionPrompt.mockResolvedValue({ prompt: 'PROMPT CONEXION' })
  copiar.mockClear()
})

describe('ConnectionPrompt (8.4)', () => {
  it('con temas elegidos copia el prompt de conexión de esos temas', async () => {
    const user = userEvent.setup()
    render(<ConnectionPrompt subjectId="s1" topicIds={['t1', 't2']} />)

    await user.click(screen.getByRole('button', { name: /Crear preguntas de conexión con IA/ }))

    expect(connectionPrompt).toHaveBeenCalledWith('s1', ['t1', 't2'])
    expect(copiar).toHaveBeenCalledWith('PROMPT CONEXION')
    expect(JSON.parse(screen.getByTestId('importador').getAttribute('data-context')!))
      .toEqual({ kind: 'connection', subjectId: 's1', deep: false })
  })

  it('sin temas hace búsqueda profunda (topicIds null, deep)', async () => {
    const user = userEvent.setup()
    render(<ConnectionPrompt subjectId="s1" topicIds={[]} />)

    await user.click(screen.getByRole('button', { name: /Crear preguntas de conexión con IA/ }))

    expect(connectionPrompt).toHaveBeenCalledWith('s1', null)
    expect(JSON.parse(screen.getByTestId('importador').getAttribute('data-context')!))
      .toEqual({ kind: 'connection', subjectId: 's1', deep: true })
  })
})
