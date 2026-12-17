using System;
using System.Collections.Generic;
using System.Globalization;
using SlotMathLab;
using UnityEngine;
using UnityEngine.UIElements;
using SimulationMode = SlotMathLab.SimulationMode;

namespace RoyalVault.EditorTools.MathLab
{
    // Line and bar charts drawn with Painter2D. They only scale and draw values they are given.
    public abstract class MathLabChart : VisualElement
    {
        protected const float Margin = 36f;
        protected static readonly Color AxisColor = new Color(0.38f, 0.40f, 0.45f);
        protected static readonly Color GridColor = new Color(0.22f, 0.23f, 0.27f);

        private readonly Label minLabel;
        private readonly Label maxLabel;
        private readonly Label xLabel;

        protected MathLabChart(string title, string xAxis)
        {
            AddToClassList("ml-chart");
            var heading = new Label(title);
            heading.AddToClassList("ml-chart-title");
            Add(heading);
            minLabel = AxisLabel("ml-axis-min");
            maxLabel = AxisLabel("ml-axis-max");
            xLabel = AxisLabel("ml-axis-x");
            xLabel.text = xAxis;
            generateVisualContent += Draw;
        }

        private Label AxisLabel(string className)
        {
            var label = new Label();
            label.AddToClassList("ml-axis-label");
            label.AddToClassList(className);
            Add(label);
            return label;
        }

        protected void SetRange(string minimum, string maximum)
        {
            minLabel.text = minimum;
            maxLabel.text = maximum;
            MarkDirtyRepaint();
        }

        protected Rect PlotArea()
        {
            Rect area = contentRect;
            return new Rect(area.x + Margin, area.y + 24f, Math.Max(1f, area.width - Margin - 8f), Math.Max(1f, area.height - 24f - 22f));
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect plot = PlotArea();
            Painter2D painter = context.painter2D;
            painter.lineWidth = 1f;
            painter.strokeColor = GridColor;
            for (int line = 1; line < 4; line++)
            {
                float y = plot.yMin + plot.height * line / 4f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(plot.xMin, y));
                painter.LineTo(new Vector2(plot.xMax, y));
                painter.Stroke();
            }

            painter.strokeColor = AxisColor;
            painter.BeginPath();
            painter.MoveTo(new Vector2(plot.xMin, plot.yMin));
            painter.LineTo(new Vector2(plot.xMin, plot.yMax));
            painter.LineTo(new Vector2(plot.xMax, plot.yMax));
            painter.Stroke();
            DrawData(painter, plot);
        }

        protected abstract void DrawData(Painter2D painter, Rect plot);

