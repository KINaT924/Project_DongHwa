# Run with PowerShell 7 on the verified Mono Windows x64 build.
param(
    [string]$Build = "$PSScriptRoot/../Builds/GraphicsQA/Win64",
    [string]$Archive = "$PSScriptRoot/../Builds/GraphicsQA/DongHwa-Demo-Win64.zip"
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Build).Path
$zipPath=[IO.Path]::GetFullPath($Archive)
if(Test-Path -LiteralPath $zipPath){throw "Choose a new archive path. $zipPath already exists."}
$assembly=Join-Path $root 'DongHwa_Data/Managed/DongHwa.dll'
if([Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($assembly)) -match 'PlayerProbe|GraphicsProbe'){
    throw 'Diagnostic code detected. Use the clean player build.'
}
$entries=@{}
foreach($name in 'DongHwa.exe','UnityPlayer.dll','UnityCrashHandler64.exe','D3D12','DongHwa_Data','MonoBleedingEdge'){
    $item=Get-Item -LiteralPath (Join-Path $root $name)
    $files=if($item.PSIsContainer){Get-ChildItem -LiteralPath $item.FullName -Recurse -File -Force}else{$item}
    foreach($file in $files){
        $rel=[IO.Path]::GetRelativePath($root,$file.FullName).Replace('\','/')
        if($rel -match '(DoNotShip|[.]pdb$|[.]log$|save[.]json|DongHwa[.]Tests|PlayerProbe|GraphicsProbe|d3d12SDKLayers[.]dll$)'){throw "Unexpected diagnostic or local data in build. $rel"}
        $entries.Add("DongHwa/$rel",$file.FullName)
    }
}
foreach($id in 0..4){
    if(!$entries.ContainsKey("DongHwa/DongHwa_Data/level$id")){throw "Missing scene $id"}
}
$zip=[IO.Compression.ZipFile]::Open($zipPath,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach($key in ($entries.Keys | Sort-Object)){
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$entries[$key],$key,[IO.Compression.CompressionLevel]::Fastest)
    }
} finally {$zip.Dispose()}
$zip=[IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    foreach($entry in $zip.Entries){
        $source=$entries[$entry.FullName]
        if(!$source){throw "Unexpected archive entry $($entry.FullName)"}
        $inputStream=$entry.Open()
        try {$hash=(Get-FileHash -InputStream $inputStream -Algorithm SHA256).Hash}
        finally {$inputStream.Dispose()}
        if($hash -ne (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash){throw "Mismatch $source"}
        $entries.Remove($entry.FullName)
    }
    if($entries.Count){throw 'Missing archive entries'}
    Write-Output "Verified $($zip.Entries.Count) files"
} finally {$zip.Dispose()}
Get-FileHash -LiteralPath $zipPath -Algorithm SHA256 | Format-List
