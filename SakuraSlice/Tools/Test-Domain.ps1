param(
    [string]$WorkDirectory = (Join-Path ([System.IO.Path]::GetTempPath()) ('SakuraSlice-domain-' + [Guid]::NewGuid().ToString('N')))
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'The Windows .NET Framework C# compiler was not found.' }
New-Item -ItemType Directory -Path $WorkDirectory -Force | Out-Null
$exe = Join-Path $WorkDirectory 'SakuraDomainSmoke.exe'
$domainFiles = Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\SakuraSlice\Scripts\Domain') -Filter '*.cs' -File | ForEach-Object FullName
& $compiler /nologo /target:exe /optimize+ /reference:System.Web.Extensions.dll "/out:$exe" $domainFiles (Join-Path $PSScriptRoot 'DomainSmoke.cs')
if ($LASTEXITCODE -ne 0) { throw "Domain compilation failed: $LASTEXITCODE" }
& $exe (Join-Path $WorkDirectory 'test.progress.json')
if ($LASTEXITCODE -ne 0) { throw "Domain test failed: $LASTEXITCODE" }
