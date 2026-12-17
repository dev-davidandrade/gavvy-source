param([string]$Output='dist\Nicho-Central-Demo.exe')
$ErrorActionPreference='Stop'
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
Push-Location (Split-Path $PSScriptRoot)
try{
 New-Item -ItemType Directory -Force dist | Out-Null
 & "$net\csc.exe" /nologo /target:winexe /main:DemoEntry /optimize+ /codepage:65001 /out:"$Output" /win32icon:Nicho.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll Nicho.cs Central.cs Integracao.cs Atualizacoes.cs Gaveta.cs instalador\Demo.cs
 if($LASTEXITCODE){throw 'Erro na compilação da demonstração'}
}finally{Pop-Location}
