import { useEffect, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { WhyBox } from '../../../shared/components/WhyBox'
import { CARD_LEVELS, EXPLICACION_NIVELES } from '../../rounds/cardLevels'
import { CopyIcon, ForbiddenIcon, GuideIcon, MasteredIcon, MethodologyIcon, NoteIcon, PendingIcon, ProjectIcon, ReferencesIcon, StuckIcon, StudyIcon, TipIcon, WarningIcon } from '../../../shared/icons'

/**
 * Página de metodología (PRD Fase 8.5).
 *
 * Da un hogar central al patrón de "refuerzo pedagógico visible" que empezó en
 * la Fase 5.1: hasta ahora el POR QUÉ de cada mecánica vivía disperso en
 * microtextos dentro de cada pantalla. Aquí se lee de corrido, y cada mecánica
 * enlaza a la pantalla donde de verdad ocurre.
 *
 * OJO, COPYRIGHT (regla del proyecto, no negociable): todo el texto de esta
 * página está redactado con palabras propias. Las ideas y los métodos se
 * explican; las frases de las fuentes NO se transcriben. Los autores se citan
 * como referencia al pie, y se deja explícito que no están afiliados a Chunker.
 *
 * Sin sistema de contenido nuevo: es JSX con los estilos que ya existen.
 */

/** Una mecánica: qué es, por qué está, y dónde vive en la app. */
function Mechanic({
  title,
  where,
  children,
}: {
  title: string
  /** Ruta de la pantalla donde esa mecánica ocurre. */
  where: { text: string; to: string }
  children: ReactNode
}) {
  return (
    <div className="mecanica">
      <h4>{title}</h4>
      <p>{children}</p>
      <Link to={where.to} className="mecanica-donde">→ {where.text}</Link>
    </div>
  )
}

export function MethodologyPage() {
  // Permite aterrizar directo en una sección (/metodologia#trabajo), que es
  // como enlaza la apertura de un bloque de trabajo. React Router no hace el
  // scroll al ancla por su cuenta, así que se hace aquí.
  //
  // OJO: el scroll se difiere con requestAnimationFrame: al llegar desde OTRA
  // ruta, hacerlo dentro del efecto no surte efecto — el navegador todavía está
  // fijando su propia posición de scroll para la página recién montada y la
  // pisa. rAF lo deja para después del primer paint, cuando esa posición ya se
  // asentó. Además `auto` en vez de `smooth`: un scroll suave se queda a medias
  // si algo lo interrumpe. (Comprobado ejecutando: con el efecto directo la
  // página se quedaba en scrollY = 0.)
  const { hash } = useLocation()
  useEffect(() => {
    // Se lee el hash del hook y, como respaldo, el del navegador (al llegar
    // por navegación SPA el del hook puede venir vacío en el primer render).
    const id = (hash || window.location.hash).slice(1)
    if (!id) return

    // OJO: setTimeout y NO requestAnimationFrame: los callbacks de animación se
    // PAUSAN cuando la pestaña está en segundo plano (document.hidden), así
    // que con rAF el scroll simplemente no ocurría hasta volver a la pestaña.
    // Comprobado ejecutando: en una pestaña hidden, rAF no disparó nunca y
    // setTimeout sí. Se reintenta unas veces porque al montar recién, el
    // destino puede no tener aún su altura definitiva.
    let intentos = 0
    let timer: ReturnType<typeof setTimeout>
    const intentar = () => {
      const destino = document.getElementById(id)
      if (destino) {
        destino.scrollIntoView({ block: 'start' })
        return
      }
      if (intentos++ < 10) timer = setTimeout(intentar, 50)
    }
    timer = setTimeout(intentar, 0)
    return () => clearTimeout(timer)
  }, [hash])

  return (
    <div className="page">

      <main className="content width-form">
        <section className="card">
          <h2><MethodologyIcon className="icon" aria-hidden="true" /> Por qué Chunker funciona así</h2>
          <p>
            Chunker tiene dos modos y no son el mismo ciclo con otro nombre: persiguen
            cosas distintas. <strong>Estudiar</strong> es adquirir algo que todavía no
            está en tu cabeza. <strong>Trabajar</strong> es rendir con lo que ya sabes
            para que algo quede terminado.
          </p>
          <p className="muted">
            Esa diferencia explica casi todo lo demás. Cuando adquieres, lo que importa
            es cómo se fija el conocimiento: por eso el ciclo de estudio te obliga a
            recordar de memoria y a espaciar los repasos. Cuando rindes, lo que importa
            es terminar algo reconocible y aprender a estimar: por eso el ciclo de
            trabajo abre con un objetivo y cierra con un registro.
          </p>
          <p className="muted">
            <a href="#flujos"><GuideIcon className="icon" aria-hidden="true" /> Cómo se usa esto</a> · <a href="#estudio"><StudyIcon className="icon" aria-hidden="true" /> Modo estudio</a> ·{' '}
            <a href="#trabajo"><ProjectIcon className="icon" aria-hidden="true" /> Modo trabajo</a> · <a href="#referencias"><ReferencesIcon className="icon" aria-hidden="true" /> Referencias</a>
          </p>
        </section>

        {/* ------------------------------ FLUJOS (11.5) ------------------------------
            Las mecánicas de abajo explican POR QUÉ funciona cada cosa. Esta
            sección responde otra pregunta distinta: QUÉ hago yo, y en qué orden.
            Va aquí y no en una ruta nueva porque un manual partido en dos
            garantiza que una de las mitades envejezca. */}
        <section className="card" id="flujos">
          <h3><GuideIcon className="icon" aria-hidden="true" /> Cómo se usa esto</h3>
          <p className="muted">
            Cada flujo es una secuencia corta. Los pasos <em>en cursiva</em> son los que
            cierran el ciclo: son justo los que se olvidan, y sin ellos la sesión no deja
            nada detrás.
          </p>

          <ol className="lista-flujos">
            <li>
              <strong>Estudiar</strong> — <Link to="/estudiar">/estudiar</Link> en una materia
              de tipo Estudio → foco → nota → descanso.
              <br />
              <em>
                Termina en: abrir <Link to="/biblioteca">/biblioteca</Link> y crear las tarjetas.
                Sin este paso la sesión no deja nada.
              </em>
            </li>
            <li>
              <strong>Trabajar</strong> — <Link to="/estudiar">/estudiar</Link> en un proyecto
              (tipo Trabajo) → objetivo + estimación → foco → cierre con registro y pendientes.
            </li>
            <li>
              <strong>Cargar un banco</strong> — <Link to="/bancos">/bancos</Link> → pegar →
              previsualizar → guardar.
            </li>
            <li>
              <strong>Repaso espaciado</strong> — <Link to="/repaso-espaciado">/repaso-espaciado</Link>.
              El carril de RETENCIÓN: trae solo tarjetas <strong>aprobadas</strong> cuando el
              espaciado calcula que toca, y es el único que escribe en la agenda SM-2.
            </li>
            <li>
              <strong>Practicar y mejorar tarjetas</strong> — <Link to="/practicar">/practicar</Link> →
              responder de memoria → marcar los problemas que encuentres → cerrar →{' '}
              <strong><CopyIcon className="icon" aria-hidden="true" /> Copiar para evaluar</strong> → pegar en el chat → corregir lo reportado desde{' '}
              <Link to="/bancos">/bancos</Link>.
              <br />
              <em>
                Practicar NO mueve el calendario: puedes machacar un tema a diario. Cuando ya lo
                respondes bien, <strong>apruebas el tema</strong> (desde su materia) y recién ahí sus
                tarjetas entran al repaso espaciado. No se califica con memoria fresca.
              </em>
            </li>
            <li>
              <strong>Intercalar</strong> — <Link to="/practicar">/practicar</Link>, 2–3 temas
              alternados entre sí.
            </li>
            <li>
              <strong>Round-trip con Obsidian</strong> — copiar el markdown → editar fuera →{' '}
              <Link to="/importar">/importar</Link>.
            </li>
            <li>
              <strong>Ritual nocturno</strong> — <Link to="/planificar">/planificar</Link>, 1–3 ítems
              para mañana. Opcional: revisar <Link to="/puente">/puente</Link> y el envío de repasos
              al calendario.
            </li>
            <li>
              <strong>Turbo (cram pre-entrevista)</strong> — <Link to="/practicar">/practicar</Link> en modo
              Turbo. Recorre el banco entero sin respetar la agenda SM-2 y sin escribir en ella. Es
              para los días previos a un evento concreto.
              <br />
              <strong className="aviso-fuerte">
                <ForbiddenIcon className="icon" aria-hidden="true" /> Nunca la noche anterior: el sueño es cuando la memoria se consolida, y cambiar horas
                de sueño por repaso el día antes te resta más de lo que te suma.
              </strong>
            </li>
          </ol>

          <h4>Señales que te muestra el sistema</h4>
          <p className="muted">
            Los flujos son lo que haces tú. Estas son las que el sistema te avisa sin que
            preguntes — y una señal que no entiendes es una señal que aprendes a ignorar.
          </p>
          <div className="tabla-scroll">
            <table className="tabla-senales">
              <thead>
                <tr>
                  <th>Señal</th>
                  <th>Dónde</th>
                  <th>Qué significa</th>
                  <th>Qué hago</th>
                </tr>
              </thead>
              <tbody>
                <tr>
                  <td><NoteIcon className="icon" aria-hidden="true" /> Notas sin tarjeta</td>
                  <td><Link to="/">/</Link></td>
                  <td>Estudiaste y no convertiste la nota en tarjetas</td>
                  <td>Abrir la nota y crearlas</td>
                </tr>
                <tr>
                  <td><WarningIcon className="icon" aria-hidden="true" /> Tarjetas reportadas</td>
                  <td><Link to="/bancos">/bancos</Link></td>
                  <td>Marcaste una pregunta o su metáfora como mala</td>
                  <td>Editarla; el reporte se cierra solo</td>
                </tr>
                <tr>
                  <td><MasteredIcon className="icon" aria-hidden="true" /> Banco dominado</td>
                  <td><Link to="/bancos">/bancos</Link></td>
                  <td>≥3 repasos y ≥90 % de acierto en el tema</td>
                  <td>Rotar a otro tema o pedir un set más difícil</td>
                </tr>
                <tr>
                  <td><StuckIcon className="icon" aria-hidden="true" /> Tarjeta atascada</td>
                  <td><Link to="/bancos">/bancos</Link></td>
                  <td>Fallas la misma una y otra vez</td>
                  <td>Reformularla o partirla en dos</td>
                </tr>
                <tr>
                  <td><TipIcon className="icon" aria-hidden="true" /> Ilusión de competencia</td>
                  <td><Link to="/repaso-espaciado">/repaso-espaciado</Link></td>
                  <td>Tres «fácil» seguidos en la misma tarjeta</td>
                  <td>Desconfía: reconocer no es recordar</td>
                </tr>
                <tr>
                  <td><PendingIcon className="icon" aria-hidden="true" /> Pendientes abiertos</td>
                  <td>tema de Trabajo</td>
                  <td>Pendientes de sesiones anteriores</td>
                  <td>Resolverlos o cerrarlos</td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>

        {/* ------------------------------ ESTUDIO ------------------------------ */}
        <section className="card" id="estudio">
          <h3><StudyIcon className="icon" aria-hidden="true" /> Modo estudio — adquirir</h3>
          <p className="muted">
            La idea rectora: no basta con "dedicarle horas". El aprendizaje depende de
            en qué <em>estado</em> pones al cerebro y de <em>cómo</em> recuperas lo
            aprendido. El ciclo de estudio existe para crear esas condiciones aunque no
            te acuerdes de crearlas tú.
          </p>

          <Mechanic title="Foco y difuso se alternan" where={{ text: 'El ciclo en Estudiar', to: '/estudiar' }}>
            Concentrarte y desconectar no son opuestos: son dos formas de procesar que se
            necesitan. Mientras estás concentrado avanzas por el camino conocido; cuando
            sueltas la atención, tu cerebro sigue trabajando en segundo plano y conecta
            ideas que de frente no encajaban. Por eso el descanso apaga la pantalla en
            lugar de ofrecerte otra cosa que mirar: mirar el móvil no es modo difuso, es
            otro foco.
          </Mechanic>

          <Mechanic title="Recuerdo activo: de memoria, no copiando" where={{ text: 'La fase de notas', to: '/estudiar' }}>
            Después del bloque de foco, el sistema te pide escribir o dictar lo que
            recuerdes <strong>sin mirar el material</strong>. El esfuerzo de recuperar es
            lo que consolida; releer, en cambio, se siente productivo y no lo es.{' '}
            <WhyBox title="¿por qué releer engaña?">
              Al releer reconoces el texto y ese reconocimiento se confunde con saberlo.
              Es una trampa perceptual: reconocer algo es mucho más fácil que producirlo
              desde cero. Solo al intentar reproducirlo descubres qué falta de verdad.
            </WhyBox>
          </Mechanic>

          <Mechanic title="Espaciado: repasar justo antes de olvidar" where={{ text: 'Tu cola de repaso', to: '/repaso-espaciado' }}>
            Repetir algo cinco veces seguidas rinde mucho menos que repetirlo cinco veces
            repartidas en semanas. El sistema calcula cuándo toca cada tarjeta según cómo
            te fue la última vez: si te costó, vuelve pronto; si te salió sola, se aleja.
            Tú solo respondes con honestidad y el calendario se ocupa.
          </Mechanic>

          <Mechanic title="Chunking: piezas con nombre" where={{ text: 'Tu biblioteca', to: '/biblioteca' }}>
            Una idea suelta se olvida; una idea con nombre, conectada a otras, se queda.
            Por eso la jerarquía es Materia → Tema → Nota y las notas se enlazan entre sí:
            estás construyendo piezas que luego puedes combinar sin tener que recordar
            cada detalle por separado.
          </Mechanic>

          <Mechanic title="Interleaving: mezclar temas a propósito" where={{ text: 'Practicar con 2–3 temas', to: '/practicar' }}>
            Estudiar un tema en bloque se siente más cómodo y enseña menos. Al alternar
            entre temas, además de ejecutar la técnica tienes que <em>elegir cuál</em>
            aplicar — que es justo lo que se te pedirá cuando el problema llegue sin
            etiqueta.
          </Mechanic>

          <Mechanic title="Empezar por lo difícil" where={{ text: 'El panel al iniciar', to: '/estudiar' }}>
            Si atacas primero lo que más te cuesta y luego lo sueltas, ese problema sigue
            cocinándose mientras haces otra cosa. Dejar lo difícil para el final suele
            significar no llegar a ello.
          </Mechanic>

          <Mechanic title="La señal anti-ilusión" where={{ text: 'Al repasar', to: '/repaso-espaciado' }}>
            Si una tarjeta te sale "fácil" una y otra vez sin fallar nunca, el sistema te
            lo dice: puede que la pregunta sea demasiado sencilla. Practicar solo lo que
            ya dominas se siente bien y no mueve nada.
          </Mechanic>

          <Mechanic title="Temporizador o cronómetro" where={{ text: 'Al elegir el modo', to: '/estudiar' }}>
            El temporizador fijo sirve para <strong>arrancar</strong>: cuando cuesta
            empezar, comprometerte a un rato corto vence la resistencia. El cronómetro
            sirve cuando ya estás dentro: cortar en seco algo que fluye es
            contraproducente, y ahí el descanso se calcula según lo que trabajaste.
          </Mechanic>
        </section>

        {/* ------------------------------ TRABAJO ------------------------------ */}
        <section className="card" id="trabajo">
          <h3><ProjectIcon className="icon" aria-hidden="true" /> Modo trabajo — rendir</h3>
          <p className="muted">
            Aquí no estás aprendiendo algo nuevo: estás produciendo. La idea rectora
            cambia: lo que importa es que cada bloque termine en algo <em>reconocible</em>
            y que aprendas a predecir cuánto cuestan las cosas.
          </p>

          <Mechanic title="Un objetivo verificable por bloque" where={{ text: 'Al abrir un bloque', to: '/estudiar' }}>
            Antes de arrancar declaras qué vas a terminar. No es burocracia: "avanzar en
            el proyecto" no tiene final, así que el bloque se difumina y cualquier cosa
            cuenta como progreso. Un objetivo con final reconocible te permite responder
            sí o no al cerrar.{' '}
            <WhyBox title="¿por qué declararlo antes?">
              Decidir de antemano qué harás quita del medio la decisión en el momento, que
              es cuando estás más cansado y más expuesto a la deriva. La intención escrita
              funciona como un compromiso contigo mismo que ya no hay que renegociar.
            </WhyBox>
          </Mechanic>

          <Mechanic title="Estimar, medir, calibrar" where={{ text: 'Estimado vs. real', to: '/metricas' }}>
            Al abrir el bloque dices cuánto crees que tomará; al cerrarlo, el sistema te
            enseña cuánto tomó de verdad. Casi todos subestimamos de forma sistemática, y
            la experiencia sola no lo corrige: lo que lo corrige es ver el desvío una y
            otra vez. Por eso el tiempo real nunca se escribe a mano — se deriva de tu
            foco, para que el dato no se pueda maquillar.
          </Mechanic>

          <Mechanic title="Distracciones aparcadas, no perseguidas" where={{ text: 'Durante el foco', to: '/estudiar' }}>
            Cuando aparece un pensamiento intruso lo escribes en una línea y sigues.
            Atenderlo cuesta mucho más que el minuto que dura: volver a cargar en la
            cabeza dónde estabas es lo caro. Escribirlo lo saca de la mente sin pagar ese
            precio.
          </Mechanic>

          <Mechanic title="El registro y el ritual de cierre" where={{ text: 'Al cerrar el bloque', to: '/estudiar' }}>
            Al terminar respondes si lograste el objetivo y, si quieres, anotas qué
            hiciste o encontraste. Sirve para dos cosas: mañana no reconstruyes el
            contexto desde cero, y hoy dejas el trabajo cerrado en vez de dándote vueltas.
            Progresar de verdad requiere saber cómo te fue, no solo repetir la rutina.{' '}
            <WhyBox title="¿por qué preguntar si lo lograste?">
              Haber estado ocupado no es haber avanzado. Sin esa pregunta, las horas
              acumuladas se leen como progreso aunque el objetivo siga donde estaba. Un
              "no" honesto no es un fracaso: es el dato que hace que la próxima estimación
              valga algo.
            </WhyBox>
          </Mechanic>

          <Mechanic title="Pendientes que sobreviven al bloque" where={{ text: 'En la biblioteca', to: '/biblioteca' }}>
            Un bloque casi nunca deja la tarea terminada: deja descubrimientos. Anotados,
            dejan de ocupar espacio en la cabeza y reaparecen donde sirven — al abrir el
            siguiente bloque, como semilla del próximo objetivo.
          </Mechanic>

          <Mechanic title="El techo diario es compartido" where={{ text: 'Tus estadísticas', to: '/' }}>
            La concentración profunda tiene un límite diario de unas pocas horas, y ese
            límite <strong>no se duplica</strong> por tener dos modos: estudiar y trabajar
            beben del mismo depósito. Si hoy hiciste varios bloques de trabajo, tu
            capacidad de estudiar ya está mermada. Planifica el día entero, no cada modo
            por su lado.
          </Mechanic>
        </section>

        {/* ------------------------- ESTADOS DE UNA TARJETA ------------------------- */}
        <section className="card" id="estados-tarjeta">
          <h3><MasteredIcon className="icon" aria-hidden="true" /> Estados de una tarjeta</h3>
          <p className="muted">
            Al elegir qué practicar, cada tarjeta lleva una marca que dice qué pasó con ella desde que la creaste o la
            editaste. {EXPLICACION_NIVELES}
          </p>
          <table className="tabla-niveles">
            <thead>
              <tr><th>Marca</th><th>Nivel</th><th>Qué significa</th></tr>
            </thead>
            <tbody>
              {CARD_LEVELS.map((n) => (
                <tr key={n.level}>
                  <td><span className={`marca-nivel ${n.tone}`}>{n.mark}</span></td>
                  <td>{n.label}</td>
                  <td>{n.explanation}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <p className="muted">
            El orden de arriba abajo es el de prioridad: una tarjeta aprobada a la que ya le toca repasar es «Toca repasar» aunque
            tenga fallas. Editar una tarjeta reinicia su nivel a «Sin practicar».
          </p>
        </section>

        {/* ---------------------------- REFERENCIAS ---------------------------- */}
        <section className="card" id="referencias">
          <h3><ReferencesIcon className="icon" aria-hidden="true" /> Referencias</h3>
          <p className="muted">
            Las explicaciones de esta página están redactadas con palabras propias. Estas
            son las fuentes que inspiraron cada mecánica; ninguna está afiliada a Chunker
            ni lo respalda.
          </p>

          <h4>Modo estudio</h4>
          <ul className="lista-referencias">
            <li>
              <strong>Barbara Oakley y Terrence Sejnowski</strong> — <em>Learning How to Learn</em>{' '}
              (Coursera) y <em>A Mind for Numbers</em> (Oakley). Inspiración metodológica
              central del sistema: foco y difuso, recuerdo activo, espaciado, chunking,
              interleaving y la ilusión de competencia.
            </li>
            <li><strong>Francesco Cirillo</strong> — técnica Pomodoro (bloques de foco con descansos).</li>
          </ul>

          <h4>Modo trabajo</h4>
          <ul className="lista-referencias">
            <li><strong>Cal Newport</strong> — <em>Deep Work</em>: trabajo profundo, bloques de tiempo y ritual de cierre.</li>
            <li><strong>K. Anders Ericsson</strong> — práctica deliberada: trabajar al borde de la capacidad con retroalimentación (<em>Peak</em>, con Robert Pool).</li>
            <li><strong>Peter Gollwitzer</strong> — intenciones de implementación: declarar qué y cuándo eleva la tasa de ejecución.</li>
            <li><strong>David Allen</strong> — <em>Getting Things Done</em>: cerrar ciclos abiertos; lo anotado deja de ocupar la mente.</li>
            <li><strong>Zoë Read-Bivens</strong> — Flowtime: cronometrar hacia arriba como alternativa al Pomodoro fijo.</li>
            <li><strong>Daniel Kahneman y Amos Tversky</strong> — la falacia de planificación, que explica por qué subestimamos de forma sistemática.</li>
          </ul>
        </section>
      </main>
    </div>
  )
}
