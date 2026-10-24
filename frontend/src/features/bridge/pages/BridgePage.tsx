import { useEffect, useState, type ReactNode } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { bridgeService } from '../services/bridgeService'
import type { Bridge, SuggestionItem, SuggestionUrgency } from '../types'
import { BridgeIcon, CopyIcon, DoneIcon, FocusIcon, MetricsIcon, OnTimeIcon, OptionalIcon, OverdueIcon, PendingIcon, ProjectIcon, StopwatchIcon, SubjectIcon, SuggestionsIcon, WarningIcon } from '../../../shared/icons'

/** Etiqueta legible de cada urgencia (el JSON viaja con el nombre del enum). */
const URGENCIA: Record<SuggestionUrgency, { icono: ReactNode; texto: string; clase: string }> = {
  // El valor `vencido` es del contrato del puente y no se traduce; solo su etiqueta visible (D7:
  // "atrasado" suena a fecha pasada, no a fracaso). En repasos se afina en FilaSugerencia.
  vencido: { icono: <OverdueIcon className="icon" aria-hidden="true" />, texto: 'atrasado', clase: 'urgencia-vencido' },
  aTiempo: { icono: <OnTimeIcon className="icon" aria-hidden="true" />, texto: 'a tiempo', clase: 'urgencia-atiempo' },
  opcional: { icono: <OptionalIcon className="icon" aria-hidden="true" />, texto: 'opcional', clase: 'urgencia-opcional' },
}

function formatearMin(min: number): string {
  if (min < 60) return `${min} min`
  const h = Math.floor(min / 60)
  const m = min % 60
  return m === 0 ? `${h} h` : `${h} h ${m} min`
}

/**
 * Vista previa del puente (PRD Fase 10.6).
 *
 * Sirve para dos cosas: verificar la fase en el navegador, y dar una salida
 * usable ANTES de que el planificador externo exista — hoy Irving puede leer
 * aquí sus sugerencias o copiarse el JSON.
 *
 * Es SOLO LECTURA a propósito: aquí no se acepta ni se descarta nada. Quien
 * decide qué entra en el día es el planificador; Chunker solo sugiere.
 */
