# SPEC: corte vertical de captación de prospectos

Especificación técnica del corte de captación de Faro Digital: API, persistencia y cliente.

## 1. Objetivo

1. Registrar a cada persona **una sola vez por anunciante**, con la prueba de su autorización de tratamiento de datos.
2. Mostrar a los analistas el listado de una campaña sin correos ni celulares completos.
3. Mantener los tiempos de respuesta con 2.412.330 prospectos en una campaña.
4. No repetir las condiciones del incidente del Black Friday.

### Fuera de alcance

- Autenticación: ya existe. El README explica cómo se integraría.
- Más endpoints, pantallas o entidades que los descritos aquí. La portada solo contiene enlaces.
- Campo «ciudad»: solo se documenta en `GUIA-EXTENSION.md`.
- Edición de datos por parte de la persona, historial de interacciones, despliegue en la nube y refresco automático.

## 2. Stack

| Pieza | Elección |
|---|---|
| Servidor | .NET 10 (LTS), C#, ASP.NET Core minimal APIs |
| Base de datos | SQL Server 2022 en contenedor |
| Acceso a datos | EF Core con migraciones; SQL directo solo en los scripts de `sql/` |
| Cliente | Vue 3, TypeScript y Vite, con Node 24 LTS |
| Pruebas de servidor | xUnit y `WebApplicationFactory` contra SQL Server en contenedor |
| Pruebas de cliente | Vitest; Playwright y axe |
| Rendimiento | Programa de consola en .NET |
| Ejecución, pruebas y medición | Docker Compose |

El proveedor InMemory de EF Core no se usa: no aplica índices únicos.

## 3. Estructura

```text
faro-captacion/
├─ README.md
├─ docs/                      SPEC, DECISIONES, INCIDENTE, RIESGOS y GUIA-EXTENSION
├─ probar.ps1                 ejecuta todas las pruebas automatizadas
├─ medir.ps1                  mide el rendimiento con el volumen real
├─ docker-compose.yml  docker/
├─ src/
│  ├─ Dominio/                entidades, vigencia, reglas de correo y celular
│  ├─ Aplicacion/             casos de uso, validación, cursor, enmascarado e interfaces
│  ├─ Infraestructura/        DbContext, migraciones y repositorios
│  ├─ Api/                    endpoints y configuración
│  └─ cliente/                Vue
├─ pruebas/
│  ├─ Api.Pruebas/
│  └─ Rendimiento/
└─ sql/                       carga de campañas y volumen sintético
```

El servidor usa arquitectura onion: las dependencias apuntan hacia `Dominio`, que no conoce a los demás. `Aplicacion` define las interfaces de los repositorios e `Infraestructura` las implementa.

## 4. Reglas de negocio

| Id | Regla |
|---|---|
| RN-01 | La identidad de un prospecto es anunciante + correo normalizado (sin espacios en los extremos y en minúsculas). |
| RN-02 | El primer registro de esa identidad es facturable. Los siguientes no lo son. |
| RN-03 | La campaña de origen es la del primer registro y no cambia. |
| RN-04 | Cada envío de la misma persona para el mismo anunciante suma una interacción. El reintento de un mismo envío no suma. |
| RN-05 | Sin aceptación de la política no se guarda ningún dato. |
| RN-06 | Con aceptación se guardan la versión y la fecha y hora, tomada del reloj del servidor al recibir el envío. |
| RN-07 | Solo se aceptan las versiones de política incluidas en la configuración. |
| RN-08 | Solo se registra dentro de la vigencia de la campaña: desde el día de inicio hasta el final del día de fin, ambos incluidos, en hora de Bogotá. |
| RN-09 | Un reenvío no modifica nombre, celular ni autorización. |
| RN-10 | El listado de una campaña muestra los prospectos cuya campaña de origen es esa. |

## 5. Datos

### 5.1 Campana

| Columna | Tipo | Notas |
|---|---|---|
| Id | int identity | Clave primaria |
| Codigo | varchar(30) | Único |
| AnuncianteCodigo | varchar(50) | |
| Nombre | nvarchar(120) | |
| Canal | nvarchar(120) | |
| FechaInicio, FechaFin | date | Días de Bogotá |

