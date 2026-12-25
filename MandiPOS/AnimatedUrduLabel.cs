using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace MandiPOS
{
    /// <summary>Animation effects supported by AnimatedUrduLabel.</summary>
    public enum TextAnimation
    {
        None,
        SwipeRight,
        SwipeLeft,
        SlideRight,
        SlideLeft,
        Typewriter,
        Fade,
        SlideUp,
        SlideDown,
        Zoom
    }

    /// <summary>
    /// Double-buffered, Unicode/RTL-friendly animated text control. Dock it Fill
    /// inside a Panel to make the animation use the panel's full client area.
    /// </summary>
    [DefaultProperty(nameof(Text))]
    [DefaultEvent(nameof(AnimationCompleted))]
    public class AnimatedUrduLabel : Control
    {
        private readonly Timer _timer;
        private TextAnimation _animation = TextAnimation.None;
        private int _duration = 900;
        private int _frameInterval = 15;
        private float _progress = 1f;
        private bool _rightToLeftText = true;
        private ContentAlignment _textAlign = ContentAlignment.MiddleCenter;
        private bool _autoStart = true;
        private bool _loop = true;
        private DateTime _started;

        public AnimatedUrduLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            UpdateStyles();
            BackColor = Color.Transparent;
            ForeColor = Color.Black;
            Font = new Font("Jameel Noori Nastaleeq", 20f, FontStyle.Regular, GraphicsUnit.Point);
            Size = new Size(360, 90);
            _timer = new Timer { Interval = _frameInterval };
            _timer.Tick += TimerTick;
            TextChanged += HandleTextChanged;
            HandleCreated += (s, e) => { if (_autoStart && _animation != TextAnimation.None) Play(); };
            Disposed += (s, e) => _timer.Dispose();
        }

        [Category("Animation"), DefaultValue(TextAnimation.None)]
        public TextAnimation Animation
        {
            get => _animation;
            set { _animation = value; Invalidate(); }
        }

        [Category("Animation"), DefaultValue(900)]
        public int AnimationDuration
        {
            get => _duration;
            set { if (value < 1) throw new ArgumentOutOfRangeException(nameof(value)); _duration = value; }
        }

        [Category("Animation"), DefaultValue(15)]
        public int FrameInterval
        {
            get => _frameInterval;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
                _frameInterval = value;
                _timer.Interval = value;
            }
        }

        [Category("Animation"), DefaultValue(true)]
        public bool AutoStart
        {
            get => _autoStart;
            set => _autoStart = value;
        }

        [Category("Animation"), DefaultValue(true)]
        [Description("Automatically starts the next animation cycle as soon as the current one completes.")]
        public bool Loop
        {
            get => _loop;
            set => _loop = value;
        }

        [Category("Appearance"), DefaultValue(true)]
        public bool RightToLeftText
        {
            get => _rightToLeftText;
            set { _rightToLeftText = value; Invalidate(); }
        }

        [Category("Appearance"), DefaultValue(ContentAlignment.MiddleCenter)]
        public ContentAlignment TextAlign
        {
            get => _textAlign;
            set { _textAlign = value; Invalidate(); }
        }

        [Browsable(false)]
        public bool IsAnimating => _timer.Enabled;

        public event EventHandler AnimationCompleted;

        /// <summary>Starts/restarts the selected effect.</summary>
        public void Play()
        {
            if (_animation == TextAnimation.None || string.IsNullOrEmpty(Text))
            {
                _progress = 1f;
                _timer.Stop();
                Invalidate();
                return;
            }
            _progress = 0f;
            _started = DateTime.UtcNow;
            _timer.Interval = _frameInterval;
            _timer.Start();
            Invalidate();
        }

        public void Stop(bool showText = true)
        {
            _timer.Stop();
            _progress = showText ? 1f : 0f;
            Invalidate();
        }

        private void HandleTextChanged(object sender, EventArgs e)
        {
            if (_autoStart && IsHandleCreated && _animation != TextAnimation.None) Play();
            else Invalidate();
        }

        private void TimerTick(object sender, EventArgs e)
        {
            double elapsed = (DateTime.UtcNow - _started).TotalMilliseconds;
            _progress = (float)Math.Min(1.0, elapsed / _duration);
            Invalidate();
            if (_progress >= 1f)
            {
                if (_loop && _animation != TextAnimation.None)
                {
                    // Keep the timer running and immediately begin the next cycle.
                    _progress = 0f;
                    _started = DateTime.UtcNow;
                    Invalidate();
                }
                else
                {
                    _timer.Stop();
                }
                AnimationCompleted?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Draw the background once in the buffered OnPaint surface.
            if (BackColor == Color.Transparent && Parent != null)
            {
                GraphicsState state = pevent.Graphics.Save();
                pevent.Graphics.TranslateTransform(-Left, -Top);
                InvokePaintBackground(Parent, new PaintEventArgs(pevent.Graphics, Parent.ClientRectangle));
                InvokePaint(Parent, new PaintEventArgs(pevent.Graphics, Parent.ClientRectangle));
                pevent.Graphics.Restore(state);
            }
            else
            {
                using (var brush = new SolidBrush(BackColor)) pevent.Graphics.FillRectangle(brush, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (string.IsNullOrEmpty(Text) || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (var format = new StringFormat(StringFormat.GenericTypographic))
            using (var brush = new SolidBrush(ForeColor))
            {
                format.Alignment = GetHorizontalAlignment(_textAlign);
                format.LineAlignment = GetVerticalAlignment(_textAlign);
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags |= StringFormatFlags.NoWrap;
                if (_rightToLeftText) format.FormatFlags |= StringFormatFlags.DirectionRightToLeft;

                RectangleF area = new RectangleF(0, 0, ClientSize.Width, ClientSize.Height);
                float p = EaseOutCubic(_progress);
                GraphicsState state = g.Save();
                switch (_animation)
                {
                    case TextAnimation.SwipeRight:
                        g.SetClip(new RectangleF(0, 0, area.Width * p, area.Height));
                        break;
                    case TextAnimation.SwipeLeft:
                        g.SetClip(new RectangleF(area.Width * (1f - p), 0, area.Width * p, area.Height));
                        break;
                    case TextAnimation.SlideRight:
                    case TextAnimation.SlideLeft:
                        // Continuous ticker: cross the whole viewport and start the
                        // next pass while the text is fully outside the opposite edge.
                        float textWidth = Math.Max(1f, g.MeasureString(Text, Font, new PointF(0, 0), format).Width);
                        float distance = area.Width + textWidth;
                        float x = _animation == TextAnimation.SlideRight
                            ? area.Width - (_progress * distance)       // right to left
                            : -textWidth + (_progress * distance);     // left to right
                        RectangleF tickerArea = new RectangleF(x, 0, textWidth + 2f, area.Height);
                        g.SetClip(area);
                        g.DrawString(Text, Font, brush, tickerArea, format);
                        g.Restore(state);
                        return;
                    case TextAnimation.SlideUp:
                        g.TranslateTransform(0, (1f - p) * area.Height);
                        break;
                    case TextAnimation.SlideDown:
                        g.TranslateTransform(0, -(1f - p) * area.Height);
                        break;
                    case TextAnimation.Zoom:
                        float scale = 0.15f + 0.85f * p;
                        g.TranslateTransform(area.Width / 2f, area.Height / 2f);
                        g.ScaleTransform(scale, scale);
                        g.TranslateTransform(-area.Width / 2f, -area.Height / 2f);
                        break;
                    case TextAnimation.Fade:
                        brush.Color = Color.FromArgb((int)(255 * p), ForeColor);
                        break;
                    case TextAnimation.Typewriter:
                        // Reveal Unicode text elements from the right for RTL Urdu.
                        int count = StringInfo.ParseCombiningCharacters(Text).Length;
                        int visible = (int)Math.Ceiling(count * _progress);
                        if (visible <= 0) { g.Restore(state); return; }
                        if (_rightToLeftText && visible < count)
                        {
                            int[] starts = StringInfo.ParseCombiningCharacters(Text);
                            string tail = Text.Substring(starts[count - visible]);
                            g.DrawString(tail, Font, brush, area, format);
                            g.Restore(state);
                            return;
                        }
                        else if (visible < count)
                        {
                            int[] starts = StringInfo.ParseCombiningCharacters(Text);
                            g.DrawString(Text.Substring(0, starts[visible]), Font, brush, area, format);
                            g.Restore(state);
                            return;
                        }
                        break;
                }
                g.DrawString(Text, Font, brush, area, format);
                g.Restore(state);
            }
        }

        private static float EaseOutCubic(float t) => 1f - (float)Math.Pow(1f - t, 3);
        private static StringAlignment GetHorizontalAlignment(ContentAlignment a) =>
            a == ContentAlignment.TopLeft || a == ContentAlignment.MiddleLeft || a == ContentAlignment.BottomLeft ? StringAlignment.Near :
            a == ContentAlignment.TopRight || a == ContentAlignment.MiddleRight || a == ContentAlignment.BottomRight ? StringAlignment.Far : StringAlignment.Center;
        private static StringAlignment GetVerticalAlignment(ContentAlignment a) =>
            a == ContentAlignment.TopLeft || a == ContentAlignment.TopCenter || a == ContentAlignment.TopRight ? StringAlignment.Near :
            a == ContentAlignment.BottomLeft || a == ContentAlignment.BottomCenter || a == ContentAlignment.BottomRight ? StringAlignment.Far : StringAlignment.Center;
    }
}
