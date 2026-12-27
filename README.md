# CitasMedicasApp

Aplicación web para gestionar las citas de una clínica: pacientes, médicos, consultorios, citas, consultas y recetas.

Proyecto de Bases de Datos, tema 15: Persistencia y Mapeo Objeto-Relacional con Entity Framework Core.

## Qué problema resuelve

En una clínica pequeña, las citas se suelen llevar en papel o en hojas de cálculo. Eso permite errores como darle a un médico dos citas a la misma hora, atender una cita cancelada o perder el historial de un paciente.

Esta aplicación centraliza esos datos en SQL Server y aplica las reglas en dos niveles: en la aplicación y en la base de datos.

## Funciones

- **Catálogos (CRUD):** pacientes, médicos, especialidades, consultorios y medicamentos.
- **Citas:** agendar, editar y cancelar. Al crear una cita no se acepta una fecha pasada, y un médico no puede tener dos citas a la misma hora.
- **Atender una cita:** registra la consulta (diagnóstico y observaciones), la receta con varios medicamentos y cambia la cita a `Atendida`. Todo ocurre en una **transacción**: si algo falla, no se guarda nada.
- **Auditoría:** un trigger guarda cada cambio de estado de una cita en `AuditoriaCitas`.
- **Reportes con LINQ:** citas por especialidad, los 5 medicamentos más recetados e historial de un paciente.

## Tecnologías

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core 10, con el modelo generado desde la base existente (*database first*)
- SQL Server 2022 en Docker
- T-SQL: claves foráneas, restricciones `CHECK` y `UNIQUE`, índice filtrado y triggers

## Modelo de datos

```
Especialidades 1──* Medicos 1──* Citas *──1 Pacientes
                                   │
                    Consultorios 1─┘
                                   │
                         Citas 1──1 Consultas 1──* Recetas *──1 Medicamentos
```

Reglas en la base de datos:
- `UNIQUE (MedicoId, FechaHora)` en `Citas`: un médico no puede tener dos citas a la misma hora.
- `CHECK` en `Citas.Estado`: solo `Programada`, `Atendida` o `Cancelada`.
- Índice único filtrado en `Pacientes.Dui`: el DUI es opcional, pero si se escribe no se puede repetir.
- `trg_Consultas_ValidarCita`: impide registrar una consulta de una cita cancelada.
- `trg_Citas_Auditoria`: registra los cambios de estado.

## Requisitos

- [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Con solo .NET 11 instalado, la app compila pero **no corre**, porque necesita el runtime de ASP.NET Core 10.
  - En Arch Linux: `sudo pacman -S dotnet-sdk-10.0 aspnet-runtime-10.0 aspnet-targeting-pack-10.0`
- [Docker](https://docs.docker.com/get-docker/)

Para comprobarlo, `dotnet --list-runtimes` debe mostrar `Microsoft.AspNetCore.App 10.x`.

## Instalación

Todos los comandos se ejecutan desde la carpeta del proyecto. Cambia `TU_CLAVE` por una contraseña propia: SQL Server exige al menos 8 caracteres, con mayúscula, minúscula, número y símbolo.

### 1. Clonar el repositorio

```bash
git clone https://github.com/Wxtroll/CitasMedicasApp.git
cd CitasMedicasApp
```

### 2. Levantar SQL Server en Docker

```bash
docker run -d --name citas-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='TU_CLAVE' -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

Espera unos segundos hasta que esté listo. Este comando debe mostrar `SQL Server is now ready for client connections`:

```bash
docker logs citas-sql | grep "ready for client"
```

### 3. Crear la base de datos

Los scripts se ejecutan con `sqlcmd`, que ya viene dentro del contenedor. Hay que correrlos en orden:

```bash
docker exec -i citas-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'TU_CLAVE' -C -I -b < scripts/01_crear_tablas.sql
docker exec -i citas-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'TU_CLAVE' -C -I -b < scripts/02_triggers.sql
```

- `-I` activa `QUOTED_IDENTIFIER`. Es **obligatorio**: sin esa opción falla la creación del índice filtrado de `Pacientes`.
- `-C` acepta el certificado del servidor, que en local no está firmado.
- `-b` detiene el script si ocurre un error.

Cada script debe mostrar solo `Changed database context to 'CitasMedicas'.`

### 4. Guardar la cadena de conexión

La cadena de conexión no está en el repositorio. Se guarda con `user-secrets`, fuera de la carpeta del proyecto:

```bash
dotnet user-secrets set "ConnectionStrings:CitasMedicas" "Server=localhost,1433;Database=CitasMedicas;User Id=sa;Password=TU_CLAVE;TrustServerCertificate=True"
```

### 5. Ejecutar

```bash
dotnet run
```

Abre http://localhost:5139 en el navegador.

La base empieza vacía. Para probar el flujo completo, crea en este orden: especialidad, médico, paciente, consultorio, medicamento, cita, y por último atiende la cita.

## Estructura

```
scripts/      01_crear_tablas.sql y 02_triggers.sql
Models/       entidades generadas con dotnet ef dbcontext scaffold
Data/         CitasMedicasContext (generado) y CitasMedicasContext.Triggers.cs,
              que le indica a EF Core qué tablas tienen triggers
Controllers/  CRUD, atención de citas con transacción y reportes
Views/        vistas Razor
```

## Capturas

<!-- PENDIENTE: agregar las capturas en docs/capturas/ -->

| Inicio | Citas |
|---|---|
| ![Inicio](docs/capturas/inicio.png) | ![Citas](docs/capturas/citas.png) |

| Choque de horario | Receta | Reportes |
|---|---|---|
| ![Choque de horario](docs/capturas/choque-horario.png) | ![Receta](docs/capturas/receta.png) | ![Reportes](docs/capturas/reportes.png) |

Todos los datos de las capturas son inventados.

## Qué hice yo

Hice el proyecto solo:

- **Base de datos:** diseñé el modelo y escribí los scripts SQL (tablas, claves, restricciones, índice filtrado y triggers).
- **Aplicación:** generé las entidades desde la base con `dotnet ef dbcontext scaffold` y sobre eso construí los controladores, las vistas, las validaciones, la atención de citas con transacción y los reportes con LINQ.
- **Cómo aprendí:** usé investigación propia y la IA como orientación para entender cómo funcionan las cosas, por ejemplo las transacciones, los triggers o cómo EF Core se comunica con SQL Server. Con eso decidí cómo aplicarlas en el proyecto.

Lo que más me costó fue preparar las herramientas en Linux. Al instalar el proyecto desde cero encontré dos problemas que ahora están documentados en este README: la app necesita el runtime de .NET 10 aunque esté instalado el 11, y `sqlcmd` necesita `-I` para crear el índice filtrado.

## Limitaciones conocidas

- El choque de horario solo detecta citas a la **misma hora exacta** del mismo médico. No toma en cuenta la duración: una cita de 10:00 a 10:30 no choca con otra a las 10:15.
- No hay inicio de sesión ni roles de usuario.
