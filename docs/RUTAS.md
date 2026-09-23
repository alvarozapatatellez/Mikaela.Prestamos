# Caso de Uso: Rutas de Visita

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Cobranza |
| **Página** | `/rutas` |
| **Permisos clave** | `Rutas.Read`, `Rutas.Manage` |

## 1. Objetivo

Planificar y ejecutar rutas de visita de cobranza. Permitir a los gestores y supervisores crear rutas con clientes, iniciarlas, completarlas y visualizar el progreso.

## 2. Alcance

- Crear rutas de visita asignadas a un gestor.
- Agregar clientes a una ruta con orden de visita.
- Iniciar, completar y cancelar rutas.
- Registrar visitas individuales dentro de una ruta (iniciar/finalizar).
- Ver rutas activas e históricas.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Listar rutas por gestor, fecha y estado. |
| RF2 | Crear ruta con nombre, fecha, gestor asignado y lista de clientes. |
| RF3 | Ordenar clientes en la ruta manual o por proximidad geográfica. |
| RF4 | Iniciar ruta (cambia estado a En Curso). |
| RF5 | Registrar visita a cliente: inicio, fin, observación, resultado. |
| RF6 | Completar ruta cuando todas las visitas estén gestionadas. |
| RF7 | Cancelar ruta con motivo. |
| RF8 | Ver rutas asignadas a subordinados (supervisor). |

## 4. Flujo Principal

```
1. Supervisor crea ruta en /rutas seleccionando gestor y clientes.
2. Gestor inicia la ruta desde MAUI o web.
3. Gestor visita clientes en orden, registrando cada visita.
4. Al finalizar, gestor completa la ruta.
5. Supervisor consulta avance en tiempo real (Torre de Control).
```

## 5. Reglas de Negocio

- Una ruta no puede tener clientes duplicados.
- Solo el gestor asignado puede iniciar/completar la ruta.
- Una visita debe registrar hora de inicio y fin.
- El resultado de visita puede ser: Atendido, No Atendido, Pago Acordado, etc.
- Las rutas pasadas quedan como histórico.
- Cada visita de una ruta se materializa como `AgendaGestion` con `RutaVisitaId` y `GestionCobranzaId` (vincula la ruta con la cuenta de cobranza).
- La agenda de desembolso creada al aprobar una solicitud queda sin `RutaVisitaId` hasta que un supervisor la incluya en una ruta manual.
- Al **completar** una visita se crea automáticamente un `RegistroGestion` tipo "Visita" vinculado (`AgendaGestion.RegistroGestionId`), además de un `RegistroGestion` por cada **actividad** adicional seleccionada (`ActividadIds`); el resultado es obligatorio y se valida contra el parámetro `RutaCobro.ResultadosVisita`.
- Al **iniciar** una visita se valida la geocerca del cliente (`Cliente.RadioGeocercaMts` o `RutaCobro.RadioGeocercaMts`); si está fuera se registra como advertencia sin bloquear. La duración se calcula como fin − inicio.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/rutas` | Listar rutas |
| GET | `/api/rutas/{id}` | Detalle de ruta |
| POST | `/api/rutas` | Crear ruta |
| PUT | `/api/rutas/{id}` | Editar ruta |
| POST | `/api/rutas/{id}/iniciar` | Iniciar ruta |
| POST | `/api/rutas/{id}/completar` | Completar ruta |
| POST | `/api/rutas/{id}/cancelar` | Cancelar ruta |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/iniciar` | Iniciar visita (GPS inicio + validación de geocerca) |
| POST | `/api/rutas/{rutaId}/visitas/{visitaId}/completar` | Completar visita (resultado, actividades, firma, foto, GPS fin; crea `RegistroGestion`) |
| GET | `/api/rutas/pendientes-cobro` | Preview de visitas pendientes de cobro para una fecha (rutas automáticas) |
| POST | `/api/rutas/generar-cobro` | Generar rutas automáticas de cobro para una fecha (rutas automáticas) |

## 7. Entidades Involucradas

- `RutaVisita`
- `GestionCobranza`
- `Cliente`
- `GestorCobranza`

## 8. UI/UX

- **Web**: calendario/semana de rutas, grid de rutas, diálogo de creación con selector de clientes.
- **MAUI**: vista de ruta del día con lista de clientes y botones de acción por visita.
- **Ejecutar Ruta (web)**: además de "Volver a Mis Rutas", la pantalla de ejecución ofrece un botón **"Menú principal"** (solo web) en la cabecera y un icono de inicio en la barra superior del mapa a pantalla completa, que navegan a `/gestor`. No se muestran en MAUI porque Android usa su propio botón de retroceso para salir (ver `EjecutarRuta.razor` → `IrAlMenuPrincipal`).

## 9. Consideraciones MAUI

- Las rutas del día se sincronizan al SQLite local por la mañana.
- Inicio/fin de visita requiere GPS y validación de geocerca (ver Fase 1 del roadmap MAUI).
- Las visitas offline se encolan y sincronizan.
- La salida de la pantalla de ejecución se hace con el botón de retroceso del sistema Android; por eso los controles "Menú principal" de la web están condicionados a `!_esMaui`.

## 10. Criterios de Aceptación

- [x] Se crean rutas con gestor, nombre, fecha y visitas.
- [x] Se inician/completan/cancelan rutas según estado.
- [x] Se visualiza el detalle de ruta con sus visitas.
- [x] Se inician/completan visitas dentro de una ruta en curso.
- [x] Funciona en web y MAUI.

## 11. Próximos Pasos / Mejoras

- ✅ Generación automática de rutas/agendas de cobro a partir de cuotas vencidas o gestiones en mora (Fase B de [RUTAS-COBRO-DINAMICO.md](./RUTAS-COBRO-DINAMICO.md)).
- ✅ Optimización de ruta por geolocalización (vecino más cercano en el generador automático).
- ✅ Geocerca, duración y `RegistroGestion` automático al completar visita (Fase A de RUTAS-COBRO-DINAMICO) — flujo completo verificado E2E; fixes aplicados en `RutaVisitaService` (`CreateAsync` 500 y NRE en iniciar/cancelar ruta).
- Registro de pago dentro de la visita (Fase C de RUTAS-COBRO-DINAMICO).
- Sugerencia automática de clientes a visitar.
- Integración con mapa en Torre de Control.
