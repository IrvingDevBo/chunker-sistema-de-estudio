// Tests de refuerzo (pasada independiente, change ui-hub-repaso-y-mezclas):
// ReviewPage lee `?subjects=` de la URL (D4/D7: lanzar una mezcla o "Repasar
// esta materia" reusa esta pantalla). No había tests de esta página; se
// agregan los casos borde de ese parsing — valor vacío, con espacios, ids
// repetidos — sin tocar la lógica de calificación (fuera de alcance aquí).
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi, beforeEach } from 'vitest'
import type { DueCard } from '../types'

const getDueMock = vi.fn((): Promise<DueCard[]> => Promise.resolve([]))

vi.mock('../services/cardsService', () => ({
  cardsService: {
    getDue: getDueMock,
    getDeliberate: vi.fn(() => Promise.resolve([])),
    getNext: vi.fn(() => Promise.resolve(null)),
    getDueCount: vi.fn(() => Promise.resolve(0)),
  },
}))

beforeEach(() => {
  getDueMock.mockClear()
})

async function renderReviewPage(path: string) {
  const { ReviewPage } = await import('./ReviewPage')
  render(
    <MemoryRouter initialEntries={[path]}>
      <ReviewPage />
    </MemoryRouter>,
  )
}

describe('ReviewPage — parsing del filtro ?subjects= (D4/D7)', () => {
  it('sin query param, pide la cola global (subjectIds undefined)', async () => {
    await renderReviewPage('/repaso-espaciado')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(undefined)
  })

  it('con ?subjects= vacío, lo trata como sin filtro (cola global)', async () => {
    await renderReviewPage('/repaso-espaciado?subjects=')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(undefined)
  })

  it('con un solo id, filtra a esa materia', async () => {
    await renderReviewPage('/repaso-espaciado?subjects=materia-1')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(['materia-1'])
  })

  it('con varios ids separados por coma, los pasa como array', async () => {
    await renderReviewPage('/repaso-espaciado?subjects=a,b,c')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(['a', 'b', 'c'])
  })

  it('con ids repetidos, los pasa sin deduplicar (el backend/servicio decide)', async () => {
    await renderReviewPage('/repaso-espaciado?subjects=a,a,b')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(['a', 'a', 'b'])
  })

  // Caracterización del comportamiento ACTUAL (no se asume que sea el
  // "correcto"): el parseo es `raw.split(',').filter(Boolean)`, que no
  // recorta espacios. Un id con espacios alrededor llega con ellos intactos.
  // No se reporta como bug: estos query params los genera la propia UI
  // (ReviewLaunchPage/SubjectPage) sin espacios; no hay entrada de usuario libre.
  it('con espacios alrededor de un id, NO los recorta (se preserva el espacio)', async () => {
    await renderReviewPage('/repaso-espaciado?subjects=%20a%20,b')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith([' a ', 'b'])
  })
})

describe('ReviewPage — filtro ?topics= (cierre guiado de ronda)', () => {
  it('con ?topics=t1,t2 pasa los ids de tema como segundo argumento', async () => {
    await renderReviewPage('/repaso-espaciado?topics=t1,t2')
    await screen.findByText(/solo las tarjetas que aprobaste/)
    expect(getDueMock).toHaveBeenCalledWith(undefined, ['t1', 't2'])
  })
})

describe('ReviewPage — propósito de la fase (7.2)', () => {
  it('al entrar declara que solo trae tarjetas aprobadas y que el sistema elige cuáles tocan', async () => {
    await renderReviewPage('/repaso-espaciado')
    expect(await screen.findByText(/solo las tarjetas que aprobaste/i)).toBeInTheDocument()
    expect(screen.getByText(/lo decide el espaciado/i)).toBeInTheDocument()
  })
})
