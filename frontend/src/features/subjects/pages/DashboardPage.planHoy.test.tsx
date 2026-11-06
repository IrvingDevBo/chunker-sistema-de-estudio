// quitar-fricciones-diarias (spec study-session-setup, "El plan de hoy lleva a estudiar su tema"):
// el ítem anclado a un tema ofrece "Estudiar" hacia /estudiar?subject=&topic=; el ítem sin tema no.
// El enlace existente a la Biblioteca se conserva.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'test@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))
vi.mock('../hooks/useSubjects', () => ({
  useSubjects: () => ({ subjects: [], loading: false, error: null, create: vi.fn(), remove: vi.fn() }),
}))
vi.mock('../../plans/services/plansService', () => ({
  plansService: {
    getByDate: vi.fn().mockResolvedValue({ id: 'p', date: '', items: [{ id: 'i' }] }),
    getToday: vi.fn().mockResolvedValue({
      id: 'p1',
      date: '2026-11-06',
      items: [
        { id: 'i1', text: 'Repasar rotaciones', subjectId: 's1', subjectName: '[TEST] Algoritmos', topicId: 't1', topicName: 'Árboles AVL' },
        { id: 'i2', text: 'Llamar al tutor', subjectId: null, subjectName: null, topicId: null, topicName: null },
      ],
    }),
  },
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn().mockRejectedValue(new Error('sin stats')) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: { get: vi.fn().mockRejectedValue(new Error('sin metricas')) },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getNotasSinTarjetas: vi.fn().mockRejectedValue(new Error('sin notas')), getTarjetasReportadas: vi.fn().mockResolvedValue([]) },
}))

async function renderDashboard() {
  const { DashboardPage } = await import('./DashboardPage')
  render(
    <MemoryRouter>
      <DashboardPage />
    </MemoryRouter>,
  )
}

describe('DashboardPage — plan de hoy ofrece "Estudiar"', () => {
  it('el ítem con tema ofrece "Estudiar" hacia /estudiar y conserva el enlace a la Biblioteca', async () => {
    await renderDashboard()

    const estudiar = await screen.findByRole('link', { name: /Estudiar/ })
    expect(estudiar).toHaveAttribute('href', '/estudiar?subject=s1&topic=t1')
    expect(screen.getByRole('link', { name: /Repasar rotaciones/ })).toHaveAttribute(
      'href',
      '/biblioteca?subject=s1&topic=t1',
    )
  })

  it('el ítem sin tema no ofrece "Estudiar"', async () => {
    await renderDashboard()

    await screen.findByText('Llamar al tutor')
    expect(screen.getAllByRole('link', { name: /Estudiar/ })).toHaveLength(1)
    const item = screen.getByText('Llamar al tutor').closest('li')!
    expect(item.querySelector('a')).toBeNull()
  })
})
