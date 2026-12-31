# Construit Flame et Flame.zip dans le dossier "sortie". Texte ASCII seulement (PowerShell 5.1).
$ErrorActionPreference='Stop'
$racine=Split-Path $PSScriptRoot; $o="$racine\sortie"; $f="$o\Flame"; $q="$racine\paquet"; $version='1.0.2365.46'
# 1. Composant WebView2 : paquet officiel de Microsoft, pris sur nuget.org la premiere fois
if(!(Test-Path "$q\LICENSE.txt")){
  "Telechargement de Microsoft.Web.WebView2 $version (nuget.org)"
  New-Item -ItemType Directory -Force $q | Out-Null
  [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
  Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile "$racine\paquet.zip"
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  [IO.Compression.ZipFile]::ExtractToDirectory("$racine\paquet.zip",$q); Remove-Item "$racine\paquet.zip" }
# 2. Fichiers du logiciel
if(Test-Path $f){Remove-Item $f -Recurse -Force -Confirm:$false}
New-Item -ItemType Directory -Force "$f\app" | Out-Null
foreach($d in 'lib\net45\Microsoft.Web.WebView2.Core.dll','lib\net45\Microsoft.Web.WebView2.WinForms.dll','runtimes\win-x64\native\WebView2Loader.dll'){
  $s=Get-AuthenticodeSignature "$q\$d"
  if($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notlike '*O=Microsoft Corporation*'){throw "Signature Microsoft invalide : $d"}
  Copy-Item "$q\$d" $f }
Copy-Item "$racine\Flame.html" "$f\app\index.html"
Copy-Item "$PSScriptRoot\Flame.ico" $f
Copy-Item "$racine\LICENCE.txt" $f
Copy-Item "$q\LICENSE.txt" "$f\LICENCE-WebView2.txt"
if(Test-Path "$q\NOTICE.txt"){Copy-Item "$q\NOTICE.txt" "$f\NOTICE-WebView2.txt"}
# 3. Compilation
$n="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$n\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$f\Flame.exe" "/win32icon:$f\Flame.ico" "/win32manifest:$PSScriptRoot\Flame.manifest" "/r:$f\Microsoft.Web.WebView2.Core.dll" "/r:$f\Microsoft.Web.WebView2.WinForms.dll" /r:System.Web.Extensions.dll "/r:$env:WINDIR\System32\WinMetadata\Windows.Media.winmd" "/r:$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd" "/r:$env:WINDIR\System32\WinMetadata\Windows.Storage.winmd" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.InteropServices.WindowsRuntime.dll" "/r:$n\WPF\UIAutomationClient.dll" "/r:$n\WPF\UIAutomationTypes.dll" "/r:$n\WPF\WindowsBase.dll" "$PSScriptRoot\Flame.cs"
if($LASTEXITCODE){throw 'Compilation impossible'}
# 4. Archive a donner
Copy-Item "$PSScriptRoot\installer.ps1","$PSScriptRoot\Installer.cmd","$PSScriptRoot\LISEZ-MOI.txt" $o -Force
if(Test-Path "$racine\Guide-Flame.pdf"){Copy-Item "$racine\Guide-Flame.pdf" $o -Force}
if(Test-Path "$racine\Flame.zip"){Remove-Item "$racine\Flame.zip" -Confirm:$false}
Compress-Archive "$o\*" "$racine\Flame.zip"
"PRET : $racine\Flame.zip"
