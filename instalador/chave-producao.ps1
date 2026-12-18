# Windows PowerShell 5.1 ou PowerShell 7 no Windows, em sessão interativa.
[CmdletBinding()]
param([switch]$ValidarAmbiente,[string]$Recibo)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
$subject='CN=Nicho Updates Production v1'
$store='Cert:\CurrentUser\My'
$certs=@(Get-ChildItem $store | Where-Object {$_.Subject -eq $subject -and $_.HasPrivateKey})
if($certs.Count -gt 1){throw 'Mais de uma chave de produção. Conferir as impressões digitais antes de prosseguir.'}
if($ValidarAmbiente){
 Get-Command New-SelfSignedCertificate,Export-PfxCertificate -ErrorAction Stop | Select-Object Name,Source
 "Chaves existentes: $($certs.Count)"
 return
}
$Host.UI.RawUI.WindowTitle='Gavvy | Backup da assinatura de atualizações'
Write-Host 'Gavvy | Chave de assinatura das atualizações' -ForegroundColor Cyan
Write-Host 'Guardar o backup em local seguro, fora de projetos e repositórios.'
Write-Host 'Usar uma senha exclusiva e salvá-la em um gerenciador de senhas separado.'
Write-Host 'Cancelar antes da criação fechando a janela de escolha do arquivo.'
$dialog=New-Object Windows.Forms.SaveFileDialog
$dialog.Title='Gavvy | Escolher onde guardar o backup da chave privada'
$dialog.Filter='Backup protegido (*.pfx)|*.pfx'
$dialog.FileName='Gavvy-assinatura-v1.pfx'
$dialog.InitialDirectory=[Environment]::GetFolderPath('MyDocuments')
$dialog.RestoreDirectory=$true
try{
 if($dialog.ShowDialog() -ne 'OK'){return}
 $dest=[IO.Path]::GetFullPath($dialog.FileName)
}finally{$dialog.Dispose()}
if([IO.Path]::GetExtension($dest) -ine '.pfx' -or (Test-Path -LiteralPath $dest)){throw 'Escolher um novo arquivo .pfx sem substituir um backup existente.'}
$parent=Get-Item -LiteralPath (Split-Path -Parent $dest)
while($parent){
 if(Test-Path -LiteralPath (Join-Path $parent.FullName '.git')){throw 'Guardar o arquivo fora do repositório Git.'}
 $parent=$parent.Parent
}
Write-Host 'Recomendação: usar 16 caracteres ou mais, de preferência gerados por um gerenciador de senhas.'
do{
 $pw=Read-Host 'Definir uma senha exclusiva para o arquivo .pfx' -AsSecureString
 if(!$pw.Length){$pw.Dispose();$pw=$null;Write-Host 'A senha não pode ficar vazia.'}
}until($null -ne $pw)
try{
 if($certs.Count -eq 0){
  $cert=New-SelfSignedCertificate -Subject $subject -Type Custom -FriendlyName 'Gavvy | Assinatura de atualizações v1' -CertStoreLocation $store -Provider 'Microsoft Software Key Storage Provider' -KeyAlgorithm RSA -KeyLength 3072 -KeyUsage DigitalSignature -KeyUsageProperty Sign -KeyExportPolicy ExportableEncrypted -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(15) -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3')
 }else{
  $cert=$certs[0]
  Write-Host 'Reutilizar a chave de produção existente.'
 }
 Export-PfxCertificate -Cert $cert -FilePath $dest -Password $pw -NoClobber -CryptoAlgorithmOption AES256_SHA256 -ChainOption EndEntityCertOnly | Out-Null
}finally{$pw.Dispose()}
Write-Host 'Backup criado. Para verificar a recuperação, digitar a mesma senha novamente.'
$check=Read-Host 'Confirmar senha do backup' -AsSecureString
try{
 $copy=[Security.Cryptography.X509Certificates.X509Certificate2]::new($dest,$check,[Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
 if(!$copy.HasPrivateKey -or $copy.Thumbprint -ne $cert.Thumbprint){throw 'Cópia incompatível com o certificado atual.'}
 $private=[Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($copy)
 $public=[Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPublicKey($cert)
 $challenge=[Guid]::NewGuid().ToByteArray()
 $hash=[Security.Cryptography.HashAlgorithmName]::SHA256
 $padding=[Security.Cryptography.RSASignaturePadding]::Pkcs1
 if(!$public.VerifyData($challenge,$private.SignData($challenge,$hash,$padding),$hash,$padding)){throw 'Assinatura do backup inválida.'}
 Write-Host 'Backup verificado com assinatura de teste.' -ForegroundColor Green
 Write-Host "Identificador público: $($cert.Thumbprint)"
 if($Recibo){
  [pscustomobject]@{arquivo=$dest;sha256=(Get-FileHash -LiteralPath $dest).Hash;certificado=$cert.Thumbprint} | ConvertTo-Json | Set-Content -LiteralPath $Recibo -Encoding utf8
 }
}finally{
 if($private){$private.Dispose()}
 if($public){$public.Dispose()}
 if($copy){$copy.Dispose()}
 $check.Dispose()
}
