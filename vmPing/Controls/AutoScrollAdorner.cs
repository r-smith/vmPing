using System;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using vmPing.Converters;
using vmPing.Probes;

namespace vmPing.Controls
{
    // A badge in the corner of a probe's output, shown while there's newer output below.
    // Clicking it is handled by the output box, which scrolls to the bottom.
    internal class AutoScrollAdorner : Adorner
    {
        private const double Radius = 9.0;
        private const double RingThickness = 2.0;

        public static readonly DependencyProperty ProbeBackgroundProperty = DependencyProperty.Register(
            nameof(ProbeBackground), typeof(Brush), typeof(AutoScrollAdorner),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        private static readonly Geometry s_chevronGeometry = CreateChevronGeometry();
        private static readonly Pen s_blackChevronPen = CreateChevronPen(Brushes.Black);
        private static readonly Pen s_whiteChevronPen = CreateChevronPen(Brushes.White);

        public AutoScrollAdorner(ProbeOutputBox outputBox)
            : base(outputBox)
        {
            Cursor = Cursors.Hand;

            // The probe's background color, which follows the probe's status and the theme.
            SetBinding(ProbeBackgroundProperty, new Binding($"{nameof(ProbeOutputBox.Probe)}.{nameof(Probe.Status)}")
            {
                Source = outputBox,
                Converter = new ProbeStatusToBackgroundBrushConverter()
            });
        }

        public Brush ProbeBackground
        {
            get => (Brush)GetValue(ProbeBackgroundProperty);
            set => SetValue(ProbeBackgroundProperty, value);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            // Whole pixels, so the chevron's 2px lines line up with the screen's pixels and stay sharp.
            const double RightOffset = 28.0;
            const double BottomOffset = 11.0;

            drawingContext.PushTransform(new TranslateTransform(
                AdornedElement.RenderSize.Width - RightOffset,
                AdornedElement.RenderSize.Height - BottomOffset));

            // Ring in the probe's color: it can't be seen over empty space, but keeps text away from the badge.
            Point center = new Point(0.0, 0.0);
            drawingContext.DrawEllipse(ProbeBackground, null, center, Radius + RingThickness, Radius + RingThickness);

            // Circle and down chevron: black, or white on a probe too dark for black.
            bool isBlack = !(ProbeBackground is SolidColorBrush brush && IsTooDarkForBlack(brush.Color));
            drawingContext.DrawEllipse(isBlack ? Brushes.Black : Brushes.White, null, center, Radius, Radius);
            drawingContext.DrawGeometry(null, isBlack ? s_whiteChevronPen : s_blackChevronPen, s_chevronGeometry);

            drawingContext.Pop();
            base.OnRender(drawingContext);
        }

        // Uses relative luminance, from the WCAG contrast formula. Below 0.1, black has less than
        // the 3:1 contrast WCAG asks for in icons, so white is used instead.
        private static bool IsTooDarkForBlack(Color color)
        {
            double luminance = 0.2126 * ToLinear(color.R) + 0.7152 * ToLinear(color.G) + 0.0722 * ToLinear(color.B);
            return luminance < 0.1;
        }

        private static double ToLinear(byte channel)
        {
            double value = channel / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        private static Geometry CreateChevronGeometry()
        {
            StreamGeometry chevron = new StreamGeometry();
            using (StreamGeometryContext context = chevron.Open())
            {
                context.BeginFigure(new Point(-4.0, -2.0), false, false);
                context.LineTo(new Point(0.0, 2.0), true, false);
                context.LineTo(new Point(4.0, -2.0), true, false);
            }
            chevron.Freeze();
            return chevron;
        }

        private static Pen CreateChevronPen(Brush brush)
        {
            Pen pen = new Pen(brush, 2.0)
            {
                StartLineCap = PenLineCap.Square,
                EndLineCap = PenLineCap.Square,
                LineJoin = PenLineJoin.Miter
            };
            pen.Freeze();
            return pen;
        }
    }
}