### 5.2 Prospecto

| Columna | Tipo | Notas |
|---|---|---|
| Id | bigint identity | Clave primaria |
| AnuncianteCodigo | varchar(50) | Copiado de la campaña para poder aplicar la unicidad |
| CorreoNormalizado | nvarchar(120) | Collation binaria |
| CampanaOrigenId | int | |
| Nombre | nvarchar(80) | |
| Celular | char(10) null | Solo dígitos |
| FechaRegistro | datetime2(3) | UTC |
| VersionPolitica | varchar(30) | |
| FechaAceptacion | datetime2(3) | UTC |
| Interacciones | int | Empieza en 1 |
| UltimoEnvioId | uniqueidentifier null | Último `Idempotency-Key` procesado |

Una clave foránea compuesta `(CampanaOrigenId, AnuncianteCodigo)` hacia Campana impide que el anunciante copiado difiera del de la campaña.

### 5.3 Índices

| Índice | Columnas | Para qué |
|---|---|---|
| UX_Prospecto_Anunciante_Correo (único) | AnuncianteCodigo, CorreoNormalizado | RN-01, también con solicitudes simultáneas |
| IX_Prospecto_Listado | CampanaOrigenId, FechaRegistro DESC, Id DESC; incluye Nombre, CorreoNormalizado, Celular e Interacciones | Listado, sin ordenar ni volver a la tabla |

EF Core crea por convención un índice para la clave foránea. Se desactiva: ninguna consulta lo usa.

### 5.4 Scripts

- `sql/campanas.sql`: carga las 4 campañas del proyecto. Se puede ejecutar varias veces.
- `sql/volumen.sql`: crea 2.412.330 prospectos de BF-ALMA-26 con correos `@example.com`, en una base **distinta** a la de desarrollo. En ella amplía la fecha de fin de la campaña para poder medir registros (RN-08).
- `sql/lecturas.sql`: muestra las lecturas lógicas de `COUNT`, `OFFSET` y cursor en la base de volumen.

## 6. API

### 6.1 `POST /api/campanas/{codigoCampana}/prospectos`

Cabecera opcional `Idempotency-Key`: GUID que identifica el envío.

| Campo | Validación |
|---|---|
| nombre | De 2 a 80 caracteres, sin contar espacios en los extremos |
| correo | Hasta 120 caracteres, después de normalizar. Sin espacios, comas ni caracteres invisibles; el dominio son letras, números y guiones separados por un solo punto |
| celular | Opcional. Se quitan los espacios; si queda vacío es nulo; si no, cumple `^3[0-9]{9}$` |
| aceptaPolitica | Debe ser `true` |
| versionPolitica | Debe estar en `Politica:VersionesAceptadas` |

| Respuesta | Cuándo |
|---|---|
| 201 `{ id, facturable: true, campanaOrigen }` | Primer registro, o reintento de ese mismo envío |
| 200 `{ id, facturable: false, campanaOrigen }` | Persona ya registrada con ese anunciante |
| 400 `application/problem+json` | Errores por campo. Campaña fuera de vigencia: error en `codigoCampana` |
| 404 `application/problem+json` | La campaña no existe |

Procesamiento:

1. Buscar la campaña. Si no existe, 404.
2. Validar los campos y la vigencia. Si algo falla, 400 sin escribir nada.
3. Insertar el prospecto. Si funciona, 201.
4. Si SQL Server informa clave duplicada (errores 2601 o 2627), sumar la interacción en **una sola sentencia** `UPDATE`, condicionada a que `UltimoEnvioId` sea distinto o nulo. Sin cabecera, siempre suma.
5. Responder según el resultado:

| ¿El UPDATE modificó la fila? | Interacciones | Respuesta |
|---|---|---|
| Sí | Cualquiera | 200 |
| No: mismo envío | 1 | 201, resultado original |
| No: mismo envío | Más de 1 | 200, resultado original |

No se consulta antes de insertar: dos solicitudes simultáneas pasarían esa consulta.

### 6.2 `GET /api/campanas/{codigoCampana}/prospectos`

