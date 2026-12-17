$ErrorActionPreference = 'Stop'
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$net\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:Nicho.exe /win32icon:Nicho.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll Nicho.cs Gaveta.cs Central.cs Integracao.cs Atualizacoes.cs
if ($LASTEXITCODE) { throw 'Falha ao compilar' }


