$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
  & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:IA-Local.exe /r:System.Management.dll /r:System.Web.Extensions.dll Painel.cs Ponte.cs
  if ($LASTEXITCODE) { throw "Compilation failed" }
} finally { Pop-Location }
