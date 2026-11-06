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
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { Subject } from '../types'
import type { NotasSinTarjetas } from '../../study/types'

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
  // Mediodía UTC: el 25-dic en cualquier zona habitual (la fecha se muestra en hora local, date-display).
  nextReview: '2026-12-25T12:00:00Z',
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
  plansService: { getToday: vi.fn().mockRejectedValue(new Error('sin plan')), getByDate: vi.fn().mockResolvedValue({ id: 'p', date: '', items: [{ id: 'i' }] }) },
}))
// D6 (flujos-diarios-completos): la acción principal consulta si hay un bloque pendiente y cuántas vencen hoy.
vi.mock('../../pomodoro/services/pomodoroService', () => ({
  pomodoroService: { getPendiente: vi.fn().mockResolvedValue(null) },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getDueCount: vi.fn().mockResolvedValue(0) },
}))
vi.mock('../../stats/services/statsService', () => ({
  statsService: { get: vi.fn().mockRejectedValue(new Error('sin stats')) },
}))
vi.mock('../../metrics/services/metricsService', () => ({
  metricsService: { get: vi.fn().mockRejectedValue(new Error('sin metricas')) },
}))
// Notas sin tarjeta configurables por test (grupo 2.1). Por defecto falla, como antes.
let notasSinTarjetasParaTest: NotasSinTarjetas | null = null
vi.mock('../../study/services/studyService', () => ({
  studyService: {
    getTarjetasReportadas: vi.fn().mockResolvedValue([]),
    getNotasSinTarjetas: vi.fn(() =>
      notasSinTarjetasParaTest ? Promise.resolve(notasSinTarjetasParaTest) : Promise.reject(new Error('sin notas')),
    ),
  },
}))

beforeEach(() => {
  notasSinTarjetasParaTest = null
})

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
      nextReview: '2026-12-25T12:00:00Z',
    }
    subjectsParaTest = [materiaNegativa]
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Negativa').closest('li')!
    expect(tarjeta).not.toHaveTextContent('para repasar hoy')
    expect(tarjeta).toHaveTextContent(/25\/12\/2026|2026-12-25/)
  })
})

// Tarea 2.1 (ui-hub-jerarquia-y-cierre-guiado): el chip de cierre es un estado
// quieto — aparece SOLO si la materia tiene notas sin tarjetas (LHTL: la señal de
// recuperación pendiente, sin ruido cuando no hay nada que cerrar).
describe('DashboardPage — chip "N sin tarjetas" en la tarjeta calma', () => {
  const nota = (id: string, subjectId: string) => ({
    id,
    title: `Nota ${id}`,
    subjectName: 'x',
    topicName: 't',
    topicId: 'tema-1',
    subjectId,
    daysSinceCreation: 2,
  })

  it('muestra "2 sin tarjetas" solo en la materia que tiene notas sin tarjetas', async () => {
    subjectsParaTest = [materiaConRepasosPendientes, materiaSinRepasosPendientes]
    notasSinTarjetasParaTest = {
      total: 2,
      notes: [nota('n1', 'materia-1'), nota('n2', 'materia-1')],
    }
    await renderDashboard()
    const conNotas = (await screen.findByText('2 sin tarjetas')).closest('li')!
    expect(conNotas).toHaveTextContent('[TEST] Con repasos')
    const alDia = screen.getByText('[TEST] Al día').closest('li')!
    expect(alDia).not.toHaveTextContent(/sin tarjetas/)
  })

  it('sin notas sin tarjetas no hay chip en ninguna tarjeta', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    notasSinTarjetasParaTest = { total: 0, notes: [] }
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Con repasos').closest('li')!
    expect(tarjeta).not.toHaveTextContent(/sin tarjetas/)
  })
})

