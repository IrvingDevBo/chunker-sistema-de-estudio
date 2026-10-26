import { useEffect, useState, type ReactNode } from 'react'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { ConfirmDialog } from '../../../shared/components/ConfirmDialog'
import { WhyBox } from '../../../shared/components/WhyBox'
import { googleService } from '../../google/services/googleService'
import type { GoogleStatus } from '../../google/types'
import { systemService } from '../../system/services/systemService'
import { remindersService } from '../services/remindersService'
import type { Reminder, ReminderType } from '../types'
import { CalendarIcon, DoneIcon, NotificationsOffIcon, NotificationsOnIcon, RemindersIcon, ReviewIcon, SendIcon, ServerIcon, SettingsIcon, WarningIcon } from '../../../shared/icons'

/** Metadatos de UI de cada tipo de recordatorio. */
const REMINDER_TYPES: { type: ReminderType; title: ReactNode; defaultTime: string; description: string }[] = [
  {
    type: 'SesionDiaria',
    title: <>🍅 Sesión diaria de estudio</>,
    defaultTime: '18:00',
    description: 'Una hora fija convierte el estudiar en un hábito con "señal".',
  },
  {
    type: 'RepasoNocturno',
    title: <><ReviewIcon className="icon" aria-hidden="true" /> Repaso antes de dormir</>,
    defaultTime: '22:00',
    description: 'Repasar antes de dormir consolida el material durante el sueño.',
  },
]

/**
 * Ajustes: configuración de los recordatorios (PRD Fase 5.2a). Cada tipo tiene
 * su fila (hora + activo). El botón de permiso pide la autorización de
 * notificaciones del navegador (gesto del usuario, como exige la API).
 */
