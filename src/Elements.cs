using System;
using System.Windows;
using System.Windows.Media;

namespace Caffeinate
{
    /// <summary>The cup drawn at any size, with or without steam.</summary>
    public sealed class Cup : FrameworkElement
    {
        public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
            nameof(Brush), typeof(Brush), typeof(Cup),
            new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SteamProperty = DependencyProperty.Register(
            nameof(Steam), typeof(bool), typeof(Cup),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush Brush { get => (Brush)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
        public bool Steam { get => (bool)GetValue(SteamProperty); set => SetValue(SteamProperty, value); }

        protected override void OnRender(DrawingContext dc) =>
            CupIcon.DrawCup(dc, new Rect(RenderSize), Brush, Steam);
    }

    /// <summary>The countdown ring. Fraction is the part of the time that is left, from 0 to 1.</summary>
    public sealed class Ring : FrameworkElement
    {
        private const double Thickness = 9;

        public static readonly DependencyProperty FractionProperty = DependencyProperty.Register(
            nameof(Fraction), typeof(double), typeof(Ring),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
            nameof(Brush), typeof(Brush), typeof(Ring),
            new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TrackProperty = DependencyProperty.Register(
            nameof(Track), typeof(Brush), typeof(Ring),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Fraction { get => (double)GetValue(FractionProperty); set => SetValue(FractionProperty, value); }
        public Brush Brush { get => (Brush)GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
        public Brush Track { get => (Brush)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

        protected override void OnRender(DrawingContext dc)
        {
            double radius = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2;
            if (radius <= 0) return;
            var center = new Point(ActualWidth / 2, ActualHeight / 2);
            dc.DrawEllipse(null, new Pen(Track, Thickness), center, radius, radius);

            if (Fraction <= 0) return;
            var pen = new Pen(Brush, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (Fraction >= 0.9999)
            {
                dc.DrawEllipse(null, pen, center, radius, radius);
                return;
            }

            double angle = Fraction * 2 * Math.PI;
            var start = new Point(center.X, center.Y - radius);
            var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            var arc = new StreamGeometry();
            using (var g = arc.Open())
            {
                g.BeginFigure(start, false, false);
                g.ArcTo(end, new Size(radius, radius), 0, Fraction > 0.5, SweepDirection.Clockwise, true, false);
            }
            arc.Freeze();
            dc.DrawGeometry(null, pen, arc);
        }
    }
}
