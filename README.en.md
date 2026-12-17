# PlotU

[Русский](README.md) · [Download](https://github.com/Scalleennee/PlotU/releases/latest)

PlotU is a C# plug-in for AutoCAD that prints selected model-space sheet frames into a single multi-page PDF. It handles mixed scales, orientations, and extended paper sizes without Adobe Acrobat or VBA Enabler.

## Quick start

Requires full AutoCAD 2023 x64 on Windows. Other versions have not been tested.

1. Download `PlOTU.dll` from Releases.
2. Load it using `_NETLOAD` from a folder trusted under your AutoCAD security settings.
3. Run `PLOTU` from model space.
4. Choose the output PDF, select the frame layer and the frames, and confirm printing.

Use axis-aligned rectangular lightweight polylines. PlotU detects 1:1, 1:100 and 1:500 scales, A0–A4 and supported extended formats. Sheets are sorted left to right, row by row from top to bottom. Object colors, lineweights and transparency are printed.

The built-in AutoCAD PDF plotters are used. If an exact size is unavailable, the application may print onto larger borderless media and crop the page without rescaling. Cropping does not remove hidden content. The PDF merger supports classic cross-reference tables, not all PDF variants. Always verify the result before issuing drawings.

See [demo and testing instructions](docs/testing.md). Build using `src/Build.ps1` on a machine with AutoCAD 2023 and .NET Framework. Autodesk libraries are not included.

Early preview tested at one workstation. MIT license. Unofficial third-party tool, not affiliated with Autodesk.

