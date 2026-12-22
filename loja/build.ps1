param($MakeAppx='dist\sdk\bin\10.0.28000.0\x64\makeappx.exe')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$sig=Get-AuthenticodeSignature $MakeAppx
if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notlike 'CN=Microsoft Corporation,*'){throw 'MakeAppx inválido'}
$stage="$pwd\dist\loja\$([guid]::NewGuid())"
New-Item -ItemType Directory "$stage\Assets" -Force | Out-Null
Copy-Item loja/AppxManifest.xml,Fonts/OFL.txt $stage
[xml]$manifest=Get-Content loja/AppxManifest.xml -Raw
$id=$manifest.Package.Identity
$hash=[Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::Unicode.GetBytes($id.Publisher))
$bits=($hash[0..7].ForEach({[Convert]::ToString($_,2).PadLeft(8,'0')}) -join '')+'0'
$publisher=-join (0..12 | ForEach-Object {'0123456789abcdefghjkmnpqrstvwxyz'[[Convert]::ToInt32($bits.Substring(5*$_,5),2)]})
if("$($id.Name)_$publisher" -cne 'DavidDaniel.Gavvy_p26x5af2x8xqc'){throw 'PFN divergente'}
(Get-Content instalador/Termos.txt -Raw) | Set-Content "$stage\Termos.txt" -Encoding utf8BOM
Add-Type -AssemblyName System.Drawing
$icon=[Drawing.Icon]::new("$pwd\Gavvy.ico",256,256)
$src=$icon.ToBitmap()
foreach($asset in @{Small=44;Medium=150;StoreLogo=50}.GetEnumerator()){
 $bmp=[Drawing.Bitmap]::new($asset.Value,$asset.Value)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.InterpolationMode='HighQualityBicubic'
 $g.DrawImage($src,0,0,$bmp.Width,$bmp.Height)
 $bmp.Save("$stage\Assets\$($asset.Key).png",[Drawing.Imaging.ImageFormat]::Png)
 $g.Dispose();$bmp.Dispose()
}
$src.Dispose();$icon.Dispose()
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$exe="$stage\Gavvy.exe"
& ./Fonts/Embed.ps1 "$stage.g.resources"
& "$net\csc.exe" /nologo /target:winexe "/resource:$stage.g.resources,Gavvy.g.resources" /platform:x64 /define:STORE /optimize+ /codepage:65001 /out:$exe /win32icon:Gavvy.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll Gavvy.cs Gaveta.cs Central.cs Integracao.cs loja\Store.cs
if($LASTEXITCODE -or [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString() -ne $id.Version){throw 'Compilação'}
$test=Start-Process $exe -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
if($test.ExitCode){throw 'Teste do Gavvy'}
$outputDir="$pwd\dist\01 - Microsoft Store"
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$file="$outputDir\Gavvy-$($id.Version)-x64.msix"
& $MakeAppx pack /o /d $stage /p $file
if($LASTEXITCODE){throw 'MSIX'}
Get-FileHash $file
