using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ThinkGeo.UI.Wpf.HowDoI
{
    /// <summary>
    /// Credit for the data on a map, shown in its bottom-right corner. Every basemap the
    /// gallery draws is built from OpenStreetMap, and both the ODbL the data is licensed
    /// under and the tile servers' own terms ask for the credit to be shown on the map, so
    /// the shell puts it on every sample's map. A sample that draws something else as well
    /// says so with <see cref="SetText"/>.
    /// </summary>
    public static class SampleAttribution
    {
        public const string Default = "© OpenStreetMap contributors";

        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(SampleAttribution), new PropertyMetadata(null, OnTextChanged));

        public static string GetText(DependencyObject map) => (string)map.GetValue(TextProperty);

        /// <summary>Sets the credit for a map; null or empty goes back to the default.</summary>
        public static void SetText(DependencyObject map, string value) => map.SetValue(TextProperty, value);

        /// <summary>Puts the credit on every map of a sample, once the sample is on screen.</summary>
        internal static void Attach(object content)
        {
            if (content is not FrameworkElement root) return;

            if (root.IsLoaded)
            {
                AttachToMaps(root);
            }
            else
            {
                root.Loaded += OnLoaded;
            }

            static void OnLoaded(object sender, RoutedEventArgs e)
            {
                var root = (FrameworkElement)sender;
                root.Loaded -= OnLoaded;
                AttachToMaps(root);
            }
        }

        private static void AttachToMaps(DependencyObject node)
        {
            if (node is MapView map)
            {
                // An inset map - an overview beside the main one - shows the same data
                // as the map it sits on, which already carries the credit.
                if (map.ActualWidth >= 300 && AdornerLayer.GetAdornerLayer(map) is AdornerLayer layer)
                {
                    layer.Add(new CreditAdorner(map));
                }
                return;
            }

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                AttachToMaps(VisualTreeHelper.GetChild(node, i));
            }
        }

        private static void OnTextChanged(DependencyObject map, DependencyPropertyChangedEventArgs e)
        {
            if (map is UIElement element && AdornerLayer.GetAdornerLayer(element)?.GetAdorners(element) is Adorner[] adorners)
            {
                foreach (var credit in adorners)
                {
                    (credit as CreditAdorner)?.Refresh();
                }
            }
        }

        private sealed class CreditAdorner : Adorner
        {
            private readonly Border _label;

            public CreditAdorner(UIElement map) : base(map)
            {
                IsHitTestVisible = false;
                _label = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
                    Padding = new Thickness(6, 2, 6, 2),
                    Child = new TextBlock { FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x3C, 0x40, 0x43)) },
                };
                AddVisualChild(_label);
                Refresh();
            }

            public void Refresh()
            {
                var text = GetText(AdornedElement);
                ((TextBlock)_label.Child).Text = string.IsNullOrEmpty(text) ? Default : text;
                InvalidateMeasure();
            }

            protected override int VisualChildrenCount => 1;

            protected override Visual GetVisualChild(int index) => _label;

            protected override Size MeasureOverride(Size constraint)
            {
                _label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                return AdornedElement.RenderSize;
            }

            protected override Size ArrangeOverride(Size finalSize)
            {
                var size = _label.DesiredSize;
                var map = AdornedElement.RenderSize;
                _label.Arrange(new Rect(map.Width - size.Width, map.Height - size.Height, size.Width, size.Height));
                return finalSize;
            }
        }
    }
}
