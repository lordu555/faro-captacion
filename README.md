# Captación de prospectos — Faro Digital

Registra a cada persona una sola vez por anunciante, con la prueba de su autorización de datos, y muestra a los analistas el listado por campaña con correo y celular enmascarados.

- Servidor: .NET 10, EF Core y SQL Server, en arquitectura onion
- Cliente: Vue 3 y TypeScript (`src/cliente`)

| Proyecto | Contiene | Depende de |
|---|---|---|
| `src/Dominio` | Campaña, Prospecto y sus reglas | Nada |
| `src/Aplicacion` | Casos de uso e interfaces de los repositorios | Dominio |
| `src/Infraestructura` | EF Core, migraciones y repositorios | Aplicacion |
| `src/Api` | Endpoints y configuración | Infraestructura |

## Instalar y ejecutar

Todo corre en Docker: base de datos, API, cliente, pruebas y medición. Solo hace falta Docker con Compose; los scripts `.ps1` usan PowerShell.

1. Copia `.env.ejemplo` como `.env` y define `SA_PASSWORD`. Usa letras y números, sin comillas ni `$`.
2. Ejecuta:

```powershell
docker compose up --build
```

| Pantalla | Dirección |
|---|---|
| **Inicio, con enlaces a todo** | http://localhost:8080 |
| Formulario | http://localhost:8080/campanas/NAV-ALMA-26/registro |
| Listado | http://localhost:8080/campanas/NAV-ALMA-26/prospectos |

Después de cambiar el código, repite el mismo comando.

| Para | Comando |
|---|---|
| Detener y conservar los datos | `docker compose down` |
| Borrar todo, **incluidos los datos** | `docker compose down -v` |

### Base de datos

SQL Server 2022 corre en el contenedor `sql` y guarda los datos en el volumen `faro-captacion_datos-sql`. El servicio `preparar` crea la base, aplica las migraciones y carga las campañas en cada arranque, sin borrar lo que ya existe.

Para consultarla con SSMS o Visual Studio: servidor `127.0.0.1,14333`, usuario `sa`, la clave de `.env` y «Confiar en el certificado del servidor». El puerto solo se abre en este equipo.

## Probar

Un solo comando ejecuta las pruebas del servidor, las del cliente y la revisión de accesibilidad:

```powershell
./probar.ps1
```

Si PowerShell bloquea los scripts: `powershell -ExecutionPolicy Bypass -File ./probar.ps1`. Sin PowerShell: `docker compose run --rm --build pruebas-servidor` y luego lo mismo con `pruebas-cliente`.

Las pruebas del servidor usan una base propia, `FaroCaptacion_Pruebas`, que se borra y se crea en cada ejecución. Las pruebas en navegadores simulan la API y cubren Chromium (el motor de Chrome), Edge y Firefox para Linux, en tamaño de escritorio y de tableta.

## Medir el rendimiento

```powershell
./medir.ps1
```

La primera vez crea la base `FaroCaptacion_Volumen` con 2.412.330 prospectos sintéticos en BF-ALMA-26. Como esa campaña ya cerró, el script amplía su fecha de fin **solo en esa base**. Después envía registros y listados a la vez durante 60 segundos, al ritmo del incidente.

Resultado con la API, la base y el programa en contenedores de un mismo equipo. Docker Desktop disponía de 20 procesadores lógicos y unos 16 GB de RAM:

| Caso | Solicitudes | p95 (ms) | Límite (ms) |
|---|---|---|---|
| Registro nuevo | 1.026 | 19,7 | 300 |
| Registro repetido | 114 | 22,4 | 300 |
| Primera página | 114 | 8,3 | 500 |
| Página intermedia | 114 | 6,7 | 500 |
| Página cercana al final | 114 | 9,0 | 500 |
| Listado con `desde` | 114 | 8,1 | 500 |

No hubo respuestas inesperadas. No incluye latencia de red.

Para repetir las lecturas lógicas que cita `docs/INCIDENTE.md`, después de `medir.ps1`:

```powershell
docker compose run --rm preparar-volumen lecturas
```

## API

| Método | Ruta |
|---|---|
| POST | `/api/campanas/{codigoCampana}/prospectos` |
| GET | `/api/campanas/{codigoCampana}/prospectos?desde=2026-12-11&tamano=50&cursor=…` |

- `Idempotency-Key` (cabecera opcional del POST, un GUID): repetirla en un reintento devuelve el resultado original y no suma interacción.
- `siguienteCursor` (respuesta del GET): se envía como `cursor` para pedir la página siguiente. Es `null` en la última.
- Fuera de las fechas de la campaña, el POST responde 400 en `codigoCampana`. Por eso el envío 7 de la especificación, de BF-ALMA-26, se rechaza (supuesto S-01 en `docs/DECISIONES.md`).

## Configuración

| Clave | Dónde | Para qué |
|---|---|---|
| `ConnectionStrings__Faro` | Variable de entorno de la API | Base de datos |
| `Politica:VersionesAceptadas` | `src/Api/appsettings.json` | Versiones de política que acepta la API |
| `VITE_VERSION_POLITICA` | `src/cliente/.env` | Versión que muestra y envía el formulario |
| `VITE_URL_POLITICA` | `src/cliente/.env` | Enlace al texto de la política. **Obligatorio antes de publicar** |

No hay secretos en el repositorio: la clave de SQL Server vive en `.env`, que Git ignora.

## Integrar la autenticación del listado

La autenticación ya existe y no forma parte de este corte, así que **el GET está abierto y no debe publicarse así**. Para integrarla:

1. Registrar en `src/Api/Program.cs` el esquema que use el portal, por ejemplo `AddAuthentication().AddJwtBearer(...)`, y una política `Analista` con `AddAuthorization`.
2. Agregar `app.UseAuthentication()` y `app.UseAuthorization()` antes de `app.MapProspectos()`.
3. Añadir `.RequireAuthorization("Analista")` al `MapGet` de `src/Api/EndpointsProspectos.cs`. El POST sigue siendo público.
4. En el cliente, enviar la credencial en `listar` (`src/cliente/src/api.ts`) y llevar al inicio de sesión ante un 401.

## Tabletas compartidas

Antes de una activación, desactiva en cada tableta el autorrelleno y el guardado de formularios. En Chrome y Edge administrados, la política es `AutofillAddressEnabled = false`. Sin esto, el navegador podría sugerir datos de la persona anterior.

En producción el cliente debe servirse por HTTPS: protege los datos y el navegador lo exige para generar el id de cada envío.

## Documentos

- [DECISIONES.md](docs/DECISIONES.md): supuestos y decisiones
- [INCIDENTE.md](docs/INCIDENTE.md): análisis del Black Friday
- [RIESGOS.md](docs/RIESGOS.md): riesgos técnicos
- [GUIA-EXTENSION.md](docs/GUIA-EXTENSION.md): cómo agregar «ciudad»
- [docs/SPEC.md](docs/SPEC.md): especificación
