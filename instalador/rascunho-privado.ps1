param([Parameter(Mandatory)][string]$Bin,[Parameter(Mandatory)][string]$Id)
if($Id -notmatch '^GavvyQA[a-f0-9]{32}$' -or (Resolve-Path -LiteralPath $Bin).Path -ne (Join-Path $env:TEMP "$Id\instalador\bin")){throw 'Usar somente em um ensaio isolado.'}
$ErrorActionPreference='Stop'
$env:GIT_TERMINAL_PROMPT='0'
$cred=("protocol=https`nhost=github.com`n`n" | git credential fill)
$key=($cred | Where-Object {$_ -like 'password=*'}) -replace '^password=',''
if(!$key){throw 'sem credencial'}
$headers=@{Authorization="Bearer $key";Accept='application/vnd.github+json'}
$api='https://api.github.com/repos/dev-davidandrade/gavvy-source'
if((Invoke-RestMethod -Uri https://api.github.com/user -Headers $headers).login -ne 'dev-davidandrade'){throw 'conta inesperada'}

$repo=Invoke-RestMethod $api -Headers $headers
if(!$repo.private -or !$repo.permissions.push -or $repo.full_name -ne 'dev-davidandrade/gavvy-source'){throw 'O ensaio exige o repositório privado.'}
$tag='qa-gavvy-'+$Id.Substring(7,10)
$payload=@{tag_name=$tag;name="Ensaio privado · Gavvy 1.2.1 · $tag";draft=$true;prerelease=$true;body='Somente para validação do atualizador. Binário isolado e assinatura temporária. Não publicar.'} | ConvertTo-Json
$r=Invoke-RestMethod "$api/releases" -Headers $headers -Method Post -ContentType 'application/json; charset=utf-8' -Body $payload
if(!$r.draft){throw 'Não é rascunho'}
"Rascunho privado $($r.id) / $tag"
$dest=New-Item -ItemType Directory -Path "$Bin\download"
foreach($name in 'Gavvy.update','Gavvy.exe'){
 $file=Join-Path "$Bin\1.2.2" $name
 $upload="https://uploads.github.com/repos/dev-davidandrade/gavvy-source/releases/$($r.id)/assets?name=$name"
 $asset=Invoke-RestMethod $upload -Method Post -Headers $headers -InFile $file -ContentType 'application/octet-stream'
 $hash=(Get-FileHash -LiteralPath $file).Hash
 if($asset.state -ne 'uploaded' -or $asset.digest -ne "sha256:$hash"){throw 'Resumo do envio divergente.'}
 $out=Join-Path $dest.FullName $name
 $get=$headers.Clone();$get.Accept='application/octet-stream'
 Invoke-WebRequest "$api/releases/assets/$($asset.id)" -Headers $get -OutFile $out
 if((Get-FileHash -LiteralPath $out).Hash -ne $hash){throw 'Resumo do download divergente.'}
 "GitHub OK $name $hash"
}
# Pass only the bytes returned by GitHub to the existing upgrade test.
Rename-Item -LiteralPath "$Bin\1.2.2" -NewName 'original'
Rename-Item -LiteralPath $dest.FullName -NewName '1.2.2'
