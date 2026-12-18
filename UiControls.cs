using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GameResolutionManager
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 13, 18);
        public static readonly Color Sidebar = Color.FromArgb(16, 19, 27);
        public static readonly Color Card = Color.FromArgb(21, 25, 36);
        public static readonly Color CardHover = Color.FromArgb(26, 31, 44);
        public static readonly Color Input = Color.FromArgb(13, 17, 25);
        public static readonly Color Border = Color.FromArgb(35, 42, 58);
        public static readonly Color BorderSoft = Color.FromArgb(28, 34, 48);
        public static readonly Color Text = Color.FromArgb(236, 238, 245);
        public static readonly Color Muted = Color.FromArgb(139, 147, 167);
        public static readonly Color MutedDark = Color.FromArgb(96, 104, 124);
        public static readonly Color Accent = Color.FromArgb(124, 92, 255);
        public static readonly Color AccentHover = Color.FromArgb(143, 115, 255);
        public static readonly Color AccentDark = Color.FromArgb(44, 35, 74);
        public static readonly Color Green = Color.FromArgb(61, 220, 151);
        public static readonly Color Amber = Color.FromArgb(255, 184, 77);
        public static readonly Color Red = Color.FromArgb(255, 92, 122);
        public static readonly Color RedDark = Color.FromArgb(52, 25, 35);

        public static readonly Font Body = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BodySmall = new Font("Segoe UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BodyMedium = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Semibold = new Font("Segoe UI", 9.75f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Section = new Font("Segoe UI", 8.25f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Title = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font GameTitle = new Font("Segoe UI", 19f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font IconFont = new Font("Segoe UI", 20f, FontStyle.Regular, GraphicsUnit.Point);

        public static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }
            int d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 1)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Label MakeLabel(string text, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = true;
            return label;
        }

        public static TextBox MakeTextBox(bool readOnly)
        {
            TextBox box = new TextBox();
            box.BackColor = Input;
            box.ForeColor = Text;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = Body;
            box.ReadOnly = readOnly;
            return box;
        }
    }

    public class RoundedButton : Button
    {
        public int Radius = 8;
        public bool AccentStyle = false;
        public bool DangerStyle = false;
        private bool _hover;
        private bool _down;

        public RoundedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            Font = Theme.BodyMedium;
            Cursor = Cursors.Hand;
            Height = 36;
            TabStop = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);

            Color fill;
            Color border;
            Color text;
            if (!Enabled)
            {
                fill = Theme.Card;
                border = Theme.BorderSoft;
                text = Theme.MutedDark;
            }
            else if (AccentStyle)
            {
                fill = _down ? Color.FromArgb(106, 76, 228) : (_hover ? Theme.AccentHover : Theme.Accent);
                border = fill;
                text = Color.White;
            }
            else if (DangerStyle)
            {
                fill = _down ? Color.FromArgb(70, 31, 44) : (_hover ? Theme.RedDark : Color.FromArgb(38, 22, 30));
                border = _hover ? Theme.Red : Theme.Border;
                text = Theme.Red;
            }
            else
            {
                fill = _down ? Color.FromArgb(24, 28, 40) : (_hover ? Theme.CardHover : Theme.Card);
                border = _hover ? Color.FromArgb(55, 64, 86) : Theme.Border;
                text = Theme.Text;
            }

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundRect(rect, Radius))
            {
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _down = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }

    public class ToggleSwitch : Control
    {
        private bool _checked;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);

            int h = Math.Min(Height, 24);
            int w = Math.Min(Width, 46);
            Rectangle track = new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
            Color fill = _checked ? Theme.Accent : Color.FromArgb(42, 49, 66);
            using (GraphicsPath path = Theme.RoundRect(track, h / 2))
            {
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
            }
            int knob = h - 8;
            int x = _checked ? track.Right - knob - 4 : track.X + 4;
            Rectangle knobRect = new Rectangle(x, track.Y + 4, knob, knob);
            using (SolidBrush brush = new SolidBrush(Color.White)) g.FillEllipse(brush, knobRect);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }
    }

    public class RoundedPanel : Panel
    {
        public int Radius = 14;
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundRect(rect, Radius))
            {
                using (SolidBrush brush = new SolidBrush(FillColor)) g.FillPath(brush, path);
                using (Pen pen = new Pen(BorderColor)) g.DrawPath(pen, path);
            }
        }
    }

    public class DarkComboBox : ComboBox
    {
        public DarkComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = Theme.Input;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            ItemHeight = 24;
            DropDownHeight = 220;
            IntegralHeight = false;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color back = selected ? Theme.AccentDark : Theme.Input;
            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);
            string text = GetItemText(Items[e.Index]);
            TextRenderer.DrawText(e.Graphics, text, Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
                Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
