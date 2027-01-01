using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SentinelPath.Desktop;

// Рисунок в собственной системе координат 480 × 340 масштабируется вместе с окном.
internal sealed class WelcomeArt : Control
{
    internal WelcomeArt()
    {
        Width = 480;
        Height = 340;
    }

    internal static LinearGradientBrush Gradient(string start, string end) => new()
    {
        StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight,
        GradientStops = new GradientStops { new(Color.Parse(start), 0), new(Color.Parse(end), 1) }
    };

    public override void Render(DrawingContext context)
    {
        void Shape(string path, IBrush color) => context.DrawGeometry(color, null, Geometry.Parse(path));
        void Dot(double x, double y, double size, string color) =>
            context.DrawEllipse(Brush.Parse(color), null, new Point(x, y), size, size);
        void Orbit(double x, double y, double angle, double width, double height)
        {
            using var rotation = context.PushTransform(Matrix.CreateRotation(angle, new Point(x, y)));
            context.DrawEllipse(null, new Pen(Brush.Parse("#49E4EDFF"), 1.25), new Point(x, y), width, height);
        }

        Orbit(240, 166, -.37, 223, 110);
        Orbit(240, 166, .39, 206, 119);
        Dot(64, 269, 6, "#94E3FF");
        Dot(396, 98, 5, "#DECCFF");
        Dot(98, 41, 3, "#C8C3FF");
        Dot(405, 263, 3, "#9FCBFF");
        Dot(32, 167, 3, "#E3F3FF");
        Shape("M350 20Q350 36 367 36Q350 36 350 53Q350 36 333 36Q350 36 350 20", Brushes.White);
        Shape("M80 174Q80 185 91 185Q80 185 80 196Q80 185 69 185Q80 185 80 174", Brushes.White);
        Shape("M214 286Q214 299 227 299Q214 299 214 312Q214 299 201 299Q214 299 214 286", Brush.Parse("#99F0FF"));

        Shape("M113 103Q111 86 130 83L184 74Q195 72 202 80L220 95L322 79Q339 77 341 94L363 221L140 256Z",
            Gradient("#B1DFFF", "#6FA2FF"));
        Shape("M119 115Q117 99 134 96L193 86L217 104L327 87Q342 85 344 102L362 220L140 257Z",
            Gradient("#397FEB", "#5345E9"));
        Shape("M160 98L278 49Q289 45 294 57L343 179L208 231Z", Gradient("#F6FAFF", "#ACC8FF"));
        Shape("M143 119Q142 105 156 103L310 78Q322 76 324 89L340 203L158 229Z", Gradient("#FFFFFF", "#E0EEFF"));
        Shape("M169 119L251 106L252 113L170 126Z M171 135L290 116L291 123L172 142Z", Brush.Parse("#ADBEFA"));

        Shape("M125 159Q121 145 137 142L343 108Q362 106 366 122L384 224Q387 242 369 245L170 277Q154 280 150 264Z",
            Gradient("#80DBFF", "#4D84F8"));
        Shape("M126 162Q124 149 140 146L343 112Q359 110 363 125L383 226Q386 240 367 243L170 275Q155 277 152 262Z",
            Gradient("#7FD9FF", "#436AF3"));
        Shape("M270 206L328 176L388 195L393 226Q400 286 345 319Q283 306 275 252Z", Brush.Parse("#4C2F2C9A"));
        Shape("M263 193L324 163L384 184L387 219Q391 272 336 304Q276 285 269 233Z", Gradient("#FFFFFF", "#BBD8FF"));
        Shape("M274 199L325 174L374 191L377 220Q380 264 334 292Q285 274 279 231Z", Gradient("#544DF1", "#28279F"));
        Shape("M301 228L311 218L325 231L348 202L360 211L326 253Z", Brushes.White);
    }
}
