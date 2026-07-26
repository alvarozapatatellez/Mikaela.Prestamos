# Caso de Uso: Asignación de Supervisor a Gestor

## Objetivo
Permitir asignar uno o varios supervisores a un gestor de cobranza, de forma que un gestor pueda ser supervisado por múltiples usuarios con rol **Supervisor**.

## Estado
**Completado**

## Alcance (Opción C)
La asignación de supervisores se realiza en **dos lugares**:

1. **Formulario de Gestor (`GestorCobranzaFormDialog`)**
   - Al crear o editar un gestor, se muestra una sección "Supervisores".
   - Se listan los supervisores ya asignados (visibles para quien asigna).
   - Se permite agregar un nuevo supervisor desde un selector filtrado.
   - Se permite remover supervisores existentes.

2. **Página de Supervisores (`Supervisores.razor`)**
   - Un usuario con rol Supervisor o permiso `Supervisores.Manage` puede asignar subordinados.
   - Un admin puede seleccionar cualquier supervisor del tenant.
   - Un supervisor solo puede ver y gestionar sus propios subordinados.

## Reglas de negocio

- Solo los usuarios con el rol **Supervisor** pueden ser asignados como supervisores.
- El rol **Supervisor** debe tener el permiso `Supervisores.Manage`.
- Un gestor puede tener **múltiples supervisores**.
- Un supervisor puede tener **múltiples gestores** a su cargo.
- No se permite asignar el mismo supervisor dos veces al mismo gestor.
- Solo usuarios con permiso `Supervisores.Manage` pueden asignar supervisores (tanto en el formulario de gestor como en la página de supervisores).
- Si un gestor ya tiene supervisores asignados, el usuario que está asignando debe verlos claramente para evitar duplicados o confusiones.

## Modelo de datos

```
Prestamos (PostgreSQL)
┌─────────────────────────────────────┐
│  UserSupervisionAssignment          │
│─────────────────────────────────────│
│ Id (PK)                             │
│ TenantId                            │
│ SupervisorAuthUserId                │
│ SubordinateAuthUserId               │
│ FechaAsignacion                     │
└─────────────────────────────────────┘
```

La relación es entre usuarios de Auth (identificados por `AuthUserId`), no entre entidades de Prestamos directamente.

## Flujos

### Asignar supervisor desde el formulario de gestor
```
1. Usuario abre crear/editar gestor.
2. Sección "Supervisores" muestra chips de supervisores actuales (si los hay).
3. Botón "Agregar supervisor" abre selector de usuarios con rol Supervisor.
4. Usuario selecciona supervisor y confirma.
5. Backend valida:
   - El usuario tiene permiso Supervisores.Manage.
   - El supervisor seleccionado tiene rol Supervisor.
   - No existe ya la asignación.
   - No se exceden límites de suscripción (profundidad, cantidad, etc.).
6. Se guarda la asignación y se refresca la lista.
```

### Asignar subordinado desde la página de supervisores
```
1. Usuario navega a /supervisores.
2. Si tiene permiso Supervisores.Manage, puede seleccionar un supervisor del tenant.
3. Si es supervisor sin permiso de manage, solo ve sus propios subordinados.
4. Botón "Asignar subordinado" abre selector de gestores no asignados a ese supervisor.
5. Se guarda la asignación.
```

## Requisitos Funcionales

- [x] **RF1**: Listar usuarios con rol Supervisor disponibles para asignar.
- [x] **RF2**: Mostrar supervisores ya asignados a un gestor en su formulario.
- [x] **RF3**: Agregar supervisor a un gestor desde el formulario de gestor.
- [x] **RF4**: Remover supervisor de un gestor desde el formulario de gestor.
- [x] **RF5**: Validar que solo usuarios con rol Supervisor puedan ser asignados.
- [x] **RF6**: Validar que el usuario que asigna tenga permiso `Supervisores.Manage`.
- [x] **RF7**: En página /supervisores, permitir seleccionar supervisor (admin) o ver solo los propios (supervisor).
- [x] **RF8**: Filtrar del selector los gestores/supervisores ya asignados para evitar duplicados visuales.

## Archivos involucrados

| Archivo | Cambio |
|---|---|
| `SupervisoresController.cs` | Endpoint para obtener supervisores de un gestor, validar rol de supervisor |
| `ISupervisorGestorService.cs` / `SupervisorGestorService.cs` | Métodos para obtener/remover asignaciones por subordinado |
| `IUserSupervisionAssignmentRepository.cs` / `UserSupervisionAssignmentRepository.cs` | Métodos de consulta ya existentes |
| `GestorCobranzaFormDialog.razor` | Sección de supervisores con add/remove |
| `Supervisores.razor` | Selector de supervisor para admins, filtros de asignados |
| `IAdminUserService.cs` / implementación | Obtener usuarios con rol Supervisor |
| Auth API / ApiClient | Posible endpoint `GET /api/users/by-role` para listar supervisores eficientemente |

## Decisiones Técnicas

| Tema | Decisión |
|---|---|
| Lugar de asignación | Ambos: formulario de gestor y página /supervisores |
| Permiso requerido | `Supervisores.Manage` para cualquier asignación |
| Rol de supervisor | Obligatorio: rol "Supervisor" en Auth |
| Múltiples supervisores | Soportado por diseño (1:N en UserSupervisionAssignment) |
| Identificación | Por `AuthUserId` (string), sin FK entre bases |
| Visibilidad de asignaciones existentes | Siempre mostrar chips/lista antes de permitir nueva asignación |
