using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using ThinkGeo.Core;
using ThinkGeo.Core.Styling;
using ThinkGeo.UI.Wpf;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// Eight label lessons on data built for each of them, one style document per lesson, editable beside the map;
    /// the last shows where the letters come from: glyph files, a folder of font files, or the installed fonts.
    /// </summary>
    public partial class LabelsAndFonts
    {
        private static readonly string FontsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ThinkGeo", "HowDoI", "Fonts");

        private readonly DispatcherTimer _applyTimer;
        private string _lesson = "LessonCurved";
        // Every restyle passes this same source: a document on its own has no data to draw.
        private FeatureSourceVectorTileSource _tiles;

        public LabelsAndFonts()
        {
            InitializeComponent();
            FontsFolderText.Text = FontsFolder;

            // The folder is the whole process's: the other samples draw without it.
            Unloaded += (_, _) => GpuBasemap.LocalFontsDirectory = null;

            _applyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _applyTimer.Tick += async (_, _) => { _applyTimer.Stop(); await ApplyEditorStyleAsync(); };
        }

        private void Map_Loaded(object sender, RoutedEventArgs e)
        {
            Map.MapUnit = GeographyUnit.Meter;
            NewBasemap();
            FrameLesson();
        }

        // A basemap that is replaced takes its sources with it, so a new one gets new sources.
        private void NewBasemap()
        {
            _tiles = new FeatureSourceVectorTileSource();
            _tiles.FeatureSources.Add("lessons", BuildLessons());
            Map.Basemap = new GpuBasemap(ComposeStyle(Editor.Text, _tiles));
        }

        private void Lesson_Checked(object sender, RoutedEventArgs e)
        {
            if (Editor != null && sender is RadioButton radio && radio.Tag is string key)
            {
                _lesson = key;
                Editor.Text = (string)FindResource(key);
                FontsPanel.Visibility = key == "LessonFonts" ? Visibility.Visible : Visibility.Collapsed;
                FromFolder.IsChecked = false;
                if (IsLoaded)
                {
                    FrameLesson();
                }
            }
        }

        private void Editor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            _applyTimer.Stop();
            _applyTimer.Start();
        }

        // A document that does not compile changes nothing; the map keeps the last one that worked.
        private async Task ApplyEditorStyleAsync()
        {
            if (!IsLoaded) return;

            try
            {
                await Map.Basemap.SetStyleAsync(ComposeStyle(Editor.Text, _tiles));
                Status.Foreground = Brushes.LightGreen;
                Status.Text = FormattableString.Invariant($"applied at {DateTime.Now:HH:mm:ss}");
            }
            catch (Exception exception)
            {
                Status.Foreground = Brushes.Salmon;
                Status.Text = "not applied - " + exception.Message.Split('\n')[0].TrimEnd('\r') +
                              "   (the map is still drawing the last document that worked)";
            }
        }

        /// <summary>
        /// The font folder is read when a basemap is made, so turning it on or off makes a new one.
        /// </summary>
        private void FromFolder_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            Directory.CreateDirectory(FontsFolder);
            GpuBasemap.LocalFontsDirectory = FromFolder.IsChecked == true ? FontsFolder : null;
            NewBasemap();
            _ = Map.RefreshAsync();

            var fontFiles = Directory.GetFiles(FontsFolder).Count(file => file.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".otf", StringComparison.OrdinalIgnoreCase));
            FontsStatus.Text = FromFolder.IsChecked != true
                ? string.Empty
                : fontFiles == 0
                    ? "The folder has no .ttf or .otf files yet: the installed fonts draw everything the glyphs lack."
                    : fontFiles + " font files in the folder.";
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(FontsFolder);
            Process.Start(new ProcessStartInfo(FontsFolder) { UseShellExecute = true });
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        /// <summary>
        /// The document plus the one image it references: the dot the text-optional
        /// lesson keeps when a name yields. A point style drawn once becomes the icon.
        /// </summary>
        private static MapStyle ComposeStyle(string json, FeatureSourceVectorTileSource tiles)
        {
            var style = new MapStyle(json, tiles);
            style.Images.Add("dot", PointStyle.CreateSimpleCircleStyle(GeoColor.FromHtml("#5E35B1"), 10, GeoColors.White, 2));
            return style;
        }

        /// <summary>Each lesson has its own patch of ground, framed to show it whole.</summary>
        private void FrameLesson()
        {
            var (center, scale) = _lesson switch
            {
                "LessonAnchors" => (new PointShape(-10770000, 3916000), 22000d),
                "LessonPriority" => (new PointShape(-10786000, 3904000), 40000d),
                "LessonWrap" => (new PointShape(-10770000, 3904000), 30000d),
                "LessonOptional" => (new PointShape(-10786000, 3892000), 20000d),
                "LessonCjk" => (new PointShape(-10770000, 3892000), 45000d),
                "LessonColumns" => (new PointShape(-10786000, 3880000), 40000d),
                "LessonFonts" => (new PointShape(-10770000, 3880000), 60000d),
                _ => (new PointShape(-10786000, 3916000), 45000d),
            };

            Map.CenterPoint = center;
            Map.CurrentScale = scale;
            _ = Map.RefreshAsync();
        }

        /// <summary>The lessons' data, built in code: one patch of features per lesson.</summary>

        private static InMemoryFeatureSource BuildLessons()
        {
            var features = new List<Feature>();

            void Add(BaseShape shape, string kind, string name, string rank = "", string anchor = "", string population = "")
            {
                var feature = new Feature(shape);
                feature.ColumnValues["KIND"] = kind;
                feature.ColumnValues["NAME"] = name;
                feature.ColumnValues["RANK"] = rank;
                feature.ColumnValues["ANCHOR"] = anchor;
                feature.ColumnValues["POPULATION"] = population;
                features.Add(feature);
            }

            // Curved text: two parkways winding east-west.
            Add(Winding(-10786000, 3917500, 1500, 0), "curve", "Meandering Creek Parkway");
            Add(Winding(-10786000, 3914000, 1800, 1.2), "curve", "Old Mill Heritage Trail");

            // Anchors: each point sits in the grid where its own anchor points.
            var anchors = new[]
            {
                new[] { "top-left", "top", "top-right" },
                new[] { "left", "center", "right" },
                new[] { "bottom-left", "bottom", "bottom-right" },
            };
            for (var row = 0; row < 3; row++)
            {
                for (var col = 0; col < 3; col++)
                {
                    var anchor = anchors[row][col];
                    Add(new PointShape(-10770000 + ((col - 1) * 1400), 3916000 - ((row - 1) * 1100)),
                        "anchor", anchor, anchor: anchor);
                }
            }

            // Priority: a spiral of ranked labels, far too many for the space.
            for (var i = 1; i <= 12; i++)
            {
                var angle = i * 2.399963;
                var radius = 350 + (i * 230);
                Add(new PointShape(-10786000 + (radius * Math.Cos(angle)), 3904000 + (radius * Math.Sin(angle))),
                    "rank", "Rank " + i, rank: i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            // Wrapping: names longer than anyone wants on one line, and one that is not.
            Add(new PointShape(-10772000, 3904800), "wrap", "Frisco Heritage Botanical Conservatory and Community Arboretum");
            Add(new PointShape(-10768000, 3903600), "wrap", "Panther Creek Environmental Education Center");
            Add(new PointShape(-10770000, 3901800), "wrap", "City Hall");

            // text-optional: places set close enough that not every name can fit.
            var pois = new[]
            {
                "Coffee Roastery", "Corner Bakery", "Book Cellar", "Night Market", "Tea House",
                "Vinyl Shop", "Print Studio", "Flower Cart", "Cheese Shop",
            };
            for (var i = 0; i < pois.Length; i++)
            {
                var angle = i * 2.399963;
                var radius = 200 + (i * 160);
                Add(new PointShape(-10786000 + (radius * Math.Cos(angle)), 3892000 + (radius * Math.Sin(angle))),
                    "poi", pois[i]);
            }

            // CJK vertical: the line runs north, so the name writes downward.
            Add(WindingNorth(-10770000, 3892000), "cjk", "银杏河滨绿道");

            // Several columns: each town's label is its name and its population.
            Add(new PointShape(-10788000, 3881200), "town", "Cedar Hill", population: "48200");
            Add(new PointShape(-10783800, 3881600), "town", "Maple Grove", population: "12750");
            Add(new PointShape(-10788400, 3878400), "town", "Stone Ridge", population: "3900");
            Add(new PointShape(-10784000, 3878800), "town", "Willow Bend", population: "27600");

            // Fonts: city names in six scripts, round the last patch.
            var names = new[] { "ᐃᖃᓗᐃᑦ", "São Paulo", "Москва", "Αθήνα", "香港", "서울" };
            for (var i = 0; i < names.Length; i++)
            {
                var angle = i * Math.PI / 3;
                Add(new PointShape(-10770000 + (3000 * Math.Cos(angle)), 3880000 + (2200 * Math.Sin(angle))), "script", names[i]);
            }

            var columns = new[]
            {
                new FeatureSourceColumn("NAME"), new FeatureSourceColumn("KIND"),
                new FeatureSourceColumn("RANK"), new FeatureSourceColumn("ANCHOR"),
                new FeatureSourceColumn("POPULATION"),
            };
            return new InMemoryFeatureSource(columns, features);
        }

        private static LineShape Winding(double centerX, double centerY, double amplitude, double phase)
        {
            var vertices = new Collection<Vertex>();
            for (var i = 0; i <= 48; i++)
            {
                var t = i / 48.0;
                vertices.Add(new Vertex(
                    centerX - 4200 + (t * 8400),
                    centerY + (amplitude * Math.Sin(phase + (t * Math.PI * 3)))));
            }

            return new LineShape(vertices);
        }

        private static LineShape WindingNorth(double centerX, double centerY)
        {
            var vertices = new Collection<Vertex>();
            for (var i = 0; i <= 48; i++)
            {
                var t = i / 48.0;
                vertices.Add(new Vertex(
                    centerX + (1200 * Math.Sin(t * Math.PI * 2.5)),
                    centerY - 4200 + (t * 8400)));
            }

            return new LineShape(vertices);
        }
    }
}
