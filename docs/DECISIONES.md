# Registro de decisiones — DS-FS-20261218-t0mp

Inicio: 14:20 · Fin de la Parte 1: <hora> · Fin: 16:26 (nota cometi un erro y olvide ir haciendo commits por loqneu solo se ve uno )

## Supuestos

| #    | Supuesto                                                                                        | Por qué lo asumí                                                                                                                                                     | Qué cambiaría si es falso                                                                                 |
| ---- | ----------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------- |
| S-01 | **Fuera de las fechas de la campaña no se registra. El envío 7 (Sofía, BF-ALMA-26) recibe 400** | El glosario define la campaña con inicio y fin. Los envíos vienen en orden de llegada: el 2 es de HOG, que empezó el 5 de diciembre, y BF terminó el 30 de noviembre | Se quita la validación de vigencia y el envío 7 pasa a 201. Serían 4 prospectos facturables en lugar de 3 |
| S-02 | El inicio y el fin de la campaña son días completos de Bogotá, ambos incluidos                  | La agencia está en Bogotá y la tabla solo trae fechas                                                                                                                | Solo cambia la conversión de zona horaria                                                                 |
| S-03 | No aceptar la política produce 400 en `aceptaPolitica`                                          | El contrato solo prevé 400 para datos inválidos y sin autorización no se guarda nada                                                                                 | Cambia el código de respuesta, no la regla de no guardar                                                  |
| S-04 | Los espacios en el celular son formato, no un error                                             | `315 678 9012` tiene 10 dígitos y empieza por 3                                                                                                                      | Se quita la normalización y el envío 5 pasa a 400                                                         |
| S-05 | Un reintento por red es el mismo envío y no suma interacción                                    | El glosario define interacción como «cada envío del formulario»                                                                                                      | Sobra la clave de idempotencia; el índice único sigue evitando duplicados                                 |
| S-06 | Un registro «termina» cuando el servidor lo confirma                                            | No se debe perder el registro ni dejar datos al terminar; la especificación no define «terminar»                                                                     | No se podría retener nada en memoria y un corte perdería el registro                                      |
| S-07 | Los 7 envíos llevan la versión PTD-2026-11                                                      | Es la vigente y la tabla no muestra ese dato                                                                                                                         | Cambian los resultados de los envíos con otra versión                                                     |
| S-08 | `desde` es inclusivo y se interpreta en hora de Bogotá                                          | Es el día que entiende un analista en Colombia                                                                                                                       | Solo cambia la zona de conversión                                                                         |
| S-09 | Campaña inexistente o parámetros inválidos en el GET devuelven 404 y 400                        | El contrato del GET solo define 200                                                                                                                                  | Cambian esos códigos                                                                                      |
| S-10 | El código de campaña llega en la ruta del cliente                                               | No hay endpoint para listar campañas y no se esperan más                                                                                                             | Haría falta un selector y otro endpoint                                                                   |

## Decisiones

### D-01 .NET 10 como plataforma del servidor

- **Tema:** stack
- **Contexto:** se exige .NET 8 o superior. El equipo tiene el SDK 11 y los runtimes 8, 9, 10 y 11.
- **Alternativas consideradas:**
  - .NET 11: lo más nuevo; obliga a tener el SDK 11 y no es LTS.
  - .NET 8: el mínimo pedido, pero su soporte terminó en noviembre de 2026.
- **Decisión:** .NET 10.
- **Por qué:** es la versión LTS vigente y se compila con el SDK 10 o superior.
- **Consecuencias y trade-offs:** gano soporte y facilidad para ejecutarlo; renuncio a las novedades de .NET 11, que este corte no necesita.
- **Dónde se ve:** `src/Api/Api.csproj`.

### D-02 Vue 3 con TypeScript en el cliente

- **Tema:** stack
- **Contexto:** el formulario necesita reintentos, cancelación de solicitudes y estados claros; además debo modificarlo en vivo.
- **Alternativas consideradas:**
  - React: equivalente en capacidades y con gran ecosistema; más código para formularios.
  - Angular: formularios muy completos; más estructura de la que piden dos pantallas.
  - Razor Pages: un solo proyecto; la cola sin red exigiría JavaScript a mano.
