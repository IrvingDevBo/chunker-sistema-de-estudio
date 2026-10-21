import { describe, expect, it } from 'vitest'
import { partirEnBloques } from '../../../shared/components/TextWithCode'

/**
 * Refuerzo (pasada independiente del tester, modo B) sobre la función pura
 * partirEnBloques, que sustenta el render del cuerpo de la nota. Se prueba sin
 * DOM: el parser es el que decide qué es prosa y qué es código.
 */
describe('partirEnBloques — casos borde del cuerpo de la nota', () => {
  it('un fence sin cerrar no pierde contenido: el resto queda como texto', () => {
    // POR QUÉ: la spec pide que un ``` de apertura sin cierre no rompa el render
    // ni borre texto; el regex exige cierre, así que todo el resto es prosa.
    const texto = 'Antes\n```python\nprint(1)'
    const bloques = partirEnBloques(texto)

    expect(bloques).toEqual([{ tipo: 'texto', contenido: texto }])
  })

  it('un bloque mermaid vacío produce un bloque de código sin contenido, con su etiqueta', () => {
    // POR QUÉ: un diagrama aún no escrito no debe desaparecer ni romper el parseo.
    const bloques = partirEnBloques('```mermaid\n```')

    expect(bloques).toEqual([{ tipo: 'codigo', lenguaje: 'mermaid', contenido: '' }])
  })

  it('un fence sin lenguaje declarado no asigna etiqueta', () => {
    const bloques = partirEnBloques('```\nx = 1\n```')

    expect(bloques).toEqual([{ tipo: 'codigo', lenguaje: null, contenido: 'x = 1' }])
  })

  it('dos bloques seguidos con prosa entre ambos conservan el orden', () => {
    const bloques = partirEnBloques('a\n```js\n1\n```\nb\n```mermaid\nA-->B\n```\nc')

    expect(bloques.map((b) => b.tipo)).toEqual(['texto', 'codigo', 'texto', 'codigo', 'texto'])
    expect(bloques[1]).toEqual({ tipo: 'codigo', lenguaje: 'js', contenido: '1' })
    expect(bloques[3]).toEqual({ tipo: 'codigo', lenguaje: 'mermaid', contenido: 'A-->B' })
  })

  it('un texto sin fences es un único bloque de prosa intacto', () => {
    const texto = 'Solo prosa, con std::vector y :::, sin fences.'

    expect(partirEnBloques(texto)).toEqual([{ tipo: 'texto', contenido: texto }])
  })

  it('el parser no interpreta el contenido de un bloque: :: y ::: viajan verbatim', () => {
    // POR QUÉ: el código del usuario (std::vector, Mermaid con :::) debe mostrarse tal cual.
    const bloques = partirEnBloques('```mermaid\nA[Inicio]:::paso --> B\n```')

    expect(bloques[0]).toEqual({ tipo: 'codigo', lenguaje: 'mermaid', contenido: 'A[Inicio]:::paso --> B' })
  })
})
