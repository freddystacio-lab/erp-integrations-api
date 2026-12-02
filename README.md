# 🔌 ERP Integrations API

> **En una frase:** API REST que recibe órdenes de venta desde un ERP, las transforma a un
> modelo propio y las persiste en SQL Server, con reintentos, idempotencia y bitácora de fallos.

![Estado](https://img.shields.io/badge/estado-Funcional-brightgreen)
![Licencia](https://img.shields.io/badge/licencia-MIT-blue)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2019-CC2927?logo=microsoftsqlserver&logoColor=white)
![Tests](https://img.shields.io/badge/tests-49%20en%20verde-4C1)

## 📖 Descripción

Integrar un ERP con otro sistema casi nunca es copiar campos: es traducir el idioma del
ERP al modelo propio, decidir qué pasa cuando el ERP se cae y garantizar que una orden
reenviada no se procese dos veces.

Esta API hace exactamente eso. Recibe el payload de una orden con el formato del ERP
(`orderNo`, `custCode`, `items[]`), consulta al ERP los datos maestros de cliente y
producto, convierte todo al modelo propio, guarda la orden con sus líneas y devuelve el
acuse de recibo al ERP. Si el ERP no responde, la API reintenta con backoff exponencial,
registra el fallo con su payload y responde `502` en vez de perder la información.

**Hoy incluye:** endpoints REST de clientes y productos con paginación y validación,
recepción idempotente de órdenes, mapeo explícito del payload ajeno, reintentos con
backoff exponencial, bitácora de fallos, stored procedures de T-SQL para reportes,
49 tests automatizados y Docker Compose para levantar todo con un comando.

## 📊 Estado del proyecto

| Módulo | Estado |
|---|---|
| Endpoints de clientes y productos | ✅ Completo |
| Recepción y transformación de órdenes | ✅ Completo |
| Idempotencia por `externalRef` | ✅ Completo |
| Reintentos con backoff exponencial | ✅ Completo |
| Bitácora de fallos (`IntegrationFailures`) | ✅ Completo |
| Stored procedures de reporte (T-SQL) | ✅ Completo (scripts no ejecutados en CI: requieren SQL Server) |
| Endpoint de reintento manual de fallos | 🚧 No implementado (queda como siguiente paso) |

## 🛠️ Tecnologías

| Capa | Tecnología |
|---|---|
| Lenguaje | C# 12 |
| Framework | ASP.NET Core 8 Web API |
| Base de datos | SQL Server 2019+ (EF Core 8) |
| Persistencia en tests | SQLite en memoria (no hay SQL Server ni Docker en el entorno de CI) |
| Documentación | Swagger / OpenAPI (Swashbuckle) |
| Tests | xUnit + FluentAssertions + WebApplicationFactory |
| Contenedores | Docker + docker-compose |
| SQL | T-SQL: stored procedures, CTE, índices no clustered, vista |

## 🚀 Demo

No hay demo pública. Para probarla en local:

```bash
dotnet run --project src/ErpIntegrations.Api
# http://localhost:5080/swagger
```

![Swagger de la API](docs/screenshots/swagger.png)

Detalle del endpoint que recibe las órdenes del ERP, con el payload de entrada y
todos los códigos de respuesta documentados:

![Endpoint de sincronización de órdenes](docs/screenshots/swagger-sync-orders.png)

En modo local sin Docker la API arranca con SQLite (crea el esquema sola). Con Docker
levanta SQL Server 2022 y aplica `db/schema.sql` y `db/seed.sql` automáticamente.

## 📥 Ejecutar localmente

### Requisitos

- .NET SDK 8
- SQL Server 2019+ **o** Docker (para el modo completo con stored procedures)

### Opción A — con Docker (SQL Server real)

```bash
# 1. Clonar
git clone https://github.com/freddystacio-lab/erp-integrations-api.git
cd erp-integrations-api

# 2. Levantar SQL Server + API (el esquema y los datos de ejemplo se aplican solos)
docker compose up --build

# 3. Abrir
# http://localhost:8080/swagger
```

La primera vez, el contenedor de SQL Server ejecuta `db/schema.sql`, los tres stored
procedures de `db/procedures/` y `db/seed.sql`.

### Opción B — sin Docker (modo demo con SQLite)

```bash
git clone https://github.com/freddystacio-lab/erp-integrations-api.git
cd erp-integrations-api

dotnet restore
dotnet run --project src/ErpIntegrations.Api
# http://localhost:5080/swagger
```

`appsettings.Development.json` deja el proveedor en `Sqlite` y la API crea el esquema al
arrancar. Es un modo de desarrollo: **en producción el proveedor es siempre SQL Server**.

### Configuración

Copia la plantilla y completa los valores:

```bash
cp appsettings.Example.json src/ErpIntegrations.Api/appsettings.json
```

| Clave | Para qué sirve |
|---|---|
| `ConnectionStrings:Default` | Cadena de conexión a SQL Server |
| `Database:Provider` | `SqlServer` (por defecto) o `Sqlite` (solo demo local) |
| `Erp:BaseUrl` | URL base del ERP |
| `Erp:ApiKey` | Clave que viaja en la cabecera `X-Api-Key` |
| `Erp:MaxAttempts` | Intentos totales ante fallo transitorio (por defecto `3`) |
| `Erp:InitialDelayMilliseconds` | Espera inicial del backoff (por defecto `200` ms) |

En Docker las mismas claves se pasan como variables de entorno
(`ConnectionStrings__Default`, `Erp__BaseUrl`, `Erp__ApiKey`).

### Aplicar los scripts de base de datos a mano

```bash
# Con sqlcmd (SQL Server Tools)
sqlcmd -S localhost -U sa -P '<PASSWORD>' -i db/schema.sql
sqlcmd -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_GetOrdersByDateRange.sql
sqlcmd -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_GetCustomerSummary.sql
sqlcmd -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_InsertOrderWithLines.sql
sqlcmd -S localhost -U sa -P '<PASSWORD>' -i db/seed.sql
```

## 📡 Endpoints

| Método | Ruta | Descripción | Respuestas |
|---|---|---|---|
| `GET` | `/api/customers?page=&size=` | Lista paginada de clientes | `200` |
| `GET` | `/api/customers/{id}` | Detalle de un cliente | `200`, `404` |
| `POST` | `/api/customers` | Alta de cliente | `201`, `400`, `409` |
| `GET` | `/api/products?page=&size=` | Lista paginada de productos | `200` |
| `POST` | `/api/products` | Alta de producto | `201`, `400`, `409` |
| `POST` | `/api/sync/orders` | Recibe y transforma una orden del ERP | `201`, `200`, `422`, `502` |
| `GET` | `/api/sync/orders/{externalRef}` | Estado de una orden sincronizada | `200`, `404` |
| `GET` | `/health` | Sonda de salud del servicio | `200` |

Los errores se responden siempre con `ProblemDetails` (RFC 9457) más una extensión
`errorCode` con un valor estable (`not_found`, `conflict`, `unprocessable_entity`,
`upstream_unavailable`).

### Ejemplo: recepción de una orden

```bash
curl -X POST http://localhost:5080/api/sync/orders \
  -H 'Content-Type: application/json' \
  -d '{
        "orderNo": "ERP-1001",
        "custCode": "CLI-001",
        "orderDate": "2026-11-20T10:00:00Z",
        "curr": "CLP",
        "items": [{ "sku": "SKU-100", "qty": 3, "price": 1990, "discPct": 10 }]
      }'
```

```json
{
  "id": 1,
  "externalRef": "ERP-1001",
  "customerCode": "CLI-001",
  "customerName": "Comercial Los Andes Ltda.",
  "status": "Confirmed",
  "total": 5373.00,
  "currency": "CLP",
  "createdAt": "2026-11-20T10:00:00Z",
  "acknowledged": true,
  "alreadyProcessed": false,
  "lines": [
    {
      "sku": "SKU-100",
      "productName": "Servicio mensual de soporte",
      "quantity": 3,
      "unitPrice": 1990.00,
      "discountPercent": 10.00,
      "lineTotal": 5373.00
    }
  ]
}
```

Si se envía **el mismo `orderNo`** otra vez, la respuesta es `200` con
`"alreadyProcessed": true` y **no** se crea una orden duplicada.

## 🧩 La capa de integración

El diferencial del proyecto no es el CRUD: es lo que pasa cuando el sistema externo falla.

| Situación | Qué hace la API | Respuesta |
|---|---|---|
| ERP devuelve `5xx` o timeout | Reintenta hasta 3 veces con backoff (200 ms, 400 ms, 800 ms) | `502` si se agotan los intentos |
| ERP devuelve `404` | No reintenta (un 404 no mejora) | `422` con el detalle |
| ERP devuelve `4xx` distinto de `404` | No reintenta | `502` |
| Payload con datos inválidos | Mapeo explícito y fallido | `422` + fallo en bitácora |
| Cliente o SKU desconocido | Se registra el fallo con el payload | `422` |
| Misma `externalRef` | Devuelve la orden existente | `200`, sin duplicar |
| Falla el acuse de recibo | La orden **queda persistida** y el fallo se registra | `201` con `acknowledged: false` |

Cada fallo queda en `IntegrationFailures` con origen, referencia, causa, payload (truncado)
y timestamp: eso permite reintentar manualmente y auditar qué llegó desde el ERP.

## 🗄️ Base de datos

- `db/schema.sql`: tablas, índices (incluido un **no clustered** para el reporte por fecha)
  y la vista `vw_OrderSummary`.
- `db/procedures/usp_GetOrdersByDateRange.sql`: reporte por rango de fechas con **CTE**,
  `NOCOUNT ON` y recálculo del total desde las líneas.
- `db/procedures/usp_GetCustomerSummary.sql`: agregados por cliente (`SUM`, `COUNT`,
  `GROUP BY`), agrupando por moneda y excluyendo órdenes canceladas.
- `db/procedures/usp_InsertOrderWithLines.sql`: alta de orden con líneas en una sola
  **transacción** (`BEGIN TRANSACTION` / `ROLLBACK` / `THROW`) e idempotencia por
  `ExternalRef`.
- `db/seed.sql`: datos de ejemplo **sintéticos**, sin datos reales de clientes.

> ⚠️ **Los scripts de `db/` no se ejecutan en los tests.** El entorno de pruebas no tiene
> SQL Server ni Docker, así que los tests corren sobre SQLite en memoria con el esquema
> generado desde el modelo de EF Core (`EnsureCreated`). Los stored procedures se validan
> por revisión y se aplican a mano (o con `docker compose`) en un entorno con SQL Server.

## 📁 Estructura

```
erp-integrations-api/
├── src/
│   ├── ErpIntegrations.Api/               # Program.cs, controladores, middleware
│   ├── ErpIntegrations.Application/       # servicios, DTOs, interfaces (puertos)
│   ├── ErpIntegrations.Domain/            # entidades, reglas de negocio, excepciones
│   └── ErpIntegrations.Infrastructure/    # EF, repositorios, cliente HTTP del ERP
├── tests/
│   ├── ErpIntegrations.UnitTests/         # 31 tests: dominio, mapeo, servicios, reintentos
│   └── ErpIntegrations.IntegrationTests/  # 18 tests: endpoints HTTP contra la API real
├── db/
│   ├── schema.sql                         # tablas, índices, vistas
│   ├── procedures/                        # stored procedures (uno por archivo)
│   └── seed.sql                           # datos de ejemplo sin datos reales
├── docs/
│   ├── ARCHITECTURE.md                    # diagrama de capas y flujo de sincronización
│   └── screenshots/                       # captura del Swagger funcionando
├── .editorconfig
├── .gitignore
├── appsettings.Example.json               # plantilla, SIN valores reales
├── Dockerfile
├── docker-compose.yml                     # SQL Server + API en un comando
├── ErpIntegrations.sln
└── README.md
```

Las dependencias entre capas van en un solo sentido: `Domain` no referencia nada,
`Application` referencia solo `Domain`, `Infrastructure` referencia `Domain` y
`Application`, y `Api` es el único que conoce a todas.

## 💡 Qué demuestra este proyecto

- **Integración real con un sistema externo**: cliente HTTP tipado, clasificación de
  errores (404 / 4xx / 5xx / timeout) y reintentos con backoff exponencial.
- **Transformación de datos**: mapeo explícito y auditable del payload ajeno al modelo
  propio, con las reglas de negocio (descuento por línea, redondeo, moneda ISO 4217,
  fecha ISO 8601) en un solo lugar.
- **Idempotencia**: por clave de negocio en la aplicación y por índice único en la base.
- **SQL Server de verdad**: stored procedures con CTE, agregados, transacción explícita,
  índices no clustered y vista de reporte.
- **API REST con contrato claro**: validación de entrada, paginación acotada,
  `ProblemDetails` en todos los errores y documentación OpenAPI.
- **Tests que prueban comportamiento**: 49 tests, sin librería de mocking (fakes escritos
  a mano) y con la API real levantada en los tests de integración.
- **Arquitectura en capas**: el dominio no depende del framework y se puede testear solo.

## 📚 Lo que aprendí

- **Desafío:** decidir qué hacer cuando el ERP responde bien pero el payload está incompleto.
- **Solución:** separar "el ERP no está disponible" (502, se reintenta) de "el ERP mandó
  datos que no puedo convertir" (422, no tiene sentido reintentar). El error de red y el
  error de datos son fallos distintos y se reportan distinto.
- **Lección:** la idempotencia no puede depender solo de una consulta previa en la
  aplicación. El índice único sobre `ExternalRef` es lo que garantiza que dos entregas
  simultáneas del ERP no dejen una orden duplicada.

## ✅ Verificación

```bash
dotnet build                          # compila sin errores ni avisos
dotnet test                           # 49 tests en verde
dotnet format --verify-no-changes     # formato limpio
```

| Métrica | Valor |
|---|---|
| Tests | 49 (31 unitarios + 18 de integración), 100 % en verde |
| Errores de compilación | 0 |
| Avisos de compilación | 0 |
| Cobertura de líneas del código de aplicación | 60,7 % (coverlet, sin contar los ensamblados de test) |

```bash
# Medir la cobertura
dotnet test --collect:"XPlat Code Coverage" --results-directory .coverage
```

## 🤖 Herramientas de IA utilizadas

- **OpenCode con un agente de IA:** implementación del código, los tests y la documentación
  a partir del contrato funcional que definí.
- **Mi rol:** definición del contrato funcional y de las decisiones de arquitectura
  (capas, idempotencia, clasificación de errores, esquema y stored procedures),
  revisión de cada archivo y validación con build, tests y formato antes de publicar.

## 📄 Licencia

MIT — ver [`LICENSE`](LICENSE).
