import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { CopyForAiGuide } from '../../../shared/components/CopyForAiGuide'
import { WhyBox } from '../../../shared/components/WhyBox'
import { CardUpdateImport } from '../../import/components/CardUpdateImport'
import { copiarAlPortapapeles } from '../../../shared/utils/clipboard'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import type { Topic } from '../../topics/types'
import { studyService } from '../../study/services/studyService'
import type { TarjetaReportada } from '../../study/types'
import { tutorReviewService } from '../../import/services/tutorReviewService'
import { banksService, parseBatch, PROMPT_BATCH } from '../services/banksService'
import type { CardBatchItem, MasterySignals } from '../types'
import { BanksIcon, CopyIcon, DoneIcon, GrowthIcon, MasteredIcon, MetaphorIcon, PendingIcon, PreviewIcon, QuestionIcon, StuckIcon, WarningIcon } from '../../../shared/icons'

/**
 * Bancos de preguntas (PRD Fase 6.1 + 6.4). Pega la salida de Claude, la
 * previsualiza y la convierte en tarjetas de un tema (que heredan SM-2, práctica
 * deliberada, interleaving y round-trip). Abajo, la señal de rotación: qué temas
 * ya dominas (pide un set más difícil) y qué tarjetas se atascaron (reescríbelas).
 */