export function BridgePage() {
  const [datos, setDatos] = useState<Bridge | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(true)
  const [copiado, setCopiado] = useState(false)

  useEffect(() => {
    bridgeService
      .get()
      .then(setDatos)
      .catch((e) => setError(getApiErrorMessage(e)))
      .finally(() => setCargando(false))
  }, [])

  async function copiarJson() {
    if (!datos) return
    if (await copiarAlPortapapeles(JSON.stringify(datos, null, 2))) {
      setCopiado(true)
      setTimeout(() => setCopiado(false), 2500)
    }
  }

  const ev = datos?.evidencia
  const sug = datos?.sugerencias

  return (
    <div className="page">

      <main className="content width-form">
        <section className="card">
          <h2><BridgeIcon className="icon" aria-hidden="true" /> Puente al planificador</h2>
          <p className="microtexto-pedagogico">
            Lo que Chunker sugiere para mañana y lo que registró de hoy.{' '}
            <WhyBox title="¿por qué sugerir y no decidir?">
              Chunker sabe qué material se te está venciendo, pero no conoce tus compromisos,
              tus eventos fijos ni cuántas horas te quedan de verdad. Por eso entrega
              <strong> candidatos con su porqué</strong> y el que decide eres tú (o tu
              planificador). Una sugerencia ignorada no genera deuda: si sigue haciendo falta,
              mañana reaparece con más urgencia.
            </WhyBox>
          </p>

          {cargando && <p className="muted">Cargando…</p>}
          {error && <p className="error">{error}</p>}

          {datos && (
            <div className="acciones-nota">
              <button type="button" onClick={copiarJson}>
                {copiado ? <><DoneIcon className="icon" aria-hidden="true" /> Copiado</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar JSON</>}
              </button>
              <span className="muted">contrato v{datos.version}</span>
            </div>
          )}
        </section>

        {/* ------------------------- SUGERENCIAS ------------------------- */}
        {sug && (
          <section className="card">
            <h3><SuggestionsIcon className="icon" aria-hidden="true" /> Sugerencias para el {sug.fecha}</h3>
            <p className="muted">
              {sug.items.length} {sug.items.length === 1 ? 'candidato' : 'candidatos'} ·{' '}
              <strong>{formatearMin(sug.minutosTotales)}</strong> sin contar los descartables ·{' '}
              <span title={`${sug.velocidadRepaso.muestras} muestras`}>
                {sug.velocidadRepaso.segundosPorTarjeta}s por tarjeta{' '}
                {sug.velocidadRepaso.origen === 'derivado'
                  ? '(de tu historial)'
                  : '(valor de respaldo: aún no hay repasos suficientes)'}
              </span>
            </p>

            {sug.items.length === 0 && (
              <p className="muted">Nada pendiente para ese día. Disfrútalo.</p>
            )}

            <ul className="lista-sugerencias">
              {sug.items.map((s, i) => <FilaSugerencia key={i} s={s} />)}
            </ul>
          </section>
        )}

        {/* -------------------------- EVIDENCIA -------------------------- */}
        {ev && (
          <section className="card">
            <h3><MetricsIcon className="icon" aria-hidden="true" /> Lo que hiciste el {ev.fecha}</h3>

            <div className="evidencia-resumen">
              <Dato n={ev.pomodorosCompletados} etiqueta="bloques completados" />
              <Dato n={ev.minutosFocoReal} etiqueta="min de foco" />
              <Dato n={ev.minutosNotasReal} etiqueta="min de notas/cierre" />
              <Dato n={ev.tarjetasRepasadas} etiqueta="tarjetas repasadas" />
              <Dato n={ev.pendientesResueltos} etiqueta="pendientes resueltos" />
              <Dato n={ev.rondasCerradas} etiqueta="rondas cerradas" />
            </div>

            {ev.pomodorosAbandonados > 0 && (
              <p className="muted">
                <WarningIcon className="icon" aria-hidden="true" /> {ev.pomodorosAbandonados}{' '}
                {ev.pomodorosAbandonados === 1 ? 'bloque abandonado' : 'bloques abandonados'} (no
                cuentan en el tiempo de foco).
              </p>
            )}

            {Object.keys(ev.porCalificacion).length > 0 && (
              <p className="muted">
                Calificaciones:{' '}
                {Object.entries(ev.porCalificacion).map(([k, v]) => `${k}: ${v}`).join(' · ')}
              </p>
            )}

            {ev.porMateria.length > 0 ? (
              <ul className="lista-metricas">
                {ev.porMateria.map((m) => (
                  <li key={m.materiaId} className="metrica-fila">
                    <div className="metrica-cabecera">
                      <strong>
                        {m.tipoMateria === 'Trabajo' ? <ProjectIcon className="icon" aria-hidden="true" /> : <SubjectIcon className="icon" aria-hidden="true" />} {m.materia}
                      </strong>
                      <span className="muted">
                        {m.bloques} {m.bloques === 1 ? 'bloque' : 'bloques'} ·{' '}
                        {formatearMin(m.minutosFocoReal)}
                        {m.bloquesLogrados !== null && <> · <FocusIcon className="icon" aria-hidden="true" /> {m.bloquesLogrados} con objetivo logrado</>}
                      </span>
                    </div>
                    {m.objetivo && <p className="muted"><FocusIcon className="icon" aria-hidden="true" /> {m.objetivo}</p>}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="muted">Sin bloques completados ese día.</p>
            )}

            <p className="muted">
              <PendingIcon className="icon" aria-hidden="true" /> {ev.pendientesAbiertos} pendientes abiertos en total (estado actual, no del día).
            </p>
          </section>
        )}
      </main>
    </div>
  )
}

function Dato({ n, etiqueta }: { n: number; etiqueta: string }) {
  return (
    <div className="stat">
      <span className="stat-numero">{n}</span>
      <span className="muted">{etiqueta}</span>
    </div>
  )
}

/** Una sugerencia con su porqué. El `motivo` se muestra tal cual: no se interpreta. */
function FilaSugerencia({ s }: { s: SuggestionItem }) {
  const u = URGENCIA[s.urgencia] ?? URGENCIA.opcional
  // QUÉ: en una sugerencia de repaso la urgencia alta se lee "Repaso atrasado"; en las demás, "atrasado".
  // POR QUÉ: nombra qué está atrasado sin repetir "repaso" donde el título ya lo dice (spec ui-language, D7).
  const etiqueta = s.urgencia === 'vencido' && s.tipo === 'repaso' ? 'Repaso atrasado' : u.texto
  return (
    <li className={`sugerencia ${s.descartable ? 'descartable' : ''}`}>
      <div className="sugerencia-cabecera">
        <strong>{s.titulo}</strong>
        <span className={`chip ${u.clase}`}>{u.icono} {etiqueta}</span>
      </div>
      <p className="sugerencia-motivo">{s.motivo}</p>
      <p className="muted sugerencia-pie">
        {s.minutosEstimados !== null && <><StopwatchIcon className="icon" aria-hidden="true" /> ~{formatearMin(s.minutosEstimados)} · </>}
        🧠 {s.tecnica}
        {s.descartable && <> · se puede saltar sin costo</>}
      </p>
    </li>
  )
}
