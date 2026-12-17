# PlotU

[Русский](README.md) · [Download](https://github.com/Scalleennee/PlotU/releases)

PlotU is a C# plug-in for AutoCAD that prints selected model-space sheet frames into a single multi-page PDF. It handles mixed scales, orientations, and extended paper sizes without Adobe Acrobat or VBA Enabler.

## Quick start

Requires full AutoCAD 2023 x64 on Windows. Other versions have not been tested.

1. Download `PlOTU.dll` from Releases.
2. Load it using `_NETLOAD` from a folder trusted under your AutoCAD security settings.
3. Prepare the sheet frames as described below.
4. Run `PLOTU` from model space, choose the output PDF, select the frame layer and the desired frames, and confirm printing.

## Prepare sheet frames

1. In model space, open Layer Properties with `_LAYER` and create a dedicated layer, for example `Рамкинапечать` (the default layer name in PlotU). Any dedicated layer name can be selected in the plug-in.
2. Make this layer current. If the helper outlines should not appear in the PDF, turn off the layer's Plot property.
3. Use `_RECTANG` to draw **one separate rectangle around each sheet** by picking two opposite outer corners. Do not draw one rectangle around the entire set. Use closed lightweight polylines aligned with the WCS axes, without fillets or chamfers.
4. Arrange sheets in print order from left to right, row by row from top to bottom. Mixed sizes, scales and orientations are supported.
5. From an unrotated top view, run `PLOTU`, choose the dedicated layer and select the required frames. You can window-select the whole section; objects on other layers are filtered out. Press Enter and confirm.

One frame produces one PDF page. Frame dimensions are in model units (mm), including the drawing scale. PlotU detects 1:1, 1:100 and 1:500 scales, A0–A4 and supported extended formats. Object colors, lineweights and transparency are printed.

The built-in AutoCAD PDF plotters are used. If an exact size is unavailable, the application may print onto larger borderless media and crop the page without rescaling. Cropping does not remove hidden content. The PDF merger supports classic cross-reference tables, not all PDF variants. Always verify the result before issuing drawings.

See [demo and testing instructions](docs/testing.md). Build using `src/Build.ps1` on a machine with AutoCAD 2023 and .NET Framework. Autodesk libraries are not included.

Early preview tested at one workstation. MIT license. Unofficial third-party tool, not affiliated with Autodesk.

