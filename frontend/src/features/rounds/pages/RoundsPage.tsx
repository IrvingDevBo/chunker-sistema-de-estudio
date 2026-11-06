import { FocusSignal } from '../../../shared/focus/FocusSignal'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useHideAppNavigation } from '../../../shared/navigation/NavigationVisibilityContext'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { Metaphor } from '../../../shared/components/Metaphor'
import { WhyBox } from '../../../shared/components/WhyBox'
import { TextWithCode } from '../../../shared/components/TextWithCode'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { useSpeechToText } from '../../notes/hooks/useSpeechToText'
import { studyService } from '../../study/services/studyService'
import type { HardStartTopic } from '../../study/types'
import { roundsService } from '../services/roundsService'
import { RoundReviewWithAi } from '../components/RoundReviewWithAi'
import { CardPicker } from '../components/CardPicker'
import { ConnectionPrompt } from '../components/ConnectionPrompt'
import type { RoundDetail, RoundSummary, RoundResult } from '../types'
import { subjectColorStyle } from '../../../shared/subjectColor/subjectColor'
import { BanksIcon, ClosureIcon, CopyIcon, DictateIcon, DoneIcon, FocusIcon, HistoryIcon, HitIcon, MissIcon, PauseIcon, RoundIcon, StopIcon, TurboIcon, WriteIcon } from '../../../shared/icons'

const MAX_TEMAS = 3

/** Preferencia de tamaño de ronda: se recuerda el último elegido en este navegador (mismo patrón que el modo del Setup). */
const TAMANO_KEY = 'chunker_tamano_ronda'

/** Lee el tamaño guardado; cualquier valor que no sea 10|15 cae en 15. */
function leerTamanoGuardado(): 10 | 15 {
  return localStorage.getItem(TAMANO_KEY) === '10' ? 10 : 15
}

/**
 * Rondas de práctica de entrevista (PRD Fase 6). Simulacro: escribes tu
 * respuesta de memoria, revelas la oficial, y al cerrar exportas todo para que
 * Claude lo evalúe. NO califica SM-2 (eso vive en /repaso-espaciado): son actividades
 * distintas a propósito.
 */
