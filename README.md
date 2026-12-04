# 🔌 ERP Integrations API

> **En una frase:** API REST que recibe órdenes de venta desde un ERP, las transforma a un
> modelo propio y las persiste en SQL Server, con reintentos, idempotencia y bitácora de fallos.

![Estado](https://img.shields.io/badge/estado-Funcional-brightgreen)
![Licencia](https://img.shields.io/badge/licencia-MIT-blue)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2019-CC2927?logo=microsoftsqlserver&logoColor=white)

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
Tests automatizados y Docker Compose para levantar todo con un comando.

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

### Opción A — demo local con SQL Server 2022 y ERP ficticio

Desde la raíz de esta rama, con Docker Compose y un puerto 8080 libre, usa un
nombre de proyecto nuevo. Conserva ese nombre en la sesión para reutilizar solo
el volumen de esta demo.

```bash
export COMPOSE_PROJECT_NAME="erp-demo-$(date +%s)"
docker compose up --build -d
docker compose ps -a
curl -fsS http://localhost:8080/health
```

El servicio `init` espera a SQL Server, crea o selecciona `ErpIntegrations` y
aplica esquema, tres procedimientos y semilla en una transacción. Sale con código
0 antes de iniciar la API. Una marca en esa misma transacción permite reiniciar.
Swagger está en http://localhost:8080/swagger. Solo la API publica un puerto, en
loopback. El simulador HTTP vive en la red de Compose y atiende al cliente
`CLI-DEMO`, el producto `SKU-DEMO` y los acuses.

```bash
enviar() { curl -sS -w '\nHTTP %{http_code}\n' -H 'Content-Type: application/json'   --data-binary @- http://localhost:8080/api/sync/orders; }
enviar < demo/order.json
enviar < demo/order.json
sed 's/DEMO-2001/ACK-2001/' demo/order.json | enviar
sed 's/DEMO-2001/ACK-2001/' demo/order.json | enviar
curl -sS http://localhost:8080/api/sync/orders/ACK-2001
```

| Envío | HTTP esperado | Qué observar |
|---|---|---|
| Primer `DEMO-2001` | 201 | `Confirmed`, total 5373 CLP |
| Segundo `DEMO-2001` | 200 | Mismo ID, `alreadyProcessed: true` |
| Primer `ACK-2001` | 201 | El simulador rechaza el primer acuse de cada referencia nueva con prefijo `ACK-`. Queda `Synced` con `acknowledged: false`. |
| Segundo `ACK-2001` | 200 | Mismo ID, nuevo acuse y estado `Confirmed` persistido |

Con Python 3, `python3 demo/check_http.py` comprueba el reenvío paralelo y la
recuperación de acuse por HTTP con referencias nuevas en cada ejecución.

Para la entrevista, sigue una referencia desde el POST hasta su línea en SQL.
La transacción guarda el pedido y sus líneas antes de llamar al ERP. La clave
única protege ante entregas simultáneas. El receptor del acuse debe aceptar
repeticiones de la misma referencia e ID local si se pierde la respuesta HTTP.
La bitácora guarda los fallos con un contexto independiente.

Para probar el alta transaccional, el índice único y los dos reportes sobre
datos ficticios, ejecuta el siguiente script. Revierte su pedido al terminar.

```bash
docker compose exec -T sqlserver sh -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -d ErpIntegrations' < demo/check.sql
docker compose down
```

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
# Con sqlcmd y la base ErpIntegrations creada previamente
sqlcmd -d ErpIntegrations -S localhost -U sa -P '<PASSWORD>' -i db/schema.sql
sqlcmd -d ErpIntegrations -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_GetOrdersByDateRange.sql
sqlcmd -d ErpIntegrations -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_GetCustomerSummary.sql
sqlcmd -d ErpIntegrations -S localhost -U sa -P '<PASSWORD>' -i db/procedures/usp_InsertOrderWithLines.sql
sqlcmd -d ErpIntegrations -S localhost -U sa -P '<PASSWORD>' -i db/seed.sql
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
│   ├── ErpIntegrations.UnitTests/         # dominio, mapeo, servicios, reintentos
│   └── ErpIntegrations.IntegrationTests/  # endpoints HTTP contra la API real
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
- **Tests que prueban comportamiento**: sin librería de mocking (fakes escritos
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
dotnet test ErpIntegrations.sln
```

Los tests de integración usan SQLite en memoria. La comprobación SQL y el
recorrido HTTP de la opción A usan el motor SQL Server del proyecto Compose.

## 🤖 Herramientas de IA utilizadas

- **OpenCode con un agente de IA:** implementación del código, los tests y la documentación
  a partir del contrato funcional que definí.
- **Mi rol:** definición del contrato funcional y de las decisiones de arquitectura
  (capas, idempotencia, clasificación de errores, esquema y stored procedures),
  revisión de cada archivo y validación con build, tests y formato antes de publicar.

## 📄 Licencia

MIT — ver [`LICENSE`](LICENSE).
