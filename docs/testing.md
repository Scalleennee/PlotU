# Demo and testing

Create a new empty DWG, use the model tab and a top view. Load `examples/demo.lsp` using APPLOAD and run `PLOTUDEMO`. Save the new DWG if desired. This example generates synthetic drawing content with no project information.

Run PLOTU, choose layer `PlotU_demo_frames`, select all three frames and confirm. Expected sequence: portrait A3 (top edge highest), landscape A4×3 and landscape A3 (same row). All frames have scale 1:500. Expected PDF sizes: 297 × 420, 630 × 297, 420 × 297 mm. Check scale, page count, readable text and order. The demo generator has not yet been executed inside AutoCAD.

## Standalone tests

Run `tests/RunTests.ps1` on Windows with .NET Framework. It builds and runs a separate test runner in a unique temporary directory. Tests cover 36 format/scale/orientation combinations, ordering, duplicates, unknown formats and synthetic PDF merging. This does not substitute for testing the plotter in AutoCAD.

## Feedback

For a bug report, include AutoCAD version, frame sizes, actual PDF sizes, and the error message. Remove confidential information and local paths from logs before posting. Do not upload client DWGs publicly.

