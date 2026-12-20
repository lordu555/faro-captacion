# Ejecuta todas las pruebas en Docker: servidor, cliente y accesibilidad en navegadores.
Set-Location $PSScriptRoot

foreach ($servicio in 'pruebas-servidor', 'pruebas-cliente') {
    Write-Host "`n== $servicio"
    docker compose run --rm --build $servicio
    if ($LASTEXITCODE) { Write-Host "Falló: $servicio"; exit $LASTEXITCODE }
}
Write-Host "`nTodas las pruebas pasaron."
