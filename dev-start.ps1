<#
dev-start.ps1
Helper para levantar el entorno de desarrollo de Mikaela.Prestamos con Docker Compose.
Uso:
  .\dev-start.ps1           # crea .env.dev desde ejemplo si hace falta, crea ./secrets si no existe y levanta docker compose
  .\dev-start.ps1 -CreateSecrets  # fuerza creación de archivos de secrets con valores extraídos de .env.dev o placeholders
  .\dev-start.ps1 -Rebuild    # forzar --build al levantar
  .\dev-start.ps1 -Detach     # levantar en modo detached (-d)
#>
param (
    [switch]$CreateSecrets,
    [switch]$Rebuild,
    [switch]$Detach
)

Set-StrictMode -Version Latest

if ($PSScriptRoot) { Set-Location $PSScriptRoot }

function Copy-IfMissing($src, $dst) {
    if (-not (Test-Path $dst)) {
        Copy-Item -Path $src -Destination $dst -Force
        Write-Host "Creado $dst desde $src"
    }
}

if (-not (Test-Path ".env.dev")) {
    if (Test-Path ".env.dev.example") {
        Copy-IfMissing ".env.dev.example" ".env.dev"
    }
    else {
        Write-Warning ".env.dev.example no existe. Crea .env.dev manualmente antes de ejecutar."
    }
}
else {
    Write-Host ".env.dev ya existe, no se sobrescribirá."
}

if (-not (Test-Path ".env")) {
    if (Test-Path ".env.dev") {
        Copy-IfMissing ".env.dev" ".env"
        Write-Host ".env creado desde .env.dev (no se añadirá al repo)."
    }
}

$secretsDir = Join-Path -Path (Get-Location) -ChildPath "secrets"
if (-not (Test-Path $secretsDir)) {
    New-Item -ItemType Directory -Path $secretsDir | Out-Null
    Write-Host "Carpeta ./secrets creada"
}

function Get-EnvValueFromFile($filePath, $key) {
    if (-not (Test-Path $filePath)) { return $null }
    $lines = Get-Content $filePath | ForEach-Object { $_.Trim() }
    foreach ($line in $lines) {
        if ($line -match "^$([regex]::Escape($key))=(.*)$") {
            return $Matches[1]
        }
    }
    return $null
}

$jwtSecretFile = Join-Path $secretsDir "jwt_secret"
$dbConnFile = Join-Path $secretsDir "db_connection"

$jwtFromEnv = Get-EnvValueFromFile ".env.dev" "JWT_SECRET"
$dbConnFromEnv = Get-EnvValueFromFile ".env.dev" "DB_CONNECTION"

if ($CreateSecrets -or -not (Test-Path $jwtSecretFile)) {
    if ($jwtFromEnv) {
        Set-Content -Path $jwtSecretFile -Value $jwtFromEnv -NoNewline
        Write-Host "jwt_secret creado desde .env.dev"
    }
    else {
        if (-not (Test-Path $jwtSecretFile)) { Set-Content -Path $jwtSecretFile -Value "change_me_local_jwt_secret" -NoNewline }
        Write-Host "jwt_secret creado con placeholder. Edítalo en ./secrets/jwt_secret"
    }
}

if ($CreateSecrets -or -not (Test-Path $dbConnFile)) {
    if ($dbConnFromEnv) {
        Set-Content -Path $dbConnFile -Value $dbConnFromEnv -NoNewline
        Write-Host "db_connection creado desde .env.dev"
    }
    else {
        if (-not (Test-Path $dbConnFile)) {         Set-Content -Path $dbConnFile -Value "Host=postgres;Port=5432;Database=PrestamosDb;Username=postgres;Password=change_me" -NoNewline }
        Write-Host "db_connection creado con placeholder. Edítalo en ./secrets/db_connection"
    }
}

$args = @('compose','up')
if ($Rebuild) { $args += '--build' }
if ($Detach) { $args += '-d' }

Write-Host "Ejecutando: docker $($args -join ' ')"
$proc = Start-Process -FilePath 'docker' -ArgumentList $args -NoNewWindow -Wait -PassThru
if ($proc.ExitCode -ne 0) {
    Write-Error "docker compose finalizó con código $($proc.ExitCode)"
}
else {
    Write-Host "docker compose finalizó correctamente"
}
