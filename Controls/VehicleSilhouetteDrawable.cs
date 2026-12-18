using Raphael.Driver.Services;

namespace Raphael.Driver.Controls
{
    /// <summary>
    /// The minimal outline of a van seen from one side, for the guided vehicle photos (RE-065):
    /// FRONT, BACK, RIGHT, LEFT or INTERIOR. The part to frame is drawn in the accent colour, the
    /// rest in a thin line, so the driver sees at a glance which photo comes next.
    /// </summary>
    public sealed class VehicleSilhouetteDrawable : IDrawable
    {
        public string View { get; set; } = "FRONT";

        public void Draw(ICanvas c, RectF r)
        {
            var ink = ThemeManager.GetColor("InkColor", Colors.Black);
            var accent = ThemeManager.GetColor("AccentColor", Color.FromArgb("#C2362F"));

            // Everything is drawn on a 100 x 60 board, centred and scaled to fit.
            var scale = Math.Min(r.Width / 100f, r.Height / 60f);
            c.SaveState();
            c.Translate(r.Center.X - 50 * scale, r.Center.Y - 30 * scale);
            c.Scale(scale, scale);
            c.StrokeLineJoin = LineJoin.Round;
            c.StrokeLineCap = LineCap.Round;

            switch (View)
            {
                case "FRONT": Front(c, accent, ink, rear: false); break;
                case "BACK": Front(c, accent, ink, rear: true); break;
                case "RIGHT": Side(c, accent, ink, facingRight: true); break;
                case "LEFT": Side(c, accent, ink, facingRight: false); break;
                // RE-119: the official guide.
                case "FRONT_DRIVER": Corner(c, accent, ink, rear: false); break;
                case "REAR_PASSENGER": Corner(c, accent, ink, rear: true); break;
                case "DASHBOARD": Dashboard(c, accent, ink); break;
                case "SAFETY_KIT": SafetyKit(c, accent, ink); break;
                default: Interior(c, accent, ink); break;
            }
            c.RestoreState();
        }

        /// <summary>The van head-on (or from behind): body, windscreen, lights, wheels.</summary>
        private static void Front(ICanvas c, Color accent, Color ink, bool rear)
        {
            c.StrokeColor = accent;
            c.StrokeSize = 2.4f;
            var body = new PathF();
            body.MoveTo(24, 50); body.LineTo(24, 18); body.CurveTo(24, 10, 30, 6, 38, 6);
            body.LineTo(62, 6); body.CurveTo(70, 6, 76, 10, 76, 18); body.LineTo(76, 50); body.Close();
            c.DrawPath(body);

            c.StrokeSize = 1.6f;
            if (rear)
            {
                c.DrawLine(50, 9, 50, 48);                          // the two rear doors
                c.DrawRoundedRectangle(29, 11, 18, 14, 2);
                c.DrawRoundedRectangle(53, 11, 18, 14, 2);
            }
            else
            {
                c.DrawRoundedRectangle(29, 10, 42, 16, 3);           // windscreen
                c.DrawRoundedRectangle(38, 33, 24, 7, 2);            // grille
            }

            c.FillColor = accent;
            c.FillRoundedRectangle(27, 31, 8, 5, 1.5f);              // lights
            c.FillRoundedRectangle(65, 31, 8, 5, 1.5f);

            c.StrokeColor = ink;
            c.StrokeSize = 1.2f;
            c.DrawLine(14, 56, 86, 56);                              // the ground
            c.FillColor = ink;
            c.FillRoundedRectangle(27, 50, 9, 6, 2);                 // wheels
            c.FillRoundedRectangle(64, 50, 9, 6, 2);
        }

        /// <summary>The van side-on, nose towards <paramref name="facingRight"/>.</summary>
        private static void Side(ICanvas c, Color accent, Color ink, bool facingRight)
        {
            c.SaveState();
            if (!facingRight) { c.Translate(100, 0); c.Scale(-1, 1); }

            c.StrokeColor = accent;
            c.StrokeSize = 2.4f;
            var body = new PathF();
            body.MoveTo(8, 46); body.LineTo(8, 14); body.CurveTo(8, 10, 11, 8, 15, 8);
            body.LineTo(66, 8); body.LineTo(80, 24); body.LineTo(90, 26);
            body.CurveTo(93, 27, 94, 29, 94, 32); body.LineTo(94, 46); body.Close();
            c.DrawPath(body);

            c.StrokeSize = 1.6f;
            c.DrawRoundedRectangle(14, 13, 16, 10, 2);               // windows
            c.DrawRoundedRectangle(34, 13, 16, 10, 2);
            var front = new PathF();
            front.MoveTo(55, 13); front.LineTo(66, 13); front.LineTo(76, 24); front.LineTo(55, 24); front.Close();
            c.DrawPath(front);
            c.DrawLine(53, 10, 53, 44);                              // the sliding door

            c.StrokeColor = ink;
            c.StrokeSize = 1.2f;
            c.DrawLine(2, 56, 98, 56);
            c.FillColor = ink;
            c.FillCircle(24, 48, 8);
            c.FillCircle(78, 48, 8);
            c.FillColor = ThemeManager.GetColor("PageBackgroundColor", Colors.White);
            c.FillCircle(24, 48, 3.5f);
            c.FillCircle(78, 48, 3.5f);
            c.RestoreState();
        }

