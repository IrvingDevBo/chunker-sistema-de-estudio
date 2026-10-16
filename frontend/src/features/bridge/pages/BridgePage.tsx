import { useEffect, useState } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { WhyBox } from '../../../shared/components/WhyBox'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { bridgeService } from '../services/bridgeService'
import type { Bridge, SuggestionItem, SuggestionUrgency } from '../types'

/** Etiqueta legible de cada urgencia (el JSON viaja con el nombre del enum). */
const URGENCIA: Record<SuggestionUrgency, { texto: string; clase: string }> = {
  vencido: { texto: '🔴 vencido', clase: 'urgencia-vencido' },
  aTiempo: { texto: '🟡 a tiempo', clase: 'urgencia-atiempo' },
  opcional: { texto: '⚪ opcional', clase: 'urgencia-opcional' },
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
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">🔗 Puente</span>
        <ThemeToggle />
      </header>

      <main className="content estrecho">
        <section className="card">
          <h2>🔗 Puente al planificador</h2>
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
                {copiado ? '✅ Copiado' : '📋 Copiar JSON'}
              </button>
              <span className="muted">contrato v{datos.version}</span>
            </div>
          )}
        </section>

        {/* ------------------------- SUGERENCIAS ------------------------- */}
        {sug && (
          <section className="card">
            <h3>📋 Sugerencias para el {sug.fecha}</h3>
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
            <h3>📊 Lo que hiciste el {ev.fecha}</h3>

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
                ⚠️ {ev.pomodorosAbandonados}{' '}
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
                        {m.tipoMateria === 'Trabajo' ? '💼 ' : '📚 '}{m.materia}
                      </strong>
                      <span className="muted">
                        {m.bloques} {m.bloques === 1 ? 'bloque' : 'bloques'} ·{' '}
                        {formatearMin(m.minutosFocoReal)}
                        {m.bloquesLogrados !== null && <> · 🎯 {m.bloquesLogrados} con objetivo logrado</>}
                      </span>
                    </div>
                    {m.objetivo && <p className="muted">🎯 {m.objetivo}</p>}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="muted">Sin bloques completados ese día.</p>
            )}

            <p className="muted">
              📌 {ev.pendientesAbiertos} pendientes abiertos en total (estado actual, no del día).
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
  return (
    <li className={`sugerencia ${s.descartable ? 'descartable' : ''}`}>
      <div className="sugerencia-cabecera">
        <strong>{s.titulo}</strong>
        <span className={`chip ${u.clase}`}>{u.texto}</span>
      </div>
      <p className="sugerencia-motivo">{s.motivo}</p>
      <p className="muted sugerencia-pie">
        {s.minutosEstimados !== null && <>⏱️ ~{formatearMin(s.minutosEstimados)} · </>}
        🧠 {s.tecnica}
        {s.descartable && <> · se puede saltar sin costo</>}
      </p>
    </li>
  )
}
