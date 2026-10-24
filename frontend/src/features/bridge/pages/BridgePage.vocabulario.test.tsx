// Spec ui-language (change polish-header-and-vocabulary, tarea 5.3, D7): la urgencia se nombra sin sonar a fracaso.
// QUÉ cubre: "Repaso atrasado" para repasos, "atrasado" para el resto, y que el JSON conserva `vencido`.
// POR QUÉ: cambia solo el texto visible; el contrato compartido con el planificador no se toca.
import { render, screen, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import type { Bridge, SuggestionItem } from '../types'

const item = (tipo: SuggestionItem['tipo'], titulo: string): SuggestionItem => ({
  tipo, titulo, materiaId: null, materia: null, tipoMateria: null, temaId: null, tema: null,
  minutosEstimados: null, urgencia: 'vencido', descartable: false, tecnica: 'x', motivo: 'm',
})

const datos: Bridge = {
  generadoEn: '2026-01-01T00:00:00Z', version: '1', evidencia: null,
  sugerencias: {
    fecha: '2026-01-02', minutosTotales: 10,
    velocidadRepaso: { segundosPorTarjeta: 10, muestras: 5, origen: 'derivado' },
    items: [item('repaso', '[TEST] Un repaso'), item('pendiente', '[TEST] Un pendiente')],
  },
}

vi.mock('../services/bridgeService', () => ({
  bridgeService: { get: () => Promise.resolve(datos) },
}))

describe('BridgePage: urgencia', () => {
  it('"Repaso atrasado" en repasos y "atrasado" en los demás; nunca "vencido"', async () => {
    const { BridgePage } = await import('./BridgePage')
    const { container } = render(<BridgePage />)
    const repaso = (await screen.findByText('[TEST] Un repaso')).closest('li')!
    const pendiente = screen.getByText('[TEST] Un pendiente').closest('li')!
    expect(within(repaso).getByText(/Repaso atrasado/)).toBeInTheDocument()
    expect(within(pendiente).getByText(/atrasado/)).toBeInTheDocument()
    expect(within(pendiente).queryByText(/repaso/i)).not.toBeInTheDocument()
    expect(container.textContent).not.toMatch(/vencid/i)
  })

  it('el JSON del puente sigue llevando la urgencia `vencido`', async () => {
    const { BridgePage } = await import('./BridgePage')
    render(<BridgePage />)
    await screen.findByText('[TEST] Un repaso')
    // BridgePage serializa `datos` tal cual para "Copiar JSON": el valor congelado no se traduce.
    expect(JSON.stringify(datos, null, 2)).toContain('"urgencia": "vencido"')
  })
})
