# ApiRequestZuir

Aplicación **Blazor Web App** (modo Interactive Server) que consume una **API REST en ASP.NET Core**
para listar, crear y eliminar "Tipos de Movimiento". Todo el stack está dockerizado con
`docker-compose`.

```
Codigo   -> int
Descripcion -> string
VActiva  -> bool
```

## Índice

- [Arquitectura](#arquitectura)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Backend — ApiRequestZuir.Api](#backend--apirequestzuirapi)
- [Frontend — ApiRequestZuir (Blazor)](#frontend--apirequestzuir-blazor)
- [Configuración](#configuración)
- [Docker](#docker)
- [Cómo correrlo en local](#cómo-correrlo-en-local)
- [Endpoints de la API](#endpoints-de-la-api)
- [Despliegue en Render.com](#despliegue-en-rendercom)
- [Cloudflare Pages — limitación importante](#cloudflare-pages--limitación-importante)
- [Limitaciones conocidas](#limitaciones-conocidas)

---

## Arquitectura

Son **dos proyectos .NET independientes** en la misma solución, que se comunican por HTTP:

```mermaid
flowchart LR
    subgraph Browser["Navegador"]
        UI[Blazor UI<br/>SignalR / circuito interactivo]
    end

    subgraph AppContainer["Contenedor: app (ApiRequestZuir)"]
        Server[Blazor Server<br/>Kestrel :8080]
        HttpClientTyped[HttpClient tipado<br/>ITipoMovimientoService]
    end

    subgraph ApiContainer["Contenedor: api (ApiRequestZuir.Api)"]
        Controller[TipoMovimientoController]
        Repo[InMemoryTipoMovimientoRepository]
    end

    UI <-- WebSocket / SignalR --> Server
    Server --> HttpClientTyped
    HttpClientTyped -- "GET/POST/DELETE\nhttp://api:8080/api/tipomovimiento" --> Controller
    Controller --> Repo
```

Punto clave: como el render mode es **Interactive Server**, quien llama a la API por HTTP es el
**servidor** (dentro del contenedor `app`), no el navegador. Por eso no hace falta configurar CORS
en la API — la petición nunca sale del navegador, sale del proceso ASP.NET Core del lado servidor.

## Estructura del repositorio

```
ApiRequestZuir.sln
Dockerfile                     # build de ApiRequestZuir (Blazor)
Dockerfile.Api                 # build de ApiRequestZuir.Api
docker-compose.yml              # orquesta ambos contenedores + red compartida

ApiRequestZuir/                 # Blazor Web App (frontend)
├── Program.cs
├── appsettings.json
├── appsettings.Development.json  (ignorado por git)
├── Models/TipoMovimiento.cs
├── Services/
│   ├── ApiSettings.cs
│   ├── ITipoMovimientoService.cs
│   └── TipoMovimientoService.cs
└── Components/
    ├── App.razor
    ├── Routes.razor
    ├── Layout/NavMenu.razor
    └── Pages/
        ├── Home.razor
        ├── TiposMovimiento.razor        (grilla, ruta /tipos-movimiento)
        └── NuevoTipoMovimiento.razor    (alta, ruta /tipos-movimiento/nuevo)

ApiRequestZuir.Api/              # ASP.NET Core Web API (backend)
├── Program.cs
├── Controllers/TipoMovimientoController.cs
├── Models/TipoMovimiento.cs
└── Repositories/
    ├── ITipoMovimientoRepository.cs
    └── InMemoryTipoMovimientoRepository.cs
```

## Backend — ApiRequestZuir.Api

ASP.NET Core Web API con controladores (net8.0).

- **Modelo** (`Models/TipoMovimiento.cs`): `Codigo` (`int`, `[Range(1, int.MaxValue)]`),
  `Descripcion` (`string`, `[Required]`, `[MaxLength(200)]`), `VActiva` (`bool`).
- **Repositorio** (`Repositories/InMemoryTipoMovimientoRepository.cs`): almacenamiento **en
  memoria** (una `List<TipoMovimiento>` protegida con `lock` para concurrencia), registrado como
  **singleton**. No hay base de datos — los datos viven mientras el proceso esté arriba y se
  reinician con cada `docker compose up` / redeploy. Se sembró con los 3 registros del ejemplo
  original más 3 adicionales (`Compra`, `Venta`, `Devolucion`).
- **Controlador** (`Controllers/TipoMovimientoController.cs`), ruta base `api/tipomovimiento`:
  - `GET` → lista completa.
  - `POST` → crea uno nuevo; `409 Conflict` si el código ya existe; `400` si falla la validación.
  - `DELETE /{codigo}` → elimina; `404` si no existe.
- **Serialización JSON**: en `Program.cs` se configura
  `options.JsonSerializerOptions.PropertyNamingPolicy = null` para que el JSON de salida use
  exactamente `Codigo` / `Descripcion` / `VActiva` (PascalCase), en vez del camelCase que aplica
  ASP.NET Core por defecto.
- **Swagger**: habilitado solo en `Development` (`/swagger`).

## Frontend — ApiRequestZuir (Blazor)

Blazor Web App con **render mode global `InteractiveServer`** (definido en
`Components/App.razor`, línea `<Routes @rendermode="InteractiveServer" />`). Esto significa que
toda la interactividad (clicks, formularios, refresco de la grilla) corre sobre un circuito
SignalR mantenido por el servidor — el navegador no ejecuta lógica de negocio ni llama a la API
directamente.

- **`Services/ApiSettings.cs`**: clase de opciones (`BaseUrl`, `TipoMovimientoEndpoint`) mapeada
  desde la sección `ApiSettings` de configuración.
- **`Services/TipoMovimientoService.cs`**: `HttpClient` tipado (registrado con
  `AddHttpClient<ITipoMovimientoService, TipoMovimientoService>` en `Program.cs`), con métodos:
  - `GetTiposMovimientoAsync()` → `GET`.
  - `CrearTipoMovimientoAsync(tipo)` → `POST`, devuelve `(bool Success, string? Error)`.
  - `EliminarTipoMovimientoAsync(codigo)` → `DELETE`, devuelve `(bool Success, string? Error)`.
- **`Components/Pages/TiposMovimiento.razor`** (`/tipos-movimiento`): grilla con estado de carga,
  manejo de error con botón "Reintentar", botón **"+ Nuevo Tipo de Movimiento"** y botón
  **"Eliminar"** por fila (con confirmación vía `IJSRuntime.InvokeAsync<bool>("confirm", ...)`).
- **`Components/Pages/NuevoTipoMovimiento.razor`** (`/tipos-movimiento/nuevo`): `EditForm` +
  `DataAnnotationsValidator` para el alta.
- **`Components/Layout/NavMenu.razor`**: solo tiene "Home" y "Tipos de Movimiento" (se quitaron
  las páginas de plantilla `Counter` y `Weather`, que fueron eliminadas del proyecto).

## Configuración

La URL de la API **no está hardcodeada**: se resuelve por el sistema de configuración estándar de
ASP.NET Core (`appsettings.json` → `appsettings.{Environment}.json` → variables de entorno), en
ese orden de prioridad creciente.

| Archivo / origen | `ApiSettings:BaseUrl` | Uso |
|---|---|---|
| `appsettings.json` | `http://api:8080/` | Valor por defecto / Docker |
| `appsettings.Development.json` (no versionado) | `https://localhost:7009/` | `dotnet run` en local |
| `docker-compose.yml` (env var `ApiSettings__BaseUrl`) | `http://api:8080/` | Overridea todo lo anterior dentro de los contenedores |

Para apuntar a otra API (por ejemplo, una ya desplegada) **no hace falta tocar código ni
recompilar** — alcanza con cambiar la variable de entorno `ApiSettings__BaseUrl` (y
`ApiSettings__TipoMovimientoEndpoint` si la ruta cambia) donde se ejecute el contenedor `app`.

## Docker

- **`Dockerfile`** (frontend) y **`Dockerfile.Api`** (backend): multi-stage build idéntico en
  ambos —
  1. Stage `build` con `mcr.microsoft.com/dotnet/sdk:8.0`: restaura y publica (`dotnet publish -c
     Release`).
  2. Stage `final` con `mcr.microsoft.com/dotnet/aspnet:8.0` (runtime liviano, sin SDK): copia el
     output publicado, expone el puerto `8080` (`ASPNETCORE_HTTP_PORTS=8080`) y define el
     `ENTRYPOINT`.
- **`docker-compose.yml`**: dos servicios (`app`, `api`) en una red bridge propia (`zuir-net`),
  para que se resuelvan por nombre (`http://api:8080/`). `app` depende de `api`
  (`depends_on`) y publica el puerto `8080` del contenedor en el `8080` del host; `api` publica su
  `8080` interno en el `8081` del host (para poder probarla directo con curl/Postman).
- **`.dockerignore`**: excluye `bin/`, `obj/`, `.vs/`, archivos `.user`, git y los propios
  Dockerfiles/compose del contexto de build.

## Cómo correrlo en local

### Opción A — Docker Compose (recomendado para validar el paquete completo)

```bash
docker compose up --build
```

- App: http://localhost:8080/tipos-movimiento
- API: http://localhost:8081/api/tipomovimiento

### Opción B — `dotnet run` (más rápido para iterar)

Dos terminales, desde la raíz del repo:

```powershell
cd ApiRequestZuir.Api; dotnet run     # https://localhost:7009
cd ApiRequestZuir; dotnet run         # https://localhost:7136
```

## Endpoints de la API

Base: `/api/tipomovimiento`

| Método | Ruta | Body | Respuesta éxito | Errores |
|---|---|---|---|---|
| `GET` | `/api/tipomovimiento` | — | `200 OK` + `TipoMovimiento[]` | — |
| `POST` | `/api/tipomovimiento` | `TipoMovimiento` (JSON) | `201 Created` + objeto creado | `400` (validación), `409` (código duplicado) |
| `DELETE` | `/api/tipomovimiento/{codigo}` | — | `204 No Content` | `404` (no existe) |

## Despliegue en Render.com

Render soporta desplegar directamente desde un `Dockerfile`, y permite tener **varios Web
Services apuntando al mismo repo con distinto Dockerfile**. Pasos:

1. Subir el repo a GitHub/GitLab (Render se conecta a un repo Git, no admite subir el código
   suelto para servicios que se redeployan automáticamente).
2. **Servicio de la API** — New → Web Service:
   - Environment: `Docker`.
   - Dockerfile Path: `Dockerfile.Api`.
   - Docker Build Context: `.` (raíz del repo).
   - Sin variables de entorno adicionales necesarias (usa `appsettings.json` tal cual).
   - Anotar la URL pública que asigna Render, ej. `https://apirequestzuir-api.onrender.com`.
3. **Servicio del frontend** — New → Web Service:
   - Environment: `Docker`.
   - Dockerfile Path: `Dockerfile`.
   - Docker Build Context: `.`.
   - Variables de entorno:
     - `ApiSettings__BaseUrl` = `https://apirequestzuir-api.onrender.com/` (la URL del paso
       anterior, **con** `/` final).
     - `ApiSettings__TipoMovimientoEndpoint` = `api/tipomovimiento`.
4. Render detecta el puerto expuesto (`EXPOSE 8080` / `ASPNETCORE_HTTP_PORTS=8080`) y enruta el
   tráfico HTTPS público hacia ese puerto interno; no hace falta tocar `UseHttpsRedirection` ni
   configurar certificados — Render termina el TLS en su borde.
5. Como la API guarda todo **en memoria**, cada vez que Render reinicie/duerma el servicio (el
   plan free "duerme" tras inactividad) los datos vuelven a los 6 registros semilla. Si esto
   importa para el caso de uso real, hay que reemplazar `InMemoryTipoMovimientoRepository` por
   persistencia real (Postgres, que Render también ofrece administrado).


## Limitaciones conocidas

- Sin persistencia real: los datos de la API viven en memoria y se pierden al reiniciar el
  proceso.
- Sin autenticación/autorización en ningún extremo.
- Sin tests automatizados.
- `appsettings.Development.json` está en `.gitignore`; cada quien debe crearlo localmente
  apuntando al puerto donde corra su API en desarrollo.
