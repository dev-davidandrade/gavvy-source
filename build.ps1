$ErrorActionPreference = 'Stop'
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& ./Fonts/Embed.ps1 "Gavvy.g.resources"
& "$net\csc.exe" /nologo /target:winexe "/resource:Gavvy.g.resources,Gavvy.g.resources" /optimize+ /codepage:65001 /out:Gavvy.exe /win32icon:Gavvy.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll Gavvy.cs Gaveta.cs Central.cs Integracao.cs Atualizacoes.cs
if ($LASTEXITCODE) { throw 'Falha ao compilar' }


