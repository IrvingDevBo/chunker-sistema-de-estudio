// 6.2 + 7.1 (change separar-practica-y-repaso-espaciado): la fase de práctica se
// identifica como "Practicar y mejorar tarjetas" y, al entrar, declara su propósito
// (responder/mejorar tarjetas y que NO mueve el calendario del repaso).
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/roundsService', () => ({
  roundsService: {
    list: vi.fn(() => Promise.resolve([])),
    getOpen: vi.fn(() => Promise.resolve(null)),
  },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getHardStart: vi.fn(() => Promise.resolve([])) },
}))
vi.mock('../../notes/hooks/useSpeechToText', () => ({
  useSpeechToText: () => ({ soportado: false, escuchando: false, interim: '', error: null, iniciar: vi.fn(), detener: vi.fn() }),
}))

async function render_() {
  const { RoundsPage } = await import('./RoundsPage')
  render(<MemoryRouter><RoundsPage /></MemoryRouter>)
}

describe('RoundsPage — fase de práctica', () => {
  it('declara su propósito al entrar (la etiqueta de sección la da la barra global)', async () => {
    await render_()
    expect(await screen.findByText(/respondes y mejoras/)).toBeInTheDocument()
  })

  it('al entrar declara que practicar NO mueve el calendario del repaso', async () => {
    await render_()
    expect(await screen.findByText(/no mueve el calendario del repaso/i)).toBeInTheDocument()
  })
})
