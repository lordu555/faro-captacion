import { describe, expect, it } from 'vitest'
import { validar, type DatosFormulario } from '../validacion'

// Los mismos casos que ValidadorPruebas.cs en el servidor.
const base: DatosFormulario = { nombre: 'Laura', correo: 'laura@correo.co', celular: '', aceptaPolitica: true }
const valido = (cambio: Partial<DatosFormulario>, campo: string) => !(campo in validar({ ...base, ...cambio }))

describe('validar', () => {
  it.each([
    ['3156789012', true],
    ['315 678 9012', true],
    ['', true],
    ['   ', true],
    ['315-678-9012', false],
    ['+57 315 678 9012', false],
    ['6014567890', false],
    ['315678901', false],
  ])('celular "%s": %s', (celular, esperado) => expect(valido({ celular }, 'celular')).toBe(esperado))

  it.each([
    [' Laura.Restrepo@Correo.co ', true],
    ['laura', false],
    ['laura@correo', false],
    ['laura restrepo@correo.co', false],
    ['', false],
    ['laura@correo.co,', false],
    ['laura@correo.co.', false],
    ['laura@correo..co', false],
    ['laura,@correo.co', false],
    ['\u200Blaura@correo.co', false],
    ['laura+faro@ventas.mi-correo.com.co', true],
    ['a'.repeat(110) + '@correo.co', true],
    ['a'.repeat(111) + '@correo.co', false],
  ])('correo "%s": %s', (correo, esperado) => expect(valido({ correo }, 'correo')).toBe(esperado))

  it.each([
    [1, false],
    [2, true],
    [80, true],
    [81, false],
  ])('nombre de %i caracteres: %s', (largo, esperado) =>
    expect(valido({ nombre: ` ${'a'.repeat(largo)} ` }, 'nombre')).toBe(esperado))

  it('exige aceptar la política', () => expect(valido({ aceptaPolitica: false }, 'aceptaPolitica')).toBe(false))
})
