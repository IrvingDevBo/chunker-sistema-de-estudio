// Change flujos-diarios-completos, tarea 6.7 (spec study-phases, "No me acuerdo" en la práctica): mientras una
// tarjeta espera respuesta se ofrece "No me acuerdo". Pulsarlo, con el campo vacío, muestra la respuesta oficial y
// marca la tarjeta como fallada en UN solo paso. Junto a la opción se lee un microtexto.
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { RoundDetail } from '../types'

const saveAnswer = vi.fn((..._a: unknown[]) => Promise.resolve())

const ronda: RoundDetail = {
  id: 'r1', date: '2026-01-01', mode: 'Turbo', createdAt: '2026-01-01', closedAt: null, topics: ['Tema'],
  items: [{
    answerId: 'a1', order: 1, cardId: 'c1', question: 'Pregunta 1', answer: 'Respuesta oficial 1', topicName: 'Tema',
    subjectName: 'Materia', subjectColor: null, myAnswer: null, result: null, metaphor: null,
    questionFlagged: false, metaphorFlagged: false, remark: null, marker: null,
  }],
}

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(ronda)),
    saveAnswer: (...a: unknown[]) => saveAnswer(...a),
  },
}))
vi.mock('../../study/services/studyService', () => ({ studyService: { getHardStart: vi.fn(() => Promise.resolve([])) } }))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function abrirPregunta() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
  await userEvent.click(await screen.findByRole('button', { name: /Retomar ronda/ }))
  await screen.findByText('Pregunta 1')
}

beforeEach(() => saveAnswer.mockClear())

describe('RoundsPage — "No me acuerdo" (spec study-phases)', () => {
  it('ofrece "No me acuerdo" con su microtexto mientras la tarjeta espera respuesta', async () => {
    await abrirPregunta()

    expect(screen.getByRole('button', { name: 'No me acuerdo' })).toBeInTheDocument()
    expect(screen.getByText('¿No te acuerdas? Está bien: intentar y fallar también ayuda a fijar.')).toBeInTheDocument()
  })

  it('con el campo vacío muestra la respuesta oficial y marca "Falle" en un solo guardado', async () => {
    await abrirPregunta()

    await userEvent.click(screen.getByRole('button', { name: 'No me acuerdo' }))

    expect(await screen.findByText('Respuesta oficial 1')).toBeInTheDocument()
    expect(saveAnswer).toHaveBeenCalledTimes(1)
    expect(saveAnswer.mock.calls[0][1]).toMatchObject({ cardId: 'c1', result: 'Falle' })
    // El servidor exige texto en la respuesta: se guarda un marcador, nunca vacío.
    expect((saveAnswer.mock.calls[0][1] as { myAnswer: string }).myAnswer.trim()).not.toBe('')
  })

  it('si ya escribiste algo, lo conserva como tu respuesta', async () => {
    await abrirPregunta()
    await userEvent.type(screen.getByPlaceholderText(/Escribe lo que recuerdes/), 'algo parecido')

    await userEvent.click(screen.getByRole('button', { name: 'No me acuerdo' }))

    await screen.findByText('Respuesta oficial 1')
    expect(saveAnswer.mock.calls[0][1]).toMatchObject({ myAnswer: 'algo parecido', result: 'Falle' })
  })

  it('no se ofrece una vez revelada la respuesta', async () => {
    await abrirPregunta()
    await userEvent.click(screen.getByRole('button', { name: 'No me acuerdo' }))
    await screen.findByText('Respuesta oficial 1')

    expect(screen.queryByRole('button', { name: 'No me acuerdo' })).toBeNull()
  })
})
