# Arquitectura

Este documento explica cómo está construido el proyecto, por qué cada capa existe y
cómo fluye una orden desde que el ERP la entrega hasta que queda persistida y confirmada.

---

## 1. Capas

```
┌─────────────────────────────────────────────────────────────────┐
│  ErpIntegrations.Api                                            │
│  Controladores · ProblemDetails · Swagger · composition root   │
│  (única capa que conoce HTTP, EF Core y la configuración)       │
└───────────────────────────┬─────────────────────────────────────┘
                            │ depende de
┌───────────────────────────▼─────────────────────────────────────┐
│  ErpIntegrations.Application                                    │
│  Casos de uso · DTOs · puertos (interfaces) · mapeo del ERP    │
│  (no conoce HTTP ni SQL: las reglas viven aquí)                │
└───────────────────────────┬─────────────────────────────────────┘
                            │ depende de
┌───────────────────────────▼─────────────────────────────────────┐
│  ErpIntegrations.Domain                                         │
│  Entidades · reglas de negocio · excepciones                    │
│  (no depende de nada: es la capa más estable)                   │
└───────────────────────────▲─────────────────────────────────────┘
                            │ implementado por
┌───────────────────────────┴─────────────────────────────────────┐
│  ErpIntegrations.Infrastructure                                 │
│  EF Core · repositorios · cliente HTTP del ERP · configuración  │
└─────────────────────────────────────────────────────────────────┘
```

**Regla de dependencias:** las flechas nunca se invierten.

| Capa | Puede referenciar | No puede referenciar |
|---|---|---|
| `Domain` | nada | nada |
| `Application` | `Domain` | `Infrastructure`, `Api` |
| `Infrastructure` | `Domain`, `Application` | `Api` |
| `Api` | todas | — |

**Por qué importa:** el dominio (totales, descuentos, estados) se testea sin base de
datos, sin HTTP y sin mocks. Cambiar de EF Core a Dapper, o de HTTP a SOAP, no toca una
sola regla de negocio.

---

## 2. Flujo de sincronización

```
   ERP                              API                                   Base de datos
    │                                │                                        │
    │  POST /api/sync/orders         │                                        │
    │  {orderNo, custCode, items[]}  │                                        │
    ├───────────────────────────────►│                                        │
    │                                │ 1. ¿Ya existe ExternalRef?             │
    │                                ├──────────────►SELECT SalesOrders       │
    │                                │◄──────────────┘                        │
    │                                │   sí → 200 con la orden existente      │
    │                                │   no ↓                                  │
    │                                │ 2. Cliente del ERP (3 intentos,        │
    │◄──── GET /erp/customers/{code}─┤    backoff 200/400/800 ms)            │
    │──── 500 ──────────────────────►│   ✗ → 502 + fallo en bitácora         │
    │                                │   ✓ ↓                                  │
    │                                │ 3. Upsert de cliente y catálogo        │
    │◄──── GET /erp/products/{sku}───┤   ✗ → 422 + fallo en bitácora         │
    │                                │   ✓ ↓                                  │
    │                                │ 4. Mapeo explícito a SalesOrder        │
    │                                │   ✗ → 422 + fallo en bitácora         │
    │                                │   ✓ ↓                                  │
    │                                │ 5. INSERT cabecera + líneas ──────────►│
    │                                │◄───────────────────────────────────────┤
    │                                │ 6. Acuse de recibo al ERP              │
    │◄──── POST /erp/orders/{ref}/ack─┤   ✗ → el fallo se registra,          │
    │──── 500 ──────────────────────►│      la orden queda persistida        │
    │                                │   ✓ → Status = Confirmed              │
    │◄──── 201 Created ─────────────┤                                        │
```

### Decisiones del flujo

1. **Idempotencia antes que todo.** Se consulta `ExternalRef` antes de hacer nada, y la
   base de datos refuerza la regla con el índice único `UX_SalesOrders_ExternalRef`.
   Dos entregas simultáneas del ERP no pueden dejar dos órdenes.
2. **El ERP es el maestro.** Cliente y producto se consultan al ERP y se proyectan en la
   base local; la API no inventa datos maestros.
3. **El fallo del ERP no deshace el trabajo ya hecho.** Si el acuse de recibo falla, la
   orden queda persistida (`Status = Synced`) y el fallo se registra. El ERP reenvía la
   orden, la idempotencia la reconoce y se devuelve `200` sin duplicar.
4. **Todo fallo queda en bitácora.** `IntegrationFailures` guarda origen, referencia,
   causa, payload truncado y timestamp. Sin eso, un `502` sería un callejón sin salida.

---

## 3. Clasificación de errores