export function SettingsPage() {
  const [reminders, setReminders] = useState<Reminder[]>([])
  const [error, setError] = useState<string | null>(null)
  const [permiso, setPermiso] = useState<NotificationPermission>(
    typeof Notification !== 'undefined' ? Notification.permission : 'denied',
  )
  // Confirmación in-app de "Apagar servidor" (reemplaza window.confirm).
  const [confirmandoApagado, setConfirmandoApagado] = useState(false)

  useEffect(() => {
    remindersService.getAll().then(setReminders).catch((e) => setError(getApiErrorMessage(e)))
  }, [])

  function reminderOf(type: ReminderType) {
    return reminders.find((r) => r.type === type)
  }

  async function guardar(type: ReminderType, time: string, isActive: boolean) {
    setError(null)
    try {
      const existente = reminderOf(type)
      const guardado = existente
        ? await remindersService.update(existente.id, time, isActive)
        : await remindersService.create(type, time, isActive)
      setReminders((prev) => {
        const resto = prev.filter((r) => r.type !== type)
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
    try {
      await systemService.shutdown()
      setError('Servidor apagándose… reencender es fuera de la web.')
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  return (
    <div className="page">

      <main className="content width-form">
        <section className="card">
          <h2><RemindersIcon className="icon" aria-hidden="true" /> Recordatorios</h2>
          <p className="microtexto-pedagogico">
            Pon una hora fija para estudiar y para repasar.{' '}
            <WhyBox title="¿por qué una hora fija?">
              Un hábito tiene 4 partes: <strong>señal → rutina → recompensa → creencia</strong>. Chunker
              ya te da la recompensa (rachas); una hora fija añade la <strong>señal</strong> que
              faltaba: el tiempo se vuelve el disparador de ponerte a estudiar.
            </WhyBox>
          </p>

          {/* Estado del permiso de notificaciones del sistema. */}
          <div className="permiso-fila">
            {permiso === 'granted' ? (
              <span className="muted"><NotificationsOnIcon className="icon" aria-hidden="true" /> Notificaciones del sistema activadas.</span>
            ) : (
              <>
                <span className="muted">
                  <NotificationsOffIcon className="icon" aria-hidden="true" /> Sin permiso de notificaciones. Verás un aviso dentro de la app; para
                  notificaciones del sistema, actívalas:
                </span>
                <button type="button" className="secundario" onClick={pedirPermiso}>
                  Activar notificaciones
                </button>
              </>
            )}
          </div>

          <div className="ajustes-recordatorios">
            {REMINDER_TYPES.map((meta) => {
              const actual = reminderOf(meta.type)
              return (
                <ReminderRow
                  key={meta.type}
                  title={meta.title}
                  description={meta.description}
                  initialTime={actual?.time ?? meta.defaultTime}
                  initialActive={actual?.isActive ?? false}
                  onGuardar={(time, isActive) => guardar(meta.type, time, isActive)}
                />
              )
            })}
          </div>

          {error && <p className="error">{error}</p>}

          <p className="muted aviso-limitacion">
            <WarningIcon className="icon" aria-hidden="true" /> Con Chunker abierto en el navegador el aviso aparece aquí (banner). Si además corres
            Chunker como servicio ("siempre encendido"), el recordatorio suena como notificación de
            Windows aunque la app esté cerrada.
          </p>
        </section>

        {/* Puente con Google Calendar (Fase 9). */}
        <GoogleCalendarSection />

        {/* Apagado del servidor (Fase 5.6d) — solo relevante en el modo
            "siempre encendido". Apaga el backend; reencender es FUERA de la web. */}
        <section className="card">
          <h2><ServerIcon className="icon" aria-hidden="true" /> Servidor</h2>
          <p className="muted">
            Si corres Chunker como servicio "siempre encendido", aquí puedes apagarlo.
            <WarningIcon className="icon" aria-hidden="true" /> Para volver a encenderlo, usa <code>iniciar-chunker.bat</code> (o <code>sc start ChunkerApi</code>):
            el navegador no puede levantar un servidor apagado.
          </p>
          <button type="button" className="ghost danger" onClick={() => setConfirmandoApagado(true)}>
            Apagar servidor
          </button>

          {confirmandoApagado && (
            <ConfirmDialog
              message={
                '¿Apagar el servidor de Chunker? La web dejará de funcionar. Para reencender ' +
                'usa iniciar-chunker.bat (o sc start ChunkerApi) — no se puede desde aquí.'
              }
              confirmLabel="Apagar servidor"
              cancelLabel="Dejarlo encendido"
              onConfirm={apagarServidor}
              onClose={() => setConfirmandoApagado(false)}
            />
          )}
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
  const [estado, setEstado] = useState<GoogleStatus | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [aviso, setAviso] = useState<ReactNode>(null)
  const [ocupado, setOcupado] = useState(false)
  // Confirmación in-app de "Desconectar Google Calendar" (reemplaza window.confirm).
  const [confirmandoDesconectar, setConfirmandoDesconectar] = useState(false)

  useEffect(() => {
    googleService.getStatus().then(setEstado).catch(() => setEstado(null))

    // El callback de Google redirige aquí con ?google=… para poder decir cómo fue.
    const params = new URLSearchParams(window.location.search)
    const resultado = params.get('google')
    if (resultado === 'conectado') setAviso(<><DoneIcon className="icon" aria-hidden="true" /> Cuenta de Google conectada.</>)
    if (resultado === 'cancelado') setAviso('Conexión cancelada en Google.')
    if (resultado === 'error') setError('No se pudo completar la conexión con Google.')
    if (resultado) window.history.replaceState({}, '', '/ajustes')
  }, [])

  async function conectar() {
    setError(null)
    try {
      // NAVEGACIÓN completa, no fetch: es la pantalla de consentimiento de Google.
      window.location.href = await googleService.getConnectUrl()
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  async function desconectar() {
    setOcupado(true)
    setError(null)
    try {
      await googleService.disconnect()
      setEstado(await googleService.getStatus())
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
      const r = await googleService.sync()
      setAviso(<><SendIcon className="icon" aria-hidden="true" /> {r.created} creados, {r.updated} actualizados, {r.deleted} borrados.</>)
    } catch (e) {
      setError(getApiErrorMessage(e))
    } finally {
      setOcupado(false)
    }
  }

  async function changeNightly(isActive: boolean) {
    setError(null)
    try {
      setEstado(await googleService.setNightlyDispatch(isActive))
    } catch (e) {
      setError(getApiErrorMessage(e))
    }
  }

  if (!estado) return null

  return (
    <section className="card">
      <h2><CalendarIcon className="icon" aria-hidden="true" /> Google Calendar</h2>
      <p className="microtexto-pedagogico">
        Manda tus repasos al calendario como sugerencias de día.{' '}
        <WhyBox title="¿por qué solo la fecha?">
          Chunker sabe <strong>qué día</strong> toca repasar algo (lo calcula el espaciado), pero no
          sabe cómo es tu día. Por eso pone eventos de día completo y tentativos: la decisión de
          en qué bloque caben sigue siendo tuya, en tu planeación. Es una vía única —
          Chunker escribe en su propio calendario y <strong>nunca lee el tuyo</strong>.
        </WhyBox>
      </p>

      {!estado.configured ? (
        <p className="muted">
          <SettingsIcon className="icon" aria-hidden="true" /> Integración <strong>no configurada</strong> en este servidor. Requiere unas credenciales
          de Google (ver <code>INSTALACION.md</code>). El resto de Chunker funciona igual.
        </p>
      ) : !estado.connected ? (
        <>
          <p className="muted">No conectado.</p>
          <button type="button" onClick={conectar}>Conectar Google Calendar</button>
        </>
      ) : (
        <>
          <p className="muted">
            <DoneIcon className="icon" aria-hidden="true" /> Conectado como <strong>{estado.email ?? 'tu cuenta'}</strong>. Los repasos van al
            calendario <strong>"Chunker"</strong>.
          </p>

          <div className="acciones-nota">
            <button type="button" onClick={sincronizar} disabled={ocupado}>
              {ocupado ? 'Enviando…' : <><SendIcon className="icon" aria-hidden="true" /> Enviar repasos a Google Calendar</>}
            </button>
            <button type="button" className="ghost danger" onClick={() => setConfirmandoDesconectar(true)} disabled={ocupado}>
              Desconectar
            </button>
          </div>

          {confirmandoDesconectar && (
            <ConfirmDialog
              message="¿Desconectar Google Calendar? Los eventos ya creados se quedan en tu calendario."
              confirmLabel="Desconectar Google"
              cancelLabel="Mantener conectado"
              onConfirm={desconectar}
              onClose={() => setConfirmandoDesconectar(false)}
            />
          )}

          <label className="check">
            <input
              type="checkbox"
              checked={estado.nightlyDispatch}
              onChange={(e) => changeNightly(e.target.checked)}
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
function ReminderRow({
  title,
  description,
  initialTime,
  initialActive,
  onGuardar,
}: {
  title: ReactNode
  description: string
  initialTime: string
  initialActive: boolean
  onGuardar: (time: string, isActive: boolean) => Promise<void>
}) {
  const [time, setHora] = useState(initialTime)
  const [isActive, setActivo] = useState(initialActive)
  const [guardando, setGuardando] = useState(false)
  const [ok, setOk] = useState(false)

  async function guardar() {
    setGuardando(true)
    setOk(false)
    await onGuardar(time, isActive)
    setGuardando(false)
    setOk(true)
    setTimeout(() => setOk(false), 1500)
  }

  return (
    <div className="recordatorio-fila">
      <div className="recordatorio-info">
        <strong>{title}</strong>
        <span className="muted">{description}</span>
      </div>
      <input type="time" value={time} onChange={(e) => setHora(e.target.value)} />
      <label className="check">
        <input type="checkbox" checked={isActive} onChange={(e) => setActivo(e.target.checked)} />
        Activo
      </label>
      <button type="button" className="secundario" onClick={guardar} disabled={guardando}>
        {ok ? <><DoneIcon className="icon" aria-hidden="true" /> Guardado</> : guardando ? '…' : 'Guardar'}
      </button>
    </div>
  )
}
