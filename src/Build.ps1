$ErrorActionPreference="Stop"
$ac='C:\Program Files\Autodesk\AutoCAD 2023'
$cc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$b=$PSScriptRoot; & $cc /nologo /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /target:library /platform:x64 /optimize+ /out:"$b\PlOTU.dll" /r:"$ac\acmgd.dll" /r:"$ac\acdbmgd.dll" /r:"$ac\accoremgd.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$b\Frames.cs" "$b\Plugin.cs" "$b\Pdf.cs"
if($LASTEXITCODE -ne 0){throw "Build failed"}