- **Decisión:** Vue 3, TypeScript y Vite.
- **Por qué:** cubre la cola y los formularios con poco código.
- **Consecuencias y trade-offs:** gano simplicidad; acepto un segundo proyecto con Node.
- **Dónde se ve:** `src/cliente/`.

### D-03 EF Core en la API y SQL directo en los scripts

- **Tema:** datos
- **Contexto:** hay que insertar sin duplicar, sumar de forma atómica y listar con rapidez.
- **Alternativas consideradas:**
  - Dapper: control total del SQL; sin migraciones y con más cambios manuales por cada campo nuevo.
  - Solo EF Core: un único estilo; poco adecuado para generar 2,4 millones de filas.
- **Decisión:** EF Core con migraciones; SQL directo para cargar campañas y volumen.
- **Por qué:** el rendimiento depende del índice y del cursor, no de la librería.
- **Consecuencias y trade-offs:** gano velocidad de cambio; debo revisar el SQL generado.
- **Dónde se ve:** `src/Infraestructura/`, `sql/`.

### D-04 Arquitectura onion

- **Tema:** arquitectura
- **Contexto:** hay que separar las reglas de negocio de SQL Server y poder defender y modificar la solución en vivo.
- **Alternativas consideradas:**
  - Un proyecto con carpetas por función (vertical slice): menos archivos para dos endpoints; la separación depende de la disciplina.
  - Todo en `Program.cs`: muy rápido; difícil de probar y mantener.
- **Decisión:** cuatro proyectos: Dominio, Aplicacion, Infraestructura y Api, con las dependencias hacia el dominio.
- **Por qué:** es la arquitectura que más domino. Además, el compilador impide que el dominio dependa de la base de datos, y los casos de uso se pueden probar con repositorios falsos, como hice con el registro.
- **Consecuencias y trade-offs:** hay más proyectos e interfaces de los que exige este tamaño, y un campo nuevo toca las cuatro capas o casi todas. Mantuve solo dos repositorios y dos casos de uso, sin bibliotecas de mediación.
- **Dónde se ve:** `src/Dominio`, `src/Aplicacion`, `src/Infraestructura`, `src/Api`; prueba `Sin_autorizacion_no_se_intenta_guardar`.

### D-05 Índice único por anunciante y correo normalizado

- **Tema:** datos
- **Contexto:** hubo cobros dobles por mayúsculas, espacios y registros en dos campañas.
- **Alternativas consideradas:**
  - Único por campaña y correo: simple; cobraría dos veces a quien llega por dos campañas.
  - Único solo por correo: impediría cobrar a otro anunciante por la misma persona.
  - Validar solo en código: sin cambios de esquema; falla con solicitudes simultáneas.
- **Decisión:** índice único (AnuncianteCodigo, CorreoNormalizado), con el anunciante copiado en Prospecto y una clave foránea compuesta que impide que difiera del de la campaña.
- **Por qué:** es exactamente la identidad del glosario y la base de datos la garantiza.
- **Consecuencias y trade-offs:** gano una garantía real; acepto duplicar el código del anunciante.
- **Dónde se ve:** `src/Infraestructura/FaroDbContext.cs`, índice `UX_Prospecto_Anunciante_Correo`.

### D-06 Insertar primero y tratar el choque

- **Tema:** patrón
- **Contexto:** en el incidente, dos intentos del mismo correo se procesaron a la vez y ambos dieron 201.
- **Alternativas consideradas:**
  - Consultar y luego insertar: intuitivo; ambas solicitudes pueden pasar la consulta.
  - `MERGE` o bloqueo serializable: todo en una operación; más difícil de explicar y con más bloqueos.
- **Decisión:** insertar; si SQL Server informa clave duplicada (2601 o 2627), sumar la interacción con un solo `UPDATE`.
- **Por qué:** es correcto con concurrencia y el caso nuevo se resuelve con una escritura.
- **Consecuencias y trade-offs:** gano corrección; un repetido cuesta una excepción y otra consulta.
- **Dónde se ve:** `src/Infraestructura/Repositorios.cs`; prueba `Envios_simultaneos_distintos_crean_una_sola_persona`.

### D-07 Cabecera `Idempotency-Key` y último envío en Prospecto

