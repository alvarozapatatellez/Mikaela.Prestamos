# Caso de Uso: Cobranza

| Campo | Valor |
|-------|-------|
| **Estado** | **Completado** |
| **Módulo** | Cobranza |
| **Página** | `/cobranza` |
| **Permisos clave** | `Cobranza.Read`, `Cobranza.Manage`, `Cobranza.AsignarGestor` |

## 1. Objetivo

Centralizar la gestión de cobranza: asignar préstamos a gestores, registrar gestiones (llamadas, visitas, acuerdos), y dar seguimiento a la cartera vencida.

## 2. Alcance

- Dashboard de cobranza con métricas.
- Asignación de préstamos/cuentas a gestores.
- Registro de gestiones de cobranza.
- Vista de compromisos de pago y seguimiento.

## 3. Requisitos Funcionales

| ID | Requisito |
|----|-----------|
| RF1 | Dashboard con cartera vencida, recuperación del día, gestiones realizadas. |
| RF2 | Listar cuentas pendientes por gestor, supervisor o toda la cartera. |
| RF3 | Asignar cuentas a gestores de cobranza. |
| RF4 | Registrar gestión: tipo (llamada, visita, mensaje), resultado, observación, próximo compromiso. |
| RF5 | Registrar acuerdo de pago con fecha y monto comprometido. |
| RF6 | Alertar cuentas sin gestión en X días. |
| RF7 | Filtrar por días de atraso, monto, clasificación de cliente, zona. |

## 4. Flujo Principal

```
1. Supervisor/Gestor navega a /cobranza.
2. Sistema muestra dashboard y cuentas asignadas.
3. Usuario selecciona una cuenta y registra una gestión.
4. Sistema guarda la gestión y actualiza última fecha de contacto.
5. Si hay compromiso, se agenda recordatorio.
6. Supervisor puede reasignar cuentas entre gestores.
```

## 5. Reglas de Negocio

- Un gestor solo ve las cuentas que le están asignadas, salvo que tenga permiso `Cobranza.ReadAll`.
- Un supervisor ve las cuentas de sus subordinados.
- Cada gestión debe tener tipo, resultado y observación.
- El compromiso de pago genera una alerta si no se cumple.

## 6. API Endpoints

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/cobranza/dashboard` | Métricas de cobranza |
| GET | `/api/cobranza/cuentas` | Cuentas pendientes |
| POST | `/api/cobranza/{id}/asignar-gestor` | Asignar gestor a préstamo |
| GET | `/api/gestiones` | Listar gestiones |
| POST | `/api/gestiones` | Registrar gestión |
| POST | `/api/gestiones/{id}/acuerdo` | Registrar acuerdo de pago |

## 7. Entidades Involucradas

- `Prestamo`
- `GestionCobranza`
- `GestorCobranza`
- `Cliente`
- `Pago`
- `RutaVisita`

## 8. UI/UX

- **Web**: dashboard con tarjetas, grid de cuentas, formulario de gestión lateral.
- **MAUI**: vista resumida por gestor, botón rápido "Registrar gestión".

## 9. Consideraciones MAUI

- Registro de gestiones offline se encola y sincroniza.
- Las cuentas asignadas deben estar en SQLite local.
- El dashboard puede calcularse localmente con datos sincronizados.

## 10. Criterios de Aceptación

- [x] Se listan gestiones de cobranza con cliente, gestor y estado.
- [x] Se crean nuevas gestiones de cobranza vinculadas a un préstamo.
- [x] Se asignan/reasignan gestores a una gestión.
- [x] Se registran registros de gestión con tipo, resultado y notas.
- [x] Se visualizan los registros históricos de una gestión.
- [x] Funciona en web y MAUI.

## 11. Próximos Pasos / Mejoras

- Automatizar asignación masiva por algoritmo (zona, saldo, etc.).
- Recordatorios de compromisos vencidos.
- Integración con WhatsApp/SMS para gestiones.
