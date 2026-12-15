# Documentación de Mikaela.Prestamos

Este directorio contiene los casos de uso, roadmaps y decisiones técnicas del proyecto.

## Infraestructura y Despliegue

### Repositorios

| Repositorio | Propósito | Tecnología |
|-------------|-----------|------------|
| [`MerakodeSoft`](https://github.com/alvarozapatatellez/MerakodeSoft) | Microservicio central de autenticación, tenants, usuarios, roles y permisos. | ASP.NET Core + PostgreSQL |
| [`Mikaela.Prestamos`](https://github.com/alvarozapatatellez/Mikaela.Prestamos) | Microservicio de negocio de préstamos + UI web + app MAUI. | ASP.NET Core + Blazor + MAUI + PostgreSQL |

### Arquitectura de despliegue

El entorno de staging y producción corre en un servidor Ubuntu con **Docker + Docker Compose + Traefik**.

```text
                                    Internet
                                       │
                              Cloudflare (nube naranja)
                                       │
                              ┌────────┴────────┐
                              │  Ubuntu Server  │
                              │ Docker + Traefik│
                              │ (TLS 80/443)    │
                              └────────┬────────┘
                                       │
                              ┌────────┴────────┐
                              │   traefik-net   │  (red Docker compartida)
                              └────────┬────────┘
                                       │
        ┌──────────────────────────────┼──────────────────────────────┐
        │                              │                              │
 app.merakodesoft.com       prestamos.merakodesoft.com    api-prestamos.merakodesoft.com
        │                              │                              │
   ┌────┴────┐                  ┌──────┴──────┐                ┌──────┴──────┐
   │ Auth UI │                  │ Prestamos UI│                │ Prestamos   │
   │ :80     │                  │ (BFF) :8080 │                │ API :8080   │
   └────┬────┘                  └──────┬──────┘                └─────────────┘
        │                              │
   ┌────┴────┘                  ┌──────┴──────┐
   │ Auth API│                  │ Prestamos   │
   │ :80     │                  │ API :8080   │
   └─────────┘                  └─────────────┘

Base de datos: global-postgres-postgis (AuthDb / PrestamosDb)
```

### Dominios

| Entorno | Auth UI | Auth API | Prestamos (UI BFF) | Prestamos API (MAUI) |
|---------|---------|----------|--------------------|----------------------|
| **Staging** | `https://stg-app.merakodesoft.com` | `https://stg-api-app.merakodesoft.com` | `https://stg-prestamos.merakodesoft.com` | `https://stg-api-prestamos.merakodesoft.com` |
| **Producción** | `https://app.merakodesoft.com` | `https://api-app.merakodesoft.com` | `https://prestamos.merakodesoft.com` | `https://api-prestamos.merakodesoft.com` |

### Contenedores Docker

| Entorno | Auth | Prestamos |
|---------|------|-----------|
| **Staging** | `merakodesoft-auth-ui-staging`<br>`merakodesoft-auth-api-staging` | `merakodesoft-prestamos-ui-staging`<br>`merakodesoft-prestamos-api-staging` |
| **Producción** | `merakodesoft-auth-ui-prod`<br>`merakodesoft-auth-api-prod` | `merakodesoft-prestamos-ui-prod`<br>`merakodesoft-prestamos-api-prod` |

### Enrutamiento Traefik

| Servicio | Regla Traefik | Destino |
|----------|---------------|---------|
| Auth UI | `Host(app.merakodesoft.com)` | `merakodesoft-auth-ui-prod:80` |
| Auth API | `Host(api-app.merakodesoft.com)` | `merakodesoft-auth-api-prod:80` |
| Prestamos UI (BFF) | `Host(prestamos.merakodesoft.com)` | `merakodesoft-prestamos-ui-prod:8080` |
| Prestamos API (hubs web) | `Host(prestamos.merakodesoft.com) && PathPrefix(/hubs)` | `merakodesoft-prestamos-api-prod:8080` |
| Prestamos API (MAUI / API directa) | `Host(api-prestamos.merakodesoft.com)` | `merakodesoft-prestamos-api-prod:8080` |

> **Cloudflare:** staging y producción usan subdominios de `merakodesoft.com` proxyados (nube naranja). Traefik obtiene certificados de Let's Encrypt mediante el **DNS challenge de Cloudflare** (`certresolver=cloudflare`), usando el token `CF_DNS_API_TOKEN`. Se recomienda SSL/TLS `Full (strict)`.
>
> Ver configuración completa de Traefik en [`MerakodeSoft/docs/TRAEFIK.md`](https://github.com/alvarozapatatellez/MerakodeSoft/blob/main/docs/TRAEFIK.md).
>
> **Migraciones:** en producción las migraciones de EF Core se aplican desde el workflow de GitHub Actions; la API no ejecuta `EnsureCreated` al iniciar.

> **Nota:** En la web, la UI de Prestamos actúa como **BFF (Backend for Frontend)**: el WASM llama a `api/*` en el mismo dominio, y el servidor UI reenvía las peticiones de negocio al contenedor de la API internamente.
>
> La API de negocio también se expone en un **subdominio dedicado** (`stg-api-prestamos...` / `api-prestamos...`) para que la aplicación MAUI pueda consumirla directamente con JWT Bearer sin depender del BFF ni de cookies.

### Archivos de entorno

Los secrets se mantienen en archivos `.env` ubicados en `InfraDocker/` (fuera de los repos) y se copian a los secretos de GitHub (`STAGING_ENV_FILE`, `PROD_ENV_FILE`).

```text
D:\repos\MerakodeSoft\InfraDocker\
├── MerakodeSoft_Auth\
│   ├── STAGING_ENV_FILE
│   └── PROD_ENV_FILE
└── Mikaela_Prestamos\
    ├── STAGING_ENV_FILE
    └── PROD_ENV_FILE
```

Variables clave de Prestamos:

| Variable | Ejemplo producción | Uso |
|----------|--------------------|-----|
| `ASPNETCORE_URLS` | `http://+:8080` | Puerto de escucha de UI y API |
| `JWT_SECRET` | `Kc1h4QkZlR3h6...` | Clave compartida para validar JWT de Auth Central |
| `JWT_ISSUER` | `MerakodeSoft.Company` | Issuer del JWT |
| `JWT_AUDIENCE` | `merakodesoft.prestamos.api` | Audience esperado por la API de Prestamos |
| `DB_CONNECTION` | `Host=global-postgres-postgis;Port=5432;Database=PrestamosDb;...` | Cadena de conexión a PostgreSQL |
| `AUTH_API_URL` | `http://merakodesoft-auth-api-prod:80` | URL interna para que la API de Prestamos llame a Auth |
| `AuthApi__BaseAddress` | `http://merakodesoft-auth-api-prod:80` | URL interna para que el BFF de Prestamos llame a Auth |
| `PrestamosApi__BaseAddress` | `http://merakodesoft-prestamos-api-prod:8080` | URL interna para que el BFF llame a la API de negocio |
| `ApiUrl` | `https://prestamos.merakodesoft.com` | URL pública usada para construir la URL del hub SignalR |
| `CORS_ORIGINS` | `https://prestamos.merakodesoft.com` | Orígenes permitidos por la API |
| `RUN_SEED` | `false` | No ejecutar seed automático en producción |
| `DB_RECREATION` | `false` | No recrear la BD en producción |

### CI/CD

| Rama | Workflow | Entorno desplegado |
|------|----------|--------------------|
| `staging` | `.github/workflows/deploy-staging.yml` | Staging (`/var/www/staging/...`) |
| `main` | `.github/workflows/deploy-production.yml` | Producción (`/var/www/prod/...`) |

Ambos workflows usan un **runner self-hosted**. En cada push se genera dinámicamente un `docker-compose.yml`, se inyecta el `.env` desde el secreto correspondiente, se aplican las migraciones de EF Core y se levantan los contenedores.

### Migraciones de base de datos

- Las migraciones de producción viven en `Mikaela.Prestamos.Core.Infrastructure/Persistence/Migrations/`.
- Producción **no** usa `EnsureCreated` en el arranque.
- El workflow `.github/workflows/deploy-production.yml` ejecuta `dotnet ef database update` usando la cadena de conexión de `PROD_ENV_FILE` antes de levantar los contenedores.
- Para generar una nueva migración local:

```bash
$env:DB_CONNECTION="Host=localhost;Port=5432;Database=PrestamosDb;Username=postgres;Password=tu_password"
dotnet ef migrations add <NombreMigracion> `
  -p Mikaela.Prestamos.Core.Infrastructure/Mikaela.Prestamos.Core.Infrastructure.csproj `
  -s Mikaela.Prestamos.Api/Mikaela.Prestamos.Api.csproj `
  -o Persistence/Migrations
```

### Flujo para actualizar entorno

1. Modificar el archivo `.env` correspondiente en `InfraDocker/`.
2. Copiar el contenido al secreto de GitHub (`STAGING_ENV_FILE` o `PROD_ENV_FILE`).
3. Hacer merge/push de los cambios de código a `staging` o `main`.
4. El workflow reconstruye y despliega automáticamente.

### Comunicación entre servicios

```text
Navegador  ──HTTPS──►  Prestamos UI (BFF)
                            │
                            ├──► Auth Central (login/refresh/JWT)
                            │
                            └──► Prestamos API (negocio + SignalR hub /hubs/visitas)
```

- El **JWT de acceso** se almacena en memoria server-side (`ServerAccessTokenStore`) y se adjunta como `Authorization: Bearer` a las peticiones a la API de negocio.
- La **cookie de sesión** (`auth_cookie`) se establece en el dominio de Prestamos y mantiene la autenticación del WASM.
- El **refresh token** viaja en cookie `HttpOnly` y se usa para renovar el access token contra Auth Central.

### Almacenamiento de archivos (Garage S3)

Firmas, evidencias y fotos se guardan en **Garage (S3-compatible, `https://s3.merakodesoft.com`)** en buckets por tenant: `{env}-prestamos-{dominio}` (p. ej. `staging-prestamos-alinstante.com`).

- **Escritura:** el API sube con sus keys (`Garage__AccessKey`/`Garage__SecretKey` desde el `.env` secreto) vía `IFileStorageService.UploadAsync`, con `RequestChecksumCalculation = WHEN_REQUIRED` (Garage rechaza el chunked checksum por defecto del SDK con 400 "Invalid payload signature").
- **Lectura:** los buckets **no son de lectura pública**. La app nunca expone la URL S3 al navegador; el binario se sirve por el **proxy firmado** `GET /api/archivos?objectKey=...` (`ArchivosController`), que descarga con las mismas keys (`DownloadAsync`) y devuelve el archivo con su `Content-Type`.
- **Web (BFF):** el WASM pide `api/proxy/archivos?objectKey=...`; el `ProxyController` del BFF reenvía con el Bearer del usuario y, para respuestas binarias, hace passthrough de bytes (no `ReadAsStringAsync`).
- **UI (compartida web/MAUI):** el componente `EvidenciaImagen` renderiza el archivo como **data URI** descargado vía `IArchivoService` (nunca `src` a S3 directo). El base64 capturado en el dispositivo se muestra siempre (offline); con connection se descarga el objectKey; **sin conexión se muestra solo texto** con aviso "Disponible al conectarse a internet".
- **Fail-safe al completar visita:** si la visita cierra sin capturar firma/foto nuevas pero ya tiene registros con ellas, el servidor conserva la última (objectKey + URL) en el registro final y en la cabecera de la agenda (`CompletarVisitaAsync`).
- **Garage keys:** una key por entorno con read/write sobre su bucket basta para el API; no hace falta abrir el bucket públicamente.

### Aplicación MAUI

La app MAUI consume directamente la **API de Prestamos** usando JWT Bearer almacenado en `SecureStorage`. El login no va directamente a Auth Central: MAUI llama al endpoint `POST api/auth/login` de la **API de Prestamos**, y este endpoint se encarga de validar las credenciales contra Auth Central y devolver el JWT con el audience correcto para Prestamos.

```text
MAUI (WebView)  ──HTTPS──►  stg-api-prestamos.merakodesoft.com (staging)
                              api-prestamos.merakodesoft.com (producción)
                                    │
                                    ├──► POST api/auth/login  ──► Auth Central
                                    ├──► negocio (clientes, visitas, etc.)
                                    └──► /hubs/visitas (SignalR)
```

Por eso en la configuración de MAUI solo se necesita la URL de la **API de Prestamos**, no una URL de Auth Central.

| Build | Configuración cargada | URL de API | Marca en "Acerca de" |
|-------|----------------------|------------|----------------------|
| `Debug` (emulador) | `appsettings.json` | `http://10.0.2.2:3031` (localhost del host) | `Staging` |
| `Staging` | `appsettings.Staging.json` + `appsettings.Branding.Staging.json` | `https://stg-api-prestamos.merakodesoft.com` | `Staging` |
| `Release` / Producción | `appsettings.Production.json` + `appsettings.Branding.Production.json` | `https://api-prestamos.merakodesoft.com` | `Production` |

La selección del branding por ambiente es automática según la configuración de build:

- `Branding\<empresa>\appsettings.Branding.Staging.json` para `Staging`.
- `Branding\<empresa>\appsettings.Branding.Production.json` para `Release`.

El valor de `AppEnvironment` se lee de los `appsettings` y se muestra como un chip de color en el diálogo **Acerca de** (`Staging` naranja, `Production` verde).

#### Generar APK por entorno

##### Desde línea de comandos

```bash
# Staging
dotnet publish Mikaela.Prestamos.UI/Mikaela.Prestamos.UI/Mikaela.Prestamos.UI.csproj \
  -f net10.0-android \
  -c Staging \
  -p:AndroidPackageFormat=apk \
  -o ./artifacts/staging

# Producción
dotnet publish Mikaela.Prestamos.UI/Mikaela.Prestamos.UI/Mikaela.Prestamos.UI.csproj \
  -f net10.0-android \
  -c Release \
  -p:AndroidPackageFormat=apk \
  -o ./artifacts/production
```

##### Desde Visual Studio

1. Abre **Administrador de configuración** (`Build > Configuration Manager`).
2. En el combo **Configuración de solución activa** elige `<Nueva…>`.
3. Escribe `Staging` y selecciona **Copiar configuración de:** `Release`.
4. Marca **Crear nuevas configuraciones de proyecto** y acepta.
5. Verifica que el proyecto `Mikaela.Prestamos.UI` tenga la configuración `Staging` asignada.
6. Selecciona `Staging` + `net10.0-android` + `Any CPU` y publica (`Publish` / `Publicar`) o ejecuta `Generar > Generar solución`.

> **Importante:** el nombre debe ser exactamente `Staging` porque el `.csproj` usa la condición `'$(Configuration)' == 'Staging'`. Si usas otro nombre, también debes actualizar esa condición en `Mikaela.Prestamos.UI.csproj`.

> **Requisito previo:**
> - Staging y Producción: los subdominios de `merakodesoft.com` deben existir en Cloudflare, apuntar a la IP del servidor y estar proxyados (nube naranja). Traefik emite los certificados vía DNS-01 (certresolver `cloudflare`) y necesita un certificado válido para terminar TLS.
> - Para cambiar de empresa (branding), usar `-p:BrandingCompany=<carpeta-en-Branding>`.

## Índice de Casos de Uso

| # | Documento | Estado | Descripción |
|---|-----------|--------|-------------|
| 1 | [GESTOR-USUARIO.md](./GESTOR-USUARIO.md) | **Completado** | Vinculación entre `GestorCobranza` (Prestamos) y `User` (Auth). Crear usuario de acceso al crear gestor, vincular con usuario existente, cambiar contraseña y asignar supervisor. |
| 2 | [SUPERVISOR-GESTOR.md](./SUPERVISOR-GESTOR.md) | **Completado** | Asignación de supervisores a gestores. RF9–RF11 de GESTOR-USUARIO.md. |
| 3 | [SUPERVISORES.md](./SUPERVISORES.md) | **Completado** | Entidad `Supervisor` propia en Prestamos con tabla, perfil y usuario Auth. |
| 4 | [CLIENTES.md](./CLIENTES.md) | **Completado** | Alta, baja, edición y consulta de clientes. Georreferenciación para mapas. |
| 5 | [CONFIGURACION-PRESTAMOS.md](./CONFIGURACION-PRESTAMOS.md) | **Completado** | Configuración de productos de crédito, parámetros generales, reglas por clasificación, controles de tasa/plazo/monto. UI de clasificaciones/reglas completada. |
| 6 | [SOLICITUDES.md](./SOLICITUDES.md) | **Completado** | Solicitudes de préstamo, simulador avanzado, vencimiento, notificaciones, aprobación/rechazo, generación de préstamo/cliente/gestionCobranza y propagación de GestorId. Pendiente: fotos de documentos, plantillas de documentos. |
| 7 | [PRESTAMOS.md](./PRESTAMOS.md) | **Completado** | Administración de préstamos vigentes, plan de pagos, asignación de gestor y cálculo de mora. |
| 8 | [PAGOS.md](./PAGOS.md) | **Completado** | Registro de pagos, distribución en cuotas, recibos y anulaciones. |
| 9 | [COBRANZA.md](./COBRANZA.md) | **Completado** | Dashboard de cobranza, gestiones, asignación de cuentas y compromisos de pago. |
| 10 | [RUTAS.md](./RUTAS.md) | **Completado** | Creación y ejecución de rutas de visita. Visitas a clientes con inicio/fin. |
| 11 | [PLANTILLAS-DOCUMENTOS.md](./PLANTILLAS-DOCUMENTOS.md) | **En progreso** | Generación de documentos: Solicitud de Crédito, Recibo de Desembolso y Contrato con Garantía Mobiliaria. Plantillas con datos dinámicos, editor RichText (Quill.js) y vista previa. |
| 12 | [RUTAS-COBRO-DINAMICO.md](./RUTAS-COBRO-DINAMICO.md) | **En ejecución** | Rutas de cobro automáticas, ejecución de visitas con GPS/geocerca, registro de pagos en ruta, flujo guiado móvil-first y Torre de Control por pestañas. **Fases A, B, C, C.2 y D implementadas y verificadas E2E**. |
| 13 | [TORRE-CONTROL.md](./TORRE-CONTROL.md) | **Base Fase D implementada** | Dashboard web de supervisión en tiempo real: mapa, actividades, alertas, recorridos y reportes. Página rediseñada por pestañas (En vivo, Clientes, Histórico, Ruta por día) con filtros por vista, leyenda, labels permanentes y panel lateral contextual. Fase 8 construye el dashboard completo sobre la base Fase D. |
| 14 | [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) | **En progreso** | Roadmap técnico histórico MAUI offline-first + Torre de Control. Ver [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) para el roadmap actual ampliado. |
| 15 | [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md) | **En ejecución** | Roadmap operativo de Fase 7 (Rutas de Cobro Dinámicas): fases A–E, inventario del código, modelo de datos, endpoints y criterios. **Fases A, B, C, C.2 y D implementadas y verificadas E2E (Torre de Control por pestañas).** |

## Mejoras recientes

Últimos cambios consolidados en la rama `develop-azapata` (estado 2026-11-10):

| Tema | Archivos clave | Descripción |
|------|----------------|-------------|
| **Carga incremental de cartera** | `CarteraImportService.cs`, `GestorDirectorio.cs`, `CarteraController.cs`, `CarteraImportDialog.razor`, `plantilla_carga_cartera.xlsx` | Importar 1–5 préstamos/archivo, validación todo-o-nada, gestor estricto (usuario Auth activo), cliente por documento, duplicados, reconstrucción de pagos según saldo, `GestionCobranza` automática, consecutivo de recibos, previsualización fila a fila con bloqueo de importar. Ver [CARGA-CARTERA.md](./CARGA-CARTERA.md). |
| **Permiso `Cartera.Import`** | `seed-tenant.json` (Auth), `Permissions.cs`, API roles | Agregado al seed del rol Admin del tenant de Prestamos; asignado por API en staging/prod (149 permisos). PRs Auth #47/#48, Prestamos #150/#151. |
| **Mensajes de previsualización** | `CarteraImportService.cs`, `CarteraImportDialog.razor` | Tres estados: "Cliente nuevo", "Cliente creado en este archivo (reutilizado)", "Cliente existente reutilizado" + indicación de pagos reconstruidos vs históricos. |
| **Plantilla actualizada** | `plantilla_carga_cartera.xlsx` (regla 5) | Registrar usuario (rol Gestor) + gestor antes de cargar; sin gestores la carga se bloquea. |
| **Solicitudes de crédito offline** | `NuevaSolicitud.razor`, `MisSolicitudes.razor`, `VerSolicitud.razor`, `MauiSolicitudGestorService.cs`, `OperacionSyncService.cs` | El gestor puede crear solicitudes sin conexión, con bienes de garantía y fotos de documentos; se sincronizan al recuperar red. |
| **Backup de solicitudes locales** | `MauiSolicitudGestorService.cs`, `LocalDbMigrationHelper.cs` | Exportar/importar solicitudes locales a JSON (Share/FilePicker) y migración idempotente del esquema SQLite. |
| **Persistencia de tema oscuro** | `IThemeService.cs`, `MauiThemeService.cs`, `GestorLayout.razor`, `MainLayout.razor` | El modo oscuro/claro se guarda por usuario en `Preferences` y se restaura al iniciar la app. |
| **UX offline sin errores** | `Dashboard.razor`, `MisSolicitudes.razor`, `MisRutas.razor`, `Rutas.razor`, `CatalogSyncService.cs` | Pantallas que requieren servidor no muestran errores de conexión cuando no hay red; fallback de gestores cuando falta el permiso `Gestores.Read`. |
| **Build MAUI por ambiente** | `MauiProgram.cs`, `Mikaela.Prestamos.UI.csproj`, `appsettings.*.json`, `Branding/al-instante/appsettings.Branding.*.json`, `AcercaDeDialog.razor`, `IAppInfoService` | Selección automática de URL y entorno (`Staging`/`Production`) según configuración de build; badge visible en "Acerca de". |
| **Pagos Realizados del gestor** | `Pages/Gestor/PagosRealizados.razor`, `RutasVisitaController.PagosRealizadosDeGestor`, `PagoHistorialDto`, `IRutaVisitaService` | Página `/gestor/pagos-realizados`: solo los pagos del gestor autenticado, una card por pago, filtro por cliente y una sola fecha de corte, saldo reconstruido hacia atrás. Solo online. Ver [PAGOS.md](./PAGOS.md#12-pagos-realizados-vista-del-gestor). |
| **Normalización UTC** | `PrestamosDbContext` (converter global), `PagoService`, `RutaVisitaService` | Todo `DateTime` se persiste en UTC: un valor `Unspecified` se marca como UTC sin desplazar la hora; un valor con offset se convierte. Corrige la base de fechas de reportes y del ETL del BI. |
| **GPS no bloqueante** | `EjecutarRuta.razor`, `RutaVisitaService`, `OfflineRutaVisitaService` | La captura de ubicación corre en segundo plano (otro hilo) y no congela el flujo de la visita; el modal de georreferencia se abre solo con pulsación manual. |
| **Badge de errores de sincronización** | `SyncQueue`, `OperacionSyncService` | Un ítem atascado permanece en la cola y la UI indica el motivo del fallo en lugar de descartarlo silenciosamente. |
| **Toggle de vistas con iconos** | `NuevaSolicitud.razor` | El selector "formulario / resumen" usa iconos en vez de texto para ahorrar espacio en teléfono. |

Ver detalles en [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) y [CARGA-CARTERA.md](./CARGA-CARTERA.md).

## Leyenda de Estados

| Estado | Significado |
|--------|-------------|
| **Completado** | Implementado y verificado. |
| **En progreso** | Implementación parcial; tiene elementos pendientes dentro del documento. |
| **PENDIENTE** | Aún no se ha comenzado la implementación. |
| **Postergado** | Se acordó dejar para después de consolidar los flujos operativos principales. |

## Estrategia General: Web primero, luego MAUI

1. **Completar la web** para los módulos de Gestión y Cobranza.
2. **Validar que las páginas compartidas se rendericen correctamente en MAUI** (tablet y teléfono).
3. **Agregar detalles MAUI** (offline, GPS, sync, notificaciones) siguiendo el [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md).
4. La **Torre de Control** es principalmente web; MAUI participa como origen de datos (visitas GPS) y receptor de notificaciones.

---

## Orden de Trabajo — Cola de Prioridad

### ✅ FASE 1 — Completada

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 1.1 | Gestor ↔ Usuario (Auth) | GESTOR-USUARIO.md | ✅ |
| 1.2 | Supervisor ↔ Gestor | SUPERVISOR-GESTOR.md | ✅ |
| 1.3 | Supervisores (CRUD) | SUPERVISORES.md | ✅ |
| 1.4 | Clientes (CRUD) | CLIENTES.md | ✅ |
| 1.5 | Configuración de préstamos | CONFIGURACION-PRESTAMOS.md | ✅ |
| 1.6 | UI Clasificaciones y Reglas de Negocio | CONFIGURACION-PRESTAMOS.md §2.4 | ✅ |
| 1.7 | Solicitudes (flujo básico) | SOLICITUDES.md | ✅ |
| 1.8 | Préstamos (CRUD + plan de pagos) | PRESTAMOS.md | ✅ |
| 1.9 | Pagos | PAGOS.md | ✅ |
| 1.10 | Cobranza | COBRANZA.md | ✅ |
| 1.11 | Rutas de visita | RUTAS.md | ✅ |

### ✅ FASE 2 — Simulador Avanzado de Crédito (COMPLETADA)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 2.1 | `CalculadoraAvanzadaHelper` — 3 métodos de interés | SOLICITUDES.md | ✅ |
| 2.2 | Frecuencias: Manual + Días Específicos | SOLICITUDES.md | ✅ |
| 2.3 | `SimuladorCreditoDialog.razor` — UI completa con reporte | SOLICITUDES.md | ✅ |
| 2.4 | Integrar en `SolicitudCreditoFormDialog.razor` | SOLICITUDES.md | ✅ |

### ✅ FASE 3 — Solicitudes: Vencimiento, Notificaciones y Tasas por Clasificación

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 3.1 | Vencimiento automático de solicitudes (`Solicitud.DiasVencimiento`) | SOLICITUDES.md RF12 | ✅ |
| 3.2 | Notificación de solicitud pendiente al crear | SOLICITUDES.md RF13 | ✅ |
| 3.3 | Listado: resaltar solicitudes próximas a vencer/vencidas | SOLICITUDES.md RF14 | ✅ |
| 3.4 | Captura y almacenamiento de fotos de cédula (cédula frontal, posterior, selfie) | SOLICITUDES.md RF15 | ✅ |
| 3.5 | Crear/registrar los nuevos `ParametroGeneral` en seed | CONFIGURACION-PRESTAMOS.md §2.3 | ✅ |
| 3.6 | Tasas de interés por clasificación (`TasasDisponibles` — select no editable) | CONFIGURACION-PRESTAMOS.md §2.5, SOLICITUDES.md RF16 | ✅ |

### 🔧 FASE 4 — Pruebas (COMPLETADA)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 4.1 | Probar UI web completa (login → solicitud → aprobación → desembolso → pago) | SOLICITUDES.md | ✅ Flujo parcial: solicitud→aprobación→desembolso OK; pagos pendiente UI |
| 4.2 | ~~Recrear DB de Prestamos (nuevas entidades)~~ | — | ✅ No aplica |

### 🔧 FASE 5 — Gestión de Cartera (post-aprobación) (COMPLETADA)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 5.1 | Al aprobar solicitud: auto-crear RegistroGestion + AgendaGestion + PlanPago + Contrato | COBRANZA.md | ✅ |
| 5.2 | Diálogo "Nuevo Registro de Gestión" con firma digital, evidencia fotográfica y GPS | COBRANZA.md | ✅ |
| 5.3 | Dashboard de Cobranza con métricas | COBRANZA.md | ✅ |
| 5.4 | Mora automática (background service) | COBRANZA.md | ✅ |
| 5.5 | Refinanciación | SOLICITUDES.md | ✅ |
| 5.6 | Plantillas de documentos (ContratoTemplate, RichText, placeholders) | PLANTILLAS-DOCUMENTOS.md | ✅ |
| 5.6.1 | Plantillas: generador, bienes reales, preview/impresión/compartir | PLANTILLAS-DOCUMENTOS.md | ✅ |

### 🚀 FASE 6 — Pagos UI (COMPLETADA)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 6.1 | UI de registro de pagos (grid de préstamos, diálogo con Cuotas/Pagar/Historial, botón Pagar en cuota vigente, pago parcial) | PAGOS.md | ✅ |
| 6.2 | Recibo de pago (plantilla + preview + compartir; PDF/impresión pendiente en Fase 10) | PAGOS.md | ✅ |
| 6.3 | Anulación de pagos con motivo (revierte distribución, saldo y estado; permiso `Pagos.Manage`) | PAGOS.md | ✅ |
| 6.4 | Historial de pagos por préstamo/cliente | PAGOS.md | ✅ |
| 6.5 | Fix botón "Registrar Pago" (MudTabs `KeepPanelsAlive`) + preview automático del recibo al registrar | PAGOS.md | ✅ |
| 6.6 | Fix recálculo de saldo al registrar pago (`DetectChanges` previo al recálculo) + columnas Saldo Capital / Saldo a Pagar | PAGOS.md | ✅ |

> **Cierre Fase 6:** pendiente transversal para **todas** las fases: exportación PDF e impresión de recibos/documentos → Fase 10 Plantillas.

### 🚀 FASE 7 — Rutas de Cobro Dinámicas

> **Roadmap detallado:** [ROADMAP-FASE7-RUTAS-COBRO.md](./ROADMAP-FASE7-RUTAS-COBRO.md) — fases A→E, inventario del código, modelo de datos, endpoints, permisos y criterios de aceptación.

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 7.1 | Ciclo de vida de visita con GPS, geocerca y duración + `RegistroGestion` automático (multi-actividad, resultado, firma y foto) | RUTAS-COBRO-DINAMICO.md · Fase A | ✅ |
| 7.2 | Generador automático de rutas desde cuotas vencidas/próximas (background diario + generación manual con preview) | RUTAS-COBRO-DINAMICO.md · Fase B | ✅ |
| 7.3 | Registro de pago dentro de la visita | RUTAS-COBRO-DINAMICO.md · Fase C | ✅ |
| 7.3.1 | Flujo guiado de ejecución móvil-first en `UI.Shared` (Mis Rutas `/mis-rutas` + Ejecutar Ruta `/rutas/{id}/ejecutar` con actividades dinámicas y pago inline) | RUTAS-COBRO-DINAMICO.md · Fase C.2 | ✅ |
| 7.4 | ~~MAUI offline-first para ejecución de rutas~~ (movido a **Fase 9**) | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🔜 |
| 7.5 | Base Torre de Control para rutas (hub SignalR + activas/estadísticas/recorrido + página `/torre-control` con mapa, KPIs y feed; **rediseñada por pestañas**: En vivo, Clientes, Histórico, Ruta por día) | RUTAS-COBRO-DINAMICO.md · Fase D | ✅ |

> **Avance Fase 7:** implementados el ciclo de vida de la visita (geocerca por Haversine, duración, resultado validado contra el parámetro `RutaCobro.ResultadosVisita`, firma/foto, y `RegistroGestion` automático por actividad seleccionada), el generador de rutas de cobro (agrupación por gestor/fecha, orden por vecino más cercano, `EsRutaCobroAutomatica`, background diario programado y generación manual con preview en `/rutas`), el **pago dentro de la visita** (endpoint `POST /api/rutasvisita/visitas/{agendaId}/registrar-pago`, `VisitaPagoService`, vínculos `Pago.AgendaGestionId`/`AgendaGestion.PagoId`/`RegistroGestion.PagoId` y botón "Registrar pago" en el detalle de ruta; script `docs/sql/rutas_cobro_fase_c_pago_visita.sql`) y el **flujo guiado de ejecución móvil-first en `UI.Shared`** (página `/mis-rutas` con tarjetas de ruta y auto-refresh 30 s, y página `/rutas/{id}/ejecutar` con progreso, chips dinámicos de actividades `TiposGestion.ActivaParaVisita`, acciones inline por visita incluyendo pago cuando `PrestamoId` tiene valor, footer sticky y scroll a la siguiente visita; `GetByGestorAsync` ahora devuelve visitas completas con `DireccionCliente`/`TelefonoCliente`). **Fase D (Torre de Control base) ✅**: hub `/hubs/visitas` (`VisitaIniciada`/`VisitaFinalizada`/`AlertaGeocerca`/`AlertaVisitaProlongada`, grupos por tenant, JWT `?access_token=` solo en `/hubs`, `SignalRVisitaEventoPublisher`), endpoints `GET /api/rutasvisita/activas|estadisticas|{rutaId}/recorrido` con política `Visitas.ControlTower`, `RutaEstadisticasService` (KPIs) y página `/torre-control` en `UI.Shared` (mapa Leaflet + `KpiCard` + feed/alertas en vivo) con auth del hub vía `accessTokenFactory` (`GET /api/torre-control/token`: cookie Web / fetch Web.Client / SecureStorage MAUI). Permisos `Visitas.*` + menú "Torre de Control" insertados para el tenant real. **Verificado E2E** (activas/estadísticas/recorrido → 200, sin token → 401; negotiate 200/401; token endpoint 200/401; cliente SignalR recibió en vivo `VisitaIniciada`/`AlertaGeocerca`/`VisitaFinalizada` y `AlertaVisitaProlongada`). Fix: `VisitaProlongadaBackgroundService` fija `ITenantContext` por scope. Siguiente: Fase E (MAUI offline-first).

> **Rediseño Torre de Control (por pestañas) ✅:** la página `/torre-control` ahora se organiza por pestañas de flujo del usuario — **En vivo** (KPIs + mapa de visitas/rutas activas con feed SignalR), **Clientes** (cartera en mapa con geocercas, switch Geocercas, selector "Centrar en cliente" y lista lateral clickeable), **Histórico** (filtros desde/hasta/gestor + Aplicar/Limpiar, puntos por estado y lista clickeable) y **Ruta por día** (fecha/gestor + tarjetas de ruta con "Ver recorrido", polyline con puntos numerados) — sobre un único mapa Leaflet compartido con labels permanentes y popup al hacer clic. Nuevos endpoints de mapa con política `Visitas.ControlTower`: `GET /api/rutasvisita/clientes`, `GET /api/rutasvisita/visitas?desde=&hasta=&gestorId=` y `GET /api/rutasvisita/rutas-dia?fecha=&gestorId=`. Leaflet ahora es self-hosted en `UI.Shared/wwwroot/lib/leaflet` (se eliminó el CDN). Fix: `GetClientesMapaAsync` mapea el gestor por `GestorCobranza.Id` (no por `AuthUserId`).

### 🚀 FASE 8 — Torre de Control

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 8.1 | Mapa con clientes + visitas activas | TORRE-CONTROL.md | ✅ base (pestañas Clientes y En vivo; geocercas, centrado y panel lateral) |
| 8.2 | Dashboard de supervisión en tiempo real | TORRE-CONTROL.md | 🔜 |
| 8.3 | Alertas y reportes | TORRE-CONTROL.md | 🔜 |
| 8.4 | Mapa, alertas y estadísticas de visitas (integración Rutas) | RUTAS-COBRO-DINAMICO.md · Fase D | ✅ base (página `/torre-control` con mapa Leaflet + KPIs + feed SignalR + pestañas Clientes/Histórico/Ruta por día) |

### 🚀 FASE 9 — MAUI Offline-First

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 9.1 | Arquitectura offline: SQLite local, cola de sync, reglas de resolución de conflictos | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | ✅ base |
| 9.2 | Visitas Offline + GPS + Geocerca + duración + resultado + firma/foto | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🚧 |
| 9.3 | Sincronización pull/push: rutas del día, visitas, clientes, pagos y nuevos clientes ↔ API | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🚧 |
| 9.4 | Captura de nuevos clientes offline (solicitud básica + fotos) | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🔜 |
| 9.5 | Recorrido optimizado del día (orden de visitas, mapa sin conexión, navegación a cliente) | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🚧 Modo "recorrido tipo Waze" implementado en `EjecutarRuta.razor` (lista-primero + mapa a pantalla completa, tarjeta del pin con "Navegar" al punto exacto, chooser Waze/Google Maps); falta el mapa offline |
| 9.6 | Dashboard del gestor (visitas pendientes/realizadas, cobro del día, clientes nuevos) | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🔜 |
| 9.7 | Impresión de recibos vía Bluetooth (pequeñas impresoras térmicas) | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🔜 |
| 9.8 | Validar rendering móvil de Cobranza y Rutas en MAUI | [FASE9-MAUI-OFFLINE.md](./FASE9-MAUI-OFFLINE.md) | 🔜 |

> **Avance Fase 9:** además del cierre diario offline-first por gestor (guardado local con cola de sync, chips de resumen de la jornada y trazabilidad), ya está implementado el **modo "recorrido tipo Waze"** en `EjecutarRuta.razor` (`/rutas/{id}/ejecutar`):
> - **GPS nativo validado**: al presionar "Iniciar ruta" se solicita el permiso de ubicación y se verifica que el GPS esté activo (`IGpsService`/`MauiGpsService`); si falta permiso o está apagado avisa y permite abrir ajustes.
> - **Lista-primero**: la vista principal es la lista de visitas con botón **"Ver mapa"**; el mapa Leaflet se abre a **pantalla completa** (overlay con botón para volver a la lista). Pines numerados por el orden de la ruta, polyline, posición GPS y leyenda de estados.
> - **Tarjeta del pin seleccionado**: al tocar un marcador aparece una tarjeta sobre el mapa con el nombre, dirección, distancia desde tu posición y el botón **"Navegar a este cliente"** (garantiza la navegación a ese punto exacto) junto con "Llegué — Iniciar visita"; con visita en curso muestra "Completar visita". Sin selección sugiere el cliente más cercano.
> - **Barra inferior según el momento**: elige a quién visitar (con **sugerido** = el pendiente más cercano a tu posición) → "Llegué — Iniciar visita" → visita en curso con "Completar visita" → "Finalizar ruta".
> - **Navegación externa con chooser**: detecta **Waze** y **Google Maps**; si hay varias apps pregunta cuál abrir (`SeleccionarNavegacionDialog`) y navega turn-by-turn solo con conexión; **sin internet** se usa el mapa interno (línea de guía hacia el objetivo) y la visita se gestiona igual (offline-first).
> - **Orden libre**: el gestor elige a cada cliente; al completar, sugiere el siguiente más cercano. Pendiente: mapa sin conexión (tiles offline) y bluetooth/impresión térmica.
> - **"Gestionar Pago" sin 403 para gestores**: en Android, el gestor solo tiene `Rutas.Read` (no `Prestamos.Read`), por lo que `GET /api/prestamos/{id}` devolvía 403. Se agregó el endpoint con alcance `GET /api/rutasvisita/visitas/{agendaId}/prestamo` (política `Rutas.Read`) que valida que la visita pertenezca al gestor autenticado (o subordinado de su supervisor / `Rutas.ReadAll`) y devuelve el `PrestamoDetalleDto`. `PagoFormDialog` ahora recibe `AgendaId` y carga el préstamo por ese canal; el path por `PrestamoId` queda solo para administradores.
> - **Actividades congruentes con el propósito de la visita**: los botones de actividad de `EjecutarRuta.razor` ahora se deducen del contexto de la visita: **Desembolso** solo si `GestionEstado == PendienteDesembolso`; **Solicitud de Crédito** solo si la visita NO es de desembolso; **"Registrar pago"** solo si hay préstamo y la visita no es de desembolso; **Verificación de Garantía** y **Georreferencia** siempre disponibles.
> - **Diálogos específicos por actividad**: se crearon `GeorreferenciaDialog.razor` y `VerificacionGarantiaDialog.razor`. La **Georreferencia** usa el GPS nativo del dispositivo (`IGpsService`) + un mapa Leaflet con pin arrastrable/clicable (`window.geoMap`) para marcar o ajustar el punto exacto; al guardar llama `POST /api/rutasvisita/visitas/{agendaId}/georreferencia` (política `Rutas.Manage`) que registra la actividad **y actualiza la ubicación del cliente** (`Cliente.Ubicacion`). La **Verificación de Garantía** registra resultado/notas/foto vía `RegistrarActividadAsync`.
> - **GPS nativo en todos los diálogos de actividad**: `DesembolsoDialog`, `SolicitudCreditoDialog` y `RegistrarActividadDialog` ya no usan `JSRuntime`/`window.appInterop.getCurrentPosition` (GPS del navegador/WebView); inyectan `IGpsService` para usar el GPS nativo del celular en MAUI (y el del navegador en web).
> - **`PagoFormDialog` responsive para Android**: el encabezado en línea se reemplazó por tarjeta con chips apilados; las tablas (Cuotas e Historial) usan `Breakpoint="Breakpoint.Md"` para renderizar filas apiladas con etiquetas en pantallas pequeñas; la barra de pestañas y el panel permiten scroll horizontal.

### 🚀 FASE 10 — Plantillas (PDF, Recibo, Solicitud, imágenes)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 10.1 | Plantillas: generación PDF | PLANTILLAS-DOCUMENTOS.md | 📋 |
| 10.2 | Plantillas: plantillas para Recibo y Solicitud | PLANTILLAS-DOCUMENTOS.md | 📋 |
| 10.3 | Plantillas: logo y firma como imágenes | PLANTILLAS-DOCUMENTOS.md | 📋 |

### 🚀 FASE 11 — Optimizaciones

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 11.1 | Resolver problema de cookie grande (access_token JWT ~5KB) | — | ✅ |

---

## Resumen Rápido

```
FASE 1  ✅  Gestión + Cobranza + Rutas
FASE 2  ✅  Simulador Avanzado de Crédito
FASE 3  ✅  Vencimiento + Notificaciones + Tasas por Clasificación
FASE 4  ✅  Pruebas web (flujo parcial: solicitud→aprobación→desembolso OK)
FASE 5  ✅  Gestión de Cartera (post-aprobación) + Refinanciación + Plantillas (sin PDF)
FASE 6  ✅  Pagos UI (registro, recibo, anulación, historial y fixes de cierre) → siguiente: FASE 7
FASE 7  🚀  Rutas de Cobro Dinámicas: Fases A ✅, B ✅, C ✅, C.2 ✅ y D ✅ (visitas con geocerca/duración/RegistroGestion + generador automático — ahora incluye todo lo atrasado, auto-crea GestionCobranza en EnMora, agrega a rutas existentes y cierra rutas viejas diariamente + pago en visita + flujo guiado móvil-first + Torre de Control por pestañas con hub SignalR y página /torre-control). **Fase E (MAUI offline) se movió a Fase 9.**
FASE 8  🚀  Torre de Control (dashboard completo; base Fase D ya en producción)
FASE 9  🚀  MAUI Offline-First
FASE 10 📋  Plantillas PDF / Recibo / Solicitud / imágenes
FASE 11 ✅  Cookie fix: access_token JWT (~5KB) movido de cookie a memoria server-side (MemoryCache keyed por usuario); refresh_token (~88B) queda en cookie.
```

> **Regla:** Completar una fase antes de pasar a la siguiente. Cada fase puede tener tareas paralelas dentro de ella, pero no mezclar fases.

## Notas

- ✅ **Completado**: el menú superior se renombró a "Gestión de Cartera" y el ítem de navegación interno se mantuvo como "Cobranza" (`/cobranza`), cubriendo todo el ciclo post-aprobación (desembolso, gestión diaria, mora, refinanciación).
- **Plantillas**: las plantillas usan `{{placeholders}}` que se reemplazan en tiempo de renderizado. El usuario edita visualmente con Quill.js (RichTextEditor) y puede insertar campos dinámicos desde un dropdown categorizado.

## Pendientes a Futuro

| # | Tarea | Estado |
|---|-------|--------|
| 1 | Menú "Acerca de" (versión, build, copyright, usuario/tenant) | ✅ Implementado en MAUI y Web |
| 2 | Modal "Acerca de": enlaces "contactar" / "reportar problema" | 🚀 A futuro |