- **Tema:** patrón
- **Contexto:** si se pierde la respuesta, el cliente no sabe si el registro se guardó y reintenta.
- **Alternativas consideradas:**
  - Solo el índice único: sin cambios; cuenta interacciones falsas y cambia la respuesta original.
  - Tabla de envíos: reconoce cualquier reintento; agrega una tercera entidad.
- **Decisión:** cabecera opcional con un GUID, guardado en `UltimoEnvioId`.
- **Por qué:** corrige el conteo sin romper el contrato ni agregar entidades.
- **Consecuencias y trade-offs:** un reintento intercalado con otro envío suma una interacción de más, nunca un cobro.
- **Dónde se ve:** `src/Aplicacion/RegistrarProspecto.cs`, `src/Infraestructura/Repositorios.cs`, `src/cliente/src/api.ts`.

### D-08 Cola de envíos en memoria

- **Tema:** diseño
- **Contexto:** la red de las tabletas se corta con frecuencia y las usan decenas de personas al día.
- **Alternativas consideradas:**
  - Bloquear el formulario hasta confirmar: muy simple; detiene la tableta durante el corte.
  - IndexedDB cifrado: sobrevive a una recarga; deja datos en disco y la clave queda en el mismo navegador.
- **Decisión:** cola en memoria con reintentos a los 2, 4, 8, 16 y luego cada 30 s, y el mensaje «Pendiente de confirmar».
- **Por qué:** cubre el corte de red sin escribir datos personales en la tableta.
- **Consecuencias y trade-offs:** atiende a la siguiente persona; si se recarga o apaga la tableta, se pierde lo pendiente. Lo reduzco con un aviso antes de cerrar, que también cubre el primer envío.
- **Dónde se ve:** `src/cliente/src/cola.ts`, R-02 en `RIESGOS.md`.

### D-09 Rechazar fuera de vigencia con 400 en `codigoCampana`

- **Tema:** diseño
- **Contexto:** las campañas tienen fecha de fin, pero el contrato no dice qué responder fuera de ella.
- **Alternativas consideradas:**
  - Aceptar siempre: no pierde prospectos; la fecha de fin no serviría y habría cobros discutibles.
  - 409: más preciso; agrega una respuesta que el contrato no tiene.
  - Margen de 24 horas: cubre envíos en cola; el margen sería un número inventado.
- **Decisión:** 400 asociado al código de campaña, según el reloj del servidor.
- **Por qué:** una fecha de fin que no impide registrar no sirve, y el código de campaña ya es una entrada del contrato.
- **Consecuencias y trade-offs:** evita cobros fuera de fecha; un envío en cola que llegue después de medianoche del último día se rechaza.
- **Dónde se ve:** `src/Dominio/Campana.cs`; prueba `La_vigencia_usa_el_dia_de_Bogota`.

### D-10 Quitar los espacios del celular

- **Tema:** diseño
- **Contexto:** el envío 5 trae `315 678 9012`.
- **Alternativas consideradas:**
  - Validación estricta: literal; rechaza un número que se entiende bien.
  - Aceptar también guiones, paréntesis y `+57`: más cómodo; agrega reglas que los ejemplos no piden.
- **Decisión:** quitar espacios y exigir `^3[0-9]{9}$`, en cliente y servidor.
- **Por qué:** resuelve el caso mostrado y guarda un solo formato.
- **Consecuencias y trade-offs:** quien escriba `+57` verá un error. Queda como mejora futura.
- **Dónde se ve:** `src/Dominio/Contacto.cs`, `src/Aplicacion/ValidadorRegistro.cs` y `src/cliente/src/validacion.ts`, probados con los mismos casos.

### D-11 Lista de versiones de política aceptadas

- **Tema:** seguridad
- **Contexto:** hay que conservar la prueba de la versión aceptada.
- **Alternativas consideradas:**
  - Aceptar cualquier texto: simple; guardaría como prueba versiones inexistentes.
  - Solo la vigente: estricto; un cambio de política rechazaría envíos en cola que aceptaron la anterior.
- **Decisión:** lista en configuración, hoy solo con PTD-2026-11.
- **Por qué:** la prueba solo sirve si la versión existe.
- **Consecuencias y trade-offs:** al publicar una política hay que actualizar la configuración. La hora es la del servidor, posterior a la real si el envío esperó en cola.
- **Dónde se ve:** `src/Api/appsettings.json`.

