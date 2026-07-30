# Documentación de Mikaela.Prestamos

Este directorio contiene los casos de uso, roadmaps y decisiones técnicas del proyecto.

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
| 12 | [RUTAS-COBRO-DINAMICO.md](./RUTAS-COBRO-DINAMICO.md) | **En diseño** | Rutas de cobro automáticas, ejecución de visitas con GPS/geocerca, registro de pagos en ruta y estadísticas. |
| 13 | [TORRE-CONTROL.md](./TORRE-CONTROL.md) | **PENDIENTE** | Dashboard web de supervisión en tiempo real: mapa, actividades, alertas, recorridos y reportes. |
| 14 | [ROADMAP-MAUI-TORRE-CONTROL.md](./ROADMAP-MAUI-TORRE-CONTROL.md) | **En progreso** | Roadmap técnico MAUI offline-first + Torre de Control. Fase 0 completada, Fase 1 en cola. |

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
| 3.4 | Captura y almacenamiento de fotos de cédula (pendiente definir estrategia de almacenamiento) | SOLICITUDES.md RF15 | 📋 Pendiente |
| 3.5 | Crear/registrar los nuevos `ParametroGeneral` en seed | CONFIGURACION-PRESTAMOS.md §2.3 | ✅ |
| 3.6 | Tasas de interés por clasificación (`TasasDisponibles` — select no editable) | CONFIGURACION-PRESTAMOS.md §2.5, SOLICITUDES.md RF16 | ✅ |

### 🔧 FASE 4 — Pruebas y Cookie

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 4.1 | Probar UI web completa (login → solicitud → aprobación) | SOLICITUDES.md | ✅ Flujo validado |
| 4.2 | ~~Recrear DB de Prestamos (nuevas entidades)~~ | — | ✅ No aplica: se eliminó la validación de techo `TasaDefecto`; `TasasDisponibles` gobierna las tasas. |
| 4.3 | Resolver problema de cookie grande (access_token JWT ~5KB) | — | 🔜 |

### 🔧 FASE 5 — Gestión de Cartera (post-aprobación) (EN PROGRESO)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 5.1 | Al aprobar solicitud: auto-crear RegistroGestion ("Desembolso pendiente") + AgendaGestion en FechaDesembolso + generar PlanPago y Contrato | COBRANZA.md | ✅ |
| 5.2 | Diálogo "Nuevo Registro de Gestión" con firma digital, evidencia fotográfica y GPS; transición automática PendienteDesembolso → AlDía al registrar desembolso | COBRANZA.md | ✅ |
| 5.3 | Dashboard de Cobranza con métricas (cuentas por estado, gestiones del día, desembolsos pendientes) | COBRANZA.md | ✅ |
| 5.4 | Mora automática: background service que detecta cuotas vencidas y cambia estado GestionCobranza a EnMora y Prestamo a Mora | COBRANZA.md | ✅ |
| 5.5 | Refinanciación: nueva solicitud vinculada al préstamo actual cuando no puede pagar | SOLICITUDES.md | ✅ |
| 5.6 | Plantillas de documentos: entidad ContratoTemplate, editor RichText (Quill.js), placeholders {{...}}, seed de plantilla por defecto | PLANTILLAS-DOCUMENTOS.md | ✅ |
| 5.6.1 | Plantillas: generador usa plantilla DB, bienes reales, preview/impresión/compartir | PLANTILLAS-DOCUMENTOS.md | ✅ |
| 5.6.2 | Plantillas: generación PDF | PLANTILLAS-DOCUMENTOS.md | 📋 Postergado |
| 5.6.3 | Plantillas: plantillas para Recibo y Solicitud | PLANTILLAS-DOCUMENTOS.md | 📋 Postergado |
| 5.6.4 | Plantillas: logo y firma como imágenes | PLANTILLAS-DOCUMENTOS.md | 📋 Postergado |

### 📋 FASE 6 — Torre de Control (PENDIENTE)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 6.1 | Mapa con clientes + visitas activas | TORRE-CONTROL.md | 🔜 |
| 6.2 | Dashboard de supervisión en tiempo real | TORRE-CONTROL.md | 🔜 |
| 6.3 | Alertas y reportes | TORRE-CONTROL.md | 🔜 |

### 📋 FASE 7 — MAUI Offline-First (PENDIENTE)

| # | Tarea | Documento | Estado |
|---|-------|-----------|--------|
| 7.1 | Fase 1 MAUI: Visitas Offline + GPS + Geocerca | ROADMAP-MAUI-TORRE-CONTROL.md | 🔜 |
| 7.2 | Validar rendering de Cobranza y Rutas en MAUI | — | 🔜 |
| 7.3 | Sincronización SQLite ↔ API | ROADMAP-MAUI-TORRE-CONTROL.md | 🔜 |

### 📋 FASE 8 — Rutas de Cobro Dinámicas (EN DISEÑO)

| # | Tarea | Documento | Estado |
|---|---|-------|-----------|--------|
| 8.1 | Ciclo de vida de visita con GPS, geocerca y duración | RUTAS-COBRO-DINAMICO.md | 🔜 |
| 8.2 | Generador automático de rutas desde cuotas vencidas/próximas | RUTAS-COBRO-DINAMICO.md | 🔜 |
| 8.3 | Registro de pago dentro de la visita | RUTAS-COBRO-DINAMICO.md | 🔜 |
| 8.4 | Torre de Control: mapa, alertas y estadísticas de visitas | RUTAS-COBRO-DINAMICO.md | 🔜 |
| 8.5 | MAUI offline-first para ejecución de rutas | RUTAS-COBRO-DINAMICO.md | 🔜 |

---

## Resumen Rápido

```
FASE 1 ✅  Gestión + Cobranza + Rutas (completado)
FASE 2 ✅  Simulador Avanzado de Crédito (completado)
FASE 3 ✅  Vencimiento + Notificaciones + Tasas por Clasificación (completado, pendiente RF15 fotos)
FASE 4 ✅  Pruebas web (flujo completo validado) + Cookie fix (pendiente)
FASE 5 🔧  Gestión de Cartera (post-aprobación): 5.1–5.5 completados; 5.6 Plantillas de documentos en progreso (entidad ContratoTemplate + CRUD + RichTextEditor ✅; generador usa plantilla DB con fallback ✅; bienes reales ✅; preview/impresión/compartir ✅; PDF, recibo/solicitud e imágenes logo/firma postergados para después de garantizar flujos operativos)
FASE 6 📋  Torre de Control
FASE 7 📋  MAUI Offline-First
FASE 8 📋  Rutas de Cobro Dinámicas (en diseño)
```

> **Regla:** Completar una fase antes de pasar a la siguiente. Cada fase puede tener tareas paralelas dentro de ella, pero no mezclar fases.

## Notas

- ✅ **Completado**: el menú superior se renombró a "Gestión de Cartera" y el ítem de navegación interno se mantuvo como "Cobranza" (`/cobranza`), cubriendo todo el ciclo post-aprobación (desembolso, gestión diaria, mora, refinanciación).
- **Plantillas**: las plantillas usan `{{placeholders}}` que se reemplazan en tiempo de renderizado. El usuario edita visualmente con Quill.js (RichTextEditor) y puede insertar campos dinámicos desde un dropdown categorizado.
