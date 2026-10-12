import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { PorQue } from '../../../shared/components/PorQue'
import { subjectsService } from '../../subjects/services/subjectsService'
import { vocabulario, type Subject } from '../../subjects/types'
import { metricasService } from '../services/metricasService'
import type { Metricas, MetricaTema } from '../types'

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
export function MetricasPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [subjectId, setSubjectId] = useState(searchParams.get('subject') ?? '')
  const [datos, setDatos] = useState<Metricas | null>(null)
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
    metricasService
      .get(subjectId)
      .then(setDatos)
      .catch((e) => setError(getApiErrorMessage(e)))
      .finally(() => setCargando(false))
    // `setSearchParams` NO va en las deps a propósito: su identidad cambia en
    // cada render y el efecto que la usa volvería a dispararse en bucle.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [subjectId])

  const voc = vocabulario(datos?.tipo ?? 'Estudio')
  const conEstimacion = datos?.temas.filter((t) => t.estimadoMin != null) ?? []
  const sinEstimacion = datos?.temas.filter((t) => t.estimadoMin == null) ?? []

  // Escala común de la vista "Comparar": el valor más grande de todo el
  // conjunto define el 100% del eje, para que las barras sean comparables
  // entre sí y no cada una contra sí misma.
  const maximo = Math.max(
    1,
    ...conEstimacion.flatMap((t) => [t.estimadoMin ?? 0, t.realMin]),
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
  function FilaTema({ t }: { t: MetricaTema }) {
    const estimado = t.estimadoMin ?? 0
    const pct = estimado > 0 ? Math.round((t.realMin / estimado) * 100) : null
    const delta = t.realMin - estimado
    return (
      <li className="metrica-fila">
        <div className="metrica-cabecera">
          <strong>{t.nombre}</strong>
          <span className="muted">
            {formatearMin(t.realMin)} / {formatearMin(estimado)}
            {pct !== null && (
              <> · <span className={pct > 100 ? 'excedido' : ''}>{pct}%</span></>
            )}
            {delta !== 0 && (
              <> · {delta > 0 ? '+' : '−'}{formatearMin(Math.abs(delta))}</>
            )}
          </span>
        </div>
        {vista === 'progreso'
          ? <BarraProgreso estimado={estimado} real={t.realMin} />
          : <BarrasComparar estimado={estimado} real={t.realMin} />}
        <p className="muted metrica-pie">
          {t.bloques} {t.bloques === 1 ? 'bloque' : 'bloques'}
          {/* El % de logro solo tiene sentido en trabajo (en estudio no se
              declara objetivo, así que siempre sería 0). */}
          {datos?.tipo === 'Trabajo' && t.bloques > 0 && (
            <> · 🎯 {Math.round((t.logrados / t.bloques) * 100)}% con objetivo logrado</>
          )}
        </p>
      </li>
    )
  }

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">📊 Estimado vs. real</span>
      </header>

      <main className="content estrecho">
        <section className="card">
          <h2>📊 ¿Cuánto creías que tomaría?</h2>
          <p className="microtexto-pedagogico">
            Compara tu estimación con el tiempo de foco real.{' '}
            <PorQue>
              Estimar mal no se corrige con experiencia sino con <strong>contraste</strong>:
              ver el desvío es lo que reajusta el criterio para la próxima. Pasarse no es
              un fallo — es información. El tiempo real se deriva de tus bloques, no lo
              anotas tú, así que el dato no se puede maquillar.
            </PorQue>
          </p>

          <div className="metricas-controles">
            <select value={subjectId} onChange={(e) => setSubjectId(e.target.value)}>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.tipo === 'Trabajo' ? '💼 ' : '📚 '}{s.nombre}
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
              <h3>{voc.icono} {datos.subjectNombre} — total</h3>
              <div className="metrica-cabecera">
                <span className="muted">
                  {formatearMin(datos.totalRealMin)} de {formatearMin(datos.totalEstimadoMin)} estimados
                  {datos.totalEstimadoMin > 0 && (
                    <> · <span className={datos.totalRealMin > datos.totalEstimadoMin ? 'excedido' : ''}>
                      {Math.round((datos.totalRealMin / datos.totalEstimadoMin) * 100)}%
                    </span></>
                  )}
                </span>
              </div>
              {vista === 'progreso'
                ? <BarraProgreso estimado={datos.totalEstimadoMin} real={datos.totalRealMin} />
                : <BarrasComparar estimado={datos.totalEstimadoMin} real={datos.totalRealMin} />}
              <p className="muted metrica-pie">
                {datos.totalBloques} {datos.totalBloques === 1 ? 'bloque' : 'bloques'} completados
                {datos.tipo === 'Trabajo' && datos.totalBloques > 0 && (
                  <> · 🎯 {Math.round((datos.totalLogrados / datos.totalBloques) * 100)}% con objetivo logrado</>
                )}
              </p>
            </section>

            <section className="card">
              <h3>Por {voc.tema.toLowerCase()}</h3>
              {conEstimacion.length === 0 && (
                <p className="muted">
                  Ninguna {voc.tema.toLowerCase()} tiene estimación todavía. Fíjala en 📚 Biblioteca.
                </p>
              )}
              <ul className="lista-metricas">
                {conEstimacion.map((t) => <FilaTema key={t.temaId} t={t} />)}
              </ul>
            </section>

            {/* Temas sin estimar: se listan aparte para no mezclarlos con los
                que sí tienen contraste (una barra sin pista no dice nada). */}
            {sinEstimacion.length > 0 && (
              <section className="card">
                <h3>Sin estimar</h3>
                <p className="muted">
                  Estas {voc.temas.toLowerCase()} tienen tiempo real pero ninguna hipótesis contra
                  la cual compararlo. Fija su estimación en{' '}
                  <Link to={`/biblioteca?subject=${datos.subjectId}`}>📚 Biblioteca</Link>.
                </p>
                <ul className="lista-metricas">
                  {sinEstimacion.map((t) => (
                    <li key={t.temaId} className="metrica-fila">
                      <div className="metrica-cabecera">
                        <strong>{t.nombre}</strong>
                        <span className="muted">
                          {formatearMin(t.realMin)} · {t.bloques} {t.bloques === 1 ? 'bloque' : 'bloques'}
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
