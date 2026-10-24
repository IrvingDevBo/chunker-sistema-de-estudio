// Spec ui-language, "Acciones deshabilitadas que dicen qué falta": en Practicar, sin ningún
// tema elegido, el botón para empezar la ronda indica qué falta en vez de mostrar "(— temas)".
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

describe('RoundsPage — botón de empezar sin temas (ui-language)', () => {
  it('queda deshabilitado y dice que falta elegir al menos un tema', async () => {
    const { RoundsPage } = await import('./RoundsPage')
    render(<MemoryRouter><RoundsPage /></MemoryRouter>)

    const boton = await screen.findByRole('button', { name: /elige al menos un tema/i })
    expect(boton).toBeDisabled()
    expect(screen.queryByText(/—/, { selector: 'button' })).toBeNull()
  })
})
