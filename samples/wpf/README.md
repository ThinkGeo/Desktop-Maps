# WPF Samples

These are the samples for ThinkGeo Desktop Maps for WPF. Each folder is a separate application with its own solution.

- `HowDoISample` is the ThinkGeo 15 gallery: maps drawn from style documents, with 3D terrain, a tilted camera, vector tile styling and the data displays built on them. It targets .NET 10. Start here; its [README](HowDoISample/README.md) shows every sample, with animations.
- `HowDoISample.Classic` is the gallery for the classic API: `LayerOverlay`, `FeatureLayer`, `ZoomLevelSet` and the `Style` classes. It targets .NET 10 and .NET Framework 4.8, for applications that stay on .NET Framework.
- `NauticalChartsViewer` is a viewer for S-57 nautical charts drawn with their S-52 styling. It targets .NET 10.

The samples target .NET 10, but the ThinkGeo packages themselves support .NET 8 and later. All ThinkGeo components come from NuGet packages. The two HowDoI galleries build for x64, because `ThinkGeo.FileGeoDatabase` uses a native library that is 64-bit only.

## Build and run

You need Windows and the .NET 10 SDK (or Visual Studio 2026).

In Visual Studio, open the solution and press F5:

- `HowDoISample/HowDoI.v15.sln`
- `HowDoISample.Classic/HowDoI.sln` (pick the `net10.0-windows` or `net48` target framework)
- `NauticalChartsViewer/NauticalChartsViewer.sln`

From the command line, in this folder:

```
dotnet build HowDoISample/HowDoI.v15.sln -c Release
dotnet run --project HowDoISample/ThinkGeo.UI.Wpf.HowDoI.v15.csproj -c Release

dotnet build HowDoISample.Classic/HowDoI.sln -c Release
dotnet run --project HowDoISample.Classic/HowDoI.csproj -c Release -f net10.0-windows

dotnet build NauticalChartsViewer/NauticalChartsViewer.sln -c Release
dotnet run --project NauticalChartsViewer/NauticalChartsViewer.csproj -c Release
```

Sample data is in each project's folder and is copied to the output folder. Samples that show ThinkGeo Cloud maps or other online services need an internet connection.

## More

- [ThinkGeo Desktop Maps documentation](https://docs.thinkgeo.com/products/desktop-maps/quickstart/)
