$ErrorActionPreference='Stop'
$testroot=Join-Path $env:TEMP 'Ensaio Nicho instalação 7AD2'
New-Item -ItemType Directory -Force -Path $testroot | Out-Null
$setup=Join-Path $PWD 'dist\Nicho-Setup-1.1.0.exe'
$default=Join-Path $env:ProgramData 'Nicho'
$custom=Join-Path $testroot 'Aplicação em português\Nicho'
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Nicho.Desktop.1_is1'
$lnk=Join-Path ([Environment]::GetFolderPath('Programs')) 'Nicho.lnk'
function Invoke-NichoCheck([string]$exe,[string]$params){
 $task=Start-Process -FilePath $exe -ArgumentList $params -WindowStyle Hidden -PassThru
 if(!$task.WaitForExit(35000)){throw "Timeout $exe"}
 if($task.ExitCode -ne 0){throw "Erro $($task.ExitCode) $exe"}
}
if((Test-Path $key) -or (Test-Path $lnk) -or (Test-Path $default) -or (Test-Path $custom)){throw 'Destino ocupado'}
$hash=(Get-FileHash "$env:LOCALAPPDATA\Nicho\caixas.xml").Hash
$old=Get-Process Nicho
if($old.Path -ne "$PWD\Nicho.exe" -or $old.MainWindowTitle){throw 'Em uso'}
$menu='HKCU:\Software\Classes\DesktopBackground\Shell\Nicho.NewBox\command'
$prior=Get-ItemPropertyValue $menu -Name '(default)'
$opts='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /MERGETASKS="!desktopmenu,!login"'
try{
 Stop-Process -InputObject $old
 $old.WaitForExit()
 foreach($dir in @($default,$custom)){
  $option=if($dir -eq $custom){' /DIR="'+$dir+'"'}else{''}
  Invoke-NichoCheck $setup ($opts+$option+' /LOG="'+$testroot+'\instalar.log"')
  $path=Get-ItemPropertyValue $key -Name InstallLocation
  "Instalado em $path"
  if($path.TrimEnd('\') -ne $dir){throw 'Pasta incorreta'}
  if((New-Object -ComObject WScript.Shell).CreateShortcut($lnk).TargetPath -ne "$dir\Nicho.exe"){throw 'Menu Iniciar'}
  if((Get-FileHash "$dir\Nicho.exe").Hash -ne (Get-FileHash '.\instalador\bin\Nicho.exe').Hash){throw 'Binário'}
  icacls $dir
  Invoke-NichoCheck "$dir\Nicho.exe" '--test'
  'Testes de gavetas e migração OK'
  Invoke-NichoCheck $setup ($opts+' /LOG="'+$testroot+'\atualizar.log"')
  if(!(Test-Path "$dir\Nicho.exe")){throw 'Atualização'}
  Invoke-NichoCheck "$dir\unins000.exe" ('/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG="'+$testroot+'\remover.log"')
  Start-Sleep -Milliseconds 850
  "Remoção: pasta=$(Test-Path $dir), registro=$(Test-Path $key), menu=$(Test-Path $lnk)"
  if((Test-Path "$dir\Nicho.exe") -or (Test-Path $key) -or (Test-Path $lnk)){throw 'Remoção incompleta'}
 }
}finally{
 (New-Object -ComObject Shell.Application).ShellExecute("$PWD\Nicho.exe","--startup","$PWD","open",1)
 "Config intacta: $($hash -eq (Get-FileHash "$env:LOCALAPPDATA\Nicho\caixas.xml").Hash)"
 "Menu intacto: $($prior -eq (Get-ItemPropertyValue $menu -Name '(default)'))"
}
