import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { subjectsService } from '../../subjects/services/subjectsService'
import type { Subject } from '../../subjects/types'
import { topicsService } from '../../topics/services/topicsService'
import { reviewMixesService } from '../services/reviewMixesService'
import type { ReviewMix } from '../types'
import { ReviewIcon, TipIcon } from '../../../shared/icons'

/**
 * Página de lanzamiento de repaso (ruta `/mezclas`, D3 de
 * ui-hub-repaso-y-mezclas). El botón de repaso del hub llega AQUÍ en vez de
 * ir directo a `/repaso-espaciado`: "Repasar todo" (cola global barajada) es la acción
 * PRIMARIA y dominante — la vía recomendada (intercalado, LHTL ficha 7) sigue
 * a la vista aunque ahora haya un paso intermedio.
 *
 * Las mezclas guardadas (D3/D4/D5) son un atajo SECUNDARIO, subordinado,
 * debajo: elegir una lanza `/repaso-espaciado` filtrado a sus materias (D4, misma
 * pantalla de sesión). Crear una mezcla muestra el "porqué" (D5): agrupar
 * materias RELACIONADAS, porque mezclar dominios ajenos es ruido, no
 * intercalado (LHTL ficha 7).
 */
export function ReviewLaunchPage() {
  const [mezclas, setMezclas] = useState<ReviewMix[]>([])
  const [materias, setMaterias] = useState<Subject[]>([])
  const [error, setError] = useState<string | null>(null)

  // Crear mezcla: formulario SECUNDARIO, oculto hasta que se pide (tarea 4).
  const [creando, setCreando] = useState(false)
  const [nombre, setNombre] = useState('')
  const [elegidas, setElegidas] = useState<string[]>([])
  const [guardando, setGuardando] = useState(false)
  // A1b (spec scoped-review): una mezcla es de materias O de temas.
  const [tipoMezcla, setTipoMezcla] = useState<'materias' | 'temas'>('materias')
  const [temasDisponibles, setTemasDisponibles] = useState<{ id: string; name: string; subjectName: string }[]>([])
  const [temasElegidos, setTemasElegidos] = useState<string[]>([])

  async function elegirTipo(tipo: 'materias' | 'temas') {
    setTipoMezcla(tipo)
    if (tipo === 'temas' && temasDisponibles.length === 0) {
      // Cargar los temas de todas las materias, cada uno con el nombre de su materia.
      const porMateria = await Promise.all(
        materias.map(async (s) => (await topicsService.getBySubject(s.id)).map((t) => ({
          id: t.id, name: t.name, subjectName: s.name,
        }))),
      )
      setTemasDisponibles(porMateria.flat())
    }
  }

  function alternarTema(id: string) {
    setTemasElegidos((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]))
  }

  useEffect(() => {
    reviewMixesService.getAll().then(setMezclas).catch((e) => setError(getApiErrorMessage(e)))
    subjectsService.getAll().then(setMaterias).catch(() => setMaterias([]))
  }, [])

  function alternarMateria(id: string) {
    setElegidas((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]))
  }

  async function crearMezcla(e: FormEvent) {
    e.preventDefault()
    const esTemas = tipoMezcla === 'temas'
    if (!nombre.trim() || (esTemas ? temasElegidos.length === 0 : elegidas.length === 0)) {
      setError(esTemas
        ? 'Elige un nombre y al menos un tema para la mezcla.'
        : 'Elige un nombre y al menos una materia para la mezcla.')
      return
    }
    setError(null)
    setGuardando(true)
    try {
      const creada = await reviewMixesService.create(esTemas
        ? { name: nombre.trim(), topicIds: temasElegidos }
        : { name: nombre.trim(), subjectIds: elegidas })
      setMezclas((prev) => [...prev, creada])
      setNombre('')
      setElegidas([])
      setTemasElegidos([])
      setCreando(false)
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setGuardando(false)
    }
  }

  async function borrarMezcla(id: string) {
    try {
      await reviewMixesService.remove(id)
      setMezclas((prev) => prev.filter((m) => m.id !== id))
    } catch (err) {
      setError(getApiErrorMessage(err))
    }
  }

  return (
    <div className="page">

      <main className="content width-form">
        {/* D3: "Repasar todo" es la acción PRIMARIA y dominante, arriba. */}
        <section className="card cta-estudiar">
          <div>
            <h2>¿Qué repasamos?</h2>
            <p className="muted">
              La cola global barajada es la vía recomendada: mezcla materias
              a propósito, no por bloques: cambiar de tema a menudo te obliga a distinguir qué método aplicar.
            </p>
            {/* QUÉ: aviso contra el repaso en piloto automático (spec subject-study-ui).
                POR QUÉ: pasar tarjetas sin intentar recordar es relectura disfrazada (LHTL). */}
            <p className="muted microtexto-pedagogico">
              <TipIcon className="icon" aria-hidden="true" /> Evita repasar en piloto automático: intenta recordar cada respuesta antes de verla.
            </p>
          </div>
          <div className="cta-botones">
            <Link to="/repaso-espaciado" className="boton-link">
              <ReviewIcon className="icon" aria-hidden="true" /> Repasar todo
            </Link>
          </div>
        </section>

        {error && <p className="error">{error}</p>}

        {/* D3: las mezclas van DEBAJO, subordinadas — un atajo, no una alternativa. */}
        <section className="card mezclas-guardadas">
          <h2 className="muted">Mezclas (atajo)</h2>

          {mezclas.length === 0 ? (
            <p className="muted">Todavía no tienes mezclas guardadas.</p>
          ) : (
            <ul className="subjects-grid">
              {mezclas.map((m) => {
                // A1b: una mezcla de temas se lanza con ?topics= (NO ?subjects=), para que la cola filtre
                // por tema y no por materia entera.
                const esTemas = (m.topics?.length ?? 0) > 0
                const destino = esTemas
                  ? `/repaso-espaciado?topics=${m.topics!.map((t) => t.topicId).join(',')}`
                  : `/repaso-espaciado?subjects=${m.subjectIds.join(',')}`
                const cuenta = esTemas
                  ? `${m.topics!.length} ${m.topics!.length === 1 ? 'tema' : 'temas'}`
                  : `${m.subjectIds.length} ${m.subjectIds.length === 1 ? 'materia' : 'materias'}`
                return (
                  <li key={m.id} className="subject-card">
                    <strong>{m.name}</strong>
                    <span className="muted">{cuenta}</span>
                    <div className="subject-card-acciones">
                      <Link to={destino} className="boton-link secundario pequeno">▶ {m.name}</Link>
                      <button className="ghost danger pequeno" onClick={() => borrarMezcla(m.id)}>
                        Eliminar
                      </button>
                    </div>
                  </li>
                )
              })}
            </ul>
          )}

          {!creando ? (
            <button type="button" className="secundario pequeno" onClick={() => setCreando(true)}>
              + Crear mezcla
            </button>
          ) : (
            <form className="row-form crear-mezcla" onSubmit={crearMezcla}>
              {/* D5: el porqué vive AQUÍ — cuando la decisión ocurre, no como cartel fijo. */}
              <p className="muted microtexto-pedagogico">
                <TipIcon className="icon" aria-hidden="true" /> Agrupa materias RELACIONADAS: mezclar dominios ajenos es solo ruido:
                no te ayuda a distinguir métodos.
              </p>
              <input
                value={nombre}
                onChange={(e) => setNombre(e.target.value)}
                placeholder="Nombre de la mezcla (ej. Programación)"
                maxLength={100}
              />
              {/* A1b: elegir si la mezcla es de materias o de temas. */}
              <div className="tipo-mezcla acciones-nota" role="group" aria-label="Tipo de mezcla">
                <button type="button" className={tipoMezcla === 'materias' ? '' : 'secundario'} aria-pressed={tipoMezcla === 'materias'} onClick={() => elegirTipo('materias')}>
                  Materias
                </button>
                <button type="button" className={tipoMezcla === 'temas' ? '' : 'secundario'} aria-pressed={tipoMezcla === 'temas'} onClick={() => elegirTipo('temas')}>
                  Temas
                </button>
              </div>
              {tipoMezcla === 'materias' ? (
                <fieldset className="mezcla-materias">
                  <legend className="muted">Materias</legend>
                  {materias.map((s) => (
                    <label key={s.id} className="check">
                      <input type="checkbox" checked={elegidas.includes(s.id)} onChange={() => alternarMateria(s.id)} />
                      {s.name}
                    </label>
                  ))}
                </fieldset>
              ) : (
                <fieldset className="mezcla-temas">
                  <legend className="muted">Temas (pueden ser de materias distintas)</legend>
                  {temasDisponibles.map((t) => (
                    <label key={t.id} className="check">
                      <input type="checkbox" checked={temasElegidos.includes(t.id)} onChange={() => alternarTema(t.id)} />
                      {t.subjectName} · {t.name}
                    </label>
                  ))}
                </fieldset>
              )}
              <div className="cta-botones">
                <button type="submit" disabled={guardando}>
                  {guardando ? 'Guardando…' : 'Guardar mezcla'}
                </button>
                <button type="button" className="secundario" onClick={() => setCreando(false)}>
                  Cancelar
                </button>
              </div>
            </form>
          )}
        </section>
      </main>
    </div>
  )
}