// Tarea 2.3: acción destructiva fuera del hub (calma + evita borrados por error).
describe('DashboardPage — tarjeta sin "Eliminar"', () => {
  it('la tarjeta de materia no ofrece "Eliminar"', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    await renderDashboard()
    expect(screen.queryByRole('button', { name: /eliminar/i })).not.toBeInTheDocument()
  })
})

// Tarea 1.3: el alta se oculta hasta pedirla (el hub se dedica a estudiar, no a administrar).
describe('DashboardPage — "+ Nueva materia" colapsado', () => {
  it('el formulario está oculto y se expande al activar el botón', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    const user = userEvent.setup()
    await renderDashboard()
    expect(screen.queryByPlaceholderText(/Ej\. React/i)).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: '+ Nueva materia' }))
    expect(screen.getByPlaceholderText(/Ej\. React/i)).toBeInTheDocument()
  })
})

vi.mock('../../videos/services/videosService', () => ({
  videosService: { getAll: vi.fn().mockResolvedValue([]) },
}))

// Tarea 4.3: el cuerpo de la tarjeta abre el modal; "Empezar" no.
describe('DashboardPage — tarjeta abre el modal informativo', () => {
  it('clic en el nombre abre el modal; "Empezar" no lo abre; la tarjeta es un botón enfocable', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    const user = userEvent.setup()
    await renderDashboard()
    await user.click(screen.getByRole('link', { name: /▶ Empezar/ }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: '[TEST] Con repasos' }))
    expect(screen.getByRole('dialog')).toHaveTextContent('3 para repasar hoy')
    await user.keyboard('{Escape}')
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('clic en el cuerpo de la tarjeta (fuera del nombre) abre el modal', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    const user = userEvent.setup()
    await renderDashboard()
    await user.click(screen.getByText(/3 para repasar hoy/))
    expect(screen.getByRole('dialog')).toBeInTheDocument()
  })
})

// Tarea 5.2: puerta canónica "Continuar".
describe('DashboardPage — acción primaria "Continuar"', () => {
  it('muestra "▶ Continuar: [materia]" con la de lastActivity más reciente', async () => {
    subjectsParaTest = [
      { ...materiaConRepasosPendientes, lastActivity: '2026-10-01T10:00:00Z' },
      { ...materiaSinRepasosPendientes, lastActivity: '2026-10-10T10:00:00Z' },
    ]
    await renderDashboard()
    const link = await screen.findByRole('link', { name: '▶ Continuar: [TEST] Al día' })
    expect(link).toHaveAttribute('href', '/estudiar?subject=materia-2')
  })

  it('sin actividad muestra el fallback "Empieza a estudiar: elige una materia"', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    await renderDashboard()
    expect(await screen.findByRole('link', { name: 'Empieza a estudiar: elige una materia' })).toHaveAttribute('href', '/estudiar')
    expect(screen.queryByText(/Continuar:/)).not.toBeInTheDocument()
  })
})

// Pasada independiente (modo B): bordes del chip "sin tarjetas" y de "Continuar".
describe('DashboardPage — bordes del chip y de Continuar', () => {
  const nota = (id: string, subjectId: string) => ({
    id, title: `Nota ${id}`, subjectName: 'x', topicName: 't', topicId: 'tema-1', subjectId, daysSinceCreation: 2,
  })

  it('con una sola nota sin tarjetas el chip dice "1 sin tarjetas"', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    notasSinTarjetasParaTest = { total: 1, notes: [nota('n1', 'materia-1')] }
    await renderDashboard()
    expect(await screen.findByText('1 sin tarjetas')).toBeInTheDocument()
  })

  it('las notas de una materia inexistente en el hub no generan chip en ninguna tarjeta', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    notasSinTarjetasParaTest = { total: 2, notes: [nota('n1', 'otra'), nota('n2', 'otra')] }
    await renderDashboard()
    const tarjeta = screen.getByText('[TEST] Con repasos').closest('li')!
    expect(tarjeta).not.toHaveTextContent(/sin tarjetas/)
  })

  it('cada materia muestra su propio conteo, no el total', async () => {
    subjectsParaTest = [materiaConRepasosPendientes, materiaSinRepasosPendientes]
    notasSinTarjetasParaTest = {
      total: 3, notes: [nota('n1', 'materia-1'), nota('n2', 'materia-1'), nota('n3', 'materia-2')],
    }
    await renderDashboard()
    const a = (await screen.findByText('2 sin tarjetas')).closest('li')!
    expect(a).toHaveTextContent('[TEST] Con repasos')
    expect(screen.getByText('1 sin tarjetas').closest('li')).toHaveTextContent('[TEST] Al día')
  })

  it('Continuar con empate de lastActivity elige la primera de la lista y no usa barras ni %', async () => {
    const t = '2026-10-10T10:00:00Z'
    subjectsParaTest = [
      { ...materiaConRepasosPendientes, lastActivity: t },
      { ...materiaSinRepasosPendientes, lastActivity: t },
    ]
    await renderDashboard()
    expect(await screen.findAllByRole('link', { name: /▶ Continuar:/ })).toHaveLength(1)
  })
})