        protected static string Format(double value, bool percent)
        {
            if (percent)
            {
                return (value * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            }

            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }

    public sealed class LineChart : MathLabChart
    {
        private static readonly Color[] SeriesColors =
        {
            new Color(0.35f, 0.72f, 1f),
            new Color(0.55f, 0.58f, 0.66f),
            new Color(0.55f, 0.58f, 0.66f),
            new Color(1f, 0.74f, 0.30f),
        };

        private readonly bool percent;
        private IReadOnlyList<ChartSeries> series = new ChartSeries[0];
        private double? reference;
        private double minimum;
        private double maximum;

        public LineChart(string title, string xAxis, bool percent) : base(title, xAxis)
        {
            this.percent = percent;
        }

        // reference draws a horizontal line, e.g. the exact RTP a simulation converges to
        public void SetData(IReadOnlyList<ChartSeries> data, double? referenceValue)
        {
            series = data;
            reference = referenceValue;
            FindRange();
            SetRange(Format(minimum, percent), Format(maximum, percent));
        }

        private void FindRange()
        {
            minimum = double.MaxValue;
            maximum = double.MinValue;
            foreach (ChartSeries line in series)
            {
                foreach (ChartPoint point in line.Points)
                {
                    minimum = Math.Min(minimum, point.Y);
                    maximum = Math.Max(maximum, point.Y);
                }
            }

            if (reference.HasValue)
            {
                minimum = Math.Min(minimum, reference.Value);
                maximum = Math.Max(maximum, reference.Value);
            }

            if (minimum > maximum)
            {
                minimum = 0;
                maximum = 1;
            }

            if (maximum - minimum < 1e-9)
            {
                maximum = minimum + 1e-3;
            }
        }

        protected override void DrawData(Painter2D painter, Rect plot)
        {
            double xMinimum = double.MaxValue;
            double xMaximum = double.MinValue;
            foreach (ChartSeries line in series)
            {
                foreach (ChartPoint point in line.Points)
                {
                    xMinimum = Math.Min(xMinimum, point.X);
                    xMaximum = Math.Max(xMaximum, point.X);
                }
            }

            if (xMinimum >= xMaximum)
            {
                xMaximum = xMinimum + 1;
            }

            DrawReference(painter, plot);
            for (int seriesIndex = 0; seriesIndex < series.Count; seriesIndex++)
            {
                painter.strokeColor = SeriesColors[Math.Min(seriesIndex, SeriesColors.Length - 1)];
                painter.lineWidth = seriesIndex == 0 ? 2f : 1f;
                DrawSeries(painter, plot, series[seriesIndex], xMinimum, xMaximum);
            }
        }

        private void DrawReference(Painter2D painter, Rect plot)
        {
            if (!reference.HasValue)
            {
                return;
            }

            float y = ToY(plot, reference.Value);
            painter.strokeColor = SeriesColors[3];
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(plot.xMin, y));
            painter.LineTo(new Vector2(plot.xMax, y));
            painter.Stroke();
        }

        private void DrawSeries(Painter2D painter, Rect plot, ChartSeries line, double xMinimum, double xMaximum)
        {
            if (line.Points.Count == 0)
            {
                return;
            }

            painter.BeginPath();
            for (int pointIndex = 0; pointIndex < line.Points.Count; pointIndex++)
            {
                ChartPoint point = line.Points[pointIndex];
                float x = plot.xMin + (float)((point.X - xMinimum) / (xMaximum - xMinimum)) * plot.width;
                var position = new Vector2(x, ToY(plot, point.Y));
                if (pointIndex == 0)
                {
                    painter.MoveTo(position);
                }
                else
                {
                    painter.LineTo(position);
                }
            }

            painter.Stroke();
        }

        private float ToY(Rect plot, double value)
        {
            return plot.yMax - (float)((value - minimum) / (maximum - minimum)) * plot.height;
        }
    }

    public sealed class BarChart : MathLabChart
    {
        private static readonly Color BarColor = new Color(0.35f, 0.72f, 1f);
        private static readonly Color NegativeColor = new Color(1f, 0.45f, 0.45f);

        private readonly bool percent;
        private readonly VisualElement labels;
        private IReadOnlyList<ChartBar> bars = new ChartBar[0];
        private double maximum;

        public BarChart(string title, string xAxis, bool percent) : base(title, xAxis)
        {
            this.percent = percent;
            labels = new VisualElement();
            labels.AddToClassList("ml-bar-labels");
            Add(labels);
        }

        public void SetData(IReadOnlyList<ChartBar> data)
        {
            bars = data;
            maximum = 0;
            foreach (ChartBar bar in bars)
            {
                maximum = Math.Max(maximum, Math.Abs(bar.Value));
            }

            if (maximum <= 0)
            {
                maximum = 1;
            }

            labels.Clear();
            foreach (ChartBar bar in bars)
            {
                var label = new Label(bar.Label);
                label.tooltip = $"{bar.Label}: {Format(bar.Value, percent)}";
                label.AddToClassList("ml-bar-label");
                labels.Add(label);
            }

            SetRange("0", Format(maximum, percent));
        }

        protected override void DrawData(Painter2D painter, Rect plot)
        {
            if (bars.Count == 0)
            {
                return;
            }

            float slot = plot.width / bars.Count;
            for (int barIndex = 0; barIndex < bars.Count; barIndex++)
            {
                double value = bars[barIndex].Value;
                float height = (float)(Math.Abs(value) / maximum) * plot.height;
                float left = plot.xMin + slot * barIndex + slot * 0.15f;
                painter.fillColor = value < 0 ? NegativeColor : BarColor;
                painter.BeginPath();
                painter.MoveTo(new Vector2(left, plot.yMax));
                painter.LineTo(new Vector2(left + slot * 0.7f, plot.yMax));
                painter.LineTo(new Vector2(left + slot * 0.7f, plot.yMax - height));
                painter.LineTo(new Vector2(left, plot.yMax - height));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