### D-12 Un reenvío no cambia los datos guardados

- **Tema:** seguridad
- **Contexto:** el formulario es público y no comprueba que el correo sea de quien escribe.
- **Alternativas consideradas:**
  - Reemplazar: datos más recientes; cualquiera podría cambiar el celular de otra persona.
  - Completar solo lo vacío: aprovecha datos nuevos; permite agregar un celular falso.
- **Decisión:** solo cambian `Interacciones` y `UltimoEnvioId`.
- **Por qué:** sin verificar la identidad no es seguro modificar datos.
- **Consecuencias y trade-offs:** un cambio legítimo no se refleja y solo se conserva la primera autorización.
- **Dónde se ve:** `src/Infraestructura/Repositorios.cs`; prueba `Un_reenvio_no_cambia_los_datos_originales`.

### D-13 Paginación por cursor, sin total

- **Tema:** rendimiento
- **Contexto:** en la versión 1, la página 48.210 tardó 6,4 s y cada carga contaba toda la campaña.
- **Alternativas consideradas:**
  - `OFFSET`: permite ir a cualquier página; recorre todas las filas que salta.
  - `OFFSET` con total en caché: alivia el conteo; no arregla las páginas profundas.
- **Decisión:** cursor opaco con fecha e id, 50 filas por defecto y 100 como máximo.
- **Por qué:** con el índice adecuado, el costo no crece con la profundidad. En nuestra base, la página 48.210 necesita 43.726 lecturas con `OFFSET` y 5 con cursor.
- **Consecuencias y trade-offs:** se pierden el total exacto y el salto a una página cualquiera.
- **Dónde se ve:** `src/Infraestructura/Repositorios.cs`, `src/Aplicacion/Cursor.cs` y `sql/lecturas.sql`.

### D-14 Índice que cubre el listado

- **Tema:** rendimiento
- **Contexto:** el plan de la versión 1 muestra un recorrido del índice y un ordenamiento.
- **Alternativas consideradas:**
  - Índice solo por campaña: pequeño; obliga a ordenar.
  - Índice por campaña, fecha e id sin columnas incluidas: evita ordenar; vuelve a la tabla por cada fila.
- **Decisión:** (CampanaOrigenId, FechaRegistro DESC, Id DESC), con las columnas del listado incluidas.
- **Por qué:** la consulta lee en orden solo las filas que muestra.
- **Consecuencias y trade-offs:** ocupa más espacio, duplica datos personales en el índice y cada interacción también lo actualiza. Para no encarecer más cada registro, quité el índice que EF Core crea para la clave foránea: ninguna consulta lo usa.
- **Dónde se ve:** `src/Infraestructura/FaroDbContext.cs`, índice `IX_Prospecto_Listado`.

### D-15 Guardar en UTC y filtrar por día de Bogotá

- **Tema:** datos
- **Contexto:** a las 7 p. m. de Bogotá ya es el día siguiente en UTC.
- **Alternativas consideradas:**
  - Filtrar por día UTC: simple; mezcla personas del día anterior.
  - Zona del navegador: flexible; dos analistas verían listas distintas.
- **Decisión:** convertir la medianoche de Bogotá a UTC y comparar con la columna sin transformarla.
- **Por qué:** coincide con lo que espera el analista y permite usar el índice.
- **Consecuencias y trade-offs:** si la agencia opera en otro país, la zona deberá ser configurable.
- **Dónde se ve:** `src/Dominio/HoraBogota.cs`; prueba `Desde_incluye_la_medianoche_de_Bogota_y_excluye_el_instante_anterior`.

### D-16 Enmascarar en el servidor y mantener los correos fuera de los logs

- **Tema:** seguridad
- **Contexto:** el navegador nunca debe recibir correos ni celulares completos, y los logs no deben tener datos personales.
- **Alternativas consideradas:**
  - Enmascarar en el cliente: menos trabajo en la API; los datos completos llegarían al navegador.
  - Confiar en la configuración por defecto de los logs: sin esfuerzo; el mensaje de clave duplicada de SQL Server incluye el correo.
