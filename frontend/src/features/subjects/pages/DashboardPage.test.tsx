// Tests del hub (change ui-hub-repaso-y-mezclas).
//
// Tarea 1.1 (ROJO): el hub muestra, por materia, "N para repasar hoy"
// (reviewsDue) y la fecha CONCRETA del próximo repaso (nextReview) — nunca
// texto relativo ("mañana"/"ayer"). Hoy la tarjeta no pinta nada de esto.
//
// Por qué se mockean useAuth/useSubjects y los servicios: DashboardPage hace
// varias llamadas de red al montar (stats, plan, métricas, notas sin
// tarjeta); mockearlas aísla el test en lo que importa — qué recibe y
// renderiza por materia — sin levantar un backend real.
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'

vi.mock('../../auth/hooks/useAuth', () => ({
  useAuth: () => ({ user: { userId: 'u1', email: 'test@test.local', name: '[TEST] Irving' }, logout: vi.fn() }),
}))

const materiaConRepasosPendientes: Subject = {
  id: 'materia-1',
  name: '[TEST] Con repasos',
  description: null,
  color: '#7c3aed',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 3,
  nextReview: '2026-10-15T10:00:00Z',
  reviewUrgency: 'vencido',
}

const materiaSinRepasosPendientes: Subject = {
  id: 'materia-2',
  name: '[TEST] Al día',
  description: null,
  color: '#22c55e',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 0,
  nextReview: '2026-12-25T00:00:00Z',
  reviewUrgency: 'opcional',
}

const materiaSinAgenda: Subject = {
  id: 'materia-3',
  name: '[TEST] Sin agenda',
  description: null,
  color: '#64748b',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 0,
  nextReview: null,
  reviewUrgency: 'opcional',
}

// Tarea 2.1: tres materias con urgencias mezcladas, EN ESTE ORDEN desde el
// backend (opcional, vencido, aTiempo) para que la aserción de orden no
// pueda pasar "por casualidad" si el hub no reordenara nada.
const materiaOpcional: Subject = {
  id: 'materia-opcional',
  name: '[TEST] Opcional',
  description: null,
  color: '#64748b',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 0,
  nextReview: null,
  reviewUrgency: 'opcional',
}
const materiaVencida: Subject = {
  id: 'materia-vencida',
  name: '[TEST] Vencida',
  description: null,
  color: '#ef4444',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 5,
  nextReview: null,
  reviewUrgency: 'vencido',
}
const materiaATiempo: Subject = {
  id: 'materia-a-tiempo',
  name: '[TEST] A tiempo',
  description: null,
  color: '#eab308',
  createdAt: '2026-01-01T00:00:00Z',
  type: 'Estudio',
  reviewsDue: 0,
  nextReview: '2026-11-01T00:00:00Z',
  reviewUrgency: 'aTiempo',
}

let subjectsParaTest: Subject[] = [
  materiaConRepasosPendientes,
  materiaSinRepasosPendientes,
  materiaSinAgenda,
]

vi.mock('../hooks/useSubjects', () => ({
  useSubjects: () => ({
    subjects: subjectsParaTest,
    loading: false,
    error: null,
    create: vi.fn(),
    remove: vi.fn(),
  }),
}))

vi.mock('../../plans/services/plansService', () => ({
  plansService: { getToday: vi.fn().mockRejectedValue(new Error('sin plan')) },
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn().mockRejectedValue(new Error('sin stats')) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: { get: vi.fn().mockRejectedValue(new Error('sin metricas')) },
}))
vi.mock('../../study/services/studyService', () => ({
  studyService: { getNotasSinTarjetas: vi.fn().mockRejectedValue(new Error('sin notas')) },
}))

async function renderDashboard() {
  const { DashboardPage } = await import('./DashboardPage')
  render(
    <MemoryRouter>
      <DashboardPage />
    </MemoryRouter>,
  )
}

describe('DashboardPage — estado de repaso en la tarjeta de materia', () => {
  it('muestra "N para repasar hoy" cuando la materia tiene reviewsDue > 0', async () => {
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Con repasos').closest('li')!
    expect(tarjeta).toHaveTextContent('3 para repasar hoy')
  })

  it('muestra la fecha CONCRETA del próximo repaso, nunca texto relativo', async () => {
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Al día').closest('li')!
    // Fecha concreta en formato dd/mm/aaaa (u otro formato de fecha explícito);
    // NUNCA "mañana", "ayer" ni "en N días".
    expect(tarjeta).toHaveTextContent(/25\/12\/2026|2026-12-25/)
    expect(tarjeta).not.toHaveTextContent(/mañana|ayer|en \d+ días?/i)
  })

  it('materia sin nextReview no muestra fecha de próximo repaso y no rompe (nace en verde: caracteriza 1.2)', async () => {
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Sin agenda').closest('li')!
    expect(tarjeta).not.toHaveTextContent(/próximo:/)
  })
})

