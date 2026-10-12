import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { Metafora } from '../../../shared/components/Metafora'
import { PorQue } from '../../../shared/components/PorQue'
import { TextoConCodigo } from '../../../shared/components/TextoConCodigo'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { useSpeechToText } from '../../notes/hooks/useSpeechToText'
import { studyService } from '../../study/services/studyService'
import type { HardStartTopic } from '../../study/types'
import { rondasService } from '../services/rondasService'
import type { RondaDetalle, RondaResumen, ResultadoRonda } from '../types'

const MAX_TEMAS = 3

/**
 * Rondas de práctica de entrevista (PRD Fase 6). Simulacro: escribes tu
 * respuesta de memoria, revelas la oficial, y al cerrar exportas todo para que
 * Claude lo evalúe. NO califica SM-2 (eso vive en /repaso): son actividades
 * distintas a propósito.
 */
export function RondasPage() {
  const [vista, setVista] = useState<'config' | 'activa' | 'detalle'>('config')

  // --- Configuración
  const [temas, setTemas] = useState<HardStartTopic[]>([])
  const [seleccion, setSeleccion] = useState<string[]>([])
  const [tamano, setTamano] = useState<10 | 15>(15)
  const [turbo, setTurbo] = useState(false)
  const [historial, setHistorial] = useState<RondaResumen[]>([])
  const [abierta, setAbierta] = useState<RondaDetalle | null>(null)

  // --- Ronda activa / detalle
  const [ronda, setRonda] = useState<RondaDetalle | null>(null)
  const [idx, setIdx] = useState(0)
  const [revelada, setRevelada] = useState(false)
  const [miTexto, setMiTexto] = useState('')
  const [mdCopiado, setMdCopiado] = useState(false)
  // Fase 11.4: dos copiados distintos, cada uno con su propio acuse.
  const [promptCopiado, setPromptCopiado] = useState(false)

  // --- Fase 11.2: marcas de problema de la tarjeta abierta.
  const [malPregunta, setMalPregunta] = useState(false)
  const [malMetafora, setMalMetafora] = useState(false)
  const [observacion, setObservacion] = useState('')
  const hayMarca = malPregunta || malMetafora

  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(false)

  // Dictado: reutiliza el hook de Web Speech de las notas (PRD 6.2).
  const dictado = useSpeechToText((t) => setMiTexto((prev) => (prev ? `${prev} ${t}` : t)))

  useEffect(() => {
    studyService.getHardStart().then((t) => setTemas(t.filter((x) => x.notas > 0))).catch((e) => setError(getApiErrorMessage(e)))
    rondasService.list().then(setHistorial).catch(() => setHistorial([]))
    rondasService.getAbierta().then(setAbierta).catch(() => setAbierta(null))
  }, [])

  function alternarTema(id: string) {
    setSeleccion((prev) => {
      if (prev.includes(id)) return prev.filter((x) => x !== id)
      if (prev.length >= MAX_TEMAS) return prev
      return [...prev, id]
    })
  }

  function abrirItem(r: RondaDetalle, i: number) {
    setIdx(i)
    setRevelada(false)
    setMiTexto(r.items[i]?.miRespuesta ?? '')
    // Las marcas son POR TARJETA: si no se recargaran aquí, al pasar a la
    // siguiente se arrastrarían las de la anterior y marcarías tarjetas sanas.
    setMalPregunta(r.items[i]?.preguntaConProblema ?? false)
    setMalMetafora(r.items[i]?.metaforaConProblema ?? false)
    setObservacion(r.items[i]?.observacion ?? '')
  }

  async function empezar() {
    setError(null)
    setCargando(true)
    try {
      const r = await rondasService.crear({ temaIds: seleccion, turbo, tamano })
      setRonda(r)
      abrirItem(r, 0)
      setVista('activa')
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setCargando(false)
    }
  }

  function retomar() {
    if (!abierta) return
    setRonda(abierta)
    // Reanudar en la primera pendiente (o al inicio si ya están todas).
    const primeraPendiente = abierta.items.findIndex((i) => !i.miRespuesta)
    abrirItem(abierta, primeraPendiente >= 0 ? primeraPendiente : 0)
    setVista('activa')
  }

  const item = ronda?.items[idx] ?? null

  /**
   * ÚNICO punto de guardado de una respuesta. Existe porque el endpoint
   * reemplaza la fila entera: si "La saqué" mandara solo el resultado, borraría
   * las marcas de problema recién puestas (la trampa #13 otra vez — un campo
   * omitido es un borrado silencioso). Cada llamada envía el estado COMPLETO y
   * el patch solo dice qué cambia en esta acción.
   */
  async function guardar(patch: {
    resultado?: ResultadoRonda | null
    preguntaConProblema?: boolean
    metaforaConProblema?: boolean
    observacion?: string
  }) {
    if (!ronda || !item?.cardId) return
    const marcaPregunta = patch.preguntaConProblema ?? malPregunta
    const marcaMetafora = patch.metaforaConProblema ?? malMetafora
    const obs = patch.observacion ?? observacion
    const resultado = patch.resultado !== undefined ? patch.resultado : (item.resultado ?? null)

    await rondasService.guardarRespuesta(ronda.id, {
      cardId: item.cardId,
      miRespuesta: miTexto.trim(),
      resultado,
      preguntaConProblema: marcaPregunta,
      metaforaConProblema: marcaMetafora,
      observacion: obs.trim() === '' ? null : obs.trim(),
    })

    setRonda({
      ...ronda,
      items: ronda.items.map((it, i) =>
        i === idx
          ? {
              ...it,
              miRespuesta: miTexto.trim(),
              resultado,
              preguntaConProblema: marcaPregunta,
              metaforaConProblema: marcaMetafora,
              observacion: obs.trim() === '' ? null : obs.trim(),
            }
          : it,
      ),
    })
  }

  async function revelar() {
    if (!ronda || !item) return
    if (!miTexto.trim()) {
      setError('Escribe tu respuesta antes de revelar (recuerdo activo: primero de memoria).')
      return
    }
    setError(null)
    if (dictado.escuchando) dictado.detener()
    try {
      await guardar({})
      setRevelada(true)
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function marcar(resultado: ResultadoRonda) {
    try {
      await guardar({ resultado })
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  /** Fase 11.2: alterna una casilla de problema y persiste de inmediato. */
  async function alternarMarca(cual: 'pregunta' | 'metafora') {
    const nuevo = cual === 'pregunta' ? !malPregunta : !malMetafora
    if (cual === 'pregunta') setMalPregunta(nuevo)
    else setMalMetafora(nuevo)
    try {
      await guardar(cual === 'pregunta' ? { preguntaConProblema: nuevo } : { metaforaConProblema: nuevo })
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  function siguiente() {
    if (!ronda) return
    if (idx + 1 < ronda.items.length) abrirItem(ronda, idx + 1)
  }

  async function terminar() {
    if (!ronda) return
    setCargando(true)
    try {
      const cerrada = await rondasService.cerrar(ronda.id)
      setRonda(cerrada)
      setVista('detalle')
      rondasService.list().then(setHistorial).catch(() => {})
      setAbierta(null)
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setCargando(false)
    }
  }

  async function abrirDetalle(id: string) {
    setError(null)
    try {
      setRonda(await rondasService.get(id))
      setVista('detalle')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  /**
   * Fase 11.4: dos copiados con propósitos distintos.
   * - conPrompt: instrucciones + ronda en un solo pegado, para evaluar.
   * - sin prompt: el markdown pelado, para archivar o para Obsidian.
   * El texto del prompt lo arma el BACKEND (no se duplica aquí — D-51).
   */
  async function copiar(conPrompt: boolean) {
    if (!ronda) return
    try {
      const md = await rondasService.getMarkdown(ronda.id, conPrompt)
      const ok = await copiarAlPortapapeles(md.contenido)
      if (!ok) return
      if (conPrompt) {
        setPromptCopiado(true)
        setTimeout(() => setPromptCopiado(false), 2500)
      } else {
        setMdCopiado(true)
        setTimeout(() => setMdCopiado(false), 2500)
      }
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  // ------------------------------ Vista: activa ------------------------------
  if (vista === 'activa' && ronda && item) {
    const esUltima = idx + 1 >= ronda.items.length
    return (
      <div className="page">
        <header className="topbar">
          <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
          <span className="muted">{turbo || ronda.modo === 'Turbo' ? '⚡ Turbo' : '🎤 Ronda'} · {idx + 1}/{ronda.items.length}</span>
        </header>
        <main className="content estrecho centrado">
          <p className="chip contexto-chip">🎯 {ronda.temas.join(' · ')}</p>
          <div className="card tarjeta-repaso">
            <p className="chip contexto-chip">
              <span className="subject-color" style={{ backgroundColor: item.materiaColor ?? '#64748b' }} />
              {item.materiaNombre} · {item.temaNombre}
            </p>
            <p className="pregunta">{item.pregunta}</p>

            {!revelada ? (
              <>
                <label className="muted">Tu respuesta (de memoria):</label>
                <textarea
                  className="ronda-textarea"
                  value={miTexto}
                  onChange={(e) => setMiTexto(e.target.value)}
                  rows={5}
                  placeholder="Escribe lo que recuerdes antes de ver la respuesta oficial…"
                />
                {dictado.soportado && (
                  <button type="button" className="ghost pequeno" onClick={dictado.escuchando ? dictado.detener : dictado.iniciar}>
                    {dictado.escuchando ? '⏹ Detener dictado' : '🎙 Dictar'}
                  </button>
                )}
                {dictado.interim && <p className="muted">{dictado.interim}…</p>}
                <button onClick={revelar}>Revelar respuesta oficial</button>
              </>
            ) : (
              <>
                <div className="ronda-comparacion">
                  <div>
                    <h4>✅ Oficial</h4>
                    <TextoConCodigo texto={item.respuesta} className="respuesta" />
                  </div>
                  <div>
                    <h4>✍️ La mía</h4>
                    <TextoConCodigo texto={item.miRespuesta ?? ''} className="respuesta mia" />
                  </div>
                </div>
                {/* Fase 7.5: metáfora tras revelar, colapsada. */}
                <Metafora texto={item.metafora} />
                <div className="ronda-automarcado">
                  <span className="muted">¿Cómo te fue? (opcional)</span>
                  <button className={`ghost pequeno ${item.resultado === 'Saque' ? 'activo' : ''}`} onClick={() => marcar('Saque')}>👍 La saqué</button>
                  <button className={`ghost pequeno ${item.resultado === 'Falle' ? 'activo' : ''}`} onClick={() => marcar('Falle')}>👎 La fallé</button>
                </div>

                {/* Fase 11.2: reportar que el problema es de la TARJETA, no mío.
                    Solo aparece DESPUÉS de revelar: antes de ver la respuesta
                    oficial no puedes juzgar la pregunta, solo tu ignorancia —
                    y tener la casilla a mano invita a culpar a la tarjeta para
                    no admitir el fallo. */}
                <div className="ronda-reporte">
                  <label>
                    <input
                      type="checkbox"
                      checked={malPregunta}
                      onChange={() => alternarMarca('pregunta')}
                    />{' '}
                    La pregunta está mal
                  </label>
                  <label
                    className={item.metafora ? '' : 'deshabilitado'}
                    title={
                      item.metafora
                        ? 'La analogía no ayuda o induce a error'
                        : 'Esta tarjeta no tiene metáfora'
                    }
                  >
                    <input
                      type="checkbox"
                      checked={malMetafora}
                      disabled={!item.metafora}
                      onChange={() => alternarMarca('metafora')}
                    />{' '}
                    La metáfora no me sirve
                  </label>

                  {/* El campo solo existe si hay algo que explicar: cero
                      fricción cuando no hay nada que reportar. */}
                  {hayMarca && (
                    <input
                      className="ronda-observacion"
                      value={observacion}
                      maxLength={500}
                      placeholder="¿Qué le ves de malo? (opcional)"
                      onChange={(e) => setObservacion(e.target.value)}
                      onBlur={() => guardar({ observacion }).catch((e) => setError(getApiErrorMessage(e)))}
                    />
                  )}
                </div>
                {esUltima ? (
                  <button onClick={terminar} disabled={cargando}>{cargando ? 'Cerrando…' : '🏁 Terminar ronda'}</button>
                ) : (
                  <button onClick={siguiente}>Siguiente ▶</button>
                )}
              </>
            )}
          </div>
          {error && <p className="error">{error}</p>}
          <button className="ghost pequeno" onClick={terminar} disabled={cargando}>Terminar y cerrar ahora</button>
        </main>
      </div>
    )
  }

  // ------------------------------ Vista: detalle ------------------------------
  if (vista === 'detalle' && ronda) {
    const respondidas = ronda.items.filter((i) => i.miRespuesta).length
    return (
      <div className="page">
        <header className="topbar">
          <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
          <span className="muted">📄 Detalle de ronda</span>
        </header>
        <main className="content estrecho">
          {ronda.cerradaAt && (
            <section className="card banner-evaluar">
              <strong>✅ Ronda lista para evaluar</strong>
              <p className="muted">Cópiala y pégasela a Claude AHORA — el feedback consolida mejor recién terminada.</p>
              <div className="acciones-nota">
                <button onClick={() => copiar(true)}>
                  {promptCopiado ? '✅ Copiado' : '📋 Copiar para evaluar'}
                </button>
                <button className="ghost pequeno" onClick={() => copiar(false)}>
                  {mdCopiado ? '✅ Copiado' : '📋 Copiar solo la ronda'}
                </button>
              </div>
            </section>
          )}
          <section className="card">
            <h2>🎤 Ronda del {ronda.fecha}</h2>
            <p className="muted">{ronda.modo} · {ronda.temas.join(' · ')} · {respondidas}/{ronda.items.length} respondidas</p>
            <ol className="ronda-detalle-lista">
              {ronda.items.map((it, i) => (
                <li key={it.respuestaId}>
                  <p className="pregunta-mini">{i + 1}. {it.pregunta}</p>
                  <p className="muted"><strong>Oficial:</strong></p>
                  <TextoConCodigo texto={it.respuesta} className="respuesta" />
                  <p className="respuesta mia"><strong>La mía:</strong> {it.miRespuesta ?? <em>(sin responder)</em>}
                    {it.resultado && <span className="chip"> {it.resultado === 'Saque' ? '👍' : '👎'} {it.resultado}</span>}
                  </p>
                  <Metafora texto={it.metafora} />
                </li>
              ))}
            </ol>
            {error && <p className="error">{error}</p>}
            <button className="ghost" onClick={() => setVista('config')}>← Volver a rondas</button>
          </section>
        </main>
      </div>
    )
  }

  // ------------------------------ Vista: config ------------------------------
  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">🎤 Rondas de práctica</span>
      </header>
      <main className="content estrecho">
        {abierta && (
          <section className="card banner-evaluar">
            <strong>⏸ Tienes una ronda a medias</strong>
            <p className="muted">Del {abierta.fecha} · {abierta.items.filter((i) => i.miRespuesta).length}/{abierta.items.length} respondidas.</p>
            <button onClick={retomar}>▶ Retomar ronda</button>
          </section>
        )}

        <section className="card">
          <h2>🎤 Nueva ronda</h2>
          <p className="microtexto-pedagogico">
            Elige 1 tema (o 2–3 para mezclar) y responde de memoria antes de ver la oficial.{' '}
            <PorQue>
              Escribir tu respuesta ANTES de verla es recuerdo activo (pilar 2): recuperar de memoria
              fija más que releer. Una ronda cabe en un Pomodoro; el juicio de si acertaste lo da
              Claude fuera, con el markdown que exportas.
            </PorQue>
          </p>

          <ul className="lista-temas-intercalar">
            {temas.map((t) => (
              <li key={t.topicId}>
                <label className="check">
                  <input
                    type="checkbox"
                    checked={seleccion.includes(t.topicId)}
                    disabled={!seleccion.includes(t.topicId) && seleccion.length >= MAX_TEMAS}
                    onChange={() => alternarTema(t.topicId)}
                  />
                  {t.subjectNombre} · <strong>{t.topicNombre}</strong>{' '}
                  <span className="muted">({t.notas} {t.notas === 1 ? 'nota' : 'notas'})</span>
                </label>
              </li>
            ))}
          </ul>
          {temas.length === 0 && <p className="muted">Aún no hay temas con notas. Pega un banco en 🏦 Bancos o crea tarjetas.</p>}

          <div className="ronda-opciones">
            <label className={turbo ? 'muted tachado' : ''}>
              Tamaño:{' '}
              <select value={tamano} onChange={(e) => setTamano(Number(e.target.value) as 10 | 15)} disabled={turbo}>
                <option value={10}>10 preguntas</option>
                <option value={15}>15 preguntas</option>
              </select>
            </label>
            <label className="check">
              <input type="checkbox" checked={turbo} onChange={(e) => setTurbo(e.target.checked)} />
              ⚡ Turbo (todas, ignora la agenda)
            </label>
          </div>

          {turbo && (
            <p className="microtexto-pedagogico">
              <PorQue titulo="⚡ ¿cuándo usar Turbo?">
                El turbo sirve para un evento cercano; su efecto dura semanas, no meses. No reemplaza
                el espaciado, y no lo uses la noche anterior: la consolidación ocurre durmiendo.
              </PorQue>
            </p>
          )}

          {error && <p className="error">{error}</p>}

          <button onClick={empezar} disabled={cargando || seleccion.length === 0}>
            {cargando ? 'Preparando…' : turbo ? '⚡ Empezar Turbo' : `🎤 Empezar ronda (${seleccion.length || '—'} ${seleccion.length === 1 ? 'tema' : 'temas'})`}
          </button>
        </section>

        {historial.length > 0 && (
          <section className="card">
            <h2>🕘 Rondas anteriores</h2>
            <ul className="ronda-historial">
              {historial.map((r) => (
                <li key={r.id}>
                  <button className="link-como-boton" onClick={() => abrirDetalle(r.id)}>
                    {r.fecha} · {r.modo} · {r.temas.join(', ')}
                  </button>
                  <span className="muted"> — {r.respondidas}/{r.total} {r.cerradaAt ? '· cerrada' : '· abierta'}</span>
                </li>
              ))}
            </ul>
          </section>
        )}
      </main>
    </div>
  )
}