- **Decisión:** enmascarar antes de responder, capturar el error de duplicado y desactivar los logs de EF Core que lo escribirían.
- **Por qué:** lo que no sale del servidor no se puede filtrar en el navegador.
- **Consecuencias y trade-offs:** se pierde algo de detalle al diagnosticar errores. Al quitar esta protección, la prueba de logs falla: la fuga era real.
- **Dónde se ve:** `src/Aplicacion/Enmascarador.cs`, `src/Infraestructura/RegistroServicios.cs`; prueba `Los_logs_no_contienen_datos_personales`.

### D-17 Mismo mensaje para registro nuevo y repetido

- **Tema:** seguridad
- **Contexto:** la respuesta permite saber si un correo ya estaba registrado.
- **Alternativas consideradas:**
  - Mostrar «ya estabas registrado»: más informativo; lo revela a cualquiera que use la tableta.
  - Responder siempre igual desde la API: más seguro; rompe el contrato.
- **Decisión:** la pantalla muestra el mismo mensaje con 200 y 201.
- **Por qué:** protege en pantalla sin cambiar el contrato.
- **Consecuencias y trade-offs:** protección parcial: la respuesta sigue visible en la red.
- **Dónde se ve:** `src/cliente/src/pantallas/PantallaRegistro.vue`, R-06 en `RIESGOS.md`.

### D-18 Botón «Actualizar» en lugar de refresco automático

- **Tema:** operación
- **Contexto:** el refresco cada 5 s acumuló solicitudes y siguió en pestañas ocultas.
- **Alternativas consideradas:**
  - Automático cada 60 s, sin solaparse y con pausa: datos recientes; más código y un control para pausarlo.
  - Tiempo real: inmediato; complejo e ilegible con 1.150 registros por minuto.
- **Decisión:** actualización manual, con la hora de la última carga visible.
- **Por qué:** no se pide refresco automático y elimina el multiplicador del incidente.
- **Consecuencias y trade-offs:** el analista no ve lo nuevo hasta pulsar.
- **Dónde se ve:** `src/cliente/src/pantallas/PantallaListado.vue`.

### D-19 Identificar los campos y apagar el autorrelleno en la tableta

- **Tema:** diseño
- **Contexto:** WCAG 1.3.5 pide identificar el propósito de los campos, pero una tableta compartida no debe recordar datos.
- **Alternativas consideradas:**
  - `autocomplete="off"`: todo en el código; incumple ese criterio y el navegador puede ignorarlo.
  - Un modo web y otro de tableta: se adapta a cada uso; mantiene el incumplimiento en la tableta.
- **Decisión:** valores `name`, `email` y `tel-national`, y autorrelleno desactivado por política del navegador en las tabletas.
- **Por qué:** quien controla el autorrelleno es el navegador, no la página.
- **Consecuencias y trade-offs:** depende de que cada tableta esté bien configurada.
- **Dónde se ve:** `src/cliente/`, `README.md`, `RIESGOS.md`.

### D-20 Probar contra SQL Server real

- **Tema:** pruebas
- **Contexto:** la regla principal depende de un índice único.
- **Alternativas consideradas:**
  - EF InMemory: rápido; no aplica índices únicos.
  - SQLite: aplica índices únicos; sus errores y bloqueos difieren de los de SQL Server.
- **Decisión:** pruebas de integración contra SQL Server en un contenedor, con el reloj fijo; las reglas puras se prueban sin base de datos.
- **Por qué:** una prueba de duplicados sin el motor real no demuestra nada.
- **Consecuencias y trade-offs:** son más lentas y necesitan un SQL Server: `probar.ps1` lo levanta y pasa la conexión en `FARO_CONEXION_PRUEBAS`.
- **Dónde se ve:** `pruebas/Api.Pruebas/`.

### D-21 Medir con un programa en .NET y carga simultánea

- **Tema:** rendimiento
- **Contexto:** el listado dejó sin conexiones al registro; medirlos por separado no lo mostraría.
- **Alternativas consideradas:**
  - k6: informes completos; requiere otra instalación.
  - Medir solo el SQL: rápido; no demuestra el tiempo de la API.
