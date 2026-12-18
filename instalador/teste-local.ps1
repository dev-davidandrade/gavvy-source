$ErrorActionPreference='Stop'
$testroot=Join-Path $env:TEMP 'Ensaio Gavvy instalação 7AD2'
New-Item -ItemType Directory -Force -Path $testroot | Out-Null
$setup=Join-Path $PWD 'dist\Gavvy-Setup-1.2.1.exe'
$default=Join-Path $env:ProgramData 'Gavvy'
$custom=Join-Path $testroot 'Aplicação em português\Gavvy'
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Gavvy.Desktop.1_is1'
$lnk=Join-Path ([Environment]::GetFolderPath('Programs')) 'Gavvy.lnk'
function Invoke-GavvyCheck([string]$exe,[string]$params){
 $task=Start-Process -FilePath $exe -ArgumentList $params -WindowStyle Hidden -PassThru
 if(!$task.WaitForExit(35000)){throw "Timeout $exe"}
 if($task.ExitCode -ne 0){throw "Erro $($task.ExitCode) $exe"}
}
if((Test-Path $key) -or (Test-Path $lnk) -or (Test-Path $default) -or (Test-Path $custom)){throw 'Destino ocupado'}
$hash=(Get-FileHash "$env:LOCALAPPDATA\Gavvy\caixas.xml").Hash
$old=Get-Process Gavvy
if($old.Path -ne "$PWD\Gavvy.exe" -or $old.MainWindowTitle){throw 'Em uso'}
$menu='HKCU:\Software\Classes\DesktopBackground\Shell\Gavvy.NewBox\command'
$prior=Get-ItemPropertyValue $menu -Name '(default)'
$opts='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /MERGETASKS="!desktopmenu,!login"'
try{
 Stop-Process -InputObject $old
 $old.WaitForExit()
 foreach($dir in @($default,$custom)){
  $option=if($dir -eq $custom){' /DIR="'+$dir+'"'}else{''}
  Invoke-GavvyCheck $setup ($opts+$option+' /LOG="'+$testroot+'\instalar.log"')
  $path=Get-ItemPropertyValue $key -Name InstallLocation
  "Instalado em $path"
  if($path.TrimEnd('\') -ne $dir){throw 'Pasta incorreta'}
  if((New-Object -ComObject WScript.Shell).CreateShortcut($lnk).TargetPath -ne "$dir\Gavvy.exe"){throw 'Menu Iniciar'}
  if((Get-FileHash "$dir\Gavvy.exe").Hash -ne (Get-FileHash '.\instalador\bin\Gavvy.exe').Hash){throw 'Binário'}
  icacls $dir
  Invoke-GavvyCheck "$dir\Gavvy.exe" '--test'
  'Testes de gavetas e migração OK'
  Invoke-GavvyCheck $setup ($opts+' /LOG="'+$testroot+'\atualizar.log"')
  if(!(Test-Path "$dir\Gavvy.exe")){throw 'Atualização'}
  Invoke-GavvyCheck "$dir\unins000.exe" ('/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG="'+$testroot+'\remover.log"')
  Start-Sleep -Milliseconds 850
  "Remoção: pasta=$(Test-Path $dir), registro=$(Test-Path $key), menu=$(Test-Path $lnk)"
  if((Test-Path "$dir\Gavvy.exe") -or (Test-Path $key) -or (Test-Path $lnk)){throw 'Remoção incompleta'}
 }
}finally{
 (New-Object -ComObject Shell.Application).ShellExecute("$PWD\Gavvy.exe","--startup","$PWD","open",1)
 "Config intacta: $($hash -eq (Get-FileHash "$env:LOCALAPPDATA\Gavvy\caixas.xml").Hash)"
 "Menu intacto: $($prior -eq (Get-ItemPropertyValue $menu -Name '(default)'))"
}
