import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { subjectsService } from '../../subjects/services/subjectsService'
import { vocabulario, type Subject } from '../../subjects/types'
import { metricsService } from '../services/metricsService'
import type { Metrics, TopicMetric } from '../types'
import { FocusIcon, LibraryIcon, MetricsIcon, ProjectIcon, SubjectIcon } from '../../../shared/icons'

type Vista = 'progreso' | 'comparar'

/** "1h 35m" — los minutos crudos dejan de leerse a partir de un par de horas. */
function formatearMin(min: number): string {
  if (min < 60) return `${min}m`
  const h = Math.floor(min / 60)
  const m = min % 60
  return m === 0 ? `${h}h` : `${h}h ${m}m`
}

/**
 * Métricas estimado-vs-real (PRD Fase 8.4).
 *
 * FUNDAMENTO: la experiencia sola no calibra — uno puede subestimar durante
 * años sin enterarse. Lo que calibra es el CONTRASTE explícito entre lo que
 * creíste que tomaría y lo que tomó. Por eso el tiempo real nunca se captura a
 * mano: se deriva del foco ya registrado, para que no haya forma de "maquillar"
 * el dato ni trabajo extra de anotarlo.
 *
 * Dos vistas de los MISMOS datos, ambas con divs + CSS (sin librería de
 * gráficos, coherente con el criterio del proyecto):
 *  - Progreso (bullet): una barra por tema, la pista es el estimado y el
 *    relleno lo consumido; el exceso se pinta en rojo al pasarse.
 *  - Comparar: dos barras apareadas (estimado y real) sobre un eje común.
 */
