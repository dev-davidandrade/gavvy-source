param([switch]$GitHubPrivado)
$ErrorActionPreference='Stop'
$src=Split-Path $PSScriptRoot
$id='GavvyQA'+[guid]::NewGuid().ToString('N')
$root=Join-Path $env:TEMP $id
$bin="$root\instalador\bin"
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Path $bin | Out-Null
Copy-Item "$src\Gavvy.ico","$src\Gaveta.cs","$src\Central.cs","$src\Integracao.cs" $root
foreach($name in 'Gavvy.cs','Atualizacoes.cs','Updater.cs'){
 $code=[IO.File]::ReadAllText("$src\$name").Replace('Local\Gavvy',('Local\'+$id)).Replace('SpecialFolder.LocalApplicationData),"Gavvy"','SpecialFolder.LocalApplicationData),"'+$id+'"')
 [IO.File]::WriteAllText("$root\$name",$code)
}
$key=[Security.Cryptography.RSA]::Create(3072)
$base=[IO.File]::ReadAllText("$root\Atualizacoes.cs")
try{
 foreach($v in '1.2.2','1.2.1','1.2.0'){
  [IO.File]::WriteAllText("$root\Atualizacoes.cs",$base.Replace('1.2.1.0',"$v.0"))
  if($v -eq '1.2.2'){
   'class Broken { static void Main(){System.Environment.Exit(3);} }' | Set-Content "$root\Broken.cs"
   & "$net\csc.exe" /nologo /target:winexe /define:HELPER /out:"$bin\Gavvy.exe" "$root\Broken.cs" "$root\Atualizacoes.cs"
  }else{
   & "$net\csc.exe" /nologo /target:winexe /codepage:65001 /out:"$bin\Gavvy.exe" /lib:"$net\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll "$root\Gavvy.cs" "$root\Gaveta.cs" "$root\Central.cs" "$root\Integracao.cs" "$root\Atualizacoes.cs"
  }
  if($LASTEXITCODE){throw 'build QA'}
  & "$PSScriptRoot\assinatura.ps1" -Root $root -TestKey $key
  New-Item -ItemType Directory -Path "$bin\$v" | Out-Null
  Copy-Item "$bin\Gavvy.exe","$bin\Gavvy.update" "$bin\$v"
 }
}finally{$key.Dispose()}
if($GitHubPrivado){
 # Only the QA harness authenticates. The signed application never receives the credential.
 & "$PSScriptRoot\rascunho-privado.ps1" -Bin $bin -Id $id
}
& "$net\csc.exe" /nologo /target:exe /main:TestEntry /codepage:65001 /define:HELPER /out:"$bin\Test.exe" /r:System.Windows.Forms.dll,System.Drawing.dll "$root\Atualizacoes.cs" "$root\Updater.cs" "$bin\Trust.cs" "$PSScriptRoot\Test.cs"
if($LASTEXITCODE){throw 'compilação dos ensaios'}
try{
 & "$bin\Test.exe"
 if($LASTEXITCODE){throw 'Falha nos ensaios de recuperação'}
}finally{
 Get-Process -Name Gavvy -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq "$bin\Gavvy.exe"} | Stop-Process
}
