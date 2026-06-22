using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FoundationDesigner.Commands;
using FoundationDesigner.Models;
using Color = System.Windows.Media.Color;

namespace FoundationDesigner.ViewModels
{
	public sealed partial class FoundationResultViewModel : ObservableObject
	{
		private readonly Document?          _revitDoc;
		private readonly IList<ElementId>?  _foundationIds;

		public FoundationResultViewModel(FoundationPickInfo          pickInfo,
		                                 FoundationDesignerViewModel inputs,
		                                 Document?                   revitDoc      = null,
		                                 IList<ElementId>?           foundationIds = null)
		{
			_revitDoc      = revitDoc;
			_foundationIds = foundationIds;

			// Thực hiện tính toán, kết quả ghi vào các property của class này
			FoundationCalculator.Calculate(pickInfo, inputs, this);

			// Khởi tạo thép thực tế với giá trị mặc định (φ12@150)
			UpdateAsxActual();
			UpdateAsyActual();
		}

		public string WindowTitle => (_foundationIds?.Count ?? 0) > 1
			? $"Kết quả tính toán - {_foundationIds!.Count} móng đơn"
			: "Kết quả tính toán - Chọn thép móng đơn";

		private static readonly SolidColorBrush GreenBrush = new(Color.FromRgb(46, 125, 50));
		private static readonly SolidColorBrush RedBrush   = new(Color.FromRgb(198, 40, 40));

		// ============================================================
		// Ket qua tinh toan
		// ============================================================
		[ObservableProperty] private double _r;              // suc chiu tai nen R   (kPa)
		[ObservableProperty] private double _qMax;           // ap luc max            (kPa)
		[ObservableProperty] private double _qMin;           // ap luc min            (kPa)
		[ObservableProperty] private double _qTb;            // ap luc trung binh     (kPa)
		[ObservableProperty] private double _foundationB;    // chieu rong mong B     (m)
		[ObservableProperty] private double _foundationL;    // chieu dai mong L      (m)
		[ObservableProperty] private double _foundationH;    // chieu cao mong h      (m)
		[ObservableProperty] private double _asxRequired;    // Asx yeu cau           (mm2/m)
		[ObservableProperty] private double _asyRequired;    // Asy yeu cau           (mm2/m)

		// ---- Cảnh báo kích thước ----
		[ObservableProperty] private bool   _hasWarning;
		[ObservableProperty] private string _warningText = "";

		// Thong so hinh hoc (dung de ve thep va thong tin)
		[ObservableProperty] private double _columnB;        // chieu rong cot        (m)
		[ObservableProperty] private double _columnH;        // chieu cao cot         (m)
		[ObservableProperty] private double _hm;             // chieu sau dat mong    (m)

		// ---- Kiem tra dieu kien nen ----
		public bool CheckQtb  => QTb  <= R;
		public bool CheckQmax => QMax <= 1.2 * R;
		public bool CheckQmin => QMin >= 0;

		public string         TextQtb  => CheckQtb  ? "ĐẠT" : "KHÔNG ĐẠT";
		public string         TextQmax => CheckQmax ? "ĐẠT" : "KHÔNG ĐẠT";
		public string         TextQmin => CheckQmin ? "ĐẠT" : "KHÔNG ĐẠT";
		public SolidColorBrush BgQtb   => CheckQtb  ? GreenBrush : RedBrush;
		public SolidColorBrush BgQmax  => CheckQmax ? GreenBrush : RedBrush;
		public SolidColorBrush BgQmin  => CheckQmin ? GreenBrush : RedBrush;

