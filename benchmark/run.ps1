$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot\..\LIB\net48"
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /r:NewLife.Omron.dll /r:NewLife.Core.dll /r:NewLife.IoT.dll "$PSScriptRoot\Loopback.cs"
    if ($LASTEXITCODE) { throw "Compilation failed" }
    & .\Loopback.exe
    if ($LASTEXITCODE) { throw "Benchmark failed" }
} finally {
    Pop-Location
}
