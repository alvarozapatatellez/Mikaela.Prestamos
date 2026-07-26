# Caso de Uso: Gestión de Supervisores

## Objetivo
Crear una entidad `Supervisor` en Prestamos con su propia tabla, similar a `GestorCobranza`, de forma que cada supervisor tenga un perfil y un usuario de Auth para login. Desde una tabla de supervisores se le podrán asignar gestores.

## Estado
**Completado**

## Modelo de datos

```
Prestamos (PostgreSQL)
┌─────────────────────────────────────┐
│  Supervisor                         │
│─────────────────────────────────────│
│ Id (PK)                             │
│ TenantId                            │
│ AuthUserId                          │
│ NombreCompleto                      │
│ Email                               │
│ Telefono                            │
│ IsActive                            │
│ CreatedAt                           │
└─────────────────────────────────────┘
```

Relación con Auth (1:1 por AuthUserId):

```
Auth.User (UserId) ←──► Prestamos.Supervisor (AuthUserId)
```

La asignación de gestores a supervisores sigue usando `UserSupervisionAssignment` con `SupervisorAuthUserId` (el AuthUserId del supervisor).

## Flujo

### Crear supervisor
1. Ir a `/supervisores`.
2. Botón "Nuevo Supervisor".
3. Modal pide:
   - Nombre completo
   - Teléfono
   - Email (parte local + dominio del tenant)
   - Contraseña y confirmación
   - Roles (opcional)
4. Backend crea usuario en Auth y luego perfil de Supervisor en Prestamos.

### Asignar gestores a un supervisor
1. En la tabla de supervisores, botón "Asignar gestores" o "Ver subordinados".
2. Se abre página/modal con selector de gestores.
3. Se crea registro en `UserSupervisionAssignment`.

## Requisitos funcionales

- [x] **RF1**: Tabla `Supervisor` en Prestamos.
- [x] **RF2**: CRUD de supervisores (perfil + usuario Auth).
- [x] **RF3**: Página `/supervisores` que muestre la tabla de supervisores.
- [x] **RF4**: Asignar gestores a un supervisor desde la tabla.
- [x] **RF5**: Ver subordinados de un supervisor.
- [x] **RF6**: El supervisor debe tener login en Auth.
- [x] **RF7**: Validar que el email no esté duplicado.
- [x] **RF8**: Validar que un AuthUserId no esté asignado a más de un supervisor.

## Archivos involucrados

| Archivo | Cambio |
|---|---|
| `Supervisor.cs` | Nueva entidad de dominio |
| `ISupervisorRepository.cs` / `SupervisorRepository.cs` | Acceso a datos |
| `ISupervisorService.cs` / `SupervisorService.cs` | Lógica de negocio |
| `SupervisoresController.cs` | Endpoints CRUD de perfiles de supervisor |
| `SupervisorAssignmentsController.cs` | Endpoints de asignación de subordinados |
| `Supervisores.razor` | Página de tabla de supervisores |
| `SupervisorFormDialog.razor` | Modal para crear/editar supervisor |
| `SupervisorSubordinatesDialog.razor` | Modal para ver subordinados de un supervisor |
| `AsignarGestorDialog.razor` | Reutilizado para asignar gestores a supervisor |
| `UserSupervisionAssignmentRepository.cs` | Métodos para consultar asignaciones por supervisor |
| `SupervisorDto.cs` | DTOs de supervisor (Application y UI.Shared) |
| `ISupervisorService.cs` / `SupervisorService.cs` (UI) | Cliente API para perfiles de supervisor |

## Nota importante

Este cambio agrega una nueva tabla a la base de datos. Como el proyecto no usa migraciones, será necesario **eliminar y recrear la base de datos** para que `EnsureCreated()` genere el nuevo esquema.
