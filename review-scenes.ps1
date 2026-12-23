$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build/clean7 | Out-Null
Copy-Item SPECTRE.exe build/clean7/
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$dir=(New-Item -ItemType Directory -Force 'build/preview7').FullName
$exe=(Resolve-Path 'build/clean7/SPECTRE.exe').Path
$asm=[Reflection.Assembly]::LoadFrom($exe)
$d=[Desk]::new($true,"$dir\$([guid]::NewGuid()).txt")
function Save-DeskView([string]$name) {
 $size=$d.body.Size
 $bmp=[Drawing.Bitmap]::new($size.Width,$size.Height)
 try{$d.body.DrawToBitmap($bmp,[Drawing.Rectangle]::new([Drawing.Point]::Empty,$size));$bmp.Save("$dir\$name.png",[Drawing.Imaging.ImageFormat]::Png)}finally{$bmp.Dispose()}
}
function Save-WallView([string]$name) {
 $room=$d.draft.Frame
 if(!$room){throw 'invalid'}
 $bmp=[Drawing.Bitmap]::new(3840,2160)
 $g=[Drawing.Graphics]::FromImage($bmp)
 try{[Projection]::Paint($g,$bmp.Size,$room,$false,0,1,$null,$true);$bmp.Save("$dir\$name.png",[Drawing.Imaging.ImageFormat]::Png)}finally{$g.Dispose();$bmp.Dispose()}
}
try{
$d.ClientSize=[Drawing.Size]::new(1340,840)
$d.FitView()
$d.body.Parent=$null
$d.body.CreateControl()
$cards=$asm.GetType("Desk").GetField("photos",[Reflection.BindingFlags]"NonPublic,Instance").GetValue($d)
$next=$asm.GetType("Desk").GetField("nextScenes",[Reflection.BindingFlags]"NonPublic,Instance").GetValue($d)
$previous=$asm.GetType("Desk").GetField("previousScenes",[Reflection.BindingFlags]"NonPublic,Instance").GetValue($d)
foreach($n in 4,4,3,4){
 if(@($cards|Where-Object Visible).Count -ne $n -or $d.mode.SelectedIndex -ne 9){throw "Scene page check $n"}
 $next.PerformClick()
}
$previous.PerformClick()
$previous.PerformClick()
if(!$cards[10].Visible){throw 'Wrap to final page'}
$cards[10].PerformClick()
if($d.mode.SelectedIndex -ne 24){throw 'Final scene selection'}

$d.countBox.Text="4"
$d.fixture.SelectedIndex=6
foreach($s in 9,8,10,17,18,19,20,21,22,23,24){
 $d.mode.SelectedIndex=$s
 foreach($range in 25,100,200,300){
  $d.values[3].Text="$range"
  if(!$d.draft.Frame.Visible -or $d.draft.Frame.Pattern -ne $s -or $d.draft.Frame.Count -ne 4 -or $d.draft.Frame.Range -ne $range){throw "Invalid scene $s $range"}
  Save-WallView "scene$($s)-$range"
  if($range -eq 100 -and $s -in 9,18,24){Save-DeskView "desk$s"}
 }
}
$d.ClientSize=[Drawing.Size]::new(814,608)
$d.FitView()
Save-DeskView 'compact'
}finally{$d.body.Dispose();$d.Dispose()}
