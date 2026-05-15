using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace YouDrawIGuess.Controls
{
    // 1. 绘图辅助工具：处理圆角路径
    public static class GraphicsHelper
    {
        public static GraphicsPath GetRoundRectPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            // 确保半径不会超过矩形的一半
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // 2. 圆角动画按钮
    public class ModernButton : Button
    {
        private Timer _timer;
        private float _hoverOpacity = 0; // 0 到 1 的过渡值
        private bool _isHovering = false;

        public int BorderRadius { get; set; } = 15;
        public Color HoverColor { get; set; } = Color.FromArgb(40, Color.White); // 悬停时的亮光颜色

        public ModernButton()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.Cursor = Cursors.Hand;
            this.DoubleBuffered = true;

            _timer = new Timer { Interval = 15 };
            _timer.Tick += (s, e) => {
                if (_isHovering && _hoverOpacity < 1.0f) _hoverOpacity += 0.15f;
                else if (!_isHovering && _hoverOpacity > 0f) _hoverOpacity -= 0.15f;
                else _timer.Stop();
                this.Invalidate(); // 触发重绘
            };
        }

        protected override void OnMouseEnter(EventArgs e) { _isHovering = true; _timer.Start(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _isHovering = false; _timer.Start(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width, Height);

            using (GraphicsPath path = GraphicsHelper.GetRoundRectPath(rect, BorderRadius))
            {
                this.Region = new Region(path); // 关键：裁剪圆角边缘

                // 绘制基础背景
                using (SolidBrush brush = new SolidBrush(this.Enabled ? BackColor : Color.LightGray))
                    pevent.Graphics.FillPath(brush, path);

                // 绘制悬停渐变动画层
                if (_hoverOpacity > 0)
                {
                    int alpha = (int)(_hoverOpacity * 100); // 最大透明度100
                    using (SolidBrush hoverBrush = new SolidBrush(Color.FromArgb(alpha, HoverColor)))
                        pevent.Graphics.FillPath(hoverBrush, path);
                }

                // 绘制文字
                TextRenderer.DrawText(pevent.Graphics, Text, Font, rect, ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // 3. 圆角面板 (用于包裹容器)
    public class ModernPanel : Panel
    {
        public int BorderRadius { get; set; } = 20;

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath path = GraphicsHelper.GetRoundRectPath(rect, BorderRadius))
            {
                this.Region = new Region(path);
                using (SolidBrush brush = new SolidBrush(BackColor))
                    e.Graphics.FillPath(brush, path);
            }
        }
    }
}
