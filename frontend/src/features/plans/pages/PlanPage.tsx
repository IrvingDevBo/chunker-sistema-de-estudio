import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { DoneIcon, PlanTomorrowIcon } from '../../../shared/icons'
import { WhyBox } from '../../../shared/components/WhyBox'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { plansService } from '../services/plansService'
import { formatPlanDay, localDateKey } from '../../../shared/dates/dates'
import type { CreatePlanItem, DailyPlan } from '../types'

const MAX_ITEMS = 3

/** Fila de edición de un ítem del plan (texto + ancla opcional materia/tema). */
interface FilaItem {
  text: string
  subjectId: string
  topicId: string
}

/**
 * Planner nocturno (PRD Fase 5.3). Por defecto planifica MAÑANA: escribir la
 * noche anterior lo que estudiarás libera la memoria de trabajo (ficha 3) y
 * deja trabajar al subconsciente durante el sueño (ficha 15). El límite de 3
 * ítems se aplica AQUÍ (no solo en el backend): el botón "+ tema" se
 * deshabilita al llegar a 3.
 */
export function PlanPage() {
  const navigate = useNavigate()
  // Mañana como día LOCAL: la clave AAAA-MM-DD va al backend (DateOnly) y la
  // etiqueta en lenguaje natural va a la pantalla (date-display, helper único).
  const hoy = new Date()
  const manana = new Date(hoy.getFullYear(), hoy.getMonth(), hoy.getDate() + 1)
  const fecha = localDateKey(manana)

  const [subjects, setSubjects] = useState<Subject[]>([])
  const [topicsPorMateria, setTopicsPorMateria] = useState<Record<string, Topic[]>>({})
  const [filas, setFilas] = useState<FilaItem[]>([{ text: '', subjectId: '', topicId: '' }])
  const [planExistente, setPlanExistente] = useState<DailyPlan | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  const [guardado, setGuardado] = useState(false)

  useEffect(() => {
    subjectsService.getAll().then(setSubjects).catch((e) => setError(getApiErrorMessage(e)))
    // Si ya planeaste mañana, se carga para editar (no duplicar).
    plansService
      .getByDate(fecha)
      .then((plan) => {
        if (!plan) return
        setPlanExistente(plan)
        setFilas(
          plan.items.map((i) => ({
            text: i.text,
            subjectId: i.subjectId ?? '',
            topicId: i.topicId ?? '',
          })),
        )
      })
      .catch((e) => setError(getApiErrorMessage(e)))
  }, [fecha])

  // Carga perezosa de los temas de una materia (para el select de tema).
  async function cargarTemas(subjectId: string) {
    if (!subjectId || topicsPorMateria[subjectId]) return
    try {
      const temas = await topicsService.getBySubject(subjectId)
      setTopicsPorMateria((prev) => ({ ...prev, [subjectId]: temas }))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  function actualizarFila(idx: number, cambios: Partial<FilaItem>) {
    setFilas((prev) => prev.map((f, i) => (i === idx ? { ...f, ...cambios } : f)))
  }

  function agregarFila() {
    if (filas.length >= MAX_ITEMS) return
    setFilas((prev) => [...prev, { text: '', subjectId: '', topicId: '' }])
  }

  function quitarFila(idx: number) {
    setFilas((prev) => prev.filter((_, i) => i !== idx))
  }

  async function guardar() {
    const items: CreatePlanItem[] = filas
      .filter((f) => f.text.trim() !== '')
      .map((f) => ({
        text: f.text.trim(),
        subjectId: f.subjectId || null,
        topicId: f.topicId || null,
      }))

    if (items.length === 0) {
      setError('Escribe al menos un tema para mañana.')
      return
    }

    setError(null)
    setGuardando(true)
    try {
      const plan = planExistente
        ? await plansService.update(planExistente.id, items)
        : await plansService.create(fecha, items)
      setPlanExistente(plan)
      setGuardado(true)
      setTimeout(() => navigate('/'), 1200)
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <div className="page">

      <main className="content width-form">
        <section className="card">
          <h2><PlanTomorrowIcon className="icon" aria-hidden="true" /> ¿Qué estudiarás mañana?</h2>
          <p className="microtexto-pedagogico">
            Elige 1–3 temas para mañana antes de dormir.{' '}
            <WhyBox>
              Escribir tu plan la noche anterior <strong>libera tu memoria de trabajo</strong> (deja
              de "acechar los 4 huecos") y deja que tu <strong>subconsciente</strong> prepare el
              material mientras duermes. Pocos temas a propósito: menos es más.
            </WhyBox>
          </p>
          <p className="muted">Plan para {formatPlanDay(manana, hoy)}{planExistente && ' · editando el plan existente'}.</p>

          <div className="plan-filas">
            {filas.map((fila, idx) => {
              const temas = topicsPorMateria[fila.subjectId] ?? []
              return (
                <div key={idx} className="plan-fila">
                  <input
                    className="plan-texto"
                    value={fila.text}
                    onChange={(e) => actualizarFila(idx, { text: e.target.value })}
                    placeholder={`Tema ${idx + 1} (ej. "repasar Hooks")`}
                    maxLength={200}
                  />
                  <select
                    value={fila.subjectId}
                    onChange={(e) => {
                      actualizarFila(idx, { subjectId: e.target.value, topicId: '' })
                      cargarTemas(e.target.value)
                    }}
                    title="Anclar a materia (opcional)"
                  >
                    <option value="">— materia (opcional) —</option>
                    {subjects.map((s) => (
                      <option key={s.id} value={s.id}>{s.name}</option>
                    ))}
                  </select>
                  <select
                    value={fila.topicId}
                    onChange={(e) => actualizarFila(idx, { topicId: e.target.value })}
                    disabled={!fila.subjectId}
                    title="Anclar a tema (opcional)"
                  >
                    <option value="">— tema (opcional) —</option>
                    {temas.map((t) => (
                      <option key={t.id} value={t.id}>{t.name}</option>
                    ))}
                  </select>
                  {filas.length > 1 && (
                    <button type="button" className="chip-x" onClick={() => quitarFila(idx)} title="Quitar">
                      ×
                    </button>
                  )}
                </div>
              )
            })}
          </div>

          <button
            type="button"
            className="secundario plan-agregar"
            onClick={agregarFila}
            disabled={filas.length >= MAX_ITEMS}
          >
            {filas.length >= MAX_ITEMS ? 'Máximo 3 temas' : '+ tema'}
          </button>

          {error && <p className="error">{error}</p>}

          <div className="acciones-nota">
            <button type="button" onClick={guardar} disabled={guardando || guardado}>
              {guardado ? <><DoneIcon className="icon" aria-hidden="true" /> Guardado</> : guardando ? 'Guardando…' : <>Guardar plan de mañana <PlanTomorrowIcon className="icon" aria-hidden="true" /></>}
            </button>
            <Link to="/" className="boton-link secundario">Cancelar</Link>
          </div>
        </section>
      </main>
    </div>
  )
}