export function RoundsPage() {
  const [vista, setVista] = useState<'config' | 'activa' | 'detalle'>('config')

  // --- Configuración
  const [temas, setTemas] = useState<HardStartTopic[]>([])
  // Tarea 3.2: abierta desde una materia (?subject=) muestra solo sus temas.
  const [searchParams] = useSearchParams()
  const materiaId = searchParams.get('subject')
  const temasVisibles = materiaId ? temas.filter((t) => t.subjectId === materiaId) : temas
  const [seleccion, setSeleccion] = useState<string[]>([])
  const [size, setSize] = useState<10 | 15>(leerTamanoGuardado)
  const [turbo, setTurbo] = useState(false)
  // A1a (spec practice-card-selection): además de armar por temas, elegir tarjeta por tarjeta.
  const [modoRonda, setModoRonda] = useState<'temas' | 'tarjetas'>('temas')
  // D14 (QUÉ): tarjetas disponibles en los temas elegidos. POR QUÉ: si pides 15 y hay 3,
  // la ronda tendrá 3; avisarlo antes evita la sorpresa de una ronda más corta de lo esperado.
  // Turbo toma todas las tarjetas, así que ahí el tamaño no aplica y no se avisa.
  const tarjetasDisponibles = temas
    .filter((t) => seleccion.includes(t.topicId))
    .reduce((n, t) => n + (t.cards ?? 0), 0)
  const rondaMasCorta = !turbo && tarjetasDisponibles > 0 && size > tarjetasDisponibles
  const [historial, setHistorial] = useState<RoundSummary[]>([])
  const [abierta, setAbierta] = useState<RoundDetail | null>(null)

  // --- Ronda activa / detalle
  const [ronda, setRonda] = useState<RoundDetail | null>(null)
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
    studyService.getHardStart().then((t) => setTemas(t.filter((x) => x.notes > 0))).catch((e) => setError(getApiErrorMessage(e)))
    roundsService.list().then(setHistorial).catch(() => setHistorial([]))
    roundsService.getOpen().then(setAbierta).catch(() => setAbierta(null))
  }, [])

  function alternarTema(id: string) {
    setSeleccion((prev) => {
      if (prev.includes(id)) return prev.filter((x) => x !== id)
      if (prev.length >= MAX_TEMAS) return prev
      return [...prev, id]
    })
  }

  function abrirItem(r: RoundDetail, i: number) {
    setIdx(i)
    setRevelada(false)
    setMiTexto(r.items[i]?.myAnswer ?? '')
    // Las marcas son POR TARJETA: si no se recargaran aquí, al pasar a la
    // siguiente se arrastrarían las de la anterior y marcarías tarjetas sanas.
    setMalPregunta(r.items[i]?.questionFlagged ?? false)
    setMalMetafora(r.items[i]?.metaphorFlagged ?? false)
    setObservacion(r.items[i]?.remark ?? '')
  }

  async function empezar() {
    setError(null)
    setCargando(true)
    try {
      const r = await roundsService.create({ topicIds: seleccion, turbo, size })
      setRonda(r)
      abrirItem(r, 0)
      setVista('activa')
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setCargando(false)
    }
  }

  async function empezarConTarjetas(cardIds: string[]) {
    setError(null)
    setCargando(true)
    try {
      const r = await roundsService.create({ topicIds: [], turbo: false, size, cardIds })
      setRonda(r)
      abrirItem(r, 0)
      setVista('activa')
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setCargando(false)
    }
  }

  /** Cierre de ronda: arma una ronda nueva con TODAS las tarjetas de esta, barajadas. */
  async function practicarDeNuevo() {
    if (!ronda) return
    setError(null)
    setCargando(true)
    try {
      const nueva = await roundsService.repeat(ronda.id)
      setRonda(nueva)
      abrirItem(nueva, 0)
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
    const primeraPendiente = abierta.items.findIndex((i) => !i.myAnswer)
    abrirItem(abierta, primeraPendiente >= 0 ? primeraPendiente : 0)
    setVista('activa')
  }

  const item = ronda?.items[idx] ?? null

  // Ocultar la barra en sesión (polish-header-and-vocabulary, D5). QUÉ: solo con una ronda abierta
  // respondiéndose (vista activa); no en la configuración ni en el detalle/historial. POR QUÉ: la
  // ronda es recuperación activa y ya tiene su propia salida ("Terminar y cerrar ahora").
  useHideAppNavigation(vista === 'activa' && ronda != null && item != null)

  /**
   * ÚNICO punto de guardado de una respuesta. Existe porque el endpoint
   * reemplaza la fila entera: si "La saqué" mandara solo el resultado, borraría
   * las marcas de problema recién puestas (la trampa #13 otra vez — un campo
   * omitido es un borrado silencioso). Cada llamada envía el estado COMPLETO y
   * el patch solo dice qué cambia en esta acción.
   */
  async function guardar(patch: {
    resultado?: RoundResult | null
    preguntaConProblema?: boolean
    metaforaConProblema?: boolean
    observacion?: string
  }) {
    if (!ronda || !item?.cardId) return
    const marcaPregunta = patch.preguntaConProblema ?? malPregunta
    const marcaMetafora = patch.metaforaConProblema ?? malMetafora
    const obs = patch.observacion ?? observacion
    const resultado = patch.resultado !== undefined ? patch.resultado : (item.result ?? null)

    await roundsService.saveAnswer(ronda.id, {
      cardId: item.cardId,
      myAnswer: miTexto.trim(),
      result: resultado,
      questionFlagged: marcaPregunta,
      metaphorFlagged: marcaMetafora,
      remark: obs.trim() === '' ? null : obs.trim(),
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

  async function marcar(resultado: RoundResult) {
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
      const cerrada = await roundsService.close(ronda.id)
      setRonda(cerrada)
      setVista('detalle')
      roundsService.list().then(setHistorial).catch(() => {})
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
      setRonda(await roundsService.get(id))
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
      const md = await roundsService.getMarkdown(ronda.id, conPrompt)
      const ok = await copiarAlPortapapeles(md.content)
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
        <main className="content width-form centrado">
          <p className="chip contexto-chip"><FocusIcon className="icon" aria-hidden="true" /> {ronda.topics.join(' · ')}</p>
          <div className="card tarjeta-repaso">
            {/* Progreso dentro de la tarjeta (app-navigation): sin cabecera propia, el "n de N" vive aquí. */}
            <p className="muted progreso-tarjeta">{turbo || ronda.mode === 'Turbo' ? <><TurboIcon className="icon" aria-hidden="true" /> Turbo</> : <><RoundIcon className="icon" aria-hidden="true" /> Ronda</>} · {idx + 1} de {ronda.items.length}</p>
            {/* Señal de enfoque: solo mientras se recupera; se va al revelar. */}
            {!revelada && <FocusSignal />}
            <p className="chip contexto-chip subject-tint" style={subjectColorStyle(item.subjectColor)}>
              {item.subjectName} · {item.topicName}
            </p>
            <p className="pregunta">{item.question}</p>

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
                  <button type="button" className="secundario pequeno" onClick={dictado.escuchando ? dictado.detener : dictado.iniciar}>
                    {dictado.escuchando ? <><StopIcon className="icon" aria-hidden="true" /> Detener dictado</> : <><DictateIcon className="icon" aria-hidden="true" /> Dictar</>}
                  </button>
                )}
                {dictado.interim && <p className="muted">{dictado.interim}…</p>}
                <button onClick={revelar}>Revelar respuesta oficial</button>
              </>
            ) : (
              <>
                <div className="ronda-comparacion">
                  <div>
                    <h4><DoneIcon className="icon" aria-hidden="true" /> Oficial</h4>
                    <TextWithCode texto={item.answer} className="respuesta" />
                  </div>
                  <div>
                    <h4><WriteIcon className="icon" aria-hidden="true" /> La mía</h4>
                    <TextWithCode texto={item.myAnswer ?? ''} className="respuesta mia" />
                  </div>
                </div>
                {/* Fase 7.5: metáfora tras revelar, colapsada. */}
                <Metaphor texto={item.metaphor} />
                <div className="ronda-automarcado">
                  <span className="muted">¿Cómo te fue? (opcional)</span>
                  <button className={`pequeno ${item.result === 'Saque' ? '' : 'secundario'}`} onClick={() => marcar('Saque')}><HitIcon className="icon" aria-hidden="true" /> La saqué</button>
                  <button className={`pequeno ${item.result === 'Falle' ? '' : 'secundario'}`} onClick={() => marcar('Falle')}><MissIcon className="icon" aria-hidden="true" /> La fallé</button>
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
                    className={item.metaphor ? '' : 'deshabilitado'}
                    title={
                      item.metaphor
                        ? 'La analogía no ayuda o induce a error'
                        : 'Esta tarjeta no tiene metáfora'
                    }
                  >
                    <input
                      type="checkbox"
                      checked={malMetafora}
                      disabled={!item.metaphor}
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
                  <button onClick={terminar} disabled={cargando}>{cargando ? 'Cerrando…' : <><ClosureIcon className="icon" aria-hidden="true" /> Terminar ronda</>}</button>
                ) : (
                  <button onClick={siguiente}>Siguiente ▶</button>
                )}
              </>
            )}
          </div>
          {error && <p className="error">{error}</p>}
          <button className="secundario pequeno" onClick={terminar} disabled={cargando}>Terminar y cerrar ahora</button>
        </main>
      </div>
    )
  }

  // ------------------------------ Vista: detalle ------------------------------
  if (vista === 'detalle' && ronda) {
    const respondidas = ronda.items.filter((i) => i.myAnswer).length
    return (
      <div className="page">
        <main className="content width-form">
          {ronda.closedAt && (
            /* CIERRE DE LA PRÁCTICA. QUÉ: secuencia corta de pasos que cierran el ciclo. El paso
               final YA NO empuja a "Calificá en repaso" (change separar-practica-y-repaso-espaciado,
               decisión 6): calificar tarjetas respondidas hace minutos infla los intervalos con
               memoria fresca —ilusión de competencia, LHTL ficha 6—. Lo que corresponde al cerrar
               la práctica es APROBAR el tema si ya está listo (desde su materia), no ir a calificar. */
            <section className="card banner-evaluar" aria-label="Cierra la ronda">
              <strong><DoneIcon className="icon" aria-hidden="true" /> Práctica lista para evaluar</strong>
              <ol className="cierre-ronda-pasos">
                <li>
                  <p className="muted">Cópiala y pégasela a Claude AHORA — el feedback consolida mejor recién terminada.</p>
                  <div className="acciones-nota">
                    <button onClick={() => copiar(true)}>
                      {promptCopiado ? <><DoneIcon className="icon" aria-hidden="true" /> Copiado</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar para evaluar</>}
                    </button>
                    <button className="secundario pequeno" onClick={() => copiar(false)}>
                      {mdCopiado ? <><DoneIcon className="icon" aria-hidden="true" /> Copiado</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar solo la ronda</>}
                    </button>
                  </div>
                </li>
                <li className="cierre-ronda-final">
                  <p className="muted">
                    Practicar no mueve el calendario del repaso: puedes machacar estas tarjetas a
                    diario sin consecuencias. Cuando ya las respondas bien, <strong>aprueba el tema</strong>{' '}
                    desde su materia y recién ahí entran al repaso espaciado.
                  </p>
                  {/* METODOLOGÍA (LHTL ficha 6): aprobar es deliberado; no se califica con memoria fresca. */}
                  <p className="microtexto-pedagogico cierre-ronda-metodo">
                    Aprobar el tema es un gesto deliberado, no automático: así una tarjeta que todavía
                    no sabes no entra al repaso espaciado solo porque la acabas de ver.
                  </p>
                </li>
                <li className="practicar-de-nuevo">
                  {/* Practicar de nuevo: acción del cierre, con o sin mejoras importadas. El aviso es una
                      sugerencia, no bloquea el botón. */}
                  <p className="muted">Mejor tras un descanso o mañana: practicar con la memoria fresca engaña.</p>
                  <button type="button" onClick={practicarDeNuevo} disabled={cargando}>
                    Practicar de nuevo
                  </button>
                </li>
              </ol>
            </section>
          )}
          {/* Revisar con IA al cerrar (spec ai-tutor-review): selección sembrada con falladas y
              marcadas, copia el prompt de selección y monta el importador para pegar el resultado. */}
          {ronda.closedAt && (
            <RoundReviewWithAi items={ronda.items} />
          )}
          <section className="card">
            <h2><RoundIcon className="icon" aria-hidden="true" /> Ronda del {ronda.date}</h2>
            <p className="muted">{ronda.mode} · {ronda.topics.join(' · ')} · {respondidas}/{ronda.items.length} respondidas</p>
            <ol className="ronda-detalle-lista">
              {ronda.items.map((it, i) => (
                <li key={it.answerId}>
                  <p className="pregunta-mini">{i + 1}. {it.question}</p>
                  <p className="muted"><strong>Oficial:</strong></p>
                  <TextWithCode texto={it.answer} className="respuesta" />
                  <p className="respuesta mia"><strong>La mía:</strong> {it.myAnswer ?? <em>(sin responder)</em>}
                    {it.result && <span className="chip"> {it.result === 'Saque' ? <HitIcon className="icon" aria-hidden="true" /> : <MissIcon className="icon" aria-hidden="true" />} {it.result}</span>}
                  </p>
                  <Metaphor texto={it.metaphor} />
                </li>
              ))}
            </ol>
            {error && <p className="error">{error}</p>}
            <button className="secundario" onClick={() => setVista('config')}>← Volver a rondas</button>
          </section>
        </main>
      </div>
    )
  }

  // ------------------------------ Vista: config ------------------------------
  return (
    <div className="page">
      <main className="content width-form">
        {/* TEXTO DE ENTRADA (spec study-phases, "Cada fase declara su propósito al entrar"):
            qué se hace aquí, qué NO, y cómo se relaciona con el repaso espaciado. */}
        <section className="card intro-fase" aria-label="Qué es esta fase">
          <p className="muted">
            Aquí <strong>respondes y mejoras</strong> tus tarjetas: las contestas de memoria, ves la
            respuesta oficial y detectas cuáles están flojas. Practicar <strong>no mueve el calendario
            del repaso</strong> — puedes repetir el mismo tema a diario sin consecuencias. Cuando un
            tema ya lo respondes bien, lo <strong>apruebas</strong> y recién ahí sus tarjetas pasan al
            repaso espaciado.
          </p>
        </section>

        {abierta && (
          <section className="card banner-evaluar">
            <strong><PauseIcon className="icon" aria-hidden="true" /> Tienes una ronda a medias</strong>
            <p className="muted">Del {abierta.date} · {abierta.items.filter((i) => i.myAnswer).length}/{abierta.items.length} respondidas.</p>
            <button onClick={retomar}>▶ Retomar ronda</button>
          </section>
        )}

        <section className="card">
          <h2><RoundIcon className="icon" aria-hidden="true" /> Nueva ronda</h2>

          {/* A1a: cómo armar la ronda — por temas (como siempre) o eligiendo tarjetas a dedo. */}
          <div className="modo-ronda acciones-nota" role="group" aria-label="Cómo armar la ronda">
            <button type="button" className={modoRonda === 'temas' ? '' : 'secundario'} aria-pressed={modoRonda === 'temas'} onClick={() => setModoRonda('temas')}>
              Por temas
            </button>
            <button type="button" className={modoRonda === 'tarjetas' ? '' : 'secundario'} aria-pressed={modoRonda === 'tarjetas'} onClick={() => setModoRonda('tarjetas')}>
              Elegir tarjetas
            </button>
          </div>

          {modoRonda === 'tarjetas' && (
            <CardPicker onConfirm={empezarConTarjetas} cargando={cargando} />
          )}

          {modoRonda === 'temas' && (<>
          <p className="microtexto-pedagogico">
            Elige 1 tema (o 2–3 para mezclar) y responde de memoria antes de ver la oficial.{' '}
            <WhyBox>
              Escribir tu respuesta ANTES de verla es recuerdo activo (pilar 2): recuperar de memoria
              fija más que releer. Una ronda cabe en un Pomodoro; el juicio de si acertaste lo da
              Claude fuera, con el markdown que exportas.
            </WhyBox>
          </p>

          <ul className="lista-temas-intercalar">
            {temasVisibles.map((t) => (
              <li key={t.topicId}>
                <label className="check">
                  <input
                    type="checkbox"
                    checked={seleccion.includes(t.topicId)}
                    disabled={!seleccion.includes(t.topicId) && seleccion.length >= MAX_TEMAS}
                    onChange={() => alternarTema(t.topicId)}
                  />
                  {t.subjectName} · <strong>{t.topicName}</strong>{' '}
                  <span className="muted">({t.notes} {t.notes === 1 ? 'nota' : 'notas'})</span>
                  {/* D14: estado del tema (mismo criterio que la página de la materia):
                      sin tarjetas en práctica = aprobado. Sin dato de tarjetas, no se afirma nada. */}
                  {(t.cards ?? 0) > 0 && (
                    <>
                      {' '}
                      <span className="chip">
                        {(t.cardsInPractice ?? 0) > 0 ? `${t.cardsInPractice} en práctica` : 'aprobado'}
                      </span>
                    </>
                  )}
                </label>
              </li>
            ))}
          </ul>
          {temasVisibles.length === 0 && (
            <p className="muted">
              {materiaId
                ? <>Esta materia aún no tiene temas con notas. Pega un banco en <BanksIcon className="icon" aria-hidden="true" /> Bancos o crea tarjetas.</>
                : <>Aún no hay temas con notas. Pega un banco en <BanksIcon className="icon" aria-hidden="true" /> Bancos o crea tarjetas.</>}
            </p>
          )}

          <div className="ronda-opciones">
            <label className={turbo ? 'muted tachado' : ''}>
              Tamaño:{' '}
              <select value={size} onChange={(e) => {
                  const nuevo = Number(e.target.value) as 10 | 15
                  setSize(nuevo)
                  localStorage.setItem(TAMANO_KEY, String(nuevo))
                }} disabled={turbo}>
                <option value={10}>10 preguntas</option>
                <option value={15}>15 preguntas</option>
              </select>
            </label>
            <label className="check">
              <input type="checkbox" checked={turbo} onChange={(e) => setTurbo(e.target.checked)} />
              <TurboIcon className="icon" aria-hidden="true" /> Turbo (todas, ignora la agenda)
            </label>
          </div>

          {rondaMasCorta && (
            <p className="muted" role="status">
              Pides {size} preguntas, pero hay {tarjetasDisponibles}{' '}
              {tarjetasDisponibles === 1 ? 'tarjeta' : 'tarjetas'}: la ronda tendrá{' '}
              {tarjetasDisponibles} {tarjetasDisponibles === 1 ? 'pregunta' : 'preguntas'}.
            </p>
          )}

          {turbo && (
            <p className="microtexto-pedagogico">
              <WhyBox title="¿Cuándo usar Turbo?">
                El turbo sirve para un evento cercano; su efecto dura semanas, no meses. No reemplaza
                el espaciado, y no lo uses la noche anterior: la consolidación ocurre durmiendo.
              </WhyBox>
            </p>
          )}

          {error && <p className="error">{error}</p>}

          <button onClick={empezar} disabled={cargando || seleccion.length === 0}>
            {/* Spec ui-language: el botón deshabilitado dice QUÉ falta, en vez de "(— temas)". */}
            {cargando
              ? 'Preparando…'
              : seleccion.length === 0
                ? 'Elige al menos un tema'
                : turbo
                  ? <><TurboIcon className="icon" aria-hidden="true" /> Empezar Turbo</>
                  : <><RoundIcon className="icon" aria-hidden="true" /> {
                    /* D8 — QUÉ: si la ronda será más corta, el botón dice el número REAL de preguntas.
                       POR QUÉ: coherente con el aviso de arriba; no se deshabilita porque una ronda corta es válida. */
                    rondaMasCorta
                      ? `Empezar ronda (${tarjetasDisponibles} ${tarjetasDisponibles === 1 ? 'pregunta' : 'preguntas'})`
                      : `Empezar ronda (${seleccion.length} ${seleccion.length === 1 ? 'tema' : 'temas'})`
                  }</>}
          </button>

          {/* A2f (spec connection-questions): crear preguntas de conexión con la IA según la selección. */}
          {(() => {
            const temaSel = temas.find((t) => seleccion.includes(t.topicId))
            const conexionSubjectId = temaSel?.subjectId ?? materiaId ?? null
            return conexionSubjectId
              ? <ConnectionPrompt subjectId={conexionSubjectId} topicIds={seleccion} />
              : null
          })()}
          </>)}
        </section>

        {historial.length > 0 && (
          <section className="card">
            <h2><HistoryIcon className="icon" aria-hidden="true" /> Rondas anteriores</h2>
            <ul className="ronda-historial">
              {historial.map((r) => (
                <li key={r.id}>
                  <button className="link-como-boton" onClick={() => abrirDetalle(r.id)}>
                    {r.date} · {r.mode} · {r.topics.join(', ')}
                  </button>
                  <span className="muted"> — {r.answered}/{r.total} {r.closedAt ? '· cerrada' : '· abierta'}</span>
                </li>
              ))}
            </ul>
          </section>
        )}
      </main>
    </div>
  )
}
