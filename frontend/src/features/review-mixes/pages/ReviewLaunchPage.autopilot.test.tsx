// Spec subject-study-ui (change polish-header-and-vocabulary, tarea 6.2): aviso contra el piloto automático.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../services/reviewMixesService', () => ({
  reviewMixesService: { getAll: vi.fn(() => Promise.resolve([])), create: vi.fn(), remove: vi.fn() },
}))
vi.mock('../../subjects/services/subjectsService', () => ({
  subjectsService: { getAll: vi.fn(() => Promise.resolve([])) },
}))

describe('ReviewLaunchPage: aviso de piloto automático', () => {
  it('muestra el aviso junto a "Repasar todo"', async () => {
    const { ReviewLaunchPage } = await import('./ReviewLaunchPage')
    render(<MemoryRouter><ReviewLaunchPage /></MemoryRouter>)
    const aviso = await screen.findByText(/piloto automático/i)
    const link = screen.getByRole('link', { name: /Repasar todo/ })
    expect(aviso.closest('section')).toBe(link.closest('section'))
    expect(aviso.textContent).toMatch(/recordar/i)
  })
})