| Parámetro | Regla |
|---|---|
| desde | Opcional, `AAAA-MM-DD`. Inclusivo desde las 00:00 de Bogotá |
| tamano | De 1 a 100; por defecto 50 |
| cursor | Opcional y opaco. Contiene solo la fecha y el id de la última fila |

```json
{
  "items": [
    {
      "id": 1,
      "nombre": "Laura Restrepo",
      "correo": "l•••@correo.co",
      "celular": "•••••••890",
      "fechaRegistro": "2026-12-10T17:00:00Z",
      "interacciones": 2
    }
  ],
  "siguienteCursor": null
}
```

- Orden: `FechaRegistro DESC, Id DESC`.
- Se piden `tamano + 1` filas para saber si hay otra página. No hay `COUNT` ni `OFFSET`.
- `desde` se convierte una vez a UTC; nunca se transforma la columna.
- Parámetros inválidos: 400. Campaña inexistente: 404. Sin resultados: 200 con lista vacía.
- Si el cliente cancela, se cancela también la consulta SQL.
- Un celular nulo se devuelve como `null`.

## 7. Cliente

| Ruta | Pantalla |
|---|---|
| `/` | Portada con enlaces, solo para facilitar la revisión |
| `/campanas/:codigo/registro` | Formulario público |
| `/campanas/:codigo/prospectos` | Listado para analistas |

### 7.1 Formulario

- Aplica las mismas validaciones que el servidor, que siempre tiene la última palabra.
- Genera un GUID por envío y lo conserva en todos sus reintentos.
- Muestra cada error de la API junto a su campo. Los de `codigoCampana` y `versionPolitica` aparecen como mensaje general.
- Muestra el mismo mensaje de éxito con 200 y 201.
- Si el rechazo no corresponde a ningún campo, limpia el formulario: la persona no puede corregir nada.
- La versión de política que se muestra y se envía sale de la configuración del cliente.

### 7.2 Cola sin red

1. Si no hay respuesta en 10 s, falla la red o llega un 5xx, el envío pasa a una cola **en memoria** y el formulario se limpia.
2. El mensaje es «Pendiente de confirmar», nunca «Registro exitoso».
3. Se reintenta a los 2, 4, 8, 16 y luego cada 30 s.
4. Con 200 o 201 se elimina de la cola. Con otro 4xx también, y se avisa que un registro fue rechazado, sin datos personales.
5. Se muestra la cantidad de pendientes, sin nombres.
6. Si hay pendientes o un primer envío en curso, el navegador avisa antes de cerrar o recargar.
7. Cuando la cola termina, el mensaje de pendiente se reemplaza por el resultado.

### 7.3 Listado

- Filtro `desde`, botones Anterior y Siguiente, y botón Actualizar. No hay refresco automático.
- Anterior usa los cursores ya visitados, guardados en memoria.
- Actualizar vuelve a la primera página y conserva el filtro. Cambiar el filtro también vuelve a la primera.
- Cambiar el filtro cancela la solicitud anterior. Actualizar, Anterior y Siguiente quedan desactivados mientras carga.
- Si no hay respuesta en 10 s, muestra un error y permite intentarlo de nuevo.
- Muestra la hora de la última actualización. Las fechas se ven en hora de Bogotá.

### 7.4 Estados y accesibilidad

- Ambas pantallas muestran carga, vacío y error.
- WCAG 2.2 AA: etiquetas visibles, errores en texto asociados a su campo, foco en el primer error, foco en el botón mientras se envía, foco visible y cambios de estado anunciados al lector de pantalla.
- `autocomplete` con los valores `name`, `email` y `tel-national`. El autorrelleno se desactiva en la configuración de las tabletas compartidas, documentada en el README.

## 8. Seguridad y privacidad

- El enmascarado se hace en el servidor.
- No hay datos personales en URL, cursores ni logs.
- El mensaje de clave duplicada de SQL Server **incluye el correo**. Ese error se captura y los logs de EF Core que lo escribirían se desactivan. Una prueba lo comprueba.
- El cliente no guarda datos personales en el navegador. Lo único que se escribe es la posición de desplazamiento de `vue-router`, en `sessionStorage`.
- No hay secretos en el repositorio. La clave de SQL Server vive en `.env`, que Git ignora.
- El GET no debe publicarse sin integrar la autenticación existente.

