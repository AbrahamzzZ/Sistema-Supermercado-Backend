# Sistema de Ventas - Backend

API REST para las operaciones del Sistema de Ventas, desarrollada con ASP.NET Core .NET 8 y SQL Server.

## Documentación

- [Manual técnico](./Docs/Manual%20Tecnico.docx): arquitectura, configuración y operación.
- [Especificación de requerimientos](./Docs/Especificacion%20Requerimientos.docx).
- [Colección Postman](./Sistema%20Ventas.postman_collection.json): ejemplos para probar los endpoints.

## Requisitos

- .NET 8 SDK y SQL Server.
- Salida a internet hacia [countries.dev](https://countries.dev), la API pública de la que se obtiene el listado de países para el país de origen de los productos.
- Una clave de la API de OpenAI, opcional, para las funciones de análisis con IA.

## Inicio rápido local

Desde la raíz del repositorio:

1. Crear la base de datos ejecutando [`Db/DB_Sistema_Supermercado.sql`](./Db/DB_Sistema_Supermercado.sql) y configurar `ConnectionStrings:CadenaSQL` en `APIRestSistemaVentas/appsettings.Development.json`. 

2. Este proyecto ya tiene configurado `UserSecretsId` en el archivo `.csproj`, así que normalmente no es necesario inicializar User Secrets. Si trabajas con una copia donde no esté configurado, inicialízalo una sola vez:

   ```powershell
   dotnet user-secrets init --project .\APIRestSistemaVentas\APIRestSistemaVentas.csproj
   ```

3. Guardar una clave JWT propia de al menos 32 caracteres:

   ```powershell
   dotnet user-secrets set "Jwt:Key" "<clave-aleatoria-de-al-menos-32-caracteres>" --project .\APIRestSistemaVentas\APIRestSistemaVentas.csproj
   ```

4. Restaurar e iniciar la API:

   ```powershell
   dotnet run --project .\APIRestSistemaVentas\APIRestSistemaVentas.csproj --launch-profile http
   ```

Swagger: <http://localhost:5299/swagger>.

Para habilitar el asistente de IA, guarda tu clave de OpenAI en User Secrets (sin ella todo funciona menos el asistente):

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<tu-api-key>" --project .\APIRestSistemaVentas\APIRestSistemaVentas.csproj
```

El modelo predeterminado es `gpt-6-luna` y puede cambiarse con `OpenAI:Model`. En Docker, la clave se define con `OPENAI_API_KEY` en el archivo `.env`.

## Listado de países

`GET /api/paises` devuelve los países (nombre en español, código ISO y URL de la bandera) para el campo «País de origen» de los productos. Los datos vienen de la API pública [countries.dev](https://countries.dev), se guardan en memoria 24 horas y, si esa API no responde, el endpoint devuelve `503` sin afectar al resto de la API.

La configuración está en la sección `PaisesApi` de `appsettings.json` y no necesita clave:

| Clave | Valor por defecto | Variable en Docker (`.env`) |
|---|---|---|
| `PaisesApi:BaseUrl` | `https://countries.dev/` | `COUNTRIES_API_BASE_URL` |
| `PaisesApi:TimeoutSeconds` | `30` | — |
| `PaisesApi:CacheHoras` | `24` | — |

La URL base de OpenAI también es configurable (`OpenAI:BaseUrl`, o `OPENAI_BASE_URL` en Docker). Si alguna de las dos URL falta o no es válida, la API no arranca.

## Docker

Completar `.env` a partir de `.env.example` y ejecutar desde la raíz:

```powershell
docker compose up -d --build
```

Swagger: <http://localhost:8081/swagger>. La cadena de conexión debe apuntar a una instancia SQL Server accesible desde los contenedores. `OPENAI_BASE_URL` y `COUNTRIES_API_BASE_URL` son opcionales: si no se definen, se usan las URL públicas.
