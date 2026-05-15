using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace YouDrawIGuess.Controls
{
    public class DrawingPanel : Panel
    {
        private bool _isDrawing;
        private Point _lastPoint;
        private readonly List<List<DrawingSegment>> _history = new List<List<DrawingSegment>>();
        private readonly List<DrawingSegment> _currentStroke = new List<DrawingSegment>();
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly Timer _effectTimer = new Timer { Interval = 30 };
        private readonly Random _random = new Random();
        private Color _currentColor = Color.Black;
        private float _currentWidth = 3;
        private bool _isEraser;
        private bool _isRoundBrush = true;
        private Color _backgroundColor = Color.White;
        private int _opacity = 255;
        private bool _isColorPicker;
        private Bitmap _canvas;
        private Graphics _canvasGraphics;

        public DrawingPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            ResizeRedraw = true;
            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            Resize += OnResize;
            _effectTimer.Tick += EffectTimer_Tick;
            CreateCanvas();
        }

        private void CreateCanvas()
        {
            if (Width <= 0 || Height <= 0) return;
            _canvas?.Dispose();
            _canvasGraphics?.Dispose();
            _canvas = new Bitmap(Width, Height);
            _canvasGraphics = Graphics.FromImage(_canvas);
            _canvasGraphics.SmoothingMode = SmoothingMode.AntiAlias;
            _canvasGraphics.Clear(_backgroundColor);
        }

        private void OnResize(object sender, EventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            Bitmap oldCanvas = _canvas;
            Graphics oldGraphics = _canvasGraphics;
            _canvas = new Bitmap(Width, Height);
            _canvasGraphics = Graphics.FromImage(_canvas);
            _canvasGraphics.SmoothingMode = SmoothingMode.AntiAlias;
            _canvasGraphics.Clear(_backgroundColor);
            if (oldCanvas != null)
            {
                _canvasGraphics.DrawImage(oldCanvas, 0, 0);
                oldCanvas.Dispose();
                oldGraphics?.Dispose();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_canvas != null) e.Graphics.DrawImage(_canvas, 0, 0);
            if (_particles.Count == 0) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var p in _particles)
            {
                using (var brush = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, p.Alpha)), p.Color)))
                {
                    if (p.IsStar) DrawStar(e.Graphics, brush, p.Position, p.Size);
                    else e.Graphics.FillEllipse(brush, p.Position.X - p.Size / 2f, p.Position.Y - p.Size / 2f, p.Size, p.Size);
                }
            }
        }

        public void SetPenColor(Color color) { _currentColor = color; _isEraser = false; _isColorPicker = false; Cursor = Cursors.Default; }
        public void SetPenWidth(int width) { _currentWidth = width; }
        public void SetEraser(bool enabled) { _isEraser = enabled; _isColorPicker = false; Cursor = Cursors.Default; }
        public void SetBrushStyle(bool isRound) { _isRoundBrush = isRound; }
        public void SetOpacity(int opacity) { _opacity = Math.Max(0, Math.Min(255, opacity)); }
        public int GetOpacity() => _opacity;
        public void EnableColorPicker() { _isColorPicker = true; _isEraser = false; Cursor = Cursors.Cross; MessageBox.Show("取色器已启动\n\n点击屏幕上任意位置即可吸取颜色", "取色器", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        public bool IsColorPickerMode() => _isColorPicker;
        public void Clear() { _history.Clear(); _currentStroke.Clear(); _particles.Clear(); _effectTimer.Stop(); if (_canvasGraphics != null) { _canvasGraphics.Clear(_backgroundColor); Invalidate(); } }
        public void Undo() { if (_history.Count > 0) { _history.RemoveAt(_history.Count - 1); RedrawAllStrokes(); } }

        public bool SaveImage(string filePath)
        {
            try { if (_canvas == null) return false; _canvas.Save(filePath, System.Drawing.Imaging.ImageFormat.Png); return true; }
            catch (Exception ex) { MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); return false; }
        }

        public void SaveAsImage()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "PNG图片|*.png|JPEG图片|*.jpg|所有文件|*.*";
                sfd.DefaultExt = "png";
                sfd.FileName = $"画作_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                if (sfd.ShowDialog() == DialogResult.OK && SaveImage(sfd.FileName))
                    MessageBox.Show($"画作已保存到:\n{sfd.FileName}", "保存成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        public void SetBackgroundColor(Color color) { _backgroundColor = color; RedrawAllStrokes(); Refresh(); Invalidate(); }
        public Color GetBackgroundColor() => _backgroundColor;
        public Color GetCurrentColor() => _isEraser ? _backgroundColor : _currentColor;
        public float GetCurrentWidth() => _currentWidth;
        public bool IsEraserMode() => _isEraser;
        public bool IsRoundBrush() => _isRoundBrush;

        public void PlayVictoryAnimation()
        {
            _particles.Clear();
            for (int burst = 0; burst < 5; burst++)
            {
                PointF center = new PointF(_random.Next(80, Math.Max(81, Width - 80)), _random.Next(60, Math.Max(61, Height - 160)));
                for (int i = 0; i < 18; i++)
                {
                    double angle = (Math.PI * 2 / 18) * i + _random.NextDouble() * 0.25;
                    float speed = 3f + (float)_random.NextDouble() * 4f;
                    _particles.Add(new Particle { Position = center, Velocity = new PointF((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed), Color = GetRandomCelebrationColor(), Alpha = 255, Size = 6f + (float)_random.NextDouble() * 6f, Life = 28 + _random.Next(12), IsStar = _random.Next(2) == 0 });
                }
            }
            _effectTimer.Start();
            Invalidate();
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) { _isDrawing = true; _lastPoint = e.Location; _currentStroke.Clear(); }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDrawing || !Enabled) return;
            Color drawColor = _isEraser ? _backgroundColor : Color.FromArgb(_opacity, _currentColor);
            if (_isRoundBrush) DrawRoundBrush(_lastPoint, e.Location, drawColor, _currentWidth); else DrawSquareBrush(_lastPoint, e.Location, drawColor, _currentWidth);
            _currentStroke.Add(new DrawingSegment { Start = _lastPoint, End = e.Location, Color = drawColor, Width = _currentWidth, IsRoundBrush = _isRoundBrush });
            _lastPoint = e.Location;
            Invalidate();
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            if (_isDrawing && _currentStroke.Count > 0) _history.Add(new List<DrawingSegment>(_currentStroke));
            _currentStroke.Clear();
            _isDrawing = false;
        }

        private void DrawRoundBrush(Point start, Point end, Color color, float width)
        {
            using (Pen pen = new Pen(color, width))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                _canvasGraphics.DrawLine(pen, start, end);
            }
            using (SolidBrush brush = new SolidBrush(color))
            {
                float radius = width / 2;
                _canvasGraphics.FillEllipse(brush, end.X - radius, end.Y - radius, width, width);
            }
        }

        private void DrawSquareBrush(Point start, Point end, Color color, float width)
        {
            using (Pen pen = new Pen(color, width))
            {
                pen.StartCap = LineCap.Flat; pen.EndCap = LineCap.Flat; pen.LineJoin = LineJoin.Miter;
                _canvasGraphics.DrawLine(pen, start, end);
            }
            using (SolidBrush brush = new SolidBrush(color))
            {
                float half = width / 2;
                _canvasGraphics.FillRectangle(brush, end.X - half, end.Y - half, width, width);
            }
        }

        private void RedrawAllStrokes()
        {
            if (_canvasGraphics == null) return;
            _canvasGraphics.Clear(_backgroundColor);
            foreach (var stroke in _history)
                foreach (var segment in stroke)
                    if (segment.IsRoundBrush) DrawRoundBrush(segment.Start, segment.End, segment.Color, segment.Width); else DrawSquareBrush(segment.Start, segment.End, segment.Color, segment.Width);
            foreach (var segment in _currentStroke)
                if (segment.IsRoundBrush) DrawRoundBrush(segment.Start, segment.End, segment.Color, segment.Width); else DrawSquareBrush(segment.Start, segment.End, segment.Color, segment.Width);
            Invalidate();
        }

        private void EffectTimer_Tick(object sender, EventArgs e)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Position = new PointF(p.Position.X + p.Velocity.X, p.Position.Y + p.Velocity.Y);
                p.Velocity = new PointF(p.Velocity.X * 0.98f, p.Velocity.Y * 0.98f + 0.12f);
                p.Alpha -= 10; p.Life--; _particles[i] = p;
                if (p.Life <= 0 || p.Alpha <= 0) _particles.RemoveAt(i);
            }
            if (_particles.Count == 0) _effectTimer.Stop();
            Invalidate();
        }

        private static void DrawStar(Graphics g, Brush brush, PointF center, float size)
        {
            var pts = new List<PointF>();
            double outer = size, inner = size * 0.45;
            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2 + i * Math.PI / 5;
                double radius = i % 2 == 0 ? outer : inner;
                pts.Add(new PointF(center.X + (float)(Math.Cos(angle) * radius), center.Y + (float)(Math.Sin(angle) * radius)));
            }
            g.FillPolygon(brush, pts.ToArray());
        }

        private Color GetRandomCelebrationColor()
        {
            Color[] palette = { Color.Gold, Color.HotPink, Color.DeepSkyBlue, Color.MediumSpringGreen, Color.Orange, Color.Violet };
            return palette[_random.Next(palette.Length)];
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _effectTimer?.Dispose(); _canvasGraphics?.Dispose(); _canvas?.Dispose(); }
            base.Dispose(disposing);
        }
    }

    public class DrawingSegment
    {
        public Point Start { get; set; }
        public Point End { get; set; }
        public Color Color { get; set; }
        public float Width { get; set; }
        public bool IsRoundBrush { get; set; }
    }

    internal struct Particle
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
