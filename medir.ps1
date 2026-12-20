# Mide en Docker el p95 con 2.412.330 prospectos. La primera vez crea la base de volumen.
Set-Location $PSScriptRoot

docker compose --profile medir build preparar-volumen api-volumen rendimiento
if ($LASTEXITCODE) { exit $LASTEXITCODE }
docker compose run --rm rendimiento
$codigo = $LASTEXITCODE
docker compose rm --stop --force api-volumen preparar-volumen
exit $codigo
