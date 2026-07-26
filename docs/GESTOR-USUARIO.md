# Caso de Uso: Vinculación Gestor ↔ Usuario (Auth)

## Objetivo
Cada **Gestor de Cobranza** necesita un **Usuario** en el sistema de Auth para poder iniciar sesión en la plataforma web o en la app MAUI. Este caso cubre la creación y vinculación entre `GestorCobranza` (Prestamos) y `User` (Auth), así como la asignación del gestor a un supervisor.

## Estado: COMPLETADO

## Dependencias
- Auth API (usuarios, roles)
- `GestorCobranzaService` ya existente en Prestamos
- `SupervisorGestorService` ya existente en Prestamos
- Readme-Permisos.md (roles y permisos)

## Modelo de Datos

```
Auth (PostgreSQL)                          Prestamos (PostgreSQL)
┌──────────────┐                          ┌──────────────────────┐
│    User      │                          │  GestorCobranza      │
│──────────────│                          │──────────────────────│
│ UserId (PK)  │◄─────────────────────────►│ AuthUserId           │
│ TenantId     │   (1:1, por AuthUserId)   │ NombreCompleto       │
│ Email        │                          │ Telefono             │
│ PasswordHash │                          │ Email                │
│ FullName     │                          └──────────────────────┘
│ IsActive     │
└──────┬───────┘
       │ M2M via UserRole
       ▼
┌──────────────┐
│    Role      │
│──────────────│
│ RoleId (PK)  │
│ Name         │
│ IsProtected  │
└──────┬───────┘
       │ M2M via RolePermission
       ▼
┌──────────────┐
│  Permission  │
│──────────────│
│ Name         │
│ Resource     │
│ Action       │
└──────────────┘
```

## Flujo Actual

```
Crear Gestor (hoy):
1. UI → POST /api/gestores → GestorCobranzaService.CreateAsync
2. Se crea GestorCobranza con AuthUserId (ya existe en BD de Auth)
3. No se crea User en Auth automáticamente
```

## Flujo Deseado

### Opción A: Crear Gestor + Usuario en un solo paso
```
1. UI → Formulario "Nuevo Gestor" con campos:
   - Nombre Completo, Teléfono
   - Email: UI pide solo la parte local (antes del @) y muestra el dominio del tenant actual
   - Contraseña y confirmación de contraseña (con botón para mostrar/ocultar)
   - Rol (Gestor, Supervisor, Admin)
   - *El nombre de usuario se deriva automáticamente de la parte local del email*
2. POST /api/gestorescobranza/with-user
   - 2a. Backend construye email completo: parte local + dominio del tenant del usuario autenticado
   - 2b. El nombre de usuario (UserName) se establece igual a la parte local del email
   - 2c. Valida que el email completo no exista en Auth
   - 2d. Crea User en Auth API (POST /api/users) enviando EmailUser y UserName
   - 2e. Asigna Role al User (POST /api/users/{id}/roles)
   - 2f. Crea GestorCobranza con AuthUserId = nuevo User.UserId y Email = email completo
3. El nuevo usuario puede iniciar sesión inmediatamente
```

### Opción B: Vincular Gestor con Usuario existente
```
1. UI → Al crear gestor, buscar usuario existente por Email
2. POST /api/gestores { AuthUserId: userId_existente }
3. Validar que el AuthUserId existe en Auth y no está vinculado a otro gestor
```

## Requisitos Funcionales

- [x] **RF1**: Al crear un Gestor, se debe poder crear su User en Auth (email + password + rol)
- [x] **RF2**: Al crear un Gestor, se debe poder seleccionar un User existente en Auth
- [x] **RF3**: Validar que el email del user no esté duplicado en Auth
- [x] **RF4**: Validar que un AuthUserId no esté asignado a más de un Gestor
- [x] **RF5**: Si el gestor se desactiva, el User también debe desactivarse (opcional: conservar User activo)
- [x] **RF6**: El formulario de Gestor debe mostrar el estado del User vinculado (activo/inactivo)
- [x] **RF7**: Poder cambiar la contraseña del User desde la ficha del Gestor
- [x] **RF8**: Normalizar email del gestor: UI pide parte local y backend le asigna dominio del tenant actual

## Vinculación Gestor ↔ Supervisor

