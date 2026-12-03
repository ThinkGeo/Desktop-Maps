namespace NauticalChartsViewer.PresentationLib
{
    internal class ArcAngleShape : DAIShape
    {
        private Vertex start;
        private Vertex center;
        private int angle;

        public ArcAngleShape()
            : this(new Vertex(), new Vertex(), 0, 1, new RGBColor())
        {
            
        }

        public ArcAngleShape(Vertex center, Vertex start, int angle)
            : this(center, start, angle, 1, new RGBColor())
        {
            
        }

        public ArcAngleShape(Vertex center, Vertex start, int angle, int width, RGBColor color)
            : base(DAIShapeType.Angle, width, color)
        {
            this.center = center;
            this.start = start;
            this.angle = angle;
        }

        public Vertex Center
        {
            get { return center; }
            set { center = value; }
        }

        public Vertex Start
        {
            get { return start; }
            set { start = value; }
        }

        public int Angle
        {
            get { return angle; }
            set { angle = value; }
        }

        public Vertex GetEndofVertex()
        {
            // The arc ends where the start vertex lands after rotating it around the center by the angle.
            double radians = angle * System.Math.PI / 180;
            double dx = start.X - center.X;
            double dy = start.Y - center.Y;
            int x = (int)System.Math.Round(center.X + dx * System.Math.Cos(radians) - dy * System.Math.Sin(radians));
            int y = (int)System.Math.Round(center.Y + dx * System.Math.Sin(radians) + dy * System.Math.Cos(radians));
            return new Vertex(x, y);
        }
    }
}
