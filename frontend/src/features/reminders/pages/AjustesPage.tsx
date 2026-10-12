import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { PorQue } from '../../../shared/components/PorQue'
import { googleService } from '../../google/services/googleService'
import type { EstadoGoogle } from '../../google/types'
import { systemService } from '../../system/services/systemService'
import { remindersService } from '../services/remindersService'
import type { Reminder, TipoRecordatorio } from '../types'

/** Metadatos de UI de cada tipo de recordatorio. */
const TIPOS: { tipo: TipoRecordatorio; titulo: string; horaDefault: string; descripcion: string }[] = [
  {
    tipo: 'SesionDiaria',
    titulo: '🍅 Sesión diaria de estudio',
    horaDefault: '18:00',
    descripcion: 'Una hora fija convierte el estudiar en un hábito con "señal".',
  },
  {
    tipo: 'RepasoNocturno',
    titulo: '🌙 Repaso antes de dormir',
    horaDefault: '22:00',
    descripcion: 'Repasar antes de dormir consolida el material durante el sueño.',
  },
]

/**
 * Ajustes: configuración de los recordatorios (PRD Fase 5.2a). Cada tipo tiene
 * su fila (hora + activo). El botón de permiso pide la autorización de
 * notificaciones del navegador (gesto del usuario, como exige la API).
 */
