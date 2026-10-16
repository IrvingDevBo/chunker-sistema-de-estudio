// Tests de refuerzo (pasada independiente, change ui-hub-repaso-y-mezclas):
// `getDue` ganó un parámetro opcional `subjectIds` (D4/D7) para que lanzar
// una mezcla o "Repasar esta materia" reuse la misma cola. No había tests de
// este servicio; se agregan los casos borde del armado del query param.
import { describe, expect, it, vi } from 'vitest'
import { axiosClient } from '../../../shared/api/axiosClient'
import { cardsService } from './cardsService'

vi.mock('../../../shared/api/axiosClient', () => ({
  axiosClient: { get: vi.fn(() => Promise.resolve({ data: [] })) },
}))

describe('cardsService.getDue — armado del filtro por materias', () => {
  it('sin subjectIds, pide la cola global (subjects=undefined, sin filtro)', async () => {
    await cardsService.getDue()
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: undefined } })
  })

  it('con un array vacío, NO manda filtro (se trata igual que sin argumento: cola global)', async () => {
    await cardsService.getDue([])
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: undefined } })
  })

  it('con un solo id, manda ese único id (caso "Repasar esta materia")', async () => {
    await cardsService.getDue(['materia-1'])
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: 'materia-1' } })
  })

  it('con varios ids, los une con comas en el orden recibido', async () => {
    await cardsService.getDue(['a', 'b', 'c'])
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: 'a,b,c' } })
  })

  it('con ids repetidos, los pasa tal cual (no deduplica en el frontend)', async () => {
    await cardsService.getDue(['a', 'a', 'b'])
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: 'a,a,b' } })
  })
})

describe('cardsService.getDue — filtro por temas (cierre guiado de ronda)', () => {
  it('con topicIds, manda topics unidos con comas', async () => {
    await cardsService.getDue(undefined, ['t1', 't2'])
    expect(axiosClient.get).toHaveBeenCalledWith('/reviews/due', { params: { subjects: undefined, topics: 't1,t2' } })
  })
})
