// Origen de pomodoro (change note-pomodoro-origin, spec note-origin): al ver una nota, se
// muestra de dónde salió — pomodoro con fecha+tema, o "sin pomodoro" — pero NUNCA minutos.
import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { formatDate } from '../../../shared/dates/dates'
import type { Note } from '../types'

vi.mock('../services/notesService', () => ({
  notesService: {
    getByTopic: vi.fn(() => Promise.resolve([])),
    getById: vi.fn(() => Promise.resolve(nota)),
    getMarkdown: vi.fn(() => Promise.resolve({ fileName: 'a.md', markdown: '# a' })),
  },
}))
vi.mock('../../cards/services/cardsService', () => ({
  cardsService: { getByNote: vi.fn(() => Promise.resolve([])), create: vi.fn() },
}))
vi.mock('../../videos/components/VideoLinker', () => ({ VideoLinker: () => null }))

const base: Note = {
  id: 'n1', topicId: 't1', title: '[TEST] Nota', body: 'cuerpo', metaphor: null, difficulty: null,
  createdAt: '2026-01-01T00:00:00Z', updatedAt: null, tags: [], links: [], cards: 0, videos: [],
}

let nota: Note = base

async function renderDetail(n: Note) {
  nota = n
  const { NoteDetail } = await import('./NoteDetail')
  render(<NoteDetail nota={n} topics={[]} onCambio={vi.fn()} onBorrada={vi.fn()} />)
}

// Nunca debe aparecer una cifra de minutos/duración (LHTL: eso mediría "tiempo
// estudiado", no aprendizaje). "Eliminar" contiene la subcadena "min", así que
// el patrón exige los límites de palabra \b para no dar un falso positivo.
const SIN_MINUTOS = /\bmin(uto)?s?\b/i

describe('NoteDetail — origen de pomodoro (change note-pomodoro-origin)', () => {
  it('con sesión y tema, muestra fecha y tema del pomodoro', async () => {
    const n: Note = { ...base, pomodoroStartedAt: '2026-10-20T10:00:00Z', pomodoroTopicName: '[TEST] Tema' }
    await renderDetail(n)

    const date = formatDate('2026-10-20T10:00:00Z')
    expect(screen.getByText(`Creada en un pomodoro del ${date} ([TEST] Tema)`)).toBeInTheDocument()
    expect(screen.queryByText(SIN_MINUTOS)).not.toBeInTheDocument()
  })

  it('con sesión pero sin tema (tema ya no existe), muestra solo la fecha', async () => {
    const n: Note = { ...base, pomodoroStartedAt: '2026-10-20T10:00:00Z', pomodoroTopicName: null }
    await renderDetail(n)

    const date = formatDate('2026-10-20T10:00:00Z')
    expect(screen.getByText(`Creada en un pomodoro del ${date}`)).toBeInTheDocument()
    expect(screen.queryByText(SIN_MINUTOS)).not.toBeInTheDocument()
  })

  it('sin origen, muestra "Creada sin pomodoro"', async () => {
    const n: Note = { ...base, pomodoroStartedAt: null, pomodoroTopicName: null }
    await renderDetail(n)

    expect(screen.getByText('Creada sin pomodoro')).toBeInTheDocument()
    expect(screen.queryByText(SIN_MINUTOS)).not.toBeInTheDocument()
  })
})
