$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$compiler = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "C:\Program Files (x86)\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$compiler) {throw 'Instale o Inno Setup 6 para gerar o instalador.'}
New-Item -ItemType Directory -Force -Path bin, ..\dist | Out-Null
& "$net\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:bin\Nicho.exe /win32icon:..\Nicho.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll ..\Nicho.cs ..\Gaveta.cs ..\Integracao.cs
if ($LASTEXITCODE) {throw 'Falha ao compilar o aplicativo'}
$test = Start-Process .\bin\Nicho.exe -ArgumentList '--test' -PassThru -WindowStyle Hidden
if (!$test.WaitForExit(30000) -or $test.ExitCode -ne 0) {throw 'Falha nos testes internos'}
& $compiler /Qp .\Nicho.iss
if ($LASTEXITCODE) {throw 'Falha ao gerar o instalador'}