- **Decisión:** 60 s con las tasas del incidente: 19 registros y 7,6 listados por segundo, sobre 2.412.330 prospectos.
- **Por qué:** reproduce la condición que falló, con datos de la especificación.
- **Consecuencias y trade-offs:** todo corre en el mismo equipo, así que no garantiza los tiempos de producción. El p95 más alto fue de 22,4 ms.
- **Dónde se ve:** `pruebas/Rendimiento/`, `sql/volumen.sql`, `medir.ps1`; resultados en el README.

### D-22 Playwright con axe y revisión manual

- **Tema:** pruebas
- **Contexto:** se exige WCAG 2.2 AA en tres navegadores, en escritorio y tableta.
- **Alternativas consideradas:**
  - Lighthouse: ya viene en Chrome; es manual y no cubre Firefox.
  - axe sin navegador real: rápido; no comprueba el contraste.
- **Decisión:** revisar los estados de ambas pantallas en Chromium, Edge y Firefox, en dos tamaños, e incluir un recorrido del formulario solo con teclado.
- **Por qué:** muchos errores solo aparecen al cambiar de estado.
- **Consecuencias y trade-offs:** axe no detecta todo y la tableta se simula por tamaño. No hubo violaciones en los estados revisados, pero eso no demuestra por sí solo la conformidad con WCAG.
- **Dónde se ve:** `src/cliente/e2e/`.

### D-23 No separar las conexiones de registro y listado

- **Tema:** operación
- **Contexto:** en el incidente el listado agotó el pool y afectó al registro.
- **Alternativas consideradas:**
  - Un pool por tipo de operación: aísla el contagio; más configuración.
  - Réplica de lectura: aísla también la CPU y el disco; excede este corte.
- **Decisión:** un solo pool, con consultas acotadas y cancelables.
- **Por qué:** ataca la causa, que es el costo de cada consulta.
- **Consecuencias y trade-offs:** el riesgo baja, pero no desaparece; queda en `RIESGOS.md`.
- **Dónde se ve:** `src/Infraestructura/`.

### D-24 Todo en Docker

- **Tema:** operación
- **Contexto:** otra persona debe poder ejecutar, probar y medir la solución sin preparar mi mismo entorno.
- **Alternativas consideradas:**
  - LocalDB para desarrollar y Docker para revisar: depurar es más directo; hay dos formas de ejecutar que mantener y exige Windows, .NET y una versión concreta de Node.
  - Solo la base en Docker: cambios más rápidos en el código; sigue exigiendo .NET y Node en cada equipo.
- **Decisión:** base, API, cliente, pruebas, medición y creación de migraciones en contenedores, con un solo `docker-compose.yml`.
- **Por qué:** un solo entorno, con las versiones fijadas en el repositorio.
- **Consecuencias y trade-offs:** solo se necesita Docker; a cambio, cada cambio de código exige reconstruir la imagen y la primera descarga es grande. Se usa la cuenta `sa`, válida para una demostración y no para producción.
- **Dónde se ve:** `docker-compose.yml`, `docker/`, `probar.ps1`, `medir.ps1`.

### D-25 Limpiar el formulario cuando el rechazo no se puede corregir

- **Tema:** seguridad
- **Contexto:** si la campaña terminó, la persona no puede arreglar nada y se iría dejando sus datos en la tableta.
- **Alternativas consideradas:**
  - Conservar siempre los datos: evita reescribirlos; quedan a la vista de la siguiente persona.
  - Limpiar ante cualquier error: más estricto; obliga a escribir todo de nuevo por un celular mal digitado.
- **Decisión:** conservarlos solo si hay un error en un campo del formulario.
- **Por qué:** solo tiene sentido mantenerlos si se pueden corregir.
- **Consecuencias y trade-offs:** un formulario abandonado a medias sigue mostrando los datos; queda en `RIESGOS.md`.
- **Dónde se ve:** `src/cliente/src/pantallas/PantallaRegistro.vue`.

### D-26 Portada con enlaces

- **Tema:** diseño
- **Contexto:** el formulario y el listado se abren por ruta, y quien la usa tendría que escribir cada dirección. La especificación no espera más pantallas.
- **Alternativas consideradas:**
  - Dejar solo las rutas en el README: respeta el alcance al pie de la letra; es incómodo de recorrer.
  - Un menú dentro de las pantallas: siempre a mano; mostraría al público un enlace al listado de analistas.
  - Un endpoint que liste campañas: siempre actualizado; agrega un endpoint que no se pide.
