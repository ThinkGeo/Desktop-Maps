using System.ComponentModel;

namespace ThinkGeo.UI.Wpf.HowDoI.Samples
{
    /// <summary>
    /// A pulsing dot the Markers and Popups sample uses as a marker's content.
    /// </summary>
    public partial class CustomIcon : INotifyPropertyChanged
    {
        private bool _animationStarted;

        public CustomIcon()
        {
            InitializeComponent();
        }

        public bool AnimationStarted
        {
            get => _animationStarted;
            set
            {
                if (_animationStarted != value)
                {
                    _animationStarted = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnimationStarted)));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
