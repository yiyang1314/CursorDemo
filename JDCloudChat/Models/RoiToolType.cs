using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JDCloudChat.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Windows;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Converters;

    namespace ChibiAnimeStudio.Models
    {
        [JsonConverter(typeof(StringEnumConverter))]
        public enum RoiToolType
        {
            Line,
            ArrowLine,
            Crosshair,          // 新增：十字标记
            Circle,             // 支持长轴(RadiusX)与短轴(RadiusY)双锚点
            Ring,
            Rectangle,
            RoundedRectangle,
            Triangle,
            Polygon
        }

        public sealed class RoiPoint
        {
            public double X { get; set; }
            public double Y { get; set; }

            public RoiPoint() { }

            public RoiPoint(double x, double y)
            {
                X = Math.Round(x, 2);
                Y = Math.Round(y, 2);
            }

            public Point ToPoint() { return new Point(X, Y); }
            public static RoiPoint FromPoint(Point p) { return new RoiPoint(p.X, p.Y); }
        }

        public sealed class PixelBoundingBox
        {
            public int X { get; set; }
            public int Y { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
        }

        public sealed class RoiShapeData
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public RoiToolType Type { get; set; }

            public double X1 { get; set; }
            public double Y1 { get; set; }
            public double X2 { get; set; }
            public double Y2 { get; set; }

            public double CenterX { get; set; }
            public double CenterY { get; set; }

            public double CrossSize { get; set; }

            public double RadiusX { get; set; }
            public double RadiusY { get; set; }

            public double OuterRadius { get; set; }
            public double InnerRadius { get; set; }
            public double CornerRadius { get; set; }

            public List<RoiPoint> Vertices { get; set; }
            public double RotationAngle { get; set; }

            public string StrokeColor { get; set; }
            public double StrokeThickness { get; set; }
            public string FillColor { get; set; }

            public PixelBoundingBox BoundingBoxPixels { get; set; }
            public List<RoiPoint> TransformedWorldVertices { get; set; }

            [JsonIgnore]
            public bool IsSelected { get; set; }

            public RoiShapeData()
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8);
                Name = string.Empty;
                CrossSize = 40.0;
                CornerRadius = 12.0;
                Vertices = new List<RoiPoint>();
                StrokeColor = "#3B82F6";
                StrokeThickness = 2.0;
                FillColor = "#00000000";
                BoundingBoxPixels = new PixelBoundingBox();
                TransformedWorldVertices = new List<RoiPoint>();
            }

            public bool IsClosedRegion
            {
                get
                {
                    return Type == RoiToolType.Circle ||
                           Type == RoiToolType.Ring ||
                           Type == RoiToolType.Rectangle ||
                           Type == RoiToolType.RoundedRectangle ||
                           Type == RoiToolType.Triangle ||
                           Type == RoiToolType.Polygon;
                }
            }

            public Point GetPivotCenter()
            {
                switch (Type)
                {
                    case RoiToolType.Line:
                    case RoiToolType.ArrowLine:
                    case RoiToolType.Rectangle:
                    case RoiToolType.RoundedRectangle:
                        return new Point((X1 + X2) * 0.5, (Y1 + Y2) * 0.5);

                    case RoiToolType.Crosshair:
                    case RoiToolType.Circle:
                    case RoiToolType.Ring:
                        return new Point(CenterX, CenterY);

                    case RoiToolType.Triangle:
                    case RoiToolType.Polygon:
                        if (Vertices != null && Vertices.Count > 0)
                            return new Point(Vertices.Average(v => v.X), Vertices.Average(v => v.Y));
                        return new Point(X1, Y1);

                    default:
                        return new Point(X1, Y1);
                }
            }

            public void RecalculatePixelMetrics(int imgWidth, int imgHeight)
            {
                Point pivot = GetPivotCenter();
                TransformedWorldVertices.Clear();

                Rect bounds;
                switch (Type)
                {
                    case RoiToolType.Crosshair:
                        {
                            double s = Math.Max(2.0, CrossSize);
                            Point[] pts =
                            {
                        Rotate(new Point(CenterX - s, CenterY), pivot, RotationAngle),
                        Rotate(new Point(CenterX + s, CenterY), pivot, RotationAngle),
                        Rotate(new Point(CenterX, CenterY - s), pivot, RotationAngle),
                        Rotate(new Point(CenterX, CenterY + s), pivot, RotationAngle)
                    };
                            bounds = new Rect(
                                pts.Min(p => p.X),
                                pts.Min(p => p.Y),
                                pts.Max(p => p.X) - pts.Min(p => p.X),
                                pts.Max(p => p.Y) - pts.Min(p => p.Y));
                            break;
                        }

                    case RoiToolType.Circle:
                        {
                            Point[] corners =
                            {
                        Rotate(new Point(CenterX - RadiusX, CenterY - RadiusY), pivot, RotationAngle),
                        Rotate(new Point(CenterX + RadiusX, CenterY - RadiusY), pivot, RotationAngle),
                        Rotate(new Point(CenterX + RadiusX, CenterY + RadiusY), pivot, RotationAngle),
                        Rotate(new Point(CenterX - RadiusX, CenterY + RadiusY), pivot, RotationAngle)
                    };
                            bounds = new Rect(
                                corners.Min(p => p.X),
                                corners.Min(p => p.Y),
                                corners.Max(p => p.X) - corners.Min(p => p.X),
                                corners.Max(p => p.Y) - corners.Min(p => p.Y));
                            break;
                        }

                    case RoiToolType.Ring:
                        bounds = new Rect(CenterX - OuterRadius, CenterY - OuterRadius, OuterRadius * 2, OuterRadius * 2);
                        break;

                    case RoiToolType.Line:
                    case RoiToolType.ArrowLine:
                        {
                            Point p1 = Rotate(new Point(X1, Y1), pivot, RotationAngle);
                            Point p2 = Rotate(new Point(X2, Y2), pivot, RotationAngle);
                            TransformedWorldVertices.Add(RoiPoint.FromPoint(p1));
                            TransformedWorldVertices.Add(RoiPoint.FromPoint(p2));
                            bounds = new Rect(p1, p2);
                            break;
                        }

                    case RoiToolType.Rectangle:
                    case RoiToolType.RoundedRectangle:
                        {
                            double minX = Math.Min(X1, X2);
                            double maxX = Math.Max(X1, X2);
                            double minY = Math.Min(Y1, Y2);
                            double maxY = Math.Max(Y1, Y2);
                            Point[] corners =
                            {
                        Rotate(new Point(minX, minY), pivot, RotationAngle),
                        Rotate(new Point(maxX, minY), pivot, RotationAngle),
                        Rotate(new Point(maxX, maxY), pivot, RotationAngle),
                        Rotate(new Point(minX, maxY), pivot, RotationAngle)
                    };
                            for (int i = 0; i < corners.Length; i++)
                                TransformedWorldVertices.Add(RoiPoint.FromPoint(corners[i]));
                            bounds = new Rect(
                                corners.Min(p => p.X),
                                corners.Min(p => p.Y),
                                corners.Max(p => p.X) - corners.Min(p => p.X),
                                corners.Max(p => p.Y) - corners.Min(p => p.Y));
                            break;
                        }

                    case RoiToolType.Triangle:
                    case RoiToolType.Polygon:
                        {
                            if (Vertices != null && Vertices.Count > 0)
                            {
                                List<Point> worldPts = Vertices.Select(v => Rotate(v.ToPoint(), pivot, RotationAngle)).ToList();
                                for (int i = 0; i < worldPts.Count; i++)
                                    TransformedWorldVertices.Add(RoiPoint.FromPoint(worldPts[i]));
                                bounds = new Rect(
                                    worldPts.Min(p => p.X),
                                    worldPts.Min(p => p.Y),
                                    worldPts.Max(p => p.X) - worldPts.Min(p => p.X),
                                    worldPts.Max(p => p.Y) - worldPts.Min(p => p.Y));
                            }
                            else
                            {
                                bounds = new Rect(X1, Y1, 1, 1);
                            }
                            break;
                        }

                    default:
                        bounds = new Rect(X1, Y1, 1, 1);
                        break;
                }

                int x = ClampInt((int)Math.Floor(bounds.Left), 0, Math.Max(0, imgWidth - 1));
                int y = ClampInt((int)Math.Floor(bounds.Top), 0, Math.Max(0, imgHeight - 1));
                int r = ClampInt((int)Math.Ceiling(bounds.Right), 0, imgWidth);
                int b = ClampInt((int)Math.Ceiling(bounds.Bottom), 0, imgHeight);

                BoundingBoxPixels = new PixelBoundingBox
                {
                    X = x,
                    Y = y,
                    Width = Math.Max(1, r - x),
                    Height = Math.Max(1, b - y)
                };
            }

            private static int ClampInt(int val, int min, int max)
            {
                if (val < min) return min;
                if (val > max) return max;
                return val;
            }

            private static Point Rotate(Point pt, Point pivot, double deg)
            {
                if (Math.Abs(deg) < 0.001) return pt;
                double rad = deg * Math.PI / 180.0;
                double cos = Math.Cos(rad);
                double sin = Math.Sin(rad);
                double dx = pt.X - pivot.X;
                double dy = pt.Y - pivot.Y;
                return new Point(pivot.X + dx * cos - dy * sin, pivot.Y + dx * sin + dy * cos);
            }
        }

        public sealed class RoiDocument
        {
            public string ImageFileName { get; set; }
            public int ImageWidth { get; set; }
            public int ImageHeight { get; set; }
            public DateTime ExportedAt { get; set; }
            public List<RoiShapeData> Shapes { get; set; }

            public RoiDocument()
            {
                ExportedAt = DateTime.Now;
                Shapes = new List<RoiShapeData>();
            }
        }
    }
}