		partial void OnRChanged(double value)
		{
			OnPropertyChanged(nameof(CheckQtb));  OnPropertyChanged(nameof(TextQtb));  OnPropertyChanged(nameof(BgQtb));
			OnPropertyChanged(nameof(CheckQmax)); OnPropertyChanged(nameof(TextQmax)); OnPropertyChanged(nameof(BgQmax));
		}
		partial void OnQTbChanged(double value)
		{
			OnPropertyChanged(nameof(CheckQtb));  OnPropertyChanged(nameof(TextQtb));  OnPropertyChanged(nameof(BgQtb));
		}
		partial void OnQMaxChanged(double value)
		{
			OnPropertyChanged(nameof(CheckQmax)); OnPropertyChanged(nameof(TextQmax)); OnPropertyChanged(nameof(BgQmax));
		}
		partial void OnQMinChanged(double value)
		{
			OnPropertyChanged(nameof(CheckQmin)); OnPropertyChanged(nameof(TextQmin)); OnPropertyChanged(nameof(BgQmin));
		}

		// ============================================================
		// Chon thep
		// ============================================================
		private static readonly Dictionary<string, double> BarArea = new()
		{
			["φ10"] = 78.54,
			["φ12"] = 113.10,
			["φ14"] = 153.94,
			["φ16"] = 201.06,
			["φ18"] = 254.47,
			["φ20"] = 314.16,
			["φ22"] = 380.13,
			["φ25"] = 490.87,
			["φ28"] = 615.75,
			["φ32"] = 804.25,
		};

		public IReadOnlyList<string> DiameterOptions { get; } =
			new[] { "φ10", "φ12", "φ14", "φ16", "φ18", "φ20", "φ22", "φ25", "φ28", "φ32" };

		// ---- Phuong X ----
		[ObservableProperty] private string? _diaX    = "φ12";
		[ObservableProperty] private double  _spacingX = 150;   // mm
		[ObservableProperty] private double  _asxActual;        // mm2/m (tu tinh)

		// ---- Phuong Y ----
		[ObservableProperty] private string? _diaY    = "φ12";
		[ObservableProperty] private double  _spacingY = 150;
		[ObservableProperty] private double  _asyActual;

		public bool           CheckAsx => AsxActual >= AsxRequired;
		public bool           CheckAsy => AsyActual >= AsyRequired;
		public string         TextAsx  => CheckAsx ? "Asx ĐẠT yêu cầu" : "Asx KHÔNG ĐẠT";
		public string         TextAsy  => CheckAsy ? "Asy ĐẠT yêu cầu" : "Asy KHÔNG ĐẠT";
		public SolidColorBrush BgAsx   => CheckAsx ? GreenBrush : RedBrush;
		public SolidColorBrush BgAsy   => CheckAsy ? GreenBrush : RedBrush;

		partial void OnDiaXChanged(string? value)     => UpdateAsxActual();
		partial void OnSpacingXChanged(double value)  => UpdateAsxActual();
		partial void OnDiaYChanged(string? value)     => UpdateAsyActual();
		partial void OnSpacingYChanged(double value)  => UpdateAsyActual();
		partial void OnAsxRequiredChanged(double value) => NotifyAsx();
		partial void OnAsyRequiredChanged(double value) => NotifyAsy();

		private void UpdateAsxActual()
		{
			if (DiaX is not null && BarArea.TryGetValue(DiaX, out var a) && SpacingX > 0)
				AsxActual = Math.Round(a / SpacingX * 1000, 1);
			NotifyAsx();
		}

		private void UpdateAsyActual()
		{
			if (DiaY is not null && BarArea.TryGetValue(DiaY, out var a) && SpacingY > 0)
				AsyActual = Math.Round(a / SpacingY * 1000, 1);
			NotifyAsy();
		}

		private void NotifyAsx()
		{
			OnPropertyChanged(nameof(CheckAsx)); OnPropertyChanged(nameof(TextAsx)); OnPropertyChanged(nameof(BgAsx));
		}

		private void NotifyAsy()
		{
			OnPropertyChanged(nameof(CheckAsy)); OnPropertyChanged(nameof(TextAsy)); OnPropertyChanged(nameof(BgAsy));
		}

