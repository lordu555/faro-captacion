FROM mcr.microsoft.com/dotnet/sdk:10.0 AS construir
WORKDIR /repo
COPY dotnet-tools.json ./
COPY src/Dominio/Dominio.csproj src/Dominio/
COPY src/Aplicacion/Aplicacion.csproj src/Aplicacion/
COPY src/Infraestructura/Infraestructura.csproj src/Infraestructura/
COPY src/Api/Api.csproj src/Api/
RUN dotnet tool restore && dotnet restore src/Api
COPY src/Dominio src/Dominio
COPY src/Aplicacion src/Aplicacion
COPY src/Infraestructura src/Infraestructura
COPY src/Api src/Api

FROM construir AS publicar
RUN dotnet publish src/Api -c Release --no-restore -o /salida
RUN dotnet ef migrations script --idempotent --project src/Infraestructura --startup-project src/Api -o /esquema.sql

# Crea una migración nueva en la carpeta montada: docker compose run --rm --build migracion <Nombre>
FROM construir AS migracion
ENTRYPOINT ["dotnet", "ef", "migrations", "add", "--project", "src/Infraestructura", "--startup-project", "src/Api"]

FROM construir AS compilar-pruebas
COPY sql sql
COPY pruebas pruebas

FROM compilar-pruebas AS pruebas
RUN dotnet build pruebas/Api.Pruebas
ENTRYPOINT ["dotnet", "test", "pruebas/Api.Pruebas", "--no-build"]

FROM compilar-pruebas AS publicar-rendimiento
RUN dotnet publish pruebas/Rendimiento -c Release -o /salida

# Crea la base, aplica las migraciones, carga las campañas y termina.
FROM mcr.microsoft.com/mssql/server:2022-latest AS preparar
COPY --from=publicar /esquema.sql /sql/esquema.sql
COPY sql/*.sql docker/preparar.sh /sql/
ENTRYPOINT ["/bin/bash", "/sql/preparar.sh"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS rendimiento
WORKDIR /app
COPY --from=publicar-rendimiento /salida .
USER $APP_UID
ENTRYPOINT ["dotnet", "Rendimiento.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=publicar /salida .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
