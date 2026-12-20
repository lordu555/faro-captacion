// Las mismas reglas que ValidadorRegistro.cs y Contacto.cs. El servidor siempre tiene la última palabra.

export interface DatosFormulario {
  nombre: string
  correo: string
  celular: string
  aceptaPolitica: boolean
}

export type Errores = Record<string, string>

export const normalizarCorreo = (correo: string) => correo.trim().toLowerCase()
export const normalizarCelular = (celular: string) => celular.replace(/\s/g, '')

export function validar(datos: DatosFormulario): Errores {
  const errores: Errores = {}

  const nombre = datos.nombre.trim()
  if (nombre.length < 2 || nombre.length > 80) errores.nombre = 'El nombre debe tener entre 2 y 80 caracteres.'

  const correo = normalizarCorreo(datos.correo)
  if (correo.length > 120) errores.correo = 'El correo no puede superar 120 caracteres.'
  else if (!/^[^\s@,;\p{Cc}\p{Cf}]+@[\p{L}\p{N}-]+(\.[\p{L}\p{N}-]+)+$/u.test(correo))
    errores.correo = 'Escribe un correo válido, por ejemplo nombre@correo.co.'

  const celular = normalizarCelular(datos.celular)
  if (celular !== '' && !/^3[0-9]{9}$/.test(celular))
    errores.celular = 'El celular debe tener 10 dígitos y empezar por 3.'

  if (!datos.aceptaPolitica) errores.aceptaPolitica = 'Debes aceptar la política de tratamiento de datos.'

  return errores
}
