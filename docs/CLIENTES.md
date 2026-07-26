# Caso de Uso: Clientes

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Gestión |
| **Página** | `/clientes` |
| **Permisos clave** | `Clientes.Read`, `Clientes.Manage` |

## 1. Objetivo

Administrar el catálogo de clientes de la cartera de cobranza. Cada cliente pertenece a un tenant y puede tener dirección con coordenadas GPS, teléfono, clasificación y estado activo/inactivo.

## 2. Alcance

- Alta, baja, edición y consulta de clientes.
- Asignación de clasificación y reglas de negocio (la UI de administración de clasificaciones y reglas está **PENDIENTE** — ver [CONFIGURACION-PRESTAMOS.md §2.4](./CONFIGURACION-PRESTAMOS.md#24-reglas-de-negocio-por-clasificaci%C3%B3n-reglanegocioclasificacion)).
- Georreferenciación básica (latitud/longitud) para uso futuro en mapas y geocercas.
- Vista compartida web y MAUI.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Listar clientes del tenant con paginación, búsqueda y filtros. |
| RF2 | Crear cliente con nombre, identificación, teléfono, dirección, correo, coordenadas y clasificación. |
| RF3 | Editar cliente manteniendo historial de cambios (UpdatedAt/UpdatedBy). |
| RF4 | Activar/desactivar cliente (soft delete por `IsActive`). |
| RF5 | Validar unicidad de identificación dentro del tenant. |
| RF6 | Mostrar clasificación y reglas aplicadas al cliente. **Nota:** La UI para administrar las reglas por clasificación está pendiente (ver [CONFIGURACION-PRESTAMOS.md §2.4](./CONFIGURACION-PRESTAMOS.md#24-reglas-de-negocio-por-clasificaci%C3%B3n-reglanegocioclasificacion)). |
| RF7 | Soportar carga masiva futura (fuera de este caso de uso). |

## 4. Flujo Principal

```
1. Usuario con permiso Clientes.Read navega a /clientes.
2. Sistema carga listado paginado de clientes del tenant actual.
3. Usuario puede buscar por nombre, identificación o teléfono.
4. Usuario con Clientes.Manage crea/edita/desactiva un cliente.
5. Sistema valida reglas y persiste.
6. Sistema refresca el listado.
```

## 5. Reglas de Negocio

- La identificación debe ser única por tenant.
- Un cliente inactivo no aparece en rutas ni cobranza activa.
- Las coordenadas son opcionales pero requeridas para geocerca y mapa.
- `TenantId` se asigna automáticamente desde el usuario autenticado.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/clientes` | Listar clientes |
| GET | `/api/clientes/{id}` | Detalle de cliente |
| POST | `/api/clientes` | Crear cliente |
| PUT | `/api/clientes/{id}` | Actualizar cliente |
| DELETE | `/api/clientes/{id}` | Desactivar cliente |

## 7. Entidades Involucradas

- `Cliente`
- `ClasificacionCliente`
- `ReglaNegocioClasificacion`

## 8. UI/UX

- **Web**: tabla `MudDataGrid` con filtros, diálogo de formulario, botones de acción.
- **MAUI**: misma página compartida; ajustar layout para pantallas pequeñas (cards en lugar de tabla ancha si es necesario).

## 9. Consideraciones MAUI

- Los clientes se sincronizan al SQLite local en el login/sync (`CatalogSyncService`).
- Las coordenadas se usan en visitas y mapa offline.
- Crear/editar cliente online requiere conexión; lectura funciona offline.

## 10. Criterios de Aceptación

- [x] La página `/clientes` lista clientes correctamente.
- [x] Se puede crear, editar y desactivar un cliente.
- [x] La validación de identificación duplicada funciona.
- [x] El filtro y paginado responden sin recargar la página.
- [x] Se renderiza correctamente en MAUI (tablet/teléfono).

## 11. Próximos Pasos / Mejoras

- Carga masiva desde Excel/CSV.
- Historial de cambios del cliente.
- Integración con verificación de identidad externa.
