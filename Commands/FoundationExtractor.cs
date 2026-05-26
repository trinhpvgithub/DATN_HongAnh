using Autodesk.Revit.DB;
using FoundationDesigner.Models;

namespace FoundationDesigner.Commands
{
    /// <summary>
    /// Trích xuất kích thước móng và cột từ element Revit được pick
    /// </summary>
    public static class FoundationExtractor
    {
        private const double FeetToMeters = 0.3048;

        // Danh sách tên parameter thường dùng cho chiều rộng móng
        private static readonly string[] WidthNames  = { "b", "B", "Width",  "Chiều rộng", "Foundation Width",  "a", "A" };
        // Danh sách tên parameter thường dùng cho chiều dài móng
        private static readonly string[] LengthNames = { "l", "L", "Length", "Chiều dài",  "Foundation Length", "a", "A" };
        // Danh sách tên parameter thường dùng cho chiều cao móng
        private static readonly string[] HeightNames = { "h", "H", "Height", "Chiều cao",  "Thickness", "Foundation Thickness", "Depth" };

        // Tên parameter cho cột
        private static readonly string[] ColWidthNames = { "b", "B", "bc", "Width",  "bf" };
        private static readonly string[] ColDepthNames = { "h", "H", "hc", "Depth",  "d"  };

        public static FoundationPickInfo Extract(Document doc, Element element)
        {
            var info = new FoundationPickInfo
            {
                ElementIdStr = element.Id.IntegerValue.ToString(),
                FamilyName   = GetFamilyName(element),
            };

            // Thử lấy kích thước từ instance, rồi từ type
            var typeElem = doc.GetElement(element.GetTypeId());

            info.FoundationB = TryGetMeters(element, WidthNames)
                            ?? TryGetMeters(typeElem, WidthNames)
                            ?? GetBoundingBoxMin(element);

            info.FoundationL = TryGetMeters(element, LengthNames)
                            ?? TryGetMeters(typeElem, LengthNames)
                            ?? GetBoundingBoxMax(element);

            info.FoundationH = TryGetMeters(element, HeightNames)
                            ?? TryGetMeters(typeElem, HeightNames)
                            ?? 0.5;

            // Tìm cột gần nhất để lấy kích thước tiết diện
            ExtractColumnDims(doc, element, info);

            return info;
        }

        // ----------------------------------------------------------------

        private static string GetFamilyName(Element element)
        {
            if (element is FamilyInstance fi)
                return fi.Symbol?.FamilyName ?? element.Name;
            return element.Name;
        }

        private static double? TryGetMeters(Element? elem, string[] names)
        {
            if (elem == null) return null;
            foreach (var name in names)
            {
                var p = elem.LookupParameter(name);
                if (p == null || p.StorageType != StorageType.Double) continue;
                var val = p.AsDouble();
                if (val > 1e-6) return Math.Round(val * FeetToMeters, 3);
            }
            return null;
        }

        private static double GetBoundingBoxMin(Element elem)
        {
            var bb = elem.get_BoundingBox(null);
            if (bb == null) return 1.5;
            double dx = bb.Max.X - bb.Min.X;
            double dy = bb.Max.Y - bb.Min.Y;
            return Math.Round(Math.Min(dx, dy) * FeetToMeters, 3);
        }

        private static double GetBoundingBoxMax(Element elem)
        {
            var bb = elem.get_BoundingBox(null);
            if (bb == null) return 1.5;
            double dx = bb.Max.X - bb.Min.X;
            double dy = bb.Max.Y - bb.Min.Y;
            return Math.Round(Math.Max(dx, dy) * FeetToMeters, 3);
        }

        private static void ExtractColumnDims(Document doc, Element foundation, FoundationPickInfo info)
        {
            var locationPoint = (foundation.Location as LocationPoint)?.Point;
            if (locationPoint == null) return;

            // Tìm cột kết cấu gần nhất
            var columns = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralColumns)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>();

            FamilyInstance? nearest = null;
            double minDist = double.MaxValue;

            foreach (var col in columns)
            {
                if (col.Location is not LocationPoint lp) continue;
                double dist = lp.Point.DistanceTo(locationPoint);
                if (dist < minDist) { minDist = dist; nearest = col; }
            }

            // Ngưỡng 3 feet (~0.9 m) để chắc chắn đúng cột
            if (nearest == null || minDist > 3.0) return;

            var colType = doc.GetElement(nearest.GetTypeId());

            info.ColumnB = TryGetMeters(nearest, ColWidthNames)
                        ?? TryGetMeters(colType,  ColWidthNames)
                        ?? 0.3;

            info.ColumnH = TryGetMeters(nearest, ColDepthNames)
                        ?? TryGetMeters(colType,  ColDepthNames)
                        ?? 0.3;
        }
    }
}
