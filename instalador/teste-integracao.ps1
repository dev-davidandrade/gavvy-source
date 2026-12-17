$ErrorActionPreference='Stop'
$base=(Get-Location).Path
$temp=Join-Path $env:TEMP ('Nicho-QA-'+[guid]::NewGuid().ToString('N'))
$profileName=Split-Path $temp -Leaf
$qa=Join-Path $env:LOCALAPPDATA $profileName
$dir=Join-Path $temp 'Aplicação'
New-Item -ItemType Directory -Path $temp,$qa,"$temp\instalador","$temp\instalador\bin","$temp\dist" | Out-Null
Copy-Item Nicho.ico,Gaveta.cs,Central.cs,Updater.cs -Destination $temp
Copy-Item instalador\Termos.txt -Destination "$temp\instalador"
$names='Local\NichoQA721'
(Get-Content Atualizacoes.cs -Raw).Replace('Local\Nicho',$names).Replace('SpecialFolder.LocalApplicationData),"Nicho"','SpecialFolder.LocalApplicationData),"'+$profileName+'"') | Set-Content "$temp\Atualizacoes.cs"
(Get-Content Nicho.cs -Raw).Replace('Local\Nicho',$names).Replace('SpecialFolder.LocalApplicationData),"Nicho"','SpecialFolder.LocalApplicationData),"'+$profileName+'"') | Set-Content "$temp\Nicho.cs"
(Get-Content Integracao.cs -Raw).Replace('"Nicho",Command','"NichoQA721",Command').Replace('run,"Nicho"','run,"NichoQA721"').Replace('DeleteValue("Nicho"','DeleteValue("NichoQA721"') | Set-Content "$temp\Integracao.cs"
(Get-Content instalador\Nicho.iss -Raw).Replace("{localappdata}\Nicho","{localappdata}\"+$profileName).Replace('Local\Nicho',$names).Replace('Nicho.NewBox','NichoQA721.NewBox').Replace('Nicho.Desktop.1','NichoQA721.Desktop.1').Replace('ValueName: "Nicho"','ValueName: "NichoQA721"').Replace("RunKey,'Nicho'","RunKey,'NichoQA721'").Replace('{userprograms}\Recuperar Nicho','{userprograms}\Recuperar NichoQA721').Replace('{userprograms}\Nicho','{userprograms}\NichoQA721') | Set-Content "$temp\instalador\Nicho.iss" -Encoding utf8BOM
Copy-Item "$env:LOCALAPPDATA\Nicho\caixas.xml" $qa
$orig=Get-FileHash "$env:LOCALAPPDATA\Nicho\caixas.xml"
[xml]$before=Get-Content "$qa\caixas.xml" -Raw
$setup="$temp\dist\Nicho-Setup-1.1.0.exe"
$menu='HKCU:\Software\Classes\DesktopBackground\Shell\NichoQA721.NewBox\command'
$login='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$net\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:"$temp\instalador\bin\Nicho.exe" /win32icon:Nicho.ico /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll "$temp\Nicho.cs" "$temp\Gaveta.cs" "$temp\Central.cs" "$temp\Integracao.cs" "$temp\Atualizacoes.cs"
if($LASTEXITCODE){throw 'Compilação'}
& .\instalador\assinatura.ps1 -Root $temp
$compiler=@("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe","C:\Program Files (x86)\Inno Setup 6\ISCC.exe") | Where-Object {Test-Path $_} | Select-Object -First 1
& $compiler /Q "$temp\instalador\Nicho.iss"
if($LASTEXITCODE){throw 'Instalador'}
function Invoke-NichoEnsaio([string]$exe,[string]$params){
 $task=Start-Process -FilePath $exe -ArgumentList $params -WindowStyle Hidden -PassThru
 if(!$task.WaitForExit(20000) -or $task.ExitCode -ne 0){throw "Erro $exe"}
}
$opts='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-'
$qa
try{
 Invoke-NichoEnsaio $setup ($opts+' /TASKS="desktopmenu,login" /DIR="'+$dir+'"')
 $startup=Get-ItemPropertyValue $login -Name NichoQA721
 $newbox=Get-ItemPropertyValue $menu -Name '(default)'
 if($startup -ne ('"'+$dir+'\Nicho.exe" --startup') -or $newbox -ne ('"'+$dir+'\Nicho.exe" --new-box')){throw 'Registro'}
 'Integrações OK'
 $app=Start-Process "$dir\Nicho.exe" -ArgumentList '--startup' -PassThru -WindowStyle Hidden
 Start-Sleep -Seconds 3
 [xml]$after=Get-Content "$qa\caixas.xml" -Raw
 $i=0
 foreach($f in $after.ArrayOfBox.Box.Files.string){
  if(!$f.StartsWith("$qa\Atalhos\") -or (Get-FileHash -LiteralPath $f).Hash -ne (Get-FileHash -LiteralPath $before.ArrayOfBox.Box.Files.string[$i]).Hash){throw "Cópia $i"}
  $i++
 }
 "Atalhos verificados: $i. Gavetas: $($after.ArrayOfBox.Box.Count)"
 if((Get-FileHash (Get-ChildItem "$qa\Backups\*.xml")[0].FullName).Hash -ne $orig.Hash){throw 'Backup'}
 Invoke-NichoEnsaio "$dir\Nicho.exe" '--new-box'
 Start-Sleep -Seconds 1
 [xml]$after=Get-Content "$qa\caixas.xml" -Raw
 if($after.ArrayOfBox.Box.Count -ne $before.ArrayOfBox.Box.Count+1){throw 'Nova caixa'}
 "Nova caixa OK. Total: $($after.ArrayOfBox.Box.Count)"
 Stop-Process -InputObject $app
 $app.WaitForExit()
 Invoke-NichoEnsaio $setup $opts
 if((Get-ItemPropertyValue $login -Name NichoQA721) -ne $startup){throw 'Startup após atualização'}
 'Atualização OK'
}finally{
 if($app -and !$app.HasExited -and $app.Path -eq "$dir\Nicho.exe"){Stop-Process -InputObject $app;$app.WaitForExit()}
 if(Test-Path "$dir\unins000.exe"){Invoke-NichoEnsaio "$dir\unins000.exe" $opts}
}
if((Test-Path $menu) -or (Get-ItemProperty $login).NichoQA721){throw 'Integrações restantes'}
if((Get-FileHash "$env:LOCALAPPDATA\Nicho\caixas.xml").Hash -ne $orig.Hash){throw 'Config alterada'}
if(!(Test-Path "$qa\caixas.xml")){throw "Perfil QA apagado"}
"Remoção e dados OK"

