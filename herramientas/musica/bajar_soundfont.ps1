# Baja el SoundFont GeneralUser GS 2.0.3, de S. Christian Collins, a herramientas/musica/soundfonts (fuera de git, 31 MB).
# Los instrumentos acústicos de LMMS salen de ahí. Su licencia está en GeneralUser-GS-LICENSE.txt.
# Uso, desde la raíz del repo: powershell -ExecutionPolicy Bypass -File herramientas/musica/bajar_soundfont.ps1
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$commit = '684543d5e5efaef08d02be50dcda8d552478fa60'
$sha256 = '9575028c7a1f589f5770fccc8cff2734566af40cd26ed836944e9a5152688cfe'
$url = "https://raw.githubusercontent.com/mrbumpy409/GeneralUser-GS/$commit/GeneralUser-GS.sf2"
$folder = Join-Path $PSScriptRoot 'soundfonts'
$file = Join-Path $folder 'GeneralUser-GS.sf2'

if ((Test-Path $file) -and (Get-FileHash $file -Algorithm SHA256).Hash -eq $sha256) {
    Write-Host "Ya está: $file"
    exit 0
}

New-Item -ItemType Directory -Force $folder | Out-Null
# Se baja con otro nombre y se revisa antes de usarlo: un archivo cortado o cambiado nunca queda con el nombre bueno.
$fresh = "$file.nuevo"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Invoke-WebRequest -Uri $url -OutFile $fresh -UseBasicParsing
$hash = (Get-FileHash $fresh -Algorithm SHA256).Hash
if ($hash -ne $sha256) {
    Remove-Item $fresh
    throw "El SoundFont no es el esperado (SHA-256 $hash). No se guardó."
}

Move-Item -Force $fresh $file
Write-Host "Listo: $file"
