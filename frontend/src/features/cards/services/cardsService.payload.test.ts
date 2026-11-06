// Contrato del cuerpo de create/update con el backend: CreateCardDto/UpdateCardDto esperan
// Question/Answer/Metaphor (camelCase: question/answer/metaphor). Antes el frontend mandaba
// pregunta/respuesta/metafora y el backend respondía 400 ("The Answer field is required").
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { axiosClient } from '../../../shared/api/axiosClient'
import { cardsService } from './cardsService'

vi.mock('../../../shared/api/axiosClient', () => ({
  axiosClient: {
    post: vi.fn(() => Promise.resolve({ data: {} })),
    put: vi.fn(() => Promise.resolve({ data: {} })),
  },
}))

describe('cardsService — cuerpo enviado al backend', () => {
  beforeEach(() => vi.clearAllMocks())

  it('create manda question/answer/metaphor', async () => {
    await cardsService.create('n1', '¿Q?', 'A', 'M')
    expect(axiosClient.post).toHaveBeenCalledWith('/notes/n1/cards', {
      question: '¿Q?',
      answer: 'A',
      metaphor: 'M',
    })
  })

  it('create sin metáfora manda metaphor: null', async () => {
    await cardsService.create('n1', '¿Q?', 'A')
    expect(axiosClient.post).toHaveBeenCalledWith('/notes/n1/cards', {
      question: '¿Q?',
      answer: 'A',
      metaphor: null,
    })
  })

  it('update manda question/answer/metaphor', async () => {
    await cardsService.update('c1', '¿Q?', 'A', '')
    expect(axiosClient.put).toHaveBeenCalledWith('/cards/c1', {
      question: '¿Q?',
      answer: 'A',
      metaphor: null,
    })
  })
})
