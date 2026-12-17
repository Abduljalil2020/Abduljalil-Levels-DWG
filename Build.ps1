param([string]$Refs="$PSScriptRoot\refs")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$id='AbduljalilLevelsDWG'
foreach($y in 2021..2027){
$dir=New-Item -ItemType Directory -Force "Versions\$y"
if($y -lt 2025){
 $files=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xml','System.Xml.Linq','System.Data','System.Numerics') | ForEach-Object {"$env:windir\Microsoft.NET\Framework64\v4.0.30319\$_.dll"}
}else{
 $major=if($y -eq 2027){10}else{8}
 $files=foreach($runtime in 'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'){
  $base=Get-ChildItem "C:\Program Files\dotnet\shared\$runtime" -Directory -Filter "$major.*" | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1
  if(!$base){throw "Missing $runtime $major"}
  Get-ChildItem $base.FullName -Filter *.dll | Where-Object Name -NotMatch 'native|clrjit|coreclr|mscorrc|mscord|hostpolicy|hostfxr|msquic|clrgc|clretwrc|dbgshim|wpfgfx|PresentationNative|vcruntime|D3DCompiler|PenImc' | ForEach-Object FullName
 }
}
$files+=@("$Refs\$y\RevitAPI.dll","$Refs\$y\RevitAPIUI.dll")
$meta=[Microsoft.CodeAnalysis.MetadataReference[]]@($files | ForEach-Object {[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)})
$src=Get-ChildItem Source\*.cs | ForEach-Object {[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText((Get-Content $_.FullName -Raw),$null,$_.Name)}
if($y -lt 2025){$src+=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText('namespace System.Runtime.CompilerServices { internal static class IsExternalInit {} }')}
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($id,[Microsoft.CodeAnalysis.SyntaxTree[]]$src,$meta,$opt)
$f=[IO.MemoryStream]::new()
$r=$c.Emit($f)
if(!$r.Success){$r.Diagnostics | Where-Object Severity -eq Error | ForEach-Object ToString;throw "Build failed $y"}
[IO.File]::WriteAllBytes("$dir\$id.dll",$f.ToArray());$f.Dispose()
"$id $y OK"
}