export function MetricsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [subjectId, setSubjectId] = useState(searchParams.get('subject') ?? '')
  const [datos, setDatos] = useState<Metrics | null>(null)
  const [vista, setVista] = useState<Vista>('progreso')
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  useEffect(() => {
    subjectsService
      .getAll()
      .then((lista) => {
        setSubjects(lista)
        // Sin selección previa, se abre la primera (evita una pantalla vacía).
        if (!subjectId && lista.length > 0) setSubjectId(lista[0].id)
      })
      .catch((e) => setError(getApiErrorMessage(e)))
    // Solo al montar: `subjectId` cambia después por interacción.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    if (!subjectId) return
    setCargando(true)
    // La materia elegida viaja en la URL para poder enlazar directo desde el
    // tablero o el fin de un bloque (?subject=…).
    setSearchParams({ subject: subjectId }, { replace: true })
    metricsService
      .get(subjectId)
      .then(setDatos)
      .catch((e) => setError(getApiErrorMessage(e)))
      .finally(() => setCargando(false))
    // `setSearchParams` NO va en las deps a propósito: su identidad cambia en
    // cada render y el efecto que la usa volvería a dispararse en bucle.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [subjectId])

  const voc = vocabulario(datos?.type ?? 'Estudio')
  const conEstimacion = datos?.topics.filter((t) => t.estimatedMin != null) ?? []
  const sinEstimacion = datos?.topics.filter((t) => t.estimatedMin == null) ?? []

  // Escala común de la vista "Comparar": el valor más grande de todo el
  // conjunto define el 100% del eje, para que las barras sean comparables
  // entre sí y no cada una contra sí misma.
  const maximo = Math.max(
    1,
    ...conEstimacion.flatMap((t) => [t.estimatedMin ?? 0, t.actualMin]),
  )

  /** Barra estilo bullet: pista = estimado, relleno = consumido, exceso en rojo. */
  function BarraProgreso({ estimado, real }: { estimado: number; real: number }) {
    const pct = estimado > 0 ? (real / estimado) * 100 : 0
    const consumido = Math.min(100, pct)
    // El exceso se dibuja sobre la misma pista, comprimido: importa que se vea
    // que se pasó, no cuánto exactamente (ese número va al lado).
    const exceso = pct > 100 ? Math.min(100, pct - 100) : 0
    return (
      <div className="barra-pista" role="img" aria-label={`${Math.round(pct)}% del estimado`}>
        <div className="barra-consumido" style={{ width: `${consumido}%` }} />
        {exceso > 0 && <div className="barra-exceso" style={{ width: `${exceso}%` }} />}
      </div>
    )
  }

  /** Dos barras apareadas sobre el mismo eje. */
  function BarrasComparar({ estimado, real }: { estimado: number; real: number }) {
    return (
      <div className="barras-par">
        <div className="barra-fila">
          <span className="barra-etiqueta muted">est.</span>
          <div className="barra-pista">
            <div className="barra-estimado" style={{ width: `${(estimado / maximo) * 100}%` }} />
          </div>
        </div>
        <div className="barra-fila">
          <span className="barra-etiqueta muted">real</span>
          <div className="barra-pista">
            <div
              className={`barra-real ${real > estimado ? 'excedido' : ''}`}
              style={{ width: `${(real / maximo) * 100}%` }}
            />
          </div>
        </div>
      </div>
    )
  }

  /** Fila de un tema: barra + cifras (porcentaje y delta). */
  function FilaTema({ t }: { t: TopicMetric }) {
    const estimado = t.estimatedMin ?? 0
    const pct = estimado > 0 ? Math.round((t.actualMin / estimado) * 100) : null
    const delta = t.actualMin - estimado
    return (
      <li className="metrica-fila">
        <div className="metrica-cabecera">
          <strong>{t.name}</strong>
          <span className="muted">
            {formatearMin(t.actualMin)} / {formatearMin(estimado)}
            {pct !== null && (
              <> · <span className={pct > 100 ? 'excedido' : ''}>{pct}%</span></>
            )}
            {delta !== 0 && (
              <> · {delta > 0 ? '+' : '−'}{formatearMin(Math.abs(delta))}</>
            )}
          </span>
        </div>
        {vista === 'progreso'
          ? <BarraProgreso estimado={estimado} real={t.actualMin} />
          : <BarrasComparar estimado={estimado} real={t.actualMin} />}
        <p className="muted metrica-pie">
          {t.blocks} {t.blocks === 1 ? 'bloque' : 'bloques'}
          {/* El % de logro solo tiene sentido en trabajo (en estudio no se
              declara objetivo, así que siempre sería 0). */}
          {datos?.type === 'Trabajo' && t.blocks > 0 && (
            <> · <FocusIcon className="icon" aria-hidden="true" /> {Math.round((t.achieved / t.blocks) * 100)}% con objetivo logrado</>
          )}
        </p>
      </li>
    )
  }

  return (
    <div className="page">

      <main className="content width-wide">
        <section className="card">
          <h2><MetricsIcon className="icon" aria-hidden="true" /> ¿Cuánto creías que tomaría?</h2>
          <p className="microtexto-pedagogico">
            Compara tu estimación con el tiempo de foco real.{' '}
            <WhyBox>
              Estimar mal no se corrige con experiencia sino con <strong>contraste</strong>:
              ver el desvío es lo que reajusta el criterio para la próxima. Pasarse no es
              un fallo — es información. El tiempo real se deriva de tus bloques, no lo
              anotas tú, así que el dato no se puede maquillar.
            </WhyBox>
          </p>

          <div className="metricas-controles">
            <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.type === 'Trabajo' ? '💼 ' : '📚 '}{s.name}
                </option>
              ))}
            </select>
            <div className="vista-toggle">
              <button
                type="button"
                className={`ghost pequeno ${vista === 'progreso' ? 'activo' : ''}`}
                aria-pressed={vista === 'progreso'}
                onClick={() => setVista('progreso')}
              >
                Progreso
              </button>
              <button
                type="button"
                className={`ghost pequeno ${vista === 'comparar' ? 'activo' : ''}`}
                aria-pressed={vista === 'comparar'}
                onClick={() => setVista('comparar')}
              >
                Comparar
              </button>
            </div>
          </div>

          {cargando && <p className="muted">Cargando…</p>}
          {error && <p className="error">{error}</p>}
          {subjects.length === 0 && !cargando && (
            <p className="muted">Aún no hay materias ni proyectos. Créalos en el tablero.</p>
          )}
        </section>

        {datos && (
          <>
            {/* Barra-resumen del proyecto/curso: los totales son la SUMA de los
                temas (la estimación global no se almacena en ningún lado). */}
            <section className="card">
              <h3>{datos.type === 'Trabajo' ? <ProjectIcon className="icon" aria-hidden="true" /> : <SubjectIcon className="icon" aria-hidden="true" />} {datos.subjectName} — total</h3>
              <div className="metrica-cabecera">
                <span className="muted">
                  {formatearMin(datos.totalActualMin)} de {formatearMin(datos.totalEstimatedMin)} estimados
                  {datos.totalEstimatedMin > 0 && (
                    <> · <span className={datos.totalActualMin > datos.totalEstimatedMin ? 'excedido' : ''}>
                      {Math.round((datos.totalActualMin / datos.totalEstimatedMin) * 100)}%
                    </span></>
                  )}
                </span>
              </div>
              {vista === 'progreso'
                ? <BarraProgreso estimado={datos.totalEstimatedMin} real={datos.totalActualMin} />
                : <BarrasComparar estimado={datos.totalEstimatedMin} real={datos.totalActualMin} />}
              <p className="muted metrica-pie">
                {datos.totalBlocks} {datos.totalBlocks === 1 ? 'bloque' : 'bloques'} completados
                {datos.type === 'Trabajo' && datos.totalBlocks > 0 && (
                  <> · <FocusIcon className="icon" aria-hidden="true" /> {Math.round((datos.totalAchieved / datos.totalBlocks) * 100)}% con objetivo logrado</>
                )}
              </p>
            </section>

            <section className="card">
              <h3>Por {voc.topic.toLowerCase()}</h3>
              {conEstimacion.length === 0 && (
                <p className="muted">
                  Ninguna {voc.topic.toLowerCase()} tiene estimación todavía. Fíjala en <LibraryIcon className="icon" aria-hidden="true" /> Biblioteca.
                </p>
              )}
              <ul className="lista-metricas">
                {conEstimacion.map((t) => <FilaTema key={t.topicId} t={t} />)}
              </ul>
            </section>

            {/* Temas sin estimar: se listan aparte para no mezclarlos con los
                que sí tienen contraste (una barra sin pista no dice nada). */}
            {sinEstimacion.length > 0 && (
              <section className="card">
                <h3>Sin estimar</h3>
                <p className="muted">
                  Estas {voc.topics.toLowerCase()} tienen tiempo real pero ninguna hipótesis contra
                  la cual compararlo. Fija su estimación en{' '}
                  <Link to={`/biblioteca?subject=${datos.subjectId}`}><LibraryIcon className="icon" aria-hidden="true" /> Biblioteca</Link>.
                </p>
                <ul className="lista-metricas">
                  {sinEstimacion.map((t) => (
                    <li key={t.topicId} className="metrica-fila">
                      <div className="metrica-cabecera">
                        <strong>{t.name}</strong>
                        <span className="muted">
                          {formatearMin(t.actualMin)} · {t.blocks} {t.blocks === 1 ? 'bloque' : 'bloques'}
                        </span>
                      </div>
                    </li>
                  ))}
                </ul>
              </section>
            )}
          </>
        )}
      </main>
    </div>
  )
}
