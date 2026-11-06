// Change flujos-diarios-completos, tarea 10.7 (spec app-navigation, "Los recordatorios llevan a su destino", D16): al
// pulsar el recordatorio (notificación del sistema o banner) se llega a su destino: sesión diaria → estudiar con el
// primer tema del plan de hoy (o sin elegir si no hay plan); repaso nocturno → repaso.
import { act, render, screen } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

let recordatorios: unknown[] = []
let plan: unknown = null

vi.mock('../services/remindersService', () => ({ remindersService: { getAll: () => Promise.resolve(recordatorios) } }))
vi.mock('../../plans/services/plansService', () => ({ plansService: { getToday: () => Promise.resolve(plan) } }))

const notificaciones: Array<{ title: string; onclick: (() => void) | null }> = []
class NotificacionFalsa {
  static permission = 'granted'
  onclick: (() => void) | null = null
  title: string
  constructor(title: string) {
    this.title = title
    notificaciones.push(this)
  }
}

function Ubicacion() {
  const { pathname, search } = useLocation()
  return <p data-testid="ubicacion">{pathname + search}</p>
}

async function montarYDisparar(tipo: string, hora = '07:30') {
  vi.useFakeTimers({ toFake: ['Date'] })
  const [h, m] = hora.split(':').map(Number)
  vi.setSystemTime(new Date(2026, 10, 6, h, m, 0))
  recordatorios = [{ id: 'r1', type: tipo, time: hora, isActive: true }]
  const { RemindersWatcher } = await import('./RemindersWatcher')
  render(
    <MemoryRouter initialEntries={['/']}>
      <RemindersWatcher />
      <Ubicacion />
    </MemoryRouter>,
  )
  // Deja que carguen los recordatorios y luego fuerza el chequeo (sin esperar los 20 s).
  await act(async () => { await Promise.resolve(); await Promise.resolve() })
  await act(async () => {
    ;(window as unknown as { __chunkerReminders: { forzar: () => void } }).__chunkerReminders.forzar()
    await Promise.resolve()
    await Promise.resolve()
  })
}

beforeEach(() => {
  notificaciones.length = 0
  plan = null
  vi.stubGlobal('Notification', NotificacionFalsa)
})
afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

const planConTema = {
  id: 'p', date: '2026-11-06',
  items: [
    { id: 'i0', text: 'Llamar', subjectId: null, subjectName: null, topicId: null, topicName: null },
    { id: 'i1', text: 'Estudiar', subjectId: 's1', subjectName: 'M', topicId: 'T', topicName: 'Chunking' },
  ],
}

describe('RemindersWatcher — destino de cada recordatorio (D16)', () => {
  it('sesión diaria con plan: el banner y la notificación llevan al primer tema del plan', async () => {
    plan = planConTema
    await montarYDisparar('SesionDiaria')

    const enlace = await screen.findByRole('link', { name: /Es tu hora de estudiar/ })
    expect(enlace).toHaveAttribute('href', '/estudiar?subject=s1&topic=T')

    expect(notificaciones).toHaveLength(1)
    await act(async () => { notificaciones[0].onclick?.() })
    expect(screen.getByTestId('ubicacion').textContent).toBe('/estudiar?subject=s1&topic=T')
  })

  it('sesión diaria sin plan: lleva a /estudiar', async () => {
    plan = null
    await montarYDisparar('SesionDiaria')

    expect(await screen.findByRole('link', { name: /Es tu hora de estudiar/ })).toHaveAttribute('href', '/estudiar')
    await act(async () => { notificaciones[0].onclick?.() })
    expect(screen.getByTestId('ubicacion').textContent).toBe('/estudiar')
  })

  it('repaso nocturno: lleva a /mezclas', async () => {
    await montarYDisparar('RepasoNocturno', '22:00')

    expect(await screen.findByRole('link', { name: /Hora de tu repaso/ })).toHaveAttribute('href', '/mezclas')
    await act(async () => { notificaciones[0].onclick?.() })
    expect(screen.getByTestId('ubicacion').textContent).toBe('/mezclas')
  })
})