export function BanksPage() {
  const [subjects, setSubjects] = useState<Subject[]>([])
  const [temas, setTemas] = useState<Topic[]>([])
  // Tarea 3.2: abierta desde una materia (?subject=) la deja preseleccionada.
  const [searchParams] = useSearchParams()
  const [subjectId, setSubjectId] = useState(searchParams.get('subject') ?? '')
  const [topicId, setTopicId] = useState('')

  const [tituloNota, setTituloNota] = useState('')
  const [texto, setTexto] = useState('')
  const [preview, setPreview] = useState<{ cards: CardBatchItem[]; errores: string[] } | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [ok, setOk] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)
  const [promptCopiado, setPromptCopiado] = useState(false)

  const [senales, setSenales] = useState<MasterySignals | null>(null)
  // Fase 11.3: lo que marqué como malo durante una ronda y aún no he arreglado.
  const [reportadas, setReportadas] = useState<TarjetaReportada[]>([])

  useEffect(() => {
    subjectsService.getAll().then(setSubjects).catch((e) => setError(getApiErrorMessage(e)))
    banksService.getMastery().then(setSenales).catch(() => setSenales(null))
    studyService.getTarjetasReportadas().then(setReportadas).catch(() => setReportadas([]))
  }, [])

  async function elegirMateria(id: string) {
    setSubjectId(id)
    setTopicId('')
    setTemas([])
    if (!id) return
    try {
      setTemas(await topicsService.getBySubject(id))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  function previsualizar() {
    setError(null)
    setOk(null)
    setPreview(parseBatch(texto))
  }

  async function crear() {
    const parsed = preview ?? parseBatch(texto)
    if (!topicId) {
      setError('Elige la materia y el tema donde entrará el banco.')
      return
    }
    if (parsed.cards.length === 0) {
      setError('No se detectó ninguna tarjeta válida. Revisa el formato.')
      return
    }
    setError(null)
    setGuardando(true)
    try {
      const res = await banksService.createBatch(topicId, {
        noteTitle: tituloNota.trim() || null,
        cards: parsed.cards,
      })
      setOk(`Se crearon ${res.created} tarjetas en la nota "${res.noteTitle}". Ya entran a tu repaso y a /practicar.`)
      setTexto('')
      setTituloNota('')
      setPreview(null)
      // Refrescar señales por si el nuevo banco cambia algo (normalmente aún no).
      banksService.getMastery().then(setSenales).catch(() => {})
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setGuardando(false)
    }
  }

  async function copiarPrompt() {
    const okCopia = await copiarAlPortapapeles(PROMPT_BATCH)
    setPromptCopiado(okCopia)
    if (okCopia) setTimeout(() => setPromptCopiado(false), 2500)
  }

  return (
    <div className="page">

      <main className="content width-form">
        <section className="card">
          <h2><BanksIcon className="icon" aria-hidden="true" /> Pegar un banco de preguntas</h2>
          <p className="microtexto-pedagogico">
            Convierte la salida de Claude en tarjetas de golpe.{' '}
            <WhyBox>
              Cada pregunta se vuelve una <strong>tarjeta</strong> normal: hereda el repaso
              espaciado, la práctica deliberada y el interleaving. No es un tipo nuevo de dato:
              es el mismo chunking de siempre, cargado en masa.
            </WhyBox>
          </p>

          <div className="banco-destino">
            <select value={subjectId} onChange={(e) => elegirMateria(e.target.value)}>
              <option value="">— materia —</option>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>{s.name}</option>
              ))}
            </select>
            <select value={topicId} onChange={(e) => setTopicId(e.target.value)} disabled={!subjectId}>
              <option value="">— tema —</option>
              {temas.map((t) => (
                <option key={t.id} value={t.id}>{t.name}</option>
              ))}
            </select>
          </div>

          <input
            value={tituloNota}
            onChange={(e) => setTituloNota(e.target.value)}
            placeholder="Título de la nota contenedora (opcional)"
            maxLength={200}
          />

          <p className="muted formato-ayuda">
            Formato: <code>pregunta</code> · <code>---</code> · <code>respuesta</code> ·
            <code>---</code> · <code>metáfora (opcional)</code> · <code>===</code> · siguiente…
            <button type="button" className="secundario pequeno" onClick={copiarPrompt}>
              {promptCopiado ? <><DoneIcon className="icon" aria-hidden="true" /> Copiado</> : <><CopyIcon className="icon" aria-hidden="true" /> Copiar prompt para Claude</>}
            </button>
          </p>

          <textarea
            className="banco-textarea"
            value={texto}
            onChange={(e) => setTexto(e.target.value)}
            placeholder={'¿Qué es un hook en React?\n---\nUna función que…\n---\nEs como un enchufe: no importa la marca…\n===\n¿Props vs state?\n---\nProps son inmutables…'}
            rows={10}
          />

          {preview && (
            <div className="banco-preview">
              <p className="ok"><PreviewIcon className="icon" aria-hidden="true" /> {preview.cards.length} tarjetas detectadas.</p>
              {preview.errores.length > 0 && (
                <ul className="banco-errores">
                  {preview.errores.map((err, i) => (
                    <li key={i} className="error">{err}</li>
                  ))}
                </ul>
              )}
              <ol className="banco-lista-preview">
                {preview.cards.map((t, i) => (
                  <li key={i}>
                    <strong>{t.question}</strong>
                    {/* Fase 7.5: marca las que traen metáfora. */}
                    {t.metaphor && <span title={t.metaphor}> <MetaphorIcon className="icon" aria-hidden="true" /></span>}
                  </li>
                ))}
              </ol>
            </div>
          )}

          {error && <p className="error">{error}</p>}
          {ok && <p className="ok"><DoneIcon className="icon" aria-hidden="true" /> {ok}</p>}

          <div className="acciones-nota">
            <button type="button" className="secundario" onClick={previsualizar} disabled={!texto.trim()}>
              <PreviewIcon className="icon" aria-hidden="true" /> Previsualizar
            </button>
            <button type="button" onClick={crear} disabled={guardando || !texto.trim()}>
              {guardando ? 'Creando…' : 'Crear tarjetas'}
            </button>
          </div>
        </section>

        {/* Fase 11.3: lo que marqué durante una ronda y sigue sin arreglar.
            Sin este panel, las marcas de 11.2 morirían dentro de rondas
            cerradas: un campo que algo escribe y nada lee (el bug #11). */}
        {reportadas.length > 0 && (
          <section className="card reportadas-card">
            <h2><WarningIcon className="icon" aria-hidden="true" /> Tarjetas reportadas <span className="chip">{reportadas.length}</span></h2>
            <p className="microtexto-pedagogico">
              Las marcaste durante una ronda. Ábrelas, arréglalas y desaparecen de aquí solas.{' '}
              <WhyBox title="¿por qué no hay botón de 'resuelto'?">
                Porque editar la tarjeta <strong>es</strong> resolverlo. Un botón aparte permite
                marcar como hecho lo que no se hizo, y crea un estado más que mantener
                sincronizado. El sistema compara la fecha de la marca con la de tu última
                edición: si editaste después, el reporte se cierra solo.
              </WhyBox>
            </p>
            {/* A2c: revisar las reportadas con la IA (prompt de selección). Ya no hace falta una
                pantalla propia para partir una tarjeta: se parte con ^nueva-de desde el importador. */}
            {/* A2c + D12: "Revisar con IA" sobre las reportadas, con la guía de lo que sigue y el área para pegar. */}
            <CopyForAiGuide
              buttonLabel="Revisar con IA"
              buildText={async () => (await tutorReviewService.forSelection(reportadas.map((t) => t.cardId))).prompt}
            >
              <CardUpdateImport
                context={{ kind: 'selection' }}
                onApplied={() => { studyService.getTarjetasReportadas().then(setReportadas).catch(() => {}) }}
              />
            </CopyForAiGuide>
            <ul className="senal-lista">
              {reportadas.map((t) => (
                <li key={t.cardId}>
                  {/* Enlace PROFUNDO hasta la tarjeta: un banco cargado por lote
                      es UNA nota con decenas de tarjetas, así que llegar solo al
                      tema cambiaría un problema de búsqueda por otro. */}
                  <Link to={`/biblioteca?subject=${t.subjectId}&topic=${t.topicId}&note=${t.noteId}&card=${t.cardId}&returnTo=%2Fbancos&reported=1`}>
                    <strong>{t.question.length > 90 ? `${t.question.slice(0, 90)}…` : t.question}</strong>
                  </Link>
                  <span className="muted"> · {t.subjectName} / {t.topicName}</span>
                  <div>
                    {t.questionProblem && <span className="chip"><QuestionIcon className="icon" aria-hidden="true" /> pregunta</span>}{' '}
                    {t.metaphorProblem && <span className="chip"><MetaphorIcon className="icon" aria-hidden="true" /> metáfora</span>}{' '}
                    {t.origins?.includes('Round') && <span className="chip"><span aria-hidden="true">⚠️</span> Marcada en práctica</span>}{' '}
                    {t.origins?.includes('ReviewFlag') && <span className="chip"><span aria-hidden="true">🔁</span> Marcada para revisar</span>}{' '}
                    {t.origins?.includes('Fails') && <span className="chip"><span aria-hidden="true">📉</span> Falló 3 veces</span>}
                  </div>
                  {t.remarks.map((o, i) => (
                    <p key={i} className="muted"><PendingIcon className="icon" aria-hidden="true" /> {o}</p>
                  ))}
                </li>
              ))}
            </ul>
          </section>
        )}

        {/* Señal de rotación de bancos (6.4). */}
        <section className="card">
          <h2><GrowthIcon className="icon" aria-hidden="true" /> ¿Qué banco ya te queda chico?</h2>
          <p className="microtexto-pedagogico">
            El sistema solo sugiere; no borra ni rota nada.{' '}
            <WhyBox>
              Repasar un banco que ya dominas es practicar solo lo fácil (ilusión de competencia):
              toca pedir un set más difícil. Una tarjeta que se atasca no mejora repitiéndola igual:
              reescríbela más clara (Feynman).
            </WhyBox>
          </p>

          {!senales && <p className="muted">Cargando señales…</p>}
          {senales && senales.mastered.length === 0 && senales.stuck.length === 0 && (
            <p className="muted">
              Aún no hay señales: necesitan varias semanas de repasos sobre tus bancos. Es esperado.
            </p>
          )}

          {senales && senales.mastered.length > 0 && (
            <>
              <h3><MasteredIcon className="icon" aria-hidden="true" /> Dominados — pídele a Claude un set más difícil</h3>
              <ul className="senal-lista">
                {senales.mastered.map((d) => (
                  <li key={d.topicId}>
                    <strong>{d.topicName}</strong> <span className="muted">· {d.subjectName}</span>
                    {' '}<span className="chip">{Math.round(d.hitRate * 100)}% aciertos · {d.cards} tarjetas</span>
                  </li>
                ))}
              </ul>
            </>
          )}

          {senales && senales.stuck.length > 0 && (
            <>
              <h3><StuckIcon className="icon" aria-hidden="true" /> Atascadas — reescríbelas (Feynman)</h3>
              <ul className="senal-lista">
                {senales.stuck.map((a) => (
                  <li key={a.cardId}>
                    <strong>{a.question}</strong>
                    <span className="muted"> · {a.subjectName} / {a.topicName}</span>
                  </li>
                ))}
              </ul>
            </>
          )}
        </section>
      </main>
    </div>
  )
}