- **Decisión:** una portada con enlaces a las cuatro campañas de la especificación, sin lógica ni llamadas a la API.
- **Por qué:** facilita la revisión sin tocar la API ni las dos pantallas pedidas.
- **Consecuencias y trade-offs:** la lista está escrita en el código. En producción se retiraría o quedaría detrás de la autenticación.
- **Dónde se ve:** `src/cliente/src/pantallas/PantallaInicio.vue`.

### D-27 CSS propio, sin biblioteca de componentes

- **Tema:** stack
- **Contexto:** son dos pantallas y una portada, usadas en tabletas con una red que se corta. No se espera diseño de alta fidelidad.
- **Alternativas consideradas:**
  - Bootstrap: componentes listos y conocidos; pesa mucho más y obliga a revisar el contraste de su tema.
  - Tailwind CSS: rápido para ajustar; agrega una herramienta de compilación y llena las plantillas de clases.
- **Decisión:** un solo archivo CSS y las letras del sistema.
- **Por qué:** lo que usan estas pantallas cabe en un archivo pequeño.
- **Consecuencias y trade-offs:** control total de contraste, foco y peso; si el portal creciera, convendría una biblioteca.
- **Dónde se ve:** `src/cliente/src/estilos.css`.

### D-28 Dirección visual

- **Tema:** diseño
- **Contexto:** el formulario lo usa el público en centros comerciales y el listado, los analistas. No hay manual de marca.
- **Alternativas consideradas:**
  - Cálido y llamativo: atrae más en un evento; resta seriedad al listado.
  - Corporativo neutro: seguro; sin identidad propia.
- **Decisión:** azul noche de base y ámbar reservado para la acción principal y el haz de luz de la franja, que alude al nombre Faro. Tema claro fijo y sin animaciones.
- **Por qué:** en cada pantalla se distingue qué hacer, y el tema claro se lee mejor en lugares muy iluminados.
- **Consecuencias y trade-offs:** no hay tema oscuro ni logotipo: el nombre aparece en texto hasta tener la marca real.
- **Dónde se ve:** `src/cliente/src/Franja.vue`, `src/cliente/src/estilos.css`.

### D-29 Minimal APIs en lugar de controladores

- **Tema:** stack
- **Contexto:** la API tiene dos endpoints y la lógica vive en los casos de uso.
- **Alternativas consideradas:**
  - Controladores: muy conocidos y con filtros por clase; agregan una clase y más convenciones para dos métodos.
  - Biblioteca de endpoints (FastEndpoints): buena organización; suma una dependencia.
- **Decisión:** minimal APIs en un solo archivo.
- **Por qué:** rutas, parámetros y códigos de respuesta se ven juntos.
- **Consecuencias y trade-offs:** si la API creciera habría que repartir los endpoints en más archivos. Pasar a controladores no tocaría los casos de uso.
- **Dónde se ve:** `src/Api/EndpointsProspectos.cs`.

### D-30 Espera máxima de 10 segundos en el cliente

- **Tema:** diseño
- **Contexto:** con una red inestable, una solicitud puede quedar abierta sin respuesta y la persona está esperando frente a la tableta.
- **Alternativas consideradas:**
  - Sin límite: nunca abandona un envío lento; la pantalla puede quedar cargando indefinidamente.
  - Entre 2 y 3 segundos: libera antes el formulario; con una red lenta genera reintentos innecesarios.
- **Decisión:** 10 segundos, en el registro y en el listado. El registro pasa a la cola; el listado muestra un error.
- **Por qué:** deja un margen amplio sobre el límite de 300 ms del servidor sin retener demasiado a la persona.
- **Consecuencias y trade-offs:** es un valor elegido por criterio, no medido en las tabletas. Agotarlo no duplica: el reintento lleva la misma `Idempotency-Key`.
- **Dónde se ve:** `src/cliente/src/api.ts`; prueba `si no hay respuesta, deja de cargar y permite actualizar`.

### D-31 El registro no se cancela si la tableta se desconecta

