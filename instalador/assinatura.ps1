param([switch]$Local,[string]$Root=(Split-Path $PSScriptRoot),[string]$Certificate,[string]$Notes='Ensaio local',[System.Security.Cryptography.RSA]$TestKey)
$ErrorActionPreference='Stop'
$bin=Join-Path $Root 'instalador\bin'
$app=Join-Path $bin 'Nicho.exe'
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
if($Local){
 if($TestKey -or $Certificate){throw 'Não misturar chaves locais, de teste e de produção.'}
 # User-scoped CNG key, private material stays in Windows.
 $name='Nicho.Local.Updates.v1'
 if([Security.Cryptography.CngKey]::Exists($name)){
  $key=[Security.Cryptography.CngKey]::Open($name)
 }else{
  $options=[Security.Cryptography.CngKeyCreationParameters]::new()
  $options.KeyUsage=[Security.Cryptography.CngKeyUsages]::Signing
  $options.ExportPolicy=[Security.Cryptography.CngExportPolicies]::None
  $options.Parameters.Add([Security.Cryptography.CngProperty]::new('Length',[BitConverter]::GetBytes([int]3072),[Security.Cryptography.CngPropertyOptions]::None))
  $key=[Security.Cryptography.CngKey]::Create([Security.Cryptography.CngAlgorithm]::Rsa,$name,$options)
 }
 try{$rsa=[Security.Cryptography.RSACng]::new($key)}finally{$key.Dispose()}
}elseif($Certificate){
 if($TestKey){throw 'Chave de ensaio incompatível com produção.'}
 if($Certificate -notmatch '^[0-9A-Fa-f]{40}$'){throw 'Identificador de certificado inválido'}
 $cert=Get-Item -LiteralPath "Cert:\CurrentUser\My\$Certificate"
 $rsa=[System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
}elseif($TestKey){$rsa=$TestKey}
else{$rsa=[System.Security.Cryptography.RSA]::Create(3072)}
try{
 if(!$rsa -or $rsa.KeySize -lt 3072){throw 'Use uma chave RSA de 3072 bits ou maior.'}
 $public=$rsa.ToXmlString($false)
 $keyFile=Join-Path $bin 'Trust.cs'
 [IO.File]::WriteAllText($keyFile,'static class Trust { public const string Public="'+$public+'"; }')
 $version=[Reflection.AssemblyName]::GetAssemblyName($app).Version.ToString(3)
 $body="$version"+"`n"+"$((Get-FileHash $app).Hash)"+"`n"+$Notes.Trim()
 $data=[Text.Encoding]::UTF8.GetBytes($body)
 if($data.Length -gt 12000){throw 'Notas longas demais.'}
 $sig=$rsa.SignData($data,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
 [IO.File]::WriteAllText("$bin\Nicho.update",[Convert]::ToBase64String($sig)+"`n"+$body)
 & "$net\csc.exe" /nologo /target:winexe /define:HELPER /optimize+ /codepage:65001 /out:"$bin\Nicho.Updater.exe" /win32icon:"$Root\Nicho.ico" /r:System.Windows.Forms.dll,System.Drawing.dll "$Root\Atualizacoes.cs" "$Root\Updater.cs" $keyFile
 if($LASTEXITCODE){throw 'Falha ao compilar recuperador.'}
}finally{if(!$TestKey){$rsa.Dispose()}}
