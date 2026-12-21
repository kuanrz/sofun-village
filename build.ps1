param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$assets=Get-ChildItem -Path assets/*.jpg,assets/*.png | ForEach-Object {"/resource:$($_.FullName),$($_.Name)"}
New-Item -ItemType Directory -Force build | Out-Null
Add-Type -AssemblyName System.Drawing
foreach($item in Get-ChildItem -Path assets/*.jpg,assets/*.png){
    $img=[Drawing.Image]::FromFile($item.FullName)
    try {
        $thumb=$img.GetThumbnailImage(640,[int](640*$img.Height/$img.Width),$null,[IntPtr]::Zero)
        $file="$PSScriptRoot/build/$($item.BaseName).thumb"
        $thumb.Save($file,[Drawing.Imaging.ImageFormat]::Jpeg)
        $thumb.Dispose()
        $assets+="/resource:$file,$($item.BaseName).thumb"
    } finally {$img.Dispose()}
}
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest '/out:SOFUN Village.exe' /r:System.Drawing.dll /r:System.Windows.Forms.dll @assets Program.cs Projection.cs Console.cs DeskView.cs Guide.cs Measurements.cs Scenery.cs Layout.cs Panorama.cs Checks.cs
if($LASTEXITCODE){throw "Compile failed ($LASTEXITCODE)"}
if($Test){
    $p=Start-Process -FilePath "$PSScriptRoot\SOFUN Village.exe" -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
    Get-Content build/checks.txt
    if($p.ExitCode){throw "Validation failed ($($p.ExitCode))"}
}
