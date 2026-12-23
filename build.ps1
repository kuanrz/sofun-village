param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$assets=Get-ChildItem -Path assets/*.jpg,assets/*.png | Where-Object { $_.Name -notin @("indoor.png","outdoor.png","urban.png","figures.png","indoor.jpg","urban.jpg","outdoor.jpg","indoor-hd.png","urban-hd.png") } | ForEach-Object {"/resource:$($_.FullName),$($_.Name)"}
New-Item -ItemType Directory -Force build | Out-Null
Add-Type -AssemblyName System.Drawing
$backgrounds=@(Get-ChildItem -Path assets/*-uhd.jpg,assets/*-morning.jpg,assets/*-night.jpg)
if($backgrounds.Count -ne 33){throw "Expected 33 scene renders. Found $($backgrounds.Count)."}
foreach($item in $backgrounds){
    $img=[Drawing.Image]::FromFile($item.FullName)
    try {
        if($img.Width -ne 5376 -or $img.Height -ne 3024){throw "Unexpected scene resolution in $($item.Name)"}
        $thumb=[Drawing.Bitmap]::new(480,[int](480*$img.Height/$img.Width))
        $graphics=[Drawing.Graphics]::FromImage($thumb)
        try {
            $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.DrawImage($img,0,0,$thumb.Width,$thumb.Height)
        } finally {$graphics.Dispose()}
        $file="$PSScriptRoot/build/$($item.BaseName.Replace('-uhd','')).thumb"
        $thumb.Save($file,[Drawing.Imaging.ImageFormat]::Jpeg)
        $thumb.Dispose()
        $assets+="/resource:$file,$($item.BaseName.Replace('-uhd','')).thumb"
    } finally {$img.Dispose()}
}
$wpf="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/WPF"
& $compiler "/r:$wpf/WindowsBase.dll" "/r:$wpf/PresentationCore.dll" /codepage:65001 /nologo /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /win32icon:assets/SPECTRE.ico '/out:SPECTRE.exe' /resource:SOURCES.txt,SOURCES.txt "/r:$wpf/WindowsFormsIntegration.dll" "/r:$wpf/PresentationFramework.dll" /r:System.IO.Compression.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll @assets Program.cs Updates.cs Support.cs Recovery.cs PerfChecks.cs Alignment.cs Composite.cs EnvironmentControls.cs Library.cs Weather.cs Presets.cs Photography.cs Artwork.cs Projection.cs Console.cs QuickStart.cs DeskView.cs Guide.cs Measurements.cs Scenery.cs Layout.cs Checks.cs
if($LASTEXITCODE){throw "Compile failed ($LASTEXITCODE)"}
if($Test){
    $p=Start-Process -FilePath "$PSScriptRoot\SPECTRE.exe" -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
    Get-Content build/checks.txt
    if($p.ExitCode){throw "Validation failed ($($p.ExitCode))"}
}
