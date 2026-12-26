<#
.SYNOPSIS
Tests the app, compiles it to native code and creates its installer and its portable version.
.EXAMPLE
./scripts/build.ps1
#>
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = Split-Path $PSScriptRoot
$app = "$root/src/HugoUtils.App/HugoUtils.App.csproj"
$output = "$root/artifacts"
$version = dotnet msbuild $app -getProperty:Version

# The native compiler finds Visual Studio with this tool, which is not in the path by default.
$env:Path += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"

$compiler = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $compiler) {
    throw 'Inno Setup 6 is missing. Install it with: winget install JRSoftware.InnoSetup'
}

if (Test-Path $output) {
    Remove-Item $output -Recurse
}

dotnet test --solution "$root/HugoUtils.slnx" --configuration Release
dotnet publish $app --configuration Release --output "$output/app"
& $compiler /Qp "/DVersion=$version" "/DSource=$output\app" "/DOutput=$output" "$root/installer/Hugo-Utils.iss"

Compress-Archive "$output/Hugo-Utils-Setup.exe" "$output/Hugo-Utils-Setup.zip"

# The app works in portable mode when it finds the Data folder.
$portable = "$output/portable/Hugo-Utils"
New-Item "$portable/Data" -ItemType Directory | Out-Null
Copy-Item "$output/app/*" $portable -Recurse -Exclude '*.pdb', '*.xml'
Copy-Item "$root/LICENSE" "$portable/LICENSE.txt"
Copy-Item "$root/THIRD-PARTY-NOTICES.txt" $portable
Set-Content "$portable/Data/README.txt" 'Hugo-Utils saves its settings in this folder. Do not delete it.'
Compress-Archive $portable "$output/Hugo-Utils-Portable.zip"

Get-Item "$output/Hugo-Utils-*" | ForEach-Object { Write-Host ('{0} ({1:N1} MB)' -f $_.FullName, ($_.Length / 1MB)) }
