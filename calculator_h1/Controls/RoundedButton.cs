using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace calculator_h1.Controls
{
    public sealed class RoundedButton : Button
    {
        private readonly Timer animationTimer;
        private Color normalBackColor;
        private Color hoverBackColor;
        private Color pressedBackColor;
        private Color borderColor;
        private Color animatedBackColor;
        private Color targetBackColor;
        private Color disabledBackColor;
        private Color disabledForeColor;
        private int cornerRadius = 8;
        private int borderThickness;
        private int animationStep;

        public RoundedButton()
        {
            SetStyle(
                ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw,
                true);
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            TabStop = false;
            Cursor = Cursors.Hand;

            normalBackColor = Color.FromArgb(59, 59, 59);
            hoverBackColor = Color.FromArgb(72, 72, 72);
            pressedBackColor = Color.FromArgb(86, 86, 86);
            borderColor = Color.Transparent;
            disabledBackColor = Color.FromArgb(32, 32, 32);
            disabledForeColor = Color.FromArgb(94, 94, 94);
            animatedBackColor = normalBackColor;
            targetBackColor = normalBackColor;

            animationTimer = new Timer();
            animationTimer.Interval = 15;
            animationTimer.Tick += AnimationTimer_Tick;
        }

        [Category("Appearance")]
        public int CornerRadius
        {
            get { return cornerRadius; }
            set
            {
                cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        [Category("Appearance")]
        public Color NormalBackColor
        {
            get { return normalBackColor; }
            set
            {
                normalBackColor = value;
                SetTargetColor(value, false);
                Invalidate();
            }
        }

        [Category("Appearance")]
        public Color HoverBackColor
        {
            get { return hoverBackColor; }
            set { hoverBackColor = value; }
        }

        [Category("Appearance")]
        public Color PressedBackColor
        {
            get { return pressedBackColor; }
            set { pressedBackColor = value; }
        }

        [Category("Appearance")]
        public Color BorderColor
        {
            get { return borderColor; }
            set
            {
                borderColor = value;
                Invalidate();
            }
        }

        [Category("Appearance")]
        public int BorderThickness
        {
            get { return borderThickness; }
            set
            {
                borderThickness = Math.Max(0, value);
                Invalidate();
            }
        }

        [Category("Appearance")]
        public Color DisabledBackColor
        {
            get { return disabledBackColor; }
            set
            {
                disabledBackColor = value;
                Invalidate();
            }
        }

        [Category("Appearance")]
        public Color DisabledForeColor
        {
            get { return disabledForeColor; }
            set
            {
                disabledForeColor = value;
                Invalidate();
            }
        }

        private bool isPressed;

        private bool IsMouseOver
        {
            get { return ClientRectangle.Contains(PointToClient(Cursor.Position)); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            SetTargetColor(hoverBackColor, true);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!isPressed)
            {
                SetTargetColor(normalBackColor, true);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isPressed = true;
                SetTargetColor(pressedBackColor, true);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (isPressed)
            {
                isPressed = false;
                SetTargetColor(IsMouseOver ? hoverBackColor : normalBackColor, true);
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                animationTimer.Stop();
                animatedBackColor = Blend(normalBackColor, BackColor, 0.35);
            }
            else
            {
                animatedBackColor = normalBackColor;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color parentBackColor = Parent != null ? Parent.BackColor : BackColor;
            using (SolidBrush parentBrush = new SolidBrush(parentBackColor))
            {
                e.Graphics.FillRectangle(parentBrush, ClientRectangle);
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle bounds = new Rectangle(
                1,
                1,
                Math.Max(0, ClientRectangle.Width - 2),
                Math.Max(0, ClientRectangle.Height - 2));
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            int radius = Math.Min(cornerRadius, Math.Min(bounds.Width, bounds.Height) / 2);
            using (GraphicsPath path = CreateRoundedPath(bounds, radius))
            using (SolidBrush backgroundBrush = new SolidBrush(Enabled ? animatedBackColor : disabledBackColor))
            {
                e.Graphics.FillPath(backgroundBrush, path);

                if (borderThickness > 0)
                {
                    using (Pen borderPen = new Pen(borderColor, borderThickness))
                    {
                        borderPen.Alignment = PenAlignment.Inset;
                        e.Graphics.DrawPath(borderPen, path);
                    }
                }
            }

            Color textColor = Enabled ? ForeColor : disabledForeColor;
            TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
            switch (TextAlign)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.BottomLeft:
                    flags |= TextFormatFlags.Left;
                    break;
                case ContentAlignment.TopRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.BottomRight:
                    flags |= TextFormatFlags.Right;
                    break;
                default:
                    flags |= TextFormatFlags.HorizontalCenter;
                    break;
            }

            switch (TextAlign)
            {
                case ContentAlignment.TopLeft:
                case ContentAlignment.TopCenter:
                case ContentAlignment.TopRight:
                    flags |= TextFormatFlags.Top;
                    break;
                case ContentAlignment.BottomLeft:
                case ContentAlignment.BottomCenter:
                case ContentAlignment.BottomRight:
                    flags |= TextFormatFlags.Bottom;
                    break;
                default:
                    flags |= TextFormatFlags.VerticalCenter;
                    break;
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, textColor, flags);
        }

        protected override bool ShowFocusCues
        {
            get { return false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Stop();
                animationTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void SetTargetColor(Color color, bool animate)
        {
            targetBackColor = color;
            animationStep = 0;
            if (!animate || !IsHandleCreated)
            {
                animationTimer.Stop();
                animatedBackColor = color;
                Invalidate();
                return;
            }

            animationTimer.Start();
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            animationStep++;
            double progress = Math.Min(1.0, animationStep / 6.0);
            animatedBackColor = Blend(animatedBackColor, targetBackColor, progress);
            Invalidate();
            if (progress >= 1.0)
            {
                animationTimer.Stop();
            }
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius == 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int diameter = radius * 2;
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color Blend(Color from, Color to, double progress)
        {
            progress = Math.Max(0, Math.Min(1, progress));
            return Color.FromArgb(
                from.A + (int)((to.A - from.A) * progress),
                from.R + (int)((to.R - from.R) * progress),
                from.G + (int)((to.G - from.G) * progress),
                from.B + (int)((to.B - from.B) * progress));
        }
    }
}
