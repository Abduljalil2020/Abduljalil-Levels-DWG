$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$payload=2021..2027 | ForEach-Object {"/resource:Versions\$_\AbduljalilLevelsDWG.dll,$_"}
$exe="Abduljalil-Levels-DWG-Setup.exe"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ "/out:$exe" /resource:About.html,About @payload Setup.cs
if($LASTEXITCODE){throw 'Setup build failed'}
$p=Start-Process -FilePath "$PWD\$exe" -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
if($p.ExitCode -ne 0){throw "Self-test failed $($p.ExitCode)"}
"PASS: $exe, 7 installs and 7 duplicate checks"

