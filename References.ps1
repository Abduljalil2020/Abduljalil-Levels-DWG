$ErrorActionPreference='Stop'
$versions='2021.1.100','2022.1.80','2023.1.90','2024.3.60','2025.4.60','2026.4.10','2027.4.0'
foreach($v in $versions){
 $year=$v.Substring(0,4)
 $dir=New-Item -ItemType Directory -Path "refs\$year" -Force
 foreach($lib in 'RevitAPI','RevitAPIUI'){
 $n="nice3point.revit.api.$lib".ToLowerInvariant()
 $file="$dir\$lib.nupkg"
 if(!(Test-Path $file)){Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$n/$v/$n.$v.nupkg" -OutFile $file -TimeoutSec 100}
 $zip=[IO.Compression.ZipFile]::OpenRead($file)
 try{$e=$zip.Entries|Where-Object Name -eq "$lib.dll"|Select-Object -First 1;[IO.Compression.ZipFileExtensions]::ExtractToFile($e,"$dir\$lib.dll",$true);$e.FullName}finally{$zip.Dispose()}
 }
}
