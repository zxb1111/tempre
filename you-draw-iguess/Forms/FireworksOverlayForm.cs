using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace YouDrawIGuess.Forms
{
    public class FireworksOverlayForm : Form
    {
        private readonly Timer _timer;
        private readonly Random _random = new Random();
        private readonly List<FireworkParticle> _particles = new List<FireworkParticle>();
        private int _ticks;

        public FireworksOverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.Black;
            Opacity = 0.08;
            DoubleBuffered = true;

            _timer = new Timer { Interval = 30 };
            _timer.Tick += Timer_Tick;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SpawnBurstWave();
            _timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            _ticks++;
            if (_ticks % 6 == 0 && _ticks < 42)
                SpawnBurstWave();

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Position = new PointF(p.Position.X + p.Velocity.X, p.Position.Y + p.Velocity.Y);
                p.Velocity = new PointF(p.Velocity.X * 0.985f, p.Velocity.Y * 0.985f + 0.12f);
                p.Alpha -= 8;
                p.Life--;
                _particles[i] = p;
                if (p.Life <= 0 || p.Alpha <= 0)
                    _particles.RemoveAt(i);
            }

            if (_ticks > 70 && _particles.Count == 0)
            {
                _timer.Stop();
                Close();
                return;
            }

            Invalidate();
        }

        private void SpawnBurstWave()
        {
            int burstCount = 3 + _random.Next(3);
            for (int burst = 0; burst < burstCount; burst++)
            {
                var center = new PointF(
                    _random.Next(120, Math.Max(121, Width - 120)),
                    _random.Next(80, Math.Max(81, Height - 220)));

                int particleCount = 18 + _random.Next(12);
                for (int i = 0; i < particleCount; i++)
                {
                    double angle = Math.PI * 2 * i / particleCount + _random.NextDouble() * 0.18;
                    float speed = 3f + (float)_random.NextDouble() * 4.5f;
                    _particles.Add(new FireworkParticle
                    {
                        Position = center,
                        Velocity = new PointF((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed),
                        Color = RandomColor(),
                        Alpha = 255,
                        Size = 5f + (float)_random.NextDouble() * 7f,
                        Life = 28 + _random.Next(18),
                        IsStar = _random.Next(3) != 0
                    });
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var p in _particles)
            {
                using (var brush = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, p.Alpha)), p.Color)))
                {
                    if (p.IsStar)
                        DrawStar(e.Graphics, brush, p.Position, p.Size);
                    else
                        e.Graphics.FillEllipse(brush, p.Position.X - p.Size / 2f, p.Position.Y - p.Size / 2f, p.Size, p.Size);
                }
            }
        }

        private static void DrawStar(Graphics g, Brush brush, PointF center, float size)
        {
            var pts = new List<PointF>();
            double outer = size;
            double inner = size * 0.45;
            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2 + i * Math.PI / 5;
                double radius = i % 2 == 0 ? outer : inner;
                pts.Add(new PointF(center.X + (float)(Math.Cos(angle) * radius), center.Y + (float)(Math.Sin(angle) * radius)));
            }
            g.FillPolygon(brush, pts.ToArray());
        }

        private Color RandomColor()
        {
            Color[] palette = { Color.Gold, Color.OrangeRed, Color.DeepSkyBlue, Color.Violet, Color.MediumSpringGreen, Color.HotPink, Color.Aqua };
            return palette[_random.Next(palette.Length)];
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer?.Dispose();
            base.Dispose(disposing);
        }

        private struct FireworkParticle
        {
            public PointF Position { get; set; }
            public PointF Velocity { get; set; }
            public Color Color { get; set; }
            public int Alpha { get; set; }
            public float Size { get; set; }
            public int Life { get; set; }
            public bool IsStar { get; set; }
        }
    }
}
