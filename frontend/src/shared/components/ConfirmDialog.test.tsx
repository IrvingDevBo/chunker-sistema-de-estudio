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
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    await user.click(screen.getByRole('button', { name: 'Sí, hacerlo' }))

    expect(onConfirm).toHaveBeenCalledTimes(1)
    expect(onClose).toHaveBeenCalledTimes(1)
  })

  it('al cancelar, NO ejecuta la acción y cierra el modal', async () => {
    const onConfirm = vi.fn()
    const onClose = vi.fn()
    const user = userEvent.setup()
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    await user.click(screen.getByRole('button', { name: 'No, volver' }))

    expect(onConfirm).not.toHaveBeenCalled()
    expect(onClose).toHaveBeenCalledTimes(1)
  })

  it('variante destructiva: el botón de confirmar lleva el estilo destructivo', () => {
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Borrar?" destructive onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Sí, hacerlo' })).toHaveClass('boton-destructivo')
  })

  it('variante normal: el botón de confirmar NO lleva el estilo destructivo', () => {
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Continuar?" onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Sí, hacerlo' })).not.toHaveClass('boton-destructivo')
  })

  it('el foco inicial cae en el botón seguro, no en el de confirmar', () => {
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Seguro?" onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'No, volver' })).toHaveFocus()
  })

  it('Escape cierra el modal sin ejecutar la acción', async () => {
    const onConfirm = vi.fn()
    const onClose = vi.fn()
    const user = userEvent.setup()
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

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
    render(<ConfirmDialog confirmLabel="Sí, hacerlo" cancelLabel="No, volver" message="¿Seguro?" onConfirm={onConfirm} onClose={onClose} />)

    // Esta versión de React NO relanza el error síncronamente al llamador de
    // fireEvent/dispatchEvent: lo reporta por su propio canal de error no
    // capturado (visible como "Uncaught Exception" en la salida del test).
    // Por eso aquí se silencia ese reporte (ya lo evidencia la corrida de la
    // suite) y se verifica lo que de verdad importa para la spec: la
    // SECUENCIA onConfirm -> onClose en `confirmar()` se corta a medias.
    const onError = vi.fn((e: ErrorEvent) => e.preventDefault())
    window.addEventListener('error', onError)
    try {
      fireEvent.click(screen.getByRole('button', { name: 'Sí, hacerlo' }))
    } finally {
      window.removeEventListener('error', onError)
    }

    expect(onConfirm).toHaveBeenCalledTimes(1)
    expect(onClose).not.toHaveBeenCalled()
  })

  // Spec confirmation-dialog (Botones con verbos que nombran la acción), design D7:
  // las etiquetas son OBLIGATORIAS y no hay "Confirmar"/"Cancelar" por defecto.
  // QUÉ: si alguien omite las etiquetas (TypeScript lo impide; aquí se fuerza con un cast),
  // el diálogo no inventa textos genéricos. POR QUÉ: un "Cancelar" genérico es ambiguo
  // cuando la pregunta es "¿Cancelar la sesión?".
  it('no inventa "Confirmar" ni "Cancelar" por defecto cuando faltan las etiquetas', () => {
    const sinEtiquetas = { message: '¿Seguro?', onConfirm: () => {}, onClose: () => {} } as unknown as Parameters<typeof ConfirmDialog>[0]
    render(<ConfirmDialog {...sinEtiquetas} />)

    expect(screen.queryByRole('button', { name: 'Confirmar' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Cancelar' })).toBeNull()
  })

  it('muestra exactamente las etiquetas recibidas en el botón seguro y en el de confirmar', () => {
    render(<ConfirmDialog message="¿Cancelar la sesión?" cancelLabel="Seguir estudiando" confirmLabel="Sí, cancelar sesión" onConfirm={() => {}} onClose={() => {}} />)

    expect(screen.getByRole('button', { name: 'Seguir estudiando' })).toHaveFocus()
    expect(screen.getByRole('button', { name: 'Sí, cancelar sesión' })).toBeInTheDocument()
  })
})