Ya existe `SupervisorGestorService` que asigna un supervisor (User) a gestores (User) mediante `UserSupervisionAssignment`.

```
User (Supervisor) ──asigna──> User (Gestor)
                                     │
                                     ▼
                              GestorCobranza (by AuthUserId)
```

> **Nota**: los requisitos de supervisor (RF9–RF11) se implementaron en el caso de uso [SUPERVISOR-GESTOR.md](./SUPERVISOR-GESTOR.md).

- [x] **RF9**: Al crear/editar gestor, opción de asignar supervisor (implementado en edición)
- [x] **RF10**: El supervisor debe tener el rol "Supervisor"
- [x] **RF11**: Un gestor puede tener múltiples supervisores

## Pasos Pendientes

- [x] **1.** Modificar DTOs para incluir datos de usuario (`CreateGestorWithUserRequest`)
- [x] **2.** Conectar backend con Auth API (`GestoresCobranzaController.CreateWithUser`)
- [x] **3.** Validar email duplicado en Auth (usando `GET /api/users` y filtrando en controller)
- [x] **4.** Depender de `AuthUserId` para la vinculación
- [x] **5.** UI: Modificar formulario `GestorCobranzaFormDialog.razor` con sección de creación de usuario y selector de roles
- [x] **6.** ApiClient: Agregar `CreateWithUserAsync` en `GestorCobranzaClient`
- [x] **7.** UI Shared Service: Agregar `CreateWithUserAsync` en `GestorCobranzaService`
- [x] **8.** UI: Mostrar badge de estado del usuario vinculado (activo/inactivo)
- [x] **9.** UI: Botón "Cambiar Contraseña" en ficha del gestor
- [x] **10.** Validar unicidad de `AuthUserId` en `GestorCobranzaService.CreateAsync`
- [x] **11.** RF5: Desactivación en cascada del User al desactivar el gestor
- [x] **12.** RF2: Opción de vincular gestor con usuario existente en Auth
- [x] **13.** Mejora: Backend — Normalizar email del gestor usando dominio del tenant
- [x] **14.** Mejora: UI/UX — Agregar tooltips con email/username de Auth al pasar el mouse sobre el badge
- [x] **15.** Mejora: Backend — Agregar endpoint `GET /api/users/by-email` en Auth para evitar cargar todos los usuarios

## Archivos involucrados

| Archivo | Cambio necesario |
|---|---|
| `GestorCobranzaService.cs` | Llamar a Auth API para crear/vincular User |
| `CreateGestorRequest.cs` | Agregar campos opcionales de usuario |
| `GestorCobranzaDto.cs` | Agregar info del user vinculado |
| `GestoresCobranzaController.cs` | Endpoints `Create`, `CreateWithUser`, `Delete`; normalización de email por dominio de tenant |
| `ICurrentUserService.cs` / `CurrentUserService.cs` | Agregar `EmailDomain` para derivar dominio del tenant actual |
| `IGestorCobranzaRepository.cs` | Método `GetByAuthUserIdAsync` (ya existe) |
| `Gestores.razor` | Mostrar grid, badge de estado, botón cambiar contraseña, pasar dominio al diálogo |
| `GestorCobranzaFormDialog.razor` | Sección de creación de usuario, vincular usuario existente, selector de roles, campo email parte-local + dominio |
| `AdminUserService.cs` | Usar desde gestor service |
| `ChangePasswordDialog.razor` | Diálogo para cambiar contraseña del usuario vinculado |

## Decisiones Técnicas

| Tema | Decisión |
|---|---|
| Vinculación | Por `AuthUserId` (string), no FK directa entre bases de datos distintas |
| Creación de User | Llamada HTTP a Auth API desde `GestoresCobranzaController` (API layer). No se mueve a `Core.Application` para mantener Clean Architecture (Auth es infraestructura externa). |
| Normalización de email | UI envía solo la parte local; backend construye el email completo con `ICurrentUserService.EmailDomain` y lo guarda en Auth y en Prestamos. |
| Contraseña | Generar temporal o permitir que el usuario la defina |
| Rol por defecto para Gestor | "GestorCobranza" con permisos: lectura clientes, inicio/fin visitas, propio perfil |
| Desactivación en cascada | El endpoint `Delete` desactiva también el usuario vinculado en Auth |
