using System;
using ThinkGeo.Core;

namespace NauticalChartsViewer.PresentationLib
{
    public class ColorEntry
    {
        private string token;
        private string name;
        private GeoColor color;

        public ColorEntry()
        { }

        public ColorEntry(string token, Int16 red, Int16 green, Int16 blue)
            : this(token, string.Empty, red, green, blue)
        {
        }

        public ColorEntry(string token, string name, Int16 red, Int16 green, Int16 blue)
        {
            this.Token = token;
            this.Name = name;
            this.Color = GeoColor.FromArgb(255, (byte)red, (byte)green, (byte)blue);
        }

        public string Token
        {
            get { return token; }
            set { token = value; }
        }

        public string Name
        {
            get { return name; }
            set { name = value; }
        }

        public GeoColor Color
        {
            get { return color; }
            set { color = value; }
        }

    }
}