## 9. Pruebas

### 9.1 Envíos de ejemplo

Con el reloj fijo en 2026-12-10 12:00 de Bogotá, en orden:

| # | Persona y campaña | Resultado |
|---|---|---|
| 1 | Laura, NAV | 201, facturable, origen NAV-ALMA-26 |
| 2 | Laura, HOG | 200, no facturable, origen NAV-ALMA-26 |
| 3 | Laura, FIB | 201, facturable, origen FIB-CONE-26 |
| 4 | Andrés, NAV | 400 en `aceptaPolitica` |
| 5 | Valentina, NAV | 201; celular guardado como `3156789012` |
| 6 | Camilo, FIB | 400 en `celular` |
| 7 | Sofía, BF | 400 en `codigoCampana`: la campaña terminó el 2026-11-30 |

Estado final: 3 prospectos, 3 facturables, 4 interacciones y 3 rechazos. NAV lista a Valentina y a Laura (2 interacciones); FIB, a Laura; HOG y BF quedan vacías.

### 9.2 Otros casos del servidor

- Solicitudes simultáneas con el mismo correo: una sola fila y un solo 201 si los envíos son distintos.
- Reintento con la misma clave, secuencial y simultáneo: no suma y repite el resultado original.
- Reenvío con otro nombre y celular: los datos originales no cambian.
- Vigencia: primer y último instante del periodo, y los inmediatos por fuera.
- `desde`: 23:59:59 del día anterior y 00:00:00 de Bogotá.
- Paginación sin repetir ni omitir filas con fechas iguales.
- Enmascarado, límites de tamaño, cursor inválido y campaña inexistente.
- Ningún correo en los logs al producirse un duplicado.

### 9.3 Cliente

- Validación con los mismos casos que el servidor.
- Errores de la API junto a cada campo.
- Cola: reintento con la misma clave, limpieza al confirmar y almacenamiento del navegador vacío.
- Axe en los estados de ambas pantallas, con Chromium, Edge y Firefox, en tamaño de escritorio y de tableta.
- Recorrido del formulario solo con teclado.

### 9.4 Rendimiento

Con la base de volumen y la API en Release: calentamiento y luego 60 s de carga simultánea, con las tasas del incidente: 19 registros y 7,6 listados por segundo.

| Caso | Límite p95 |
|---|---|
| Registro nuevo y registro repetido | 300 ms |
| Primera página, página intermedia, página cercana al final y listado con `desde` | 500 ms |

Se publican los resultados reales y las características del equipo, se cumpla o no el límite.

## 10. Límites conocidos

| Límite | Consecuencia |
|---|---|
| La cola vive en memoria | Recargar o apagar la tableta pierde los pendientes |
| Solo se recuerda el último envío | Un reintento intercalado con otro envío suma una interacción de más; nunca un cobro |
| Envío en cola al cierre de la campaña | Se rechaza si llega después de medianoche. Si ya se había guardado y solo se perdió la respuesta, el cliente lo muestra como rechazado |
| Hora de aceptación del servidor | Para un envío en cola es posterior a la real |
| Solo se conserva la primera autorización | No queda prueba de las aceptaciones posteriores |
| La respuesta distingue 200 de 201 | Quien inspeccione la red puede saber si un correo ya estaba registrado; lo impone el contrato |
| El autorrelleno depende del equipo | Una tableta mal configurada puede sugerir datos de otra persona |
| Registro y listado comparten servidor y pool | Las consultas acotadas reducen el riesgo de contagio, pero no lo eliminan |

## 11. Mejoras futuras

- Aceptar celulares con guiones, paréntesis y prefijo `+57`.
- Permitir que la persona corrija sus datos, salvo el correo, con un enlace de un solo uso enviado a ese correo.
- Guardar el historial de envíos y autorizaciones en una tabla propia.
- Refresco automático pausado en segundo plano y sin solicitudes solapadas, si el negocio lo pide.