		// ============================================================
		// Ve thep – dat Rebar vao tat ca element mong trong Revit
		// ============================================================
		[RelayCommand]
		private void Draw()
		{
			if (_revitDoc == null || _foundationIds == null || _foundationIds.Count == 0)
			{
				MessageBox.Show(
					"Không có thông tin Revit để đặt thép.\nVui lòng chạy lại lệnh từ Revit.",
					"Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			int count = _foundationIds.Count;
			using var tx = new Transaction(_revitDoc, $"Cập nhật vị trí và đặt thép {count} móng đơn");
			try
			{
				tx.Start();
				foreach (var id in _foundationIds)
				{
					// 1. Di chuyển móng đến đúng độ sâu Hm và kéo dài cột
					RebarPlacer.AdjustFoundationDepth(_revitDoc, id, Hm, FoundationH);
					// 2. Đặt thép vào móng (dùng BoundingBox sau khi đã di chuyển)
					RebarPlacer.Place(_revitDoc, id, this);
				}
				tx.Commit();

				MessageBox.Show(
					$"Hoàn thành cho {count} móng!\n\n" +
					$"• Đã điều chỉnh vị trí móng và cột (hm = {Hm:N2} m)\n" +
					$"• Thép X: {DiaX} @ {SpacingX:F0} mm  (Asx = {AsxActual:F0} mm²/m)\n" +
					$"• Thép Y: {DiaY} @ {SpacingY:F0} mm  (Asy = {AsyActual:F0} mm²/m)",
					"Vẽ thép", MessageBoxButton.OK, MessageBoxImage.Information);

				RequestClose?.Invoke(true);
			}
			catch (Exception ex)
			{
				if (tx.HasStarted()) tx.RollBack();
				MessageBox.Show(
					$"Lỗi khi đặt thép:\n{ex.Message}",
					"Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		// ============================================================
		// Dialog commands
		// ============================================================
		public Action<bool?>? RequestClose { get; set; }

		/// <summary>
		/// Được set = true khi người dùng nhấn Hủy trong khi kết quả chưa đạt,
		/// báo cho StartupCommand biết cần mở lại form thiết kế.
		/// </summary>
		public bool ReturnToDesigner { get; private set; }

	// ============================================================
	// Kiem tra choc thung (Punching Shear – TCVN 5574:2018)
	// ============================================================
	[ObservableProperty] private double _punchingForce;    // F choc thung (kN)
	[ObservableProperty] private double _punchingResist;   // kha nang chong choc thung (kN)

	public bool            CheckPunching  => PunchingForce <= PunchingResist;
	public string          TextPunching   => CheckPunching ? "ĐẠT" : "KHÔNG ĐẠT";
	public SolidColorBrush BgPunching     => CheckPunching ? GreenBrush : RedBrush;

	partial void OnPunchingForceChanged(double value)
	{
		OnPropertyChanged(nameof(CheckPunching)); OnPropertyChanged(nameof(TextPunching)); OnPropertyChanged(nameof(BgPunching));
	}
	partial void OnPunchingResistChanged(double value)
	{
		OnPropertyChanged(nameof(CheckPunching)); OnPropertyChanged(nameof(TextPunching)); OnPropertyChanged(nameof(BgPunching));
	}

		private bool HasAnyFailure =>
			!CheckQtb || !CheckQmax || !CheckQmin || !CheckAsx || !CheckAsy || !CheckPunching || HasWarning;

		[RelayCommand]
		private void Ok() => RequestClose?.Invoke(true);

		[RelayCommand]
		private void Cancel()
		{
			ReturnToDesigner = true;
			RequestClose?.Invoke(false);
		}

		// ============================================================
		// Thong ke thep
		// ============================================================
		[RelayCommand]
		private void ShowStatistics() => ShowStatisticsAction?.Invoke(this, _foundationIds?.Count ?? 1);

		public Action<FoundationResultViewModel, int>? ShowStatisticsAction { get; set; }
	}
}
