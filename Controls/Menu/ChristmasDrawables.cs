namespace Raphael.Driver.Controls.Menu
{
    /// <summary>
    /// The pieces of the Christmas menu (U), drawn as in the design
    /// (<c>_meta/design/driver-navigation/round-4.html</c>, «#pU»). Each drawable is a function of
    /// <see cref="Time"/>, in seconds, so one clock per view drives it.
    /// </summary>
    internal abstract class TimedDrawable : IDrawable
    {
        public double Time { get; set; }
        public abstract void Draw(ICanvas canvas, RectF r);

        /// <summary>CSS «ease-in-out» from 1 to <paramref name="low"/> and back over <paramref name="period"/>.</summary>
        protected static float Twinkle(double t, double period, double low)
        {
            var k = ((t % period) + period) % period / period;
            var half = k < .5 ? k * 2 : (1 - k) * 2;
            var eased = half * half * (3 - 2 * half);
            return (float)(1 - (1 - low) * eased);
        }
    }

    /// <summary>The snow that falls over the whole page: 34 flakes, 2 to 6 px, each falling the
    /// height of the page in 7 to 15 s and drifting up to 30 px sideways («.snow i»).</summary>
    internal sealed class SnowDrawable(bool light) : TimedDrawable
    {
        private static readonly (float X, float Size, float Period, float Delay, float Drift)[] Flakes =
            Enumerable.Range(0, 34).Select(k =>
            {
                double R(int n) => (Math.Sin(k * 91.7 + n * 13.3) + 1) / 2;
                return ((float)R(1), (float)(2 + R(2) * 4), (float)(7 + R(3) * 8), (float)(R(4) * 14), (float)((R(5) - .5) * 60));
            }).ToArray();

        public override void Draw(ICanvas canvas, RectF r)
        {
            var fall = Math.Max(r.Height, 720) + 10;
            if (light) canvas.FillColor = Color.FromArgb("#BFD6E6");
            else
            {
                canvas.FillColor = Colors.White.WithAlpha(.85f);
                canvas.SetShadow(SizeF.Zero, 3, Color.FromRgba(150, 180, 200, 204));
            }
            foreach (var f in Flakes)
            {
                var k = (float)(((Time + f.Delay) % f.Period) / f.Period);
                var x = f.X * r.Width + f.Drift * k;
                var y = -10 + fall * k;
                canvas.FillCircle(x + f.Size / 2, y + f.Size / 2, f.Size / 2);
            }
        }
    }

    /// <summary>The snow piled on the bar: a white band with four drifts («.xm::before»).</summary>
    internal sealed class SnowCapDrawable(bool light) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF r)
        {
            // On a light page white snow vanished: a cooler underside, a soft blue shadow and a
            // fine frost edge give it shape there, and stay quiet on the dark themes.
            canvas.SetShadow(new SizeF(0, 2), light ? 4 : 2, light ? Color.FromRgba(40, 80, 110, 90) : Colors.Black.WithAlpha(.25f));
            canvas.SetFillPaint(new LinearGradientPaint(
                [new PaintGradientStop(0, Colors.White), new PaintGradientStop(1, Color.FromArgb(light ? "#DCE8F0" : "#EAF2F7"))],
                new Point(0, 0), new Point(0, 1)), r);
            // The band is 14 high, 4 above the bottom so its shadow shows.
            var top = r.Height - 18;
            var band = new PathF();
            band.AppendRoundedRectangle(new RectF(0, top, r.Width, 14), 12, 12, 6, 6);
            // Four drifts piled on top, a few px higher than the band; nothing hangs below it.
            foreach (var (at, radius) in new[] { (.08f, 9f), (.26f, 11f), (.70f, 10f), (.92f, 9f) })
                band.AppendCircle(r.Width * at, top + radius * .8f, radius);
            // The band alone casts the shadow; the drifts are clipped to it so none hangs below.
            var plain = new PathF();
            plain.AppendRoundedRectangle(new RectF(0, top, r.Width, 14), 12, 12, 6, 6);
            canvas.FillPath(plain);
            canvas.SaveState();
            canvas.SetShadow(SizeF.Zero, 0, Colors.Transparent);
            canvas.ClipRectangle(0, 0, r.Width, top + 14);
            canvas.FillPath(band, WindingMode.NonZero);
            canvas.RestoreState();
            if (light)
            {
                canvas.SetShadow(SizeF.Zero, 0, Colors.Transparent);
                canvas.StrokeColor = Color.FromArgb("#B9CDDA");
                canvas.StrokeSize = .8f;
                canvas.DrawPath(plain);
            }
        }
    }

    /// <summary>
    /// The string of coloured lights along the bar («.xm .lights»): a dark wire that sags between
    /// hooks, and a bulb with its socket at each hook. Each bulb lights up and goes out in turn,
    /// 1.6 s, 0.37 s after the one before; out, it is dark glass with no glow.
    /// </summary>
    internal sealed class LightsDrawable : TimedDrawable
    {
        private static readonly Color[] Colours =
            new[] { "#FF6F61", "#FFD24A", "#5FD38F", "#7CC8E0", "#FF6F61", "#FFD24A", "#5FD38F", "#7CC8E0", "#FF6F61", "#FFD24A", "#5FD38F" }
            .Select(Color.FromArgb).ToArray();
        private static readonly Color Wire = Color.FromArgb("#24313A");

        public override void Draw(ICanvas canvas, RectF r)
        {
            var step = (r.Width - 8) / (Colours.Length - 1);
            float X(int k) => 4 + k * step;
            const float hook = 3, sag = 5;

            // The wire: a swag from hook to hook, past both ends.
            var wire = new PathF();
            wire.MoveTo(-6, hook - 1);
            wire.QuadTo(X(0) - 5, hook + 2, X(0), hook);
            for (var k = 1; k < Colours.Length; k++)
                wire.QuadTo((X(k - 1) + X(k)) / 2, hook + sag * 2, X(k), hook);
            wire.QuadTo(X(Colours.Length - 1) + 5, hook + 2, r.Width + 6, hook - 1);
            canvas.StrokeColor = Wire;
            canvas.StrokeSize = 1.4f;
            canvas.DrawPath(wire);

            for (var k = 0; k < Colours.Length; k++)
            {
                var on = Twinkle(Time + k * .37, 1.6, 0);
                on = on * on * (3 - 2 * on);
                var c = Colours[k];
                var x = X(k);
                // The socket.
                canvas.SetShadow(SizeF.Zero, 0, Colors.Transparent);
                canvas.FillColor = Wire;
                canvas.FillRoundedRectangle(x - 2.2f, hook, 4.4f, 3.4f, 1);
                // The bulb: glowing when on, dark glass when off.
                var glass = Color.FromRgba(
                    c.Red * (.35f + .65f * on), c.Green * (.35f + .65f * on), c.Blue * (.35f + .65f * on), 1f);
                canvas.SetShadow(SizeF.Zero, 9 * on, c.WithAlpha(on));
                canvas.FillColor = glass;
                canvas.FillEllipse(x - 3.2f, hook + 3, 6.4f, 9.5f);
                // A glint.
                canvas.SetShadow(SizeF.Zero, 0, Colors.Transparent);
                canvas.FillColor = Colors.White.WithAlpha(.25f + .5f * on);
                canvas.FillEllipse(x - 1.6f, hook + 4.6f, 1.6f, 2.6f);
            }
        }
    }

    /// <summary>The gold star that jumps to the page in use («.xm .star»).</summary>
    internal sealed class StarDrawable : IDrawable
    {
        internal static readonly PathF Star = PathBuilder.Build("M 12 1.5 L 14.6 8.6 L 22 8.9 L 16.2 13.5 L 18.2 20.8 L 12 16.6 L 5.8 20.8 L 7.8 13.5 L 2 8.9 L 9.4 8.6 Z");

        public void Draw(ICanvas canvas, RectF r)
        {
            canvas.SetShadow(SizeF.Zero, 6, Color.FromArgb("#F2FFD24A"));
            canvas.FillColor = Color.FromArgb("#FFD24A");
            canvas.Scale(r.Width / 24, r.Height / 24);
            canvas.FillPath(Star);
        }
    }

    /// <summary>
    /// The night sky over Bethlehem at the top of All options: stars that twinkle, the star of
    /// Bethlehem and its light, the angel with its halo and wings, and the manger with the Child
    /// on the snow («.nat .sky»). Drawn on the design's 300 x 118 canvas, filling the width.
    /// </summary>
    internal sealed class NativitySkyDrawable : TimedDrawable
    {
        private static readonly Color Gold = Color.FromArgb("#FFD24A");
        private static readonly PathF Bethlehem = PathBuilder.Build("M 232 14 L 234.2 20.6 L 241 20.8 L 235.6 25 L 237.6 31.6 L 232 27.6 L 226.4 31.6 L 228.4 25 L 223 20.8 L 229.8 20.6 Z");
        private static readonly PathF Beams = PathBuilder.Build("M232 30L196 104M232 30l38 74");
        private static readonly PathF AngelBody = PathBuilder.Build("M22 18c-8 0-11 22-12 34h24c-1-12-4-34-12-34z");
        private static readonly PathF AngelWings = PathBuilder.Build("M17 24C6 16-2 22-6 34c8-4 14-4 22-2zM27 24c11-8 19-2 23 10-8-4-14-4-22-2z");
        private static readonly PathF MangerLegs = PathBuilder.Build("M0 26l10-18h44l10 18");
        private static readonly PathF MangerBox = PathBuilder.Build("M8 10h48l-6 10H14z");
        private static readonly PathF Hay = PathBuilder.Build("M12 9c6-4 34-4 40 0");
        private static readonly PathF Ground = PathBuilder.Build("M0 106c40-10 80-8 120-2s100 6 180-4V118H0z");

        public override void Draw(ICanvas canvas, RectF r)
        {
            // preserveAspectRatio="xMidYMid slice"
            var s = Math.Max(r.Width / 300, r.Height / 118);
            canvas.Translate((r.Width - 300 * s) / 2, (r.Height - 118 * s) / 2);
            canvas.Scale(s, s);

            for (var k = 0; k < 22; k++)
            {
                // One star in three twinkles, 2.2 s, each 0.3 s ahead of the one before.
                canvas.FillColor = Colors.White.WithAlpha(k % 3 == 0 ? Twinkle(Time + k * .3, 2.2, .35) : 1);
                canvas.FillCircle((k * 53) % 300, (k * 37) % 70 + 4, k % 4 != 0 ? .9f : 1.4f);
            }

            canvas.FillColor = Gold;
            canvas.FillPath(Bethlehem);
            canvas.StrokeColor = Gold.WithAlpha(.22f);
            canvas.StrokeSize = 10;
            canvas.DrawPath(Beams);

            canvas.SaveState();
            canvas.Translate(60, 22);
            canvas.StrokeColor = Gold;
            canvas.StrokeSize = 2;
            canvas.DrawEllipse(13, -1, 18, 6);
            canvas.FillColor = Color.FromArgb("#FDF6E7");
            canvas.FillCircle(22, 12, 6);
            canvas.FillColor = Colors.White;
            canvas.FillPath(AngelBody);
            canvas.FillColor = Color.FromArgb("#DCEBF5");
            canvas.FillPath(AngelWings);
            canvas.RestoreState();

            canvas.SaveState();
            canvas.Translate(118, 74);
            canvas.StrokeColor = Color.FromArgb("#C69C6D");
            canvas.StrokeSize = 3;
            canvas.DrawPath(MangerLegs);
            canvas.FillColor = Color.FromArgb("#8B5E3C");
            canvas.FillPath(MangerBox);
            canvas.StrokeColor = Color.FromArgb("#F2D47A");
            canvas.DrawPath(Hay);
            canvas.FillColor = Color.FromArgb("#FDF6E7");
            canvas.FillCircle(32, 4, 4.4f);
            canvas.StrokeColor = Gold.WithAlpha(.8f);
            canvas.StrokeSize = 1.6f;
            canvas.DrawCircle(32, 4, 8);
            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 4;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawLine(26, 9, 38, 9);
            canvas.RestoreState();

            canvas.FillColor = Colors.White;
            canvas.FillPath(Ground);
        }
    }
}
