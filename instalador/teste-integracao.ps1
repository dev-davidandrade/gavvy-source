$ErrorActionPreference='Stop'
$base=(Get-Location).Path
$temp=Join-Path $env:TEMP ('Gavvy-QA-'+[guid]::NewGuid().ToString('N'))
$profileName=Split-Path $temp -Leaf
$qa=Join-Path $env:LOCALAPPDATA $profileName
$dir=Join-Path $temp 'Aplicação'
New-Item -ItemType Directory -Path $temp,$qa,"$temp\instalador","$temp\instalador\bin","$temp\dist" | Out-Null
Copy-Item Gavvy.ico,Gaveta.cs,Central.cs,Updater.cs -Destination $temp
Copy-Item instalador\Termos.txt -Destination "$temp\instalador"
$names='Local\GavvyQA721'
(Get-Content Atualizacoes.cs -Raw).Replace('Local\Gavvy',$names).Replace('SpecialFolder.LocalApplicationData),"Gavvy"','SpecialFolder.LocalApplicationData),"'+$profileName+'"') | Set-Content "$temp\Atualizacoes.cs"
(Get-Content Gavvy.cs -Raw).Replace('Local\Gavvy',$names).Replace('SpecialFolder.LocalApplicationData),"Gavvy"','SpecialFolder.LocalApplicationData),"'+$profileName+'"') | Set-Content "$temp\Gavvy.cs"
(Get-Content Integracao.cs -Raw).Replace('"Gavvy",Command','"GavvyQA721",Command').Replace('run,"Gavvy"','run,"GavvyQA721"').Replace('DeleteValue("Gavvy"','DeleteValue("GavvyQA721"') | Set-Content "$temp\Integracao.cs"
(Get-Content instalador\Gavvy.iss -Raw).Replace("{localappdata}\Gavvy","{localappdata}\"+$profileName).Replace('Local\Gavvy',$names).Replace('Local\Nicho','Local\GavvyQAOld').Replace('Gavvy.NewBox','GavvyQA721.NewBox').Replace('Gavvy.Desktop.1','GavvyQA721.Desktop.1').Replace('ValueName: "Gavvy"','ValueName: "GavvyQA721"').Replace("RunKey,'Gavvy'","RunKey,'GavvyQA721'").Replace('{userprograms}\Recuperar Gavvy','{userprograms}\Recuperar GavvyQA721').Replace('{userprograms}\Gavvy','{userprograms}\GavvyQA721') | Set-Content "$temp\instalador\Gavvy.iss" -Encoding utf8BOM
$profileXml="$env:LOCALAPPDATA\Gavvy\caixas.xml"
if(!(Test-Path $profileXml)){$profileXml="$env:LOCALAPPDATA\Nicho\caixas.xml"}
Copy-Item $profileXml $qa
$orig=Get-FileHash $profileXml
[xml]$before=Get-Content "$qa\caixas.xml" -Raw
$setup="$temp\dist\Gavvy-Setup-1.2.2.exe"
$menu='HKCU:\Software\Classes\DesktopBackground\Shell\GavvyQA721.NewBox\command'
$login='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$net\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:"$temp\instalador\bin\Gavvy.exe" /win32icon:Gavvy.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll "$temp\Gavvy.cs" "$temp\Gaveta.cs" "$temp\Central.cs" "$temp\Integracao.cs" "$temp\Atualizacoes.cs"
if($LASTEXITCODE){throw 'Compilação'}
& .\instalador\assinatura.ps1 -Root $temp
$compiler=@("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe","C:\Program Files (x86)\Inno Setup 6\ISCC.exe") | Where-Object {Test-Path $_} | Select-Object -First 1
& $compiler /Q "$temp\instalador\Gavvy.iss"
if($LASTEXITCODE){throw 'Instalador'}
function Invoke-GavvyEnsaio([string]$exe,[string]$params){
 $task=Start-Process -FilePath $exe -ArgumentList $params -WindowStyle Hidden -PassThru
 if(!$task.WaitForExit(20000) -or $task.ExitCode -ne 0){throw "Erro $exe"}
}
$opts='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-'
$qa
try{
 Invoke-GavvyEnsaio $setup ($opts+' /TASKS="desktopmenu,login" /DIR="'+$dir+'"')
 $startup=Get-ItemPropertyValue $login -Name GavvyQA721
 $newbox=Get-ItemPropertyValue $menu -Name '(default)'
 if($startup -ne ('"'+$dir+'\Gavvy.exe" --startup') -or $newbox -ne ('"'+$dir+'\Gavvy.exe" --new-box')){throw 'Registro'}
 'Integrações OK'
 $app=Start-Process "$dir\Gavvy.exe" -ArgumentList '--startup' -PassThru -WindowStyle Hidden
 Start-Sleep -Seconds 3
 [xml]$after=Get-Content "$qa\caixas.xml" -Raw
 $i=0
 foreach($f in $after.ArrayOfBox.Box.Files.string){
  if(!$f.StartsWith("$qa\Atalhos\") -or (Get-FileHash -LiteralPath $f).Hash -ne (Get-FileHash -LiteralPath $before.ArrayOfBox.Box.Files.string[$i]).Hash){throw "Cópia $i"}
  $i++
 }
 "Atalhos verificados: $i. Gavetas: $($after.ArrayOfBox.Box.Count)"
 if((Get-FileHash (Get-ChildItem "$qa\Backups\*.xml")[0].FullName).Hash -ne $orig.Hash){throw 'Backup'}
 Invoke-GavvyEnsaio "$dir\Gavvy.exe" '--new-box'
 Start-Sleep -Seconds 1
 [xml]$after=Get-Content "$qa\caixas.xml" -Raw
 if($after.ArrayOfBox.Box.Count -ne $before.ArrayOfBox.Box.Count+1){throw 'Nova caixa'}
 "Nova caixa OK. Total: $($after.ArrayOfBox.Box.Count)"
 Stop-Process -InputObject $app
 $app.WaitForExit()
 Invoke-GavvyEnsaio $setup $opts
 if((Get-ItemPropertyValue $login -Name GavvyQA721) -ne $startup){throw 'Startup após atualização'}
 'Atualização OK'
}finally{
 if($app -and !$app.HasExited -and $app.Path -eq "$dir\Gavvy.exe"){Stop-Process -InputObject $app;$app.WaitForExit()}
 if(Test-Path "$dir\unins000.exe"){Invoke-GavvyEnsaio "$dir\unins000.exe" $opts}
}
if((Test-Path $menu) -or (Get-ItemProperty $login).GavvyQA721){throw 'Integrações restantes'}
if((Get-FileHash $profileXml).Hash -ne $orig.Hash){throw 'Config alterada'}
if(!(Test-Path "$qa\caixas.xml")){throw "Perfil QA apagado"}
"Remoção e dados OK"

