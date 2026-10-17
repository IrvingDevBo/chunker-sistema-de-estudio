// Tests en ROJO antes del código (confirmacion-feedback-y-pausa-pomodoro, grupo 1).
// Cubren los 5 escenarios de specs/confirmation-dialog/spec.md.
import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ConfirmDialog } from './ConfirmDialog'

describe('ConfirmDialog', () => {
  it('al confirmar, ejecuta la acción y cierra el modal', async () => {
    const onConfirm = vi.fn()
    const onClose = vi.fn()
    const user = userEvent.setup()
    render(<ConfirmDialog message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    await user.click(screen.getByRole('button', { name: 'Confirmar' }))

    expect(onConfirm).toHaveBeenCalledTimes(1)
    expect(onClose).toHaveBeenCalledTimes(1)
  })

  it('al cancelar, NO ejecuta la acción y cierra el modal', async () => {
    const onConfirm = vi.fn()
    const onClose = vi.fn()
    const user = userEvent.setup()
    render(<ConfirmDialog message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    await user.click(screen.getByRole('button', { name: 'Cancelar' }))

    expect(onConfirm).not.toHaveBeenCalled()
    expect(onClose).toHaveBeenCalledTimes(1)
  })

  it('variante destructiva: el botón de confirmar lleva el estilo destructivo', () => {
    render(<ConfirmDialog message="¿Borrar?" destructive onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Confirmar' })).toHaveClass('boton-destructivo')
  })

  it('variante normal: el botón de confirmar NO lleva el estilo destructivo', () => {
    render(<ConfirmDialog message="¿Continuar?" onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Confirmar' })).not.toHaveClass('boton-destructivo')
  })

  it('el foco inicial cae en el botón Cancelar, no en el de Confirmar', () => {
    render(<ConfirmDialog message="¿Seguro?" onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Cancelar' })).toHaveFocus()
  })

  it('Escape cierra el modal sin ejecutar la acción', async () => {
    const onConfirm = vi.fn()
    const onClose = vi.fn()
    const user = userEvent.setup()
    render(<ConfirmDialog message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    await user.keyboard('{Escape}')

    expect(onConfirm).not.toHaveBeenCalled()
    expect(onClose).toHaveBeenCalledTimes(1)
  })

  // Pasada independiente del tester (modo B): la spec NO define qué pasa si
  // `onConfirm` lanza. CARACTERIZACIÓN del comportamiento actual (no una regla
  // deseada): `confirmar()` llama a `onConfirm()` y LUEGO a `onClose()` en
  // secuencia síncrona (ver ConfirmDialog.tsx líneas 48-51); si `onConfirm`
  // lanza, `onClose()` nunca se alcanza y la excepción sube sin capturarse. El
  // modal queda, en los hechos, abierto (nadie llamó a onClose). Este
  // comportamiento no está especificado en specs/confirmation-dialog/spec.md;
  // se reporta para que Irving decida si quiere una regla explícita (p. ej.
  // "cerrar siempre" o "mantener abierto a propósito con mensaje de error").
  it('CARACTERIZACIÓN: si onConfirm lanza, onClose NO se llama (el modal queda sin cerrar)', () => {
    const onConfirm = vi.fn(() => {
      throw new Error('falló la acción')
    })
    const onClose = vi.fn()
    render(<ConfirmDialog message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    // Esta versión de React NO relanza el error síncronamente al llamador de
    // fireEvent/dispatchEvent: lo reporta por su propio canal de error no
    // capturado (visible como "Uncaught Exception" en la salida del test).
    // Por eso acá se silencia ese reporte (ya lo evidencia la corrida de la
    // suite) y se verifica lo que de verdad importa para la spec: la
    // SECUENCIA onConfirm -> onClose en `confirmar()` se corta a medias.
    const onError = vi.fn((e: ErrorEvent) => e.preventDefault())
    window.addEventListener('error', onError)
    try {
      fireEvent.click(screen.getByRole('button', { name: 'Confirmar' }))
    } finally {
      window.removeEventListener('error', onError)
    }

    expect(onConfirm).toHaveBeenCalledTimes(1)
    expect(onClose).not.toHaveBeenCalled()
  })
})
