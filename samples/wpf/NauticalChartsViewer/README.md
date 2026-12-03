# Nautical Charts Viewer Sample for Wpf

### Description
ThinkGeo Nautical Charts is a standalone Nuget Package which works with ThinkGeo UI Desktop/Web products. It reads and displays S-57 Electronic Navigational Charts(ENC) from the International Hydrographic Organization(IHO). It can also read style info as defined in an S-52 file. 

 When the charts viewer starts, it opens the bundled San Francisco chart (`SampleData\SanFrancisco\US5CA12M.000`). Use `File -> Open` to load other S-57 data (can be downloaded from NOAA’s website), the nautical charts will then appear on the map (an index file will be generated the first time the data is loaded). 

ThinkGeo uses a default style which can be easily modified. The Nautical Charts Viewer provides the ability to switch the map between 5 modes: Day Bright, Day Black, Day White, Dusk and Night. It also has the ability to switch boundary styles, modify labeling, and show different languages. 

![Screenshot](https://gitlab.com/thinkgeo/public/thinkgeo-desktop-maps/-/raw/master/samples/wpf/NauticalChartsViewer/Screenshot.gif)

### Requirements

This sample makes use of the following NuGet packages:

[ThinkGeo Core](https://www.nuget.org/packages/ThinkGeo.Core)

[ThinkGeo UI for Wpf](https://www.nuget.org/packages/ThinkGeo.UI.Wpf)

[ThinkGeo Nautical Charts](https://www.nuget.org/packages/ThinkGeo.NauticalCharts)

[Microsoft.Xaml.Behaviors.Wpf](https://www.nuget.org/packages/Microsoft.Xaml.Behaviors.Wpf)

### ThinkGeo UI for Wpf Resources

[ThinkGeo UI for Wpf - Quickstart and API Docs](https://docs.thinkgeo.com/products/desktop-maps/quickstart/)

[ThinkGeo UI for Wpf - Product Page](https://www.thinkgeo.com/desktop-maps)

### Additional Resources

[ThinkGeo Community Forums](https://community.thinkgeo.com/)

[ThinkGeo Website](https://www.thinkgeo.com/)

### About ThinkGeo

ThinkGeo is a GIS (Geographic Information Systems) company founded in 2004 and located in Frisco, TX. Our clients are in more than 40 industries including agriculture, energy, transportation, government, engineering, software development, and defense.