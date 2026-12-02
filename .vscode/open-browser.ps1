# Espera a que el dashboard responda y abre el navegador.
Write-Host "open-browser-start"
Write-Host "open-browser-ready"
$url = "http://localhost:5080"
for ($i = 0; $i -lt 60; $i++) {
    try {
        Invoke-WebRequest -UseBasicParsing $url -TimeoutSec 2 | Out-Null
        break
    } catch {
        Start-Sleep -Seconds 1
    }
}
Start-Process $url
