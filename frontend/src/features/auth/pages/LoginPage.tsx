import { useState, type FormEvent } from 'react'
import { ThemeToggle } from '../../../shared/theme/ThemeToggle'
import { Link, useNavigate } from 'react-router-dom'
import { getApiErrorMessage } from '../../../shared/api/axiosClient'
import { useAuth } from '../hooks/useAuth'
import { BrandIcon } from '../../../shared/icons'

/**
 * CONCEPTO: Componente funcional + formulario controlado.
 * Cada input refleja un useState y cada cambio actualiza el estado
 * ("controlled component"): React es la única fuente de verdad del form.
 */
export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault() // evita el submit clásico (recarga de página)
    setError(null)
    setLoading(true)
    try {
      await login({ email, password })
      navigate('/') // sesión creada → al dashboard
    } catch (err) {
      setError(getApiErrorMessage(err))
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="auth-layout">
      <form className="card auth-card" onSubmit={handleSubmit}>
        <h1 className="brand"><BrandIcon className="brand-icon" aria-hidden="true" /> Chunker</h1>
        <ThemeToggle />
        <p className="muted">
          Tu sistema de estudio <em>Learning How to Learn</em>
        </p>

        <label>
          Email
          <input
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="tu@email.com"
            autoComplete="email"
            required
          />
        </label>

        <label>
          Contraseña
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            placeholder="••••••••"
            autoComplete="current-password"
            required
          />
        </label>

        {error && <p className="error">{error}</p>}

        <button type="submit" disabled={loading}>
          {loading ? 'Entrando…' : 'Entrar'}
        </button>

        <p className="muted">
          ¿Primera vez? <Link to="/register">Crea tu cuenta</Link>
        </p>
      </form>
    </div>
  )
}
