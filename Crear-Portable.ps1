<#
.SYNOPSIS
  Genera las versiones portables (y opcionalmente el instalador) de Productivity Wallpaper.

.DESCRIPTION
  Ejecutar desde la carpeta del proyecto (la que tiene ProductivityWallpaper.sln):
      .\Crear-Portable.ps1                 # solo las versiones portables
      .\Crear-Portable.ps1 -Instalador     # portables + instalador (.exe)

  Requisitos: SDK de .NET 8 o posterior (dotnet --list-sdks). Para el
  instalador, ademas, Inno Setup 6 (winget install JRSoftware.InnoSetup).

  Resultado:
    portable\ProductivityWallpaper-Portable-Autonomo\   carpeta + .zip (incluye el runtime; funciona en cualquier PC)
    portable\ProductivityWallpaper-Portable-Liviana\    carpeta + .zip (necesita el Runtime de escritorio de .NET 8)
    installer\output\ProductivityWallpaper-X.Y.Z-Setup.exe   (con -Instalador)

  Cada carpeta portable lleva portable.flag (datos junto a la app), Iniciar.bat y LEEME.txt.
#>
param(
    # Version a estampar en los ejecutables. Por defecto, la del .csproj.
    [string]$Version,
    # Ademas de los .zip, genera el instalador con Inno Setup.
    [switch]$Instalador
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$project = "src/ProductivityWallpaper.App"
$csproj = Join-Path $project "ProductivityWallpaper.App.csproj"

if (-not $Version) {
    $Version = ([xml](Get-Content $csproj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version invalida: '$Version' (usar el formato 1.2.3)" }

# El proyecto apunta a .NET 8, pero cualquier SDK 8 o posterior lo compila.
$sdks = & dotnet --list-sdks
if (-not ($sdks | Where-Object { [int]($_.Split('.')[0]) -ge 8 })) {
    throw "Hace falta el SDK de .NET 8 o posterior. Instalalo con: winget install Microsoft.DotNet.SDK.8"
}

Write-Host "Productivity Wallpaper $Version" -ForegroundColor Cyan

$out = Join-Path $PSScriptRoot "portable"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory $out | Out-Null

function Publish-App([string]$Dir, [bool]$SelfContained) {
    $flag = if ($SelfContained) { "true" } else { "false" }
    & dotnet publish $project -c Release -r win-x64 --self-contained $flag -p:Version=$Version -o $Dir
    if ($LASTEXITCODE -ne 0) { throw "Fallo dotnet publish ($Dir)" }
    # Quitar archivos de depuracion que no hacen falta para usar la app.
    Get-ChildItem $Dir -Filter *.pdb -Recurse | Remove-Item -Force
}

function Build-Portable([string]$Name, [bool]$SelfContained) {
    $dir = Join-Path $out $Name
    Write-Host "== Compilando $Name ..." -ForegroundColor Cyan
    Publish-App $dir $SelfContained

    # Archivos propios de la version portable.
    New-Item -ItemType File -Path (Join-Path $dir "portable.flag") | Out-Null
    Copy-Item "portable-files\Iniciar.bat" $dir
    Copy-Item "portable-files\LEEME.txt" $dir

    $zip = Join-Path $out "$Name.zip"
    Compress-Archive -Path (Join-Path $dir "*") -DestinationPath $zip -Force
    Write-Host ("   Listo: {0} ({1:N1} MB)" -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green
}

Build-Portable "ProductivityWallpaper-Portable-Autonomo" $true
Build-Portable "ProductivityWallpaper-Portable-Liviana"  $false

if ($Instalador) {
    $iscc = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) { throw "No se encontro Inno Setup 6. Instalalo con: winget install JRSoftware.InnoSetup" }

    Write-Host "== Compilando instalador ..." -ForegroundColor Cyan
    # El instalador empaqueta un publish autonomo SIN portable.flag, para que
    # la app instalada guarde sus datos en %LOCALAPPDATA% como corresponde.
    $publish = Join-Path $PSScriptRoot "publish"
    if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
    Publish-App $publish $true

    & $iscc "/DMyAppVersion=$Version" "installer\ProductivityWallpaper.iss"
    if ($LASTEXITCODE -ne 0) { throw "Fallo Inno Setup" }
    $setup = Join-Path $PSScriptRoot "installer\output\ProductivityWallpaper-$Version-Setup.exe"
    Write-Host ("   Listo: {0} ({1:N1} MB)" -f $setup, ((Get-Item $setup).Length / 1MB)) -ForegroundColor Green
}

Write-Host ""
Write-Host "Terminado. Mira la carpeta: $out" -ForegroundColor Green
Write-Host "Para probar: entra a una de las carpetas y abre Iniciar.bat"