describe('DashboardPage — orden del hub por urgencia (D2)', () => {
  it('ordena vencido → aTiempo → opcional, sin ocultar opcionales ni usar badge de alarma', async () => {
    // Orden de llegada deliberadamente distinto al orden esperado: si el hub
    // no reordenara, esta aserción fallaría "por casualidad" en el orden correcto.
    subjectsParaTest = [materiaOpcional, materiaVencida, materiaATiempo]
    await renderDashboard()

    const nombres = screen
      .getAllByRole('listitem')
      .map((li) => li.textContent ?? '')
      .filter((t) => /\[TEST\] (Opcional|Vencida|A tiempo)/.test(t))
      .map((t) => t.match(/\[TEST\] (Opcional|Vencida|A tiempo)/)![1])

    expect(nombres).toEqual(['Vencida', 'A tiempo', 'Opcional'])

    // La opcional sigue visible (no se oculta) y la urgencia NO se pinta como
    // alerta/badge: ningún rol "alert" ni ⚠️ en la tarjeta vencida (D2).
    expect(screen.getByText('[TEST] Opcional')).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    const tarjetaVencida = screen.getByText('[TEST] Vencida').closest('li')!
    expect(tarjetaVencida).not.toHaveTextContent('⚠️')
  })

  // Caso borde: el backend es el dueño del valor de `reviewUrgency` (string
  // congelado). Si algún día manda algo que no sea 'vencido'/'aTiempo'/'opcional'
  // (typo, nueva categoría no contemplada en el frontend), el hub NO debe
  // romper: el código la trata como 'aTiempo' por defecto (RANGO_URGENCIA ??).
  // Este test congela esa tolerancia.
  it('una urgencia desconocida/inesperada no rompe el orden: se trata como "aTiempo"', async () => {
    const materiaUrgenciaDesconocida: Subject = {
      ...materiaATiempo,
      id: 'materia-desconocida',
      name: '[TEST] Urgencia rara',
      reviewUrgency: 'valor-inesperado' as unknown as Subject['reviewUrgency'],
    }
    subjectsParaTest = [materiaOpcional, materiaVencida, materiaUrgenciaDesconocida]
    await renderDashboard()

    const nombres = screen
      .getAllByRole('listitem')
      .map((li) => li.textContent ?? '')
      .filter((t) => /\[TEST\] (Opcional|Vencida|Urgencia rara)/.test(t))
      .map((t) => t.match(/\[TEST\] (Opcional|Vencida|Urgencia rara)/)![1])

    // Vencida (rango 0) primero; la desconocida cae en el rango de aTiempo (1),
    // antes que opcional (rango 2); no se cae del listado ni rompe el render.
    expect(nombres).toEqual(['Vencida', 'Urgencia rara', 'Opcional'])
    expect(screen.getByText('[TEST] Urgencia rara')).toBeInTheDocument()
  })

  // Caso borde: estabilidad REAL del sort cuando dos o más materias comparten
  // la MISMA urgencia. `Array.sort` es estable, pero el test 2.1 solo prueba
  // urgencias distintas (una por rango); si `ordenarPorUrgencia` alguna vez
  // dejara de ser estable, ese test no lo detectaría.
  it('con la misma urgencia, conserva el orden relativo de llegada (estabilidad)', async () => {
    const vencidaA: Subject = { ...materiaVencida, id: 'v-a', name: '[TEST] Vencida A' }
    const vencidaB: Subject = { ...materiaVencida, id: 'v-b', name: '[TEST] Vencida B' }
    const vencidaC: Subject = { ...materiaVencida, id: 'v-c', name: '[TEST] Vencida C' }
    subjectsParaTest = [vencidaC, vencidaA, vencidaB]
    await renderDashboard()

    const nombres = screen
      .getAllByRole('listitem')
      .map((li) => li.textContent ?? '')
      .filter((t) => /\[TEST\] Vencida [ABC]/.test(t))
      .map((t) => t.match(/\[TEST\] Vencida [ABC]/)![0])

    expect(nombres).toEqual(['[TEST] Vencida C', '[TEST] Vencida A', '[TEST] Vencida B'])
  })
})

describe('DashboardPage — robustez del texto de reviewsDue', () => {
  it('con reviewsDue muy grande, muestra la cifra completa sin romper', async () => {
    const materiaMuchasPendientes: Subject = {
      ...materiaConRepasosPendientes,
      id: 'materia-muchas',
      name: '[TEST] Muchas pendientes',
      reviewsDue: 9999,
    }
    subjectsParaTest = [materiaMuchasPendientes]
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Muchas pendientes').closest('li')!
    expect(tarjeta).toHaveTextContent('9999 para repasar hoy')
  })

  // Caso borde: reviewsDue negativo no debería ocurrir (el backend no lo
  // manda), pero si pasara, la condición `reviewsDue > 0` ya lo excluye de
  // "N para repasar hoy" — cae al siguiente criterio (nextReview). Se
  // caracteriza el comportamiento actual, no se asume que sea el "correcto".
  it('con reviewsDue negativo, no muestra "para repasar hoy" (cae a nextReview)', async () => {
    const materiaNegativa: Subject = {
      ...materiaSinRepasosPendientes,
      id: 'materia-negativa',
      name: '[TEST] Negativa',
      reviewsDue: -1,
      nextReview: '2026-12-25T00:00:00Z',
    }
    subjectsParaTest = [materiaNegativa]
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Negativa').closest('li')!
    expect(tarjeta).not.toHaveTextContent('para repasar hoy')
    expect(tarjeta).toHaveTextContent(/25\/12\/2026|2026-12-25/)
  })
})