- **Tema:** diseño
- **Contexto:** ASP.NET Core avisa cuando el cliente cierra la conexión, y con esa señal se puede detener el trabajo.
- **Alternativas consideradas:**
  - Cancelar también el registro: libera recursos antes; descarta un registro que ya había llegado.
  - Procesarlo en segundo plano: responde enseguida; exige otra infraestructura y el contrato pide el resultado.
- **Decisión:** el POST siempre termina; el GET sí se cancela, junto con su consulta SQL.
- **Por qué:** perder un registro cuesta dinero; abandonar un listado que nadie espera, no.
- **Consecuencias y trade-offs:** un registro puede guardarse sin que la tableta lo sepa. El reintento lo reconoce por su clave.
- **Dónde se ve:** `src/Api/EndpointsProspectos.cs`.

### D-32 Formato del correo

- **Tema:** diseño
- **Contexto:** el correo identifica a la persona. Si se aceptara `laura@correo.co,`, contaría como otra persona y se cobraría dos veces.
- **Alternativas consideradas:**
  - Exigir solo una arroba y un punto: muy simple; deja pasar signos sueltos al final.
  - Corregir el correo en silencio: evita el rechazo; podría guardar una dirección que la persona no escribió.
  - Verificarlo con un mensaje: demuestra que existe; exige envío de correos y más pantallas.
- **Decisión:** rechazar espacios, comas, caracteres invisibles y dominios mal formados, en cliente y servidor.
- **Por qué:** la persona ve el error y lo corrige en el momento.
- **Consecuencias y trade-offs:** un error con formato válido, como `correo.con`, sigue contando como otra persona.
- **Dónde se ve:** `src/Dominio/Contacto.cs`, `src/cliente/src/validacion.ts`, probados con los mismos casos.

## Uso de inteligencia artificial

Usé herramientas de IA durante la prueba. No les pasé secretos ni credenciales: la clave de SQL Server vive solo en `.env`, que Git ignora.

## Qué probé, qué no y por qué

**Probado**

- Caso de uso del registro sin base de datos, con repositorios falsos. El del listado se prueba a través de la API.
- Servidor, contra SQL Server real: los 7 envíos de la especificación, solicitudes simultáneas, reintentos, vigencia, filtro por fecha, paginación, validación y logs sin datos personales.
- Cliente: validación con los mismos casos que el servidor y cola de reintentos.
- Ambas pantallas en Chromium (el motor de Chrome), Edge y Firefox, en tamaño de escritorio y de tableta, con axe, recorrido del formulario con teclado y comprobación de que no quedan datos personales en el navegador.
- Rendimiento con 2.412.330 prospectos, con registro y listado simultáneos.
- Recorrido real de cliente, API y base, con Docker, en Chromium.
- `GUIA-EXTENSION.md`, en una copia: las pruebas del servidor pasan sin modificarlas y el cliente compila.

**No probado**

- Google Chrome instalado: usé Chromium, que comparte su motor.
- Navegadores de Windows de forma automatizada: `probar.ps1` usa las versiones para Linux.
- Tabletas físicas y lectores de pantalla: no tengo los dispositivos preparados; la tableta se simula por tamaño.
- El autorrelleno de los navegadores: depende de la configuración de cada equipo.
- Rendimiento con latencia de red o en un servidor equivalente a producción.
- El recorrido real no está automatizado: las pruebas en navegadores simulan la API para no depender de la fecha ni de la base.

## Lo que dejé fuera y por qué

- **Autenticación del listado:** la especificación pide no construirla. El README explica cómo integrarla.
- **Campo «ciudad»:** solo se pide la guía para agregarlo.
- **Edición de datos por la persona:** exige más endpoints, una pantalla y envío de correos.
- **Historial de envíos y autorizaciones:** exige una tercera entidad.
- **Límite de solicitudes por cliente:** en una activación, muchas personas comparten la misma red; requiere definir umbrales con operación.

## Si tuviera más tiempo

- Aceptar celulares con guiones, paréntesis y `+57`.
- Permitir que la persona corrija sus datos, salvo el correo, con un enlace de un solo uso que vence. El correo no se edita porque es su identidad ante el anunciante.
- Guardar el historial de envíos para reconocer cualquier reintento y conservar todas las autorizaciones.
- Probar en tabletas reales.
