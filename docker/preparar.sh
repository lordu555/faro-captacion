#!/bin/bash
# Crea la base BASE, aplica las migraciones y carga las campañas.
# Con el argumento «lecturas» solo compara las lecturas lógicas de la base de volumen.
set -e
export SQLCMDPASSWORD="$SA_PASSWORD"
sql() { /opt/mssql-tools18/bin/sqlcmd -S sql -U sa -C -b -I -f 65001 "$@"; }

if [ "$1" = lecturas ]; then
  sql -d "$BASE" -i /sql/lecturas.sql
  exit
fi

sql -Q "IF DB_ID('$BASE') IS NULL CREATE DATABASE [$BASE]"

# Tras un reinicio, SQL Server acepta conexiones antes de terminar de abrir una base existente.
for intento in $(seq 60); do
  sql -d "$BASE" -Q "SELECT 1" > /dev/null 2>&1 && break
  [ "$intento" = 60 ] && { echo "La base $BASE no está disponible."; exit 1; }
  sleep 1
done

sql -d "$BASE" -i /sql/esquema.sql
sql -d "$BASE" -i /sql/campanas.sql
case "$BASE" in
  *_Volumen) echo "Cargando el volumen; la primera vez tarda."; sql -d "$BASE" -i /sql/volumen.sql ;;
esac
echo "Base $BASE lista."
