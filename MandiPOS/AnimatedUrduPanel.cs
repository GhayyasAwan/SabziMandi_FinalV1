using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MandiPOS
{
    public enum AnimationType
    {
        None,
        SwipeLeft,       // Panel ke borders ke darmayan swipe
        SwipeRight,
        SlideInLeft,     // Left border se enter ho kar center rukna
        SlideInRight,    // Right border se enter ho kar center rukna
        ContinuousMarqueeLeft,  // Continuous scroll left
        ContinuousMarqueeRight, // Continuous scroll right
        Typewriter,      // Aik aik harf display hona
        FadeIn           // Smooth opacity fade
    }

    public class AnimatedUrduPanel : Panel
    {
        private Timer _animTimer;
        private float _currentOffset = 0f;
        private int _typewriterIndex = 0;
        private float _fadeAlpha = 0f;
        private string _text = "اپنا اردو متن یہاں درج کریں";
        private AnimationType _animationStyle = AnimationType.SwipeRight;
        private int _speed = 4;
        private Color _textColor = Color.Black;

        public AnimatedUrduPanel()
        {
            // Flicker-free rendering ke liye zaroori flags
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            UpdateStyles();

            // Default Urdu Nastaleeq Font setup
            Font = new Font("Jameel Noori Nastaleeq", 18f, FontStyle.Regular);
            RightToLeft = RightToLeft.Yes; // Urdu text flow

            _animTimer = new Timer();
            _animTimer.Interval = 15; // ~60 FPS smoothness
            _animTimer.Tick += OnAnimationTick;
        }

        #region Properties (Properties Window me show hon gi)

        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Category("Urdu Animation")]
        [Description("Design time aur Run time par display hone wala Urdu Text")]
        [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
        public override string Text
        {
            get => _text;
            set
            {
                _text = value ?? string.Empty;

                // Agar visual studio designer khula ho to text center me dikhayen
                if (DesignMode)
                {
                    _currentOffset = 0;
                    _typewriterIndex = _text.Length;
                    _fadeAlpha = 255f;
                }
                else
                {
                    ResetAnimation();
                }

                Invalidate();
            }
        }

        [Category("Urdu Animation")]
        [Description("Text Animation Style select karein")]
        public AnimationType AnimationStyle
        {
            get => _animationStyle;
            set
            {
                _animationStyle = value;
                ResetAnimation();
            }
        }

        [Category("Urdu Animation")]
        [Description("Animation ki Speed (1 se 20)")]
        [DefaultValue(4)]
        public int Speed
        {
            get => _speed;
            set
            {
                _speed = Math.Max(1, Math.Min(30, value));
            }
        }

        [Category("Urdu Animation")]
        [Description("Text ka Color")]
        public Color TextColor
        {
            get => _textColor;
            set
            {
                _textColor = value;
                Invalidate();
            }
        }

        #endregion

        public void StartAnimation()
        {
            ResetAnimation();
            _animTimer.Start();
        }

        public void StopAnimation()
        {
            _animTimer.Stop();
        }

        public void ResetAnimation()
        {
            Size textSize = TextRenderer.MeasureText(string.IsNullOrEmpty(_text) ? " " : _text, Font);

            switch (_animationStyle)
            {
                case AnimationType.SlideInRight:
                case AnimationType.SwipeRight:
                case AnimationType.ContinuousMarqueeRight:
                    _currentOffset = -textSize.Width;
                    break;

                case AnimationType.SlideInLeft:
                case AnimationType.SwipeLeft:
                case AnimationType.ContinuousMarqueeLeft:
                    _currentOffset = Width;
                    break;

                case AnimationType.Typewriter:
                    _typewriterIndex = 0;
                    break;

                case AnimationType.FadeIn:
                    _fadeAlpha = 0f;
                    break;

                default:
                    _currentOffset = 0;
                    break;
            }
            Invalidate();
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            Size textSize = TextRenderer.MeasureText(string.IsNullOrEmpty(_text) ? " " : _text, Font);
            int targetCenterX = (Width - textSize.Width) / 2;

            switch (_animationStyle)
            {
                case AnimationType.SwipeRight:
                    _currentOffset += _speed;
                    if (_currentOffset > Width)
                        _currentOffset = -textSize.Width;
                    break;

                case AnimationType.SwipeLeft:
                    _currentOffset -= _speed;
                    if (_currentOffset + textSize.Width < 0)
                        _currentOffset = Width;
                    break;

                case AnimationType.ContinuousMarqueeRight:
                    _currentOffset += _speed;
                    if (_currentOffset > Width)
                        _currentOffset = -textSize.Width;
                    break;

                case AnimationType.ContinuousMarqueeLeft:
                    _currentOffset -= _speed;
                    if (_currentOffset + textSize.Width < 0)
                        _currentOffset = Width;
                    break;

                case AnimationType.SlideInRight:
                    if (_currentOffset < targetCenterX)
                    {
                        _currentOffset += _speed;
                        if (_currentOffset > targetCenterX) _currentOffset = targetCenterX;
                    }
                    else
                    {
                        _animTimer.Stop(); // Target par pohnch kar stop
                    }
                    break;

                case AnimationType.SlideInLeft:
                    if (_currentOffset > targetCenterX)
                    {
                        _currentOffset -= _speed;
                        if (_currentOffset < targetCenterX) _currentOffset = targetCenterX;
                    }
                    else
                    {
                        _animTimer.Stop();
                    }
                    break;

                case AnimationType.Typewriter:
                    if (_typewriterIndex < _text.Length)
                    {
                        _typewriterIndex++;
                    }
                    else
                    {
                        _animTimer.Stop();
                    }
                    break;

                case AnimationType.FadeIn:
                    if (_fadeAlpha < 255)
                    {
                        _fadeAlpha += Math.Max(1, _speed * 2);
                        if (_fadeAlpha > 255) _fadeAlpha = 255;
                    }
                    else
                    {
                        _animTimer.Stop();
                    }
                    break;
            }

            Invalidate(); // Repaint only panel area
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            if (string.IsNullOrEmpty(_text)) return;

            Size textSize = TextRenderer.MeasureText(_text, Font);
            int yPos = (Height - textSize.Height) / 2;

            // Urdu RTL flags
            TextFormatFlags flags = TextFormatFlags.RightToLeft |
                                    TextFormatFlags.NoPadding |
                                    TextFormatFlags.SingleLine;

            switch (_animationStyle)
            {
                case AnimationType.None:
                    int defaultX = (Width - textSize.Width) / 2;
                    TextRenderer.DrawText(g, _text, Font, new Point(defaultX, yPos), _textColor, flags);
                    break;

                case AnimationType.SwipeLeft:
                case AnimationType.SwipeRight:
                case AnimationType.SlideInLeft:
                case AnimationType.SlideInRight:
                case AnimationType.ContinuousMarqueeLeft:
                case AnimationType.ContinuousMarqueeRight:
                    TextRenderer.DrawText(g, _text, Font, new Point((int)_currentOffset, yPos), _textColor, flags);
                    break;

                case AnimationType.Typewriter:
                    string visibleText = _text.Substring(0, Math.Min(_typewriterIndex, _text.Length));
                    int typeX = (Width - textSize.Width) / 2;
                    TextRenderer.DrawText(g, visibleText, Font, new Point(typeX, yPos), _textColor, flags);
                    break;

                case AnimationType.FadeIn:
                    int fadeX = (Width - textSize.Width) / 2;
                    Color blendedColor = Color.FromArgb((int)_fadeAlpha, _textColor);
                    using (Brush brush = new SolidBrush(blendedColor))
                    {
                        StringFormat sf = new StringFormat(StringFormatFlags.DirectionRightToLeft)
                        {
                            Alignment = StringAlignment.Near,
                            LineAlignment = StringAlignment.Center
                        };
                        g.DrawString(_text, Font, brush, new RectangleF(fadeX, yPos, textSize.Width, textSize.Height), sf);
                    }
                    break;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer?.Stop();
                _animTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}