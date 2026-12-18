param([switch]$TestBuild)
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $opts = @('/nologo','/optimize+','/platform:x64','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
    if ($TestBuild) {
        New-Item -ItemType Directory -Force build | Out-Null
        $opts += @('/target:exe','/define:TEST','/out:build\test.exe')
    } else {
        $opts += @('/target:winexe','/win32icon:src\kage.ico','/out:刃影.exe')
    }
    & $compiler @opts 'src\*.cs'
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
} finally { Pop-Location }

