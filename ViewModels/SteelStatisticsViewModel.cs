using System;
using System.Collections.Generic;

namespace FoundationDesigner.ViewModels
{
	/// <summary>Một dòng dữ liệu trong bảng thống kê thép.</summary>
	public sealed class SteelStatRow
	{
		public string Label        { get; init; } = "";
		public string ValueX       { get; init; } = "";
		public string ValueY       { get; init; } = "";
		public string Unit         { get; init; } = "";
		public bool   IsGroupHeader { get; init; }
		public bool   IsTotal       { get; init; }
	}

	/// <summary>
	/// ViewModel cho cửa sổ thống kê thép móng đơn.
	/// Tính toán số lượng, chiều dài và khối lượng cốt thép.
	/// </summary>
	public sealed class SteelStatisticsViewModel
	{
		// ── Trọng lượng đơn vị cốt thép (kg/m) theo đường kính ──────────
		private static readonly Dictionary<string, double> UnitWeight = new()
		{
			["φ10"] = 0.617,
			["φ12"] = 0.888,
			["φ14"] = 1.208,
			["φ16"] = 1.578,
			["φ18"] = 2.000,
			["φ20"] = 2.468,
			["φ22"] = 2.984,
			["φ25"] = 3.854,
			["φ28"] = 4.833,
			["φ32"] = 6.313,
		};

		private const double Cover = 0.05; // lớp bảo vệ mỗi đầu thanh thép (m)

		public SteelStatisticsViewModel(FoundationResultViewModel result, int foundationCount)
		{
			FoundationCount = Math.Max(foundationCount, 1);

			// Thông tin móng
			double B = result.FoundationB;
			double L = result.FoundationL;
			double H = result.FoundationH;
			FoundationSizeText = $"{B:N2} × {L:N2} × {H:N2} m";

			// Thép X / Y
			string diaX  = result.DiaX  ?? "φ12";
			string diaY  = result.DiaY  ?? "φ12";
			double sX    = result.SpacingX;
			double sY    = result.SpacingY;
			double asxReq = result.AsxRequired;
			double asyReq = result.AsyRequired;
			double asxAct = result.AsxActual;
			double asyAct = result.AsyActual;

			// Số thanh và chiều dài
			int    nX  = sX > 0 ? (int)Math.Floor(L * 1000.0 / sX) + 1 : 0;
			int    nY  = sY > 0 ? (int)Math.Floor(B * 1000.0 / sY) + 1 : 0;
			double lX  = Math.Max(B - 2.0 * Cover, 0.1);
			double lY  = Math.Max(L - 2.0 * Cover, 0.1);

			// Trọng lượng đơn vị
			double wxU = UnitWeight.TryGetValue(diaX, out var wx) ? wx : 0.0;
			double wyU = UnitWeight.TryGetValue(diaY, out var wy) ? wy : 0.0;

			double totLX  = Math.Round(nX * lX, 2);
			double totLY  = Math.Round(nY * lY, 2);
			double wX1    = Math.Round(totLX * wxU, 2);
			double wY1    = Math.Round(totLY * wyU, 2);
			double wTotal1 = Math.Round(wX1 + wY1, 2);
			double wTotalAll = Math.Round(wTotal1 * FoundationCount, 2);
			double totLXAll = Math.Round(totLX * FoundationCount, 2);
			double totLYAll = Math.Round(totLY * FoundationCount, 2);

			// ── Xây dựng danh sách dòng bảng ────────────────────────────
			Rows = new List<SteelStatRow>
			{
				// Thông số thép
				new() { Label = "Đường kính",          ValueX = diaX,                  ValueY = diaY,                  Unit = "—"      },
				new() { Label = "Khoảng cách",          ValueX = $"{sX:N0}",            ValueY = $"{sY:N0}",            Unit = "mm"     },
				new() { Label = "As yêu cầu",           ValueX = $"{asxReq:N1}",        ValueY = $"{asyReq:N1}",        Unit = "mm²/m"  },
				new() { Label = "As thực tế",           ValueX = $"{asxAct:N1}",        ValueY = $"{asyAct:N1}",        Unit = "mm²/m"  },

				// Nhóm: Số lượng
				new() { Label = "Thống kê số lượng",    IsGroupHeader = true },
				new() { Label = "Số thanh / móng",      ValueX = $"{nX}",               ValueY = $"{nY}",               Unit = "thanh"  },
				new() { Label = "Chiều dài 1 thanh",    ValueX = $"{lX:N2}",            ValueY = $"{lY:N2}",            Unit = "m"      },
				new() { Label = "Trọng lượng đơn vị",   ValueX = $"{wxU:N3}",           ValueY = $"{wyU:N3}",           Unit = "kg/m"   },
				new() { Label = "Tổng chiều dài / móng",ValueX = $"{totLX:N2}",         ValueY = $"{totLY:N2}",         Unit = "m"      },
				new() { Label = $"Tổng chiều dài ({FoundationCount} móng)",
				                                         ValueX = $"{totLXAll:N2}",      ValueY = $"{totLYAll:N2}",      Unit = "m"      },
				new() { Label = "Khối lượng / móng",    ValueX = $"{wX1:N2}",           ValueY = $"{wY1:N2}",           Unit = "kg"     },

				// Nhóm: Tổng hợp
				new() { Label = "Tổng hợp khối lượng",  IsGroupHeader = true },
				new() { Label = "Tổng KL / 1 móng",     ValueX = $"{wTotal1:N2}",       ValueY = "",                    Unit = "kg",    IsTotal = true },
				new() { Label = $"Tổng KL ({FoundationCount} móng)",
				                                         ValueX = $"{wTotalAll:N2}",     ValueY = "",                    Unit = "kg",    IsTotal = true },
			};
		}

		public int    FoundationCount    { get; }
		public string FoundationSizeText { get; }

		public IReadOnlyList<SteelStatRow> Rows { get; }
	}
}
