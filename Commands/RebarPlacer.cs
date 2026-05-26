using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Commands
{
	/// <summary>
	/// Đặt cốt thép (Rebar) vào element móng đơn trong Revit.
	/// Yêu cầu gọi trong Transaction đang mở.
	/// </summary>
	public static class RebarPlacer
	{
		private const double MToFt = 1.0 / 0.3048;
		private const double CoverM = 0.05; // lớp bảo vệ 50 mm

		// Bảng đường kính thanh thép (mm)
		private static readonly Dictionary<string, double> DiameterMm = new()
		{
			["φ10"] = 10,
			["φ12"] = 12,
			["φ14"] = 14,
			["φ16"] = 16,
			["φ18"] = 18,
			["φ20"] = 20,
			["φ22"] = 22,
			["φ25"] = 25,
			["φ28"] = 28,
			["φ32"] = 32,
		};

		/// <summary>
		/// Đặt thép đáy móng vào <paramref name="foundationId"/>.
		/// Gọi bên trong một Transaction đang mở.
		/// </summary>
		public static void Place(Document doc, ElementId foundationId,
								 FoundationResultViewModel vm)
		{
			var host = doc.GetElement(foundationId)
					   ?? throw new InvalidOperationException(
							  "Không tìm thấy element móng trong Document.");

			// Lấy bounding box của móng (tọa độ thế giới, đơn vị feet)
			var bb = host.get_BoundingBox(null)
					 ?? throw new InvalidOperationException(
							"Element móng không có BoundingBox.");

			double minX = bb.Min.X, maxX = bb.Max.X;
			double minY = bb.Min.Y, maxY = bb.Max.Y;
			double minZ = bb.Min.Z;

			double coverFt = CoverM * MToFt;

			// Tọa độ thanh thép (trừ lớp bảo vệ hai đầu)
			double barX0 = minX + coverFt, barX1 = maxX - coverFt;
			double barY0 = minY + coverFt, barY1 = maxY - coverFt;

			// Tìm RebarBarType phù hợp đường kính
			var barTypeX = FindBarType(doc, vm.DiaX ?? "φ12")
						   ?? throw new InvalidOperationException(
								  $"Không tìm thấy RebarBarType cho '{vm.DiaX}'. " +
								  "Vui lòng tải loại thép phù hợp vào dự án.");

			var barTypeY = FindBarType(doc, vm.DiaY ?? "φ12")
						   ?? throw new InvalidOperationException(
								  $"Không tìm thấy RebarBarType cho '{vm.DiaY}'. " +
								  "Vui lòng tải loại thép phù hợp vào dự án.");

			// Lớp thép Y đặt ở dưới, lớp X đặt trên lớp Y
			double diaYFt = barTypeY.BarModelDiameter;
			double diaXFt = barTypeX.BarModelDiameter;

			double zY = minZ + coverFt + diaYFt / 2.0;           // tâm thanh thép Y
			double zX = minZ + coverFt + diaYFt + diaXFt / 2.0;  // tâm thanh thép X

			double spacingXFt = vm.SpacingX / 1000.0 * MToFt;  // bước thép X (feet)
			double spacingYFt = vm.SpacingY / 1000.0 * MToFt;  // bước thép Y (feet)

			// ── Đặt thép phương Y (chạy dọc theo Y, bước theo X) ─────────
			// Số thanh = ceil(khoảng cách/bước) + 1, tối thiểu 2
			int nY = Math.Max(2, (int)Math.Round((barX1 - barX0) / spacingYFt) + 1);
			for (int i = 0; i < nY; i++)
			{
				double x = barX0 + i * (barX1 - barX0) / (nY - 1);
				PlaceStraightBar(doc, host, barTypeY,
					new XYZ(x, barY0, zY),
					new XYZ(x, barY1, zY));
			}

			// ── Đặt thép phương X (chạy dọc theo X, bước theo Y) ─────────
			int nX = Math.Max(2, (int)Math.Round((barY1 - barY0) / spacingXFt) + 1);
			for (int i = 0; i < nX; i++)
			{
				double y = barY0 + i * (barY1 - barY0) / (nX - 1);
				PlaceStraightBar(doc, host, barTypeX,
					new XYZ(barX0, y, zX),
					new XYZ(barX1, y, zX));
			}
		}

		// ── Helpers ──────────────────────────────────────────────────────

		/// <summary>Tạo một thanh thép thẳng không uốn móc.</summary>
		private static void PlaceStraightBar(Document doc, Element host,
											  RebarBarType barType,
											  XYZ start, XYZ end)
		{
			var curve = Line.CreateBound(start, end);

			Rebar.CreateFromCurves(
				doc,
				RebarStyle.Standard,
				barType, null, null,
				host, XYZ.BasisZ,
				curves: new List<Curve> { curve },
				startHookOrient: RebarHookOrientation.Left,
				endHookOrient: RebarHookOrientation.Right,
				useExistingShapeIfPossible: true,
				createNewShape: true);
		}

		/// <summary>
		/// Tìm <see cref="RebarBarType"/> gần nhất với đường kính yêu cầu.
		/// </summary>
		private static RebarBarType? FindBarType(Document doc, string diaName)
		{
			if (!DiameterMm.TryGetValue(diaName, out double mm)) mm = 12;
			double targetFt = mm / 1000.0 * MToFt;

			RebarBarType? best = null;
			double minDiff = double.MaxValue;

			foreach (RebarBarType t in new FilteredElementCollector(doc)
										   .OfClass(typeof(RebarBarType)))
			{
				double diff = Math.Abs(t.BarModelDiameter - targetFt);
				if (diff < minDiff) { minDiff = diff; best = t; }
			}

			return best;
		}
	}
}