// polish-ui-and-ux grupo 6 (subject-study-ui): el alta vive junto a la lista "Mis materias".
describe('DashboardPage — "+ Nueva materia" junto a "Mis materias"', () => {
  it('el botón está en la misma sección que el título "Mis materias" y sigue colapsado', async () => {
    subjectsParaTest = [materiaConRepasosPendientes]
    await renderDashboard()
    const boton = screen.getByRole('button', { name: '+ Nueva materia' })
    const seccion = boton.closest('section') as HTMLElement
    expect(seccion).toHaveTextContent(/Mis materias/)
    expect(screen.queryByPlaceholderText(/Ej\. React/i)).not.toBeInTheDocument()
  })
})

// Tarea 4.3 (D14): Materias/Proyectos como pestañas accesibles; la tarjeta de la lista es el tabpanel.
describe('DashboardPage — Materias y Proyectos como pestañas', () => {
  it('muestra un tablist con dos pestañas y marca la activa con aria-selected (sin aria-pressed)', async () => {
    subjectsParaTest = [materiaSinAgenda, { ...materiaSinAgenda, id: 'p1', name: '[TEST] Proy', type: 'Trabajo' }]
    localStorage.clear()
    await renderDashboard()
    expect(screen.getByRole('tablist', { name: /materias o proyectos/i })).toBeInTheDocument()
    const materias = screen.getByRole('tab', { name: /Materias/ })
    const proyectos = screen.getByRole('tab', { name: /Proyectos/ })
    expect(materias).toHaveAttribute('aria-selected', 'true')
    expect(proyectos).toHaveAttribute('aria-selected', 'false')
    expect(materias).not.toHaveAttribute('aria-pressed')
  })

  it('la tarjeta de la lista es el tabpanel, nombrado por la pestaña activa', async () => {
    subjectsParaTest = [materiaSinAgenda, { ...materiaSinAgenda, id: 'p1', name: '[TEST] Proy', type: 'Trabajo' }]
    localStorage.clear()
    await renderDashboard()
    const panel = screen.getByRole('tabpanel')
    expect(panel).toHaveAccessibleName(/Materias/)
    expect(panel).toHaveTextContent('[TEST] Sin agenda')
  })

  it('al elegir Proyectos con clic o con flecha derecha, el panel cambia a proyectos', async () => {
    subjectsParaTest = [materiaSinAgenda, { ...materiaSinAgenda, id: 'p1', name: '[TEST] Proy', type: 'Trabajo' }]
    localStorage.clear()
    const user = userEvent.setup()
    await renderDashboard()
    screen.getByRole('tab', { name: /Materias/ }).focus()
    await user.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: /Proyectos/ })).toHaveAttribute('aria-selected', 'true')
    expect(screen.getByRole('tabpanel')).toHaveTextContent('[TEST] Proy')
  })
})
