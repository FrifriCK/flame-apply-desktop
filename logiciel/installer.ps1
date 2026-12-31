# Installe Flame pour l'utilisateur en cours, sans droits d'administrateur. Texte ASCII seulement.
$ErrorActionPreference='Stop'
$d="$env:LOCALAPPDATA\Programs\Flame"
if(Get-Process Flame -ErrorAction SilentlyContinue){'Fermez Flame, puis relancez.';exit 1}
if(!(Test-Path "$PSScriptRoot\Flame\Flame.exe")){'Dossier Flame introuvable : extrayez toute l archive avant de lancer Installer.cmd.';exit 1}
New-Item -ItemType Directory -Force $d | Out-Null
Copy-Item "$PSScriptRoot\Flame\*" $d -Recurse -Force
$w=New-Object -ComObject WScript.Shell
foreach($p in [Environment]::GetFolderPath('Desktop'),[Environment]::GetFolderPath('Programs')){
  $l=$w.CreateShortcut("$p\Flame.lnk");$l.TargetPath="$d\Flame.exe";$l.WorkingDirectory=$d;$l.IconLocation="$d\Flame.exe,0";$l.Description='Flame';$l.Save()}
"Flame est installe. Un raccourci est sur votre Bureau."