        /// <summary>
        /// The van from a corner (RE-119): one end and one side in the same photo. The front and the
        /// driver side, or, mirrored, the rear doors and the passenger side.
        /// </summary>
        private static void Corner(ICanvas c, Color accent, Color ink, bool rear)
        {
            c.SaveState();
            if (rear) { c.Translate(100, 0); c.Scale(-1, 1); }

            c.StrokeColor = accent;
            c.StrokeSize = 2.4f;
            var face = new PathF();                                  // the end, seen at an angle
            face.MoveTo(10, 20); face.LineTo(30, 12); face.LineTo(30, 50); face.LineTo(10, 46); face.Close();
            c.DrawPath(face);
            var side = new PathF();                                  // the side, going away
            side.MoveTo(30, 12); side.LineTo(84, 12); side.LineTo(90, 18); side.LineTo(90, 46); side.LineTo(30, 50);
            c.DrawPath(side);

            c.StrokeSize = 1.6f;
            if (rear) c.DrawLine(20, 17, 20, 48);                    // the two rear doors
            else
            {
                var screen = new PathF();                            // windscreen
                screen.MoveTo(12, 22); screen.LineTo(28, 16); screen.LineTo(28, 28); screen.LineTo(12, 32); screen.Close();
                c.DrawPath(screen);
            }
            c.DrawRoundedRectangle(36, 16, 14, 9, 2);                // side windows
            c.DrawRoundedRectangle(54, 16, 14, 9, 2);
            c.DrawRoundedRectangle(72, 16, 12, 9, 2);

            c.FillColor = accent;
            c.FillRoundedRectangle(12, 36, 6, 4, 1.5f);              // light

            c.StrokeColor = ink;
            c.StrokeSize = 1.2f;
            c.DrawLine(4, 57, 96, 57);
            c.FillColor = ink;
            c.FillCircle(42, 50, 6.5f);
            c.FillCircle(80, 48, 6.5f);
            c.RestoreState();
        }

        /// <summary>The dashboard with the engine on (RE-119): the odometer and a warning light.</summary>
        private static void Dashboard(ICanvas c, Color accent, Color ink)
        {
            c.StrokeColor = ink;
            c.StrokeSize = 1.2f;
            c.DrawRoundedRectangle(8, 10, 84, 34, 8);                // the panel

            c.StrokeColor = accent;
            c.StrokeSize = 2.2f;
            c.DrawCircle(34, 27, 12);                                // speedometer
            c.DrawCircle(66, 27, 12);                                // tachometer
            c.DrawLine(34, 27, 42, 20);
            c.DrawLine(66, 27, 60, 19);
            c.StrokeSize = 1.4f;
            c.DrawRoundedRectangle(27, 31, 14, 5, 1);                // the odometer, to be readable

            c.FillColor = accent;
            c.FillCircle(50, 16, 2.5f);                              // a warning light

            c.StrokeColor = ink;
            c.StrokeSize = 2f;
            c.DrawArc(30, 40, 40, 30, 20, 160, false, false);        // the steering wheel
        }

        /// <summary>The safety equipment together (RE-119): triangle, first aid kit, extinguisher, flashlight.</summary>
        private static void SafetyKit(ICanvas c, Color accent, Color ink)
        {
            c.StrokeColor = accent;
            c.StrokeSize = 2.2f;
            var triangle = new PathF();                              // reflective triangle
            triangle.MoveTo(6, 48); triangle.LineTo(18, 24); triangle.LineTo(30, 48); triangle.Close();
            c.DrawPath(triangle);

            c.DrawRoundedRectangle(36, 26, 26, 22, 3);               // first aid kit
            c.FillColor = accent;
            c.FillRectangle(47, 30, 4, 14);
            c.FillRectangle(42, 35, 14, 4);

            c.DrawRoundedRectangle(68, 22, 10, 26, 4);               // fire extinguisher
            c.DrawLine(73, 22, 73, 16); c.DrawLine(73, 16, 79, 14);

            c.StrokeColor = ink;
            c.StrokeSize = 1.6f;
            c.DrawRoundedRectangle(84, 34, 12, 6, 2);                // flashlight
            c.DrawLine(4, 52, 96, 52);
        }

        /// <summary>Inside, from the back doors: the seats and the wheelchair space.</summary>
        private static void Interior(ICanvas c, Color accent, Color ink)
        {
            c.StrokeColor = ink;
            c.StrokeSize = 1.2f;
            var shell = new PathF();
            shell.MoveTo(10, 56); shell.LineTo(22, 8); shell.LineTo(78, 8); shell.LineTo(90, 56);
            c.DrawPath(shell);
            c.DrawLine(22, 8, 30, 20); c.DrawLine(78, 8, 70, 20);
            c.DrawLine(30, 20, 70, 20);

            c.StrokeColor = accent;
            c.StrokeSize = 2.2f;
            // Two seats on each side.
            foreach (var x in new[] { 20f, 32f })
            {
                c.DrawRoundedRectangle(x, 30, 10, 12, 2);
                c.DrawRoundedRectangle(x, 24, 10, 6, 2);
            }
            foreach (var x in new[] { 58f, 70f })
            {
                c.DrawRoundedRectangle(x, 30, 10, 12, 2);
                c.DrawRoundedRectangle(x, 24, 10, 6, 2);
            }
            // The wheelchair space in the middle.
            c.StrokeSize = 1.8f;
            c.DrawCircle(50, 44, 7);
            c.DrawLine(46, 30, 46, 40); c.DrawLine(46, 34, 54, 34);
            c.DrawCircle(46, 27, 2);
        }
    }
}