export function AjustesPage() {
  const [reminders, setReminders] = useState<Reminder[]>([])
  const [error, setError] = useState<string | null>(null)
  const [permiso, setPermiso] = useState<NotificationPermission>(
    typeof Notification !== 'undefined' ? Notification.permission : 'denied',
  )

  useEffect(() => {
    remindersService.getAll().then(setReminders).catch((e) => setError(getApiErrorMessage(e)))
  }, [])

  function reminderDe(tipo: TipoRecordatorio) {
    return reminders.find((r) => r.tipo === tipo)
  }

  async function guardar(tipo: TipoRecordatorio, hora: string, activo: boolean) {
    setError(null)
    try {
      const existente = reminderDe(tipo)
      const guardado = existente
        ? await remindersService.update(existente.id, hora, activo)
        : await remindersService.create(tipo, hora, activo)
      setReminders((prev) => {
        const resto = prev.filter((r) => r.tipo !== tipo)
        return [...resto, guardado]
      })
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function pedirPermiso() {
    if (typeof Notification === 'undefined') return
    setPermiso(await Notification.requestPermission())
  }

  async function apagarServidor() {
    if (!window.confirm(
      '¿Apagar el servidor de Chunker? La web dejará de funcionar. Para reencender ' +
      'usa iniciar-chunker.bat (o sc start ChunkerApi) — no se puede desde aquí.',
    )) return
    try {
      await systemService.shutdown()
      setError('Servidor apagándose… reencender es fuera de la web.')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  return (
    <div className="page">
      <header className="topbar">
        <Link to="/" className="brand sin-subrayado">🧠 Chunker</Link>
        <span className="muted">⚙️ Ajustes</span>
      </header>

      <main className="content estrecho">
        <section className="card">
          <h2>⏰ Recordatorios</h2>
          <p className="microtexto-pedagogico">
            Pon una hora fija para estudiar y para repasar.{' '}
            <PorQue titulo="¿por qué una hora fija?">
              Un hábito tiene 4 partes: <strong>señal → rutina → recompensa → creencia</strong>. Chunker
              ya te da la recompensa (rachas); una hora fija añade la <strong>señal</strong> que
              faltaba: el tiempo se vuelve el disparador de ponerte a estudiar.
            </PorQue>
          </p>

          {/* Estado del permiso de notificaciones del sistema. */}
          <div className="permiso-fila">
            {permiso === 'granted' ? (
              <span className="muted">🔔 Notificaciones del sistema activadas.</span>
            ) : (
              <>
                <span className="muted">
                  🔕 Sin permiso de notificaciones. Verás un aviso dentro de la app; para
                  notificaciones del sistema, actívalas:
                </span>
                <button type="button" className="ghost" onClick={pedirPermiso}>
                  Activar notificaciones
                </button>
              </>
            )}
          </div>

          <div className="ajustes-recordatorios">
            {TIPOS.map((meta) => {
              const actual = reminderDe(meta.tipo)
              return (
                <RecordatorioFila
                  key={meta.tipo}
                  titulo={meta.titulo}
                  descripcion={meta.descripcion}
                  horaInicial={actual?.hora ?? meta.horaDefault}
                  activoInicial={actual?.activo ?? false}
                  onGuardar={(hora, activo) => guardar(meta.tipo, hora, activo)}
                />
              )
            })}
          </div>

          {error && <p className="error">{error}</p>}

          <p className="muted aviso-limitacion">
            ⚠️ Con Chunker abierto en el navegador el aviso aparece aquí (banner). Si además corres
            Chunker como servicio ("siempre encendido"), el recordatorio suena como notificación de
            Windows aunque la app esté cerrada.
          </p>
        </section>

        {/* Puente con Google Calendar (Fase 9). */}
        <GoogleCalendarSection />

        {/* Apagado del servidor (Fase 5.6d) — solo relevante en el modo
            "siempre encendido". Apaga el backend; reencender es FUERA de la web. */}
        <section className="card">
          <h2>🔌 Servidor</h2>
          <p className="muted">
            Si corres Chunker como servicio "siempre encendido", aquí puedes apagarlo.
            ⚠️ Para volver a encenderlo, usa <code>iniciar-chunker.bat</code> (o <code>sc start ChunkerApi</code>):
            el navegador no puede levantar un servidor apagado.
          </p>
          <button type="button" className="ghost danger" onClick={apagarServidor}>
            Apagar servidor
          </button>
        </section>
      </main>
    </div>
  )
}

/**
 * Puente con Google Calendar (Fase 9). Conectar / desconectar, envío manual y
 * la casilla del envío nocturno.
 *
 * Los tres estados posibles son distintos a propósito:
 *  - NO CONFIGURADO: el servidor no tiene credenciales → la integración ni
 *    siquiera se ofrece (no tiene sentido un botón que va a fallar).
 *  - configurado pero NO conectado: se ofrece "Conectar".
 *  - conectado: se muestra la cuenta y se puede enviar o desconectar.
 */
function GoogleCalendarSection() {
  const [estado, setEstado] = useState<EstadoGoogle | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const [ocupado, setOcupado] = useState(false)

  useEffect(() => {
    googleService.getEstado().then(setEstado).catch(() => setEstado(null))

    // El callback de Google redirige aquí con ?google=… para poder decir cómo fue.
    const params = new URLSearchParams(window.location.search)
    const resultado = params.get('google')
    if (resultado === 'conectado') setAviso('✅ Cuenta de Google conectada.')
    if (resultado === 'cancelado') setAviso('Conexión cancelada en Google.')
    if (resultado === 'error') setError('No se pudo completar la conexión con Google.')
    if (resultado) window.history.replaceState({}, '', '/ajustes')
  }, [])

  async function conectar() {
    setError(null)
    try {
      // NAVEGACIÓN completa, no fetch: es la pantalla de consentimiento de Google.
      window.location.href = await googleService.getUrlConexion()
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function desconectar() {
    if (!window.confirm('¿Desconectar Google Calendar? Los eventos ya creados se quedan en tu calendario.')) return
    setOcupado(true)
    setError(null)
    try {
      await googleService.desconectar()
      setEstado(await googleService.getEstado())
      setAviso('Desconectado de Google.')
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setOcupado(false)
    }
  }

  async function sincronizar() {
    setOcupado(true)
    setError(null)
    setAviso(null)
    try {
      const r = await googleService.sincronizar()
      setAviso(`📤 ${r.creados} creados, ${r.actualizados} actualizados, ${r.borrados} borrados.`)
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setOcupado(false)
    }
  }

  async function cambiarNocturno(activo: boolean) {
    setError(null)
    try {
      setEstado(await googleService.setEnvioNocturno(activo))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  if (!estado) return null

  return (
    <section className="card">
      <h2>📅 Google Calendar</h2>
      <p className="microtexto-pedagogico">
        Manda tus repasos al calendario como sugerencias de día.{' '}
        <PorQue titulo="¿por qué solo la fecha?">
          Chunker sabe <strong>qué día</strong> toca repasar algo (lo calcula el espaciado), pero no
          sabe cómo es tu día. Por eso pone eventos de día completo y tentativos: la decisión de
          en qué bloque caben sigue siendo tuya, en tu planeación. Es una vía única —
          Chunker escribe en su propio calendario y <strong>nunca lee el tuyo</strong>.
        </PorQue>
      </p>

      {!estado.configurado ? (
        <p className="muted">
          ⚙️ Integración <strong>no configurada</strong> en este servidor. Requiere unas credenciales
          de Google (ver <code>INSTALACION.md</code>). El resto de Chunker funciona igual.
        </p>
      ) : !estado.conectado ? (
        <>
          <p className="muted">No conectado.</p>
          <button type="button" onClick={conectar}>Conectar Google Calendar</button>
        </>
      ) : (
        <>
          <p className="muted">
            ✅ Conectado como <strong>{estado.email ?? 'tu cuenta'}</strong>. Los repasos van al
            calendario <strong>"Chunker"</strong>.
          </p>

          <div className="acciones-nota">
            <button type="button" onClick={sincronizar} disabled={ocupado}>
              {ocupado ? 'Enviando…' : '📤 Enviar repasos a Google Calendar'}
            </button>
            <button type="button" className="ghost danger" onClick={desconectar} disabled={ocupado}>
              Desconectar
            </button>
          </div>

          <label className="check">
            <input
              type="checkbox"
              checked={estado.envioNocturno}
              onChange={(e) => cambiarNocturno(e.target.checked)}
            />
            Enviar automáticamente una vez al día (a la hora de tu repaso nocturno)
          </label>
          <p className="muted">
            Por defecto apagado: se empieza a mano, igual que el copiar/pegar a Obsidian. Requiere
            que Chunker corra como servicio "siempre encendido".
          </p>
        </>
      )}

      {aviso && <p className="ok">{aviso}</p>}
      {error && <p className="error">{error}</p>}
    </section>
  )
}

/** Fila editable de un recordatorio (hora + activo + guardar). */
function RecordatorioFila({
  titulo,
  descripcion,
  horaInicial,
  activoInicial,
  onGuardar,
}: {
  titulo: string
  descripcion: string
  horaInicial: string
  activoInicial: boolean
  onGuardar: (hora: string, activo: boolean) => Promise<void>
}) {
  const [hora, setHora] = useState(horaInicial)
  const [activo, setActivo] = useState(activoInicial)
  const [guardando, setGuardando] = useState(false)
  const [ok, setOk] = useState(false)

  async function guardar() {
    setGuardando(true)
    setOk(false)
    await onGuardar(hora, activo)
    setGuardando(false)
    setOk(true)
    setTimeout(() => setOk(false), 1500)
  }

  return (
    <div className="recordatorio-fila">
      <div className="recordatorio-info">
        <strong>{titulo}</strong>
        <span className="muted">{descripcion}</span>
      </div>
      <input type="time" value={hora} onChange={(e) => setHora(e.target.value)} />
      <label className="check">
        <input type="checkbox" checked={activo} onChange={(e) => setActivo(e.target.checked)} />
        Activo
      </label>
      <button type="button" className="ghost" onClick={guardar} disabled={guardando}>
        {ok ? '✅' : guardando ? '…' : 'Guardar'}
      </button>
    </div>
  )
}
