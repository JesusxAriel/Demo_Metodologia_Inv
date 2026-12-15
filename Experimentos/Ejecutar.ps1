[CmdletBinding()]
param(
    [ValidateRange(1, 1000000)]
    [int]$Replicas = 50,
    [ValidateRange(0, 2147483647)]
    [int]$SemillaBase = 20261027,
    [string]$Perfil = (Join-Path $PSScriptRoot 'perfil-demostracion-327.json'),
    [string]$Salida = (Join-Path $PSScriptRoot 'salida/lote')
)

$ErrorActionPreference = 'Stop'
$proyecto = Join-Path $PSScriptRoot 'SGAFU.Experimento.csproj'
$perfilAbsoluto = (Resolve-Path -LiteralPath $Perfil).ProviderPath
$salidaAbsoluta = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Salida)
$compilacion = Join-Path $PSScriptRoot 'salida/compilacion'

dotnet run --project $proyecto --artifacts-path $compilacion -- $perfilAbsoluto $salidaAbsoluta $Replicas $SemillaBase
if ($LASTEXITCODE -ne 0) {
    throw "El ejecutor terminó con código $LASTEXITCODE."
}
