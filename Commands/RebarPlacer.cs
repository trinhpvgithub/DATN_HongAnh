using System.Linq;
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

			var bb = host.get_BoundingBox(null)
					 ?? throw new InvalidOperationException(
							"Element móng không có BoundingBox.");

			// Lấy hệ trục cục bộ của móng để đặt thép đúng khi móng xoay
			var tf  = (host is FamilyInstance fi) ? fi.GetTransform() : Transform.Identity;
			XYZ lX  = tf.BasisX;   // phương cục bộ X (dọc theo chiều B)
			XYZ lY  = tf.BasisY;   // phương cục bộ Y (dọc theo chiều L)
			// lZ = tf.BasisZ ≈ (0,0,1) với móng nằm ngang

			// Tâm móng (XY từ bounding box, Z = đáy móng)
			double cx   = (bb.Min.X + bb.Max.X) / 2.0;
			double cy   = (bb.Min.Y + bb.Max.Y) / 2.0;
			double minZ = bb.Min.Z;

			double coverFt = CoverM * MToFt;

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

			// Nửa kích thước móng trừ lớp bảo vệ (theo trục cục bộ)
			// lX → chiều B (rộng), lY → chiều L (dài)
			double halfB = vm.FoundationB / 2.0 * MToFt - coverFt;
			double halfL = vm.FoundationL / 2.0 * MToFt - coverFt;

			double spacingXFt = vm.SpacingX / 1000.0 * MToFt;
			double spacingYFt = vm.SpacingY / 1000.0 * MToFt;

			var hookType = Find90HookType(doc);

			// ── Thép phương lX (chạy dọc lX, bước theo lY) ──────────────
			int nX = Math.Max(2, (int)Math.Round(2.0 * halfL / spacingXFt) + 1);
			for (int i = 0; i < nX; i++)
			{
				double offL = nX > 1 ? -halfL + i * 2.0 * halfL / (nX - 1) : 0.0;
				var start = new XYZ(cx + offL * lY.X - halfB * lX.X,
				                    cy + offL * lY.Y - halfB * lX.Y, zX);
				var end   = new XYZ(cx + offL * lY.X + halfB * lX.X,
				                    cy + offL * lY.Y + halfB * lX.Y, zX);
				PlaceBar(doc, host, barTypeX, start, end, hookType);
			}

			// ── Thép phương lY (chạy dọc lY, bước theo lX) ──────────────
			int nY = Math.Max(2, (int)Math.Round(2.0 * halfB / spacingYFt) + 1);
			for (int i = 0; i < nY; i++)
			{
				double offB = nY > 1 ? -halfB + i * 2.0 * halfB / (nY - 1) : 0.0;
				var start = new XYZ(cx + offB * lX.X - halfL * lY.X,
				                    cy + offB * lX.Y - halfL * lY.Y, zY);
				var end   = new XYZ(cx + offB * lX.X + halfL * lY.X,
				                    cy + offB * lX.Y + halfL * lY.Y, zY);
				PlaceBar(doc, host, barTypeY, start, end, hookType);
			}
		}

		// ── Điều chỉnh vị trí móng và cột trong Revit ────────────────────

		/// <summary>
		/// Di chuyển móng đến độ sâu <paramref name="hmMeters"/> (tính từ cao độ level)
		/// và kéo dài cột kết cấu gần nhất để chạm vào đỉnh móng.
		/// Gọi bên trong Transaction đang mở.
		/// </summary>
		public static void AdjustFoundationDepth(Document doc, ElementId foundationId,
		                                          double hmMeters, double foundationHMeters)
		{
			var host = doc.GetElement(foundationId)
					   ?? throw new InvalidOperationException("Không tìm thấy element móng.");

			var bb = host.get_BoundingBox(null)
					 ?? throw new InvalidOperationException("Element móng không có BoundingBox.");

			// Cao độ của level gắn với móng (feet)
			double levelElevFt = GetLevelElevation(doc, host);

			// Đáy móng cần nằm ở: level_elevation - hm (chuyển sang feet)
			double targetBottomFt = levelElevFt - hmMeters * MToFt;
			double deltaZ          = targetBottomFt - bb.Min.Z;

			if (Math.Abs(deltaZ) > 1e-6)
			{
				// Ưu tiên đặt trực tiếp qua parameter Base Offset
				var offsetParam = host.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
				if (offsetParam != null && !offsetParam.IsReadOnly)
					offsetParam.Set(offsetParam.AsDouble() + deltaZ);
				else
					ElementTransformUtils.MoveElement(doc, foundationId, new XYZ(0, 0, deltaZ));
			}

			// Đỉnh móng sau khi di chuyển (tọa độ tuyệt đối, feet)
			double newTopFt = targetBottomFt + foundationHMeters * MToFt;
			AdjustNearestColumn(doc, host, newTopFt);
		}

		private static double GetLevelElevation(Document doc, Element elem)
		{
			var levelId = elem.LevelId;
			if (levelId != null && levelId != ElementId.InvalidElementId &&
			    doc.GetElement(levelId) is Level level)
				return level.ProjectElevation;
			return 0.0;
		}

		/// <summary>
		/// Tìm cột kết cấu gần móng nhất (theo XY) và đặt đáy cột chạm đúng đỉnh móng.
		/// </summary>
		private static void AdjustNearestColumn(Document doc, Element foundation,
		                                         double foundationTopFt)
		{
			var locationPoint = (foundation.Location as LocationPoint)?.Point;
			if (locationPoint == null) return;

			FamilyInstance? nearest = null;
			double minDist = double.MaxValue;

			foreach (FamilyInstance col in new FilteredElementCollector(doc)
			             .OfCategory(BuiltInCategory.OST_StructuralColumns)
			             .OfClass(typeof(FamilyInstance))
			             .Cast<FamilyInstance>())
			{
				if (col.Location is not LocationPoint lp) continue;
				// Chỉ so sánh khoảng cách XY — cột và móng ở cao độ khác nhau
				double dx = lp.Point.X - locationPoint.X;
				double dy = lp.Point.Y - locationPoint.Y;
				double dist = Math.Sqrt(dx * dx + dy * dy);
				if (dist < minDist) { minDist = dist; nearest = col; }
			}

			// Ngưỡng 3 feet (~0.9 m)
			if (nearest == null || minDist > 3.0) return;

			// Lấy level của CHÍNH CỘT (không phải của móng) để tính offset đúng
			double colLevelElevFt = GetLevelElevation(doc, nearest);
			double targetOffset   = foundationTopFt - colLevelElevFt;

			var baseOffsetParam = nearest.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
			if (baseOffsetParam != null && !baseOffsetParam.IsReadOnly)
			{
				baseOffsetParam.Set(targetOffset);
			}
			else
			{
				// Fallback: dịch chuyển cột nếu parameter read-only
				var colBb = nearest.get_BoundingBox(null);
				if (colBb == null) return;
				double deltaZ = foundationTopFt - colBb.Min.Z;
				if (Math.Abs(deltaZ) > 1e-6)
					ElementTransformUtils.MoveElement(doc, nearest.Id, new XYZ(0, 0, deltaZ));
			}
		}

		// ── Helpers ──────────────────────────────────────────────────────

		/// <summary>Tạo thanh thép có móc 90° uốn lên trên ở hai đầu.</summary>
		private static void PlaceBar(Document doc, Element host,
		                             RebarBarType barType, XYZ start, XYZ end,
		                             RebarHookType? hookType)
		{
			var curve = Line.CreateBound(start, end);

			// Normal = barDir × Z  →  mặt phẳng chứa thanh thép là mặt phẳng đứng dọc theo bar
			// Với normal này, orientation Left ở cả hai đầu → móc bẻ lên +Z (lên trên)
			XYZ barDir = (end - start).Normalize();
			XYZ normal = barDir.CrossProduct(XYZ.BasisZ);
			if (normal.GetLength() < 1e-6) normal = XYZ.BasisY;
			else normal = normal.Normalize();

			Rebar.CreateFromCurves(
				doc,
				RebarStyle.Standard,
				barType, hookType, hookType,
				host, normal,
				curves: new List<Curve> { curve },
				startHookOrient: RebarHookOrientation.Left,
				endHookOrient:   RebarHookOrientation.Left,
				useExistingShapeIfPossible: true,
				createNewShape: true);
		}

		/// <summary>Tìm RebarHookType có góc gần 90° nhất trong dự án.</summary>
		private static RebarHookType? Find90HookType(Document doc)
		{
			RebarHookType? best    = null;
			double         minDiff = double.MaxValue;
			foreach (RebarHookType ht in new FilteredElementCollector(doc)
			                                 .OfClass(typeof(RebarHookType)))
			{
				double diff = Math.Abs(ht.HookAngle - Math.PI / 2.0);
				if (diff < minDiff) { minDiff = diff; best = ht; }
			}
			return best;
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