| Origen | Tipo | Respuesta HTTP | ¿Se reintenta? |
|---|---|---|---|
| Validación de entrada | `ValidationProblemDetails` | `400` | no |
| Recurso inexistente | `not_found` | `404` | no |
| Clave duplicada | `conflict` | `409` | no |
| Payload no convertible | `unprocessable_entity` | `422` | no |
| ERP caído o `5xx` | `upstream_unavailable` | `502` | sí (3 veces) |
| Error inesperado | `internal_error` | `500` | no |

El detalle de la excepción solo se expone en `Development`. En producción la respuesta
incluye el `traceId` para poder correlacionar con los logs.

---

## 4. Modelo de datos

```
Customers 1 ──── * SalesOrders 1 ──── * SalesOrderLines * ──── 1 Products
                        │
                        └── ExternalRef (único) = clave de idempotencia

IntegrationFailures  (bitácora, sin relación con el resto)
```

| Tabla | Índices | Motivo |
|---|---|---|
| `Customers` | único por `Code`, único filtrado por `Email` | El código es la clave de negocio; el filtro permite varios clientes sin correo |
| `Products` | único por `Sku` | Evita duplicar catálogo al sincronizar |
| `SalesOrders` | único por `ExternalRef`, no clustered por `CreatedAt` | Idempotencia y soporte al reporte por rango de fechas |
| `SalesOrderLines` | no clustered por `SalesOrderId` y `ProductId` | Reportes por orden y por producto |
| `IntegrationFailures` | no clustered por `OccurredAt` y `ExternalRef` | Reporte de fallos y reintento manual |

Las claves foráneas son **shadow** (`CustomerId`, `SalesOrderId`, `ProductId`): el
dominio no expone identificadores de otras entidades, solo navegaciones. Así no se puede
crear una orden sin cliente desde el código de aplicación.

---

## 5. Capa de datos

- **EF Core 8** con Fluent API: el modelo no tiene atributos de ORM, el mapeo vive en
  `Infrastructure/Persistence/Configurations`.
- **La aplicación no crea el esquema.** La fuente de verdad es `db/schema.sql`, que
  incluye índices, constraints y la vista `vw_OrderSummary`. La aplicación nunca usa
  `EnsureCreated` en SQL Server.
- **Modo demo local:** con `Database:Provider = Sqlite` la API crea el esquema al
  arrancar, para poder probarla sin Docker. Es solo desarrollo.
- **Consultas de reporte:** en T-SQL, con stored procedures (`db/procedures/`). No todo
  tiene que pasar por el ORM: los reportes con agregados y CTEs se resuelven mejor en la
  base de datos.

---

## 6. Pruebas

| Proyecto | Tipo | Qué cubre |
|---|---|---|
| `ErpIntegrations.UnitTests` | unitarios (31) | Reglas del dominio, mapeo del payload, casos de uso, reintentos y clasificación de errores del cliente HTTP |
| `ErpIntegrations.IntegrationTests` | integración (18) | La API real levantada con `WebApplicationFactory`, sobre SQLite en memoria, con el ERP simulado |

Decisiones:

- **Fakes escritos a mano, sin librería de mocking.** Se ve exactamente qué se está
  simulando en cada test, y el proyecto no suma una dependencia.
- **`TimeProvider` inyectado.** Ningún servicio lee el reloj del sistema: los tests
  fijan la hora y el resultado es determinista.
- **SQLite en memoria para los tests.** El entorno no tiene SQL Server ni Docker. Por
  eso los stored procedures **no** se ejecutan en los tests: es una limitación
  explícita del entorno, documentada en el README.
- **El ERP se simula por HTTP real** en los tests del cliente: un `HttpMessageHandler`
  programable devuelve `500`, `404` o `200` según el intento, y así se verifica que el
  reintento ocurre de verdad y no por construcción del mock.

---

## 7. Decisiones que podrían discutirse

| Decisión | Alternativa | Por qué se eligió esta |
|---|---|---|
| Sin migraciones de EF Core, esquema en `db/schema.sql` | `dotnet ef migrations` | El proyecto debe mostrar T-SQL real: stored procedures, índices y vista. Las migraciones quedan como siguiente paso si el esquema evoluciona seguido. |
| Idempotencia por `ExternalRef` (texto del ERP) | Id interno autogenerado | El ERP es quien reenvía; su referencia es la única clave estable entre sistemas. |
| Acuse de recibo "best effort" | Fallar toda la sincronización | Si el acuse falla, la orden ya está guardada. Deshacerla perdería información del ERP; el reenvío resuelve el caso sin duplicar. |
| `OperationResult` en vez de excepciones | Excepciones de dominio | Los errores esperables (no existe, ya existe) no son excepciones: se devuelven como resultado y la API los traduce a HTTP en un único punto. |
| Sin autenticación en esta versión | JWT desde el primer día | El foco del proyecto es la capa de integración. La autenticación se agrega antes de exponerlo a una red real. |
