using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FoundationDesigner.Models;

namespace FoundationDesigner.ViewModels
{
	public sealed partial class FoundationDesignerViewModel : ObservableObject
	{
		private readonly FoundationPickInfo    _pickInfo;
		private readonly Document?             _revitDoc;
		private readonly IList<ElementId>?     _foundationIds;

		public FoundationDesignerViewModel(FoundationPickInfo pickInfo,
		                                   Document?          revitDoc      = null,
		                                   IList<ElementId>?  foundationIds = null)
		{
			_pickInfo      = pickInfo;
			InitDefaultSoilLayers();
			SoilLayers.CollectionChanged += (_, __) => NotifyGeoProperties();
			_revitDoc      = revitDoc;
			_foundationIds = foundationIds;
		}

		private void InitDefaultSoilLayers()
		{
			var defaults = new[]
			{
				new SoilLayerViewModel { SoThuTu = 1, ChieuDay = 1.5, Gamma = 17.0, LucDinh =  5.0, GocMaSat =  8.0 },
				new SoilLayerViewModel { SoThuTu = 2, ChieuDay = 2.5, Gamma = 18.0, LucDinh = 12.0, GocMaSat = 16.0 },
				new SoilLayerViewModel { SoThuTu = 3, ChieuDay = 3.0, Gamma = 19.0, LucDinh = 22.0, GocMaSat = 20.0 },
				new SoilLayerViewModel { SoThuTu = 4, ChieuDay = 4.0, Gamma = 20.0, LucDinh =  3.0, GocMaSat = 28.0 },
			};
			foreach (var layer in defaults)
			{
				layer.PropertyChanged += (_, __) => NotifyGeoProperties();
				SoilLayers.Add(layer);
			}
		}

		private void NotifyGeoProperties()
		{
			OnPropertyChanged(nameof(GammaDat));
			OnPropertyChanged(nameof(LinhDinh));
			OnPropertyChanged(nameof(GocMaSat));
			OnPropertyChanged(nameof(GammaTb));
		}

		// ============================================================
		// Tai trong tai chan cot (tieu chuan)
		// ============================================================
		[ObservableProperty] private double _no = 500;       // kN  - luc doc
		[ObservableProperty] private double _mxo = 0;        // kNm - mo men theo x
		[ObservableProperty] private double _myo = 0;        // kNm - mo men theo y
		[ObservableProperty] private double _qxo = 0;        // kN  - luc ngang x
		[ObservableProperty] private double _qyo = 0;        // kN  - luc ngang y

		// ============================================================
		// Thong so dia chat
		// ============================================================
		[ObservableProperty] private double _hm = 1.5;   // m - chieu sau dat mong

		public ObservableCollection<SoilLayerViewModel> SoilLayers { get; } = new();

		[ObservableProperty] private SoilLayerViewModel? _selectedSoilLayer;

		/// <summary>Dung trọng lớp đất tại độ sâu đặt móng (kN/m³).</summary>
		public double GammaDat => GetLayerAtDepth()?.Gamma ?? 18.0;

		/// <summary>Lực dính lớp đất tại độ sâu đặt móng (kPa).</summary>
		public double LinhDinh => GetLayerAtDepth()?.LucDinh ?? 10.0;

		/// <summary>Góc ma sát trong lớp đất tại độ sâu đặt móng (°).</summary>
		public double GocMaSat => GetLayerAtDepth()?.GocMaSat ?? 20.0;

		/// <summary>Dung trọng trung bình từ mặt đất đến đáy móng (kN/m³).</summary>
		public double GammaTb => ComputeGammaTb();

		partial void OnHmChanged(double value) => NotifyGeoProperties();

		private SoilLayerViewModel? GetLayerAtDepth()
		{
			double cumDepth = 0;
			foreach (var layer in SoilLayers)
			{
				cumDepth += layer.ChieuDay;
				if (Hm <= cumDepth) return layer;
			}
			return SoilLayers.LastOrDefault();
		}

		private double ComputeGammaTb()
		{
			if (SoilLayers.Count == 0 || Hm <= 0) return 22.0;
			double sumGH = 0, remaining = Hm;
			foreach (var layer in SoilLayers)
			{
				double h = Math.Min(layer.ChieuDay, remaining);
				sumGH += layer.Gamma * h;
				remaining -= h;
				if (remaining <= 0) break;
			}
			return Math.Round(sumGH / Hm, 2);
		}

		[RelayCommand]
		private void AddLayer()
		{
			var newLayer = new SoilLayerViewModel
			{
				SoThuTu  = SoilLayers.Count + 1,
				ChieuDay = 2.0,
				Gamma    = 18.0,
				LucDinh = 10.0,
				GocMaSat = 20.0
			};
			newLayer.PropertyChanged += (_, __) => NotifyGeoProperties();
			SoilLayers.Add(newLayer);
		}

		[RelayCommand]
		private void RemoveLayer()
		{
			if (SelectedSoilLayer != null)
				SoilLayers.Remove(SelectedSoilLayer);
			else if (SoilLayers.Count > 1)
				SoilLayers.RemoveAt(SoilLayers.Count - 1);

			for (int i = 0; i < SoilLayers.Count; i++)
				SoilLayers[i].SoThuTu = i + 1;
		}

		// ============================================================
		// ============================================================
		// Khoa dia chat
		// ============================================================
		[ObservableProperty] private bool _isGeologyLocked;

		// Vat lieu
		// ============================================================
		[ObservableProperty] private string? _capBeTong = "B25";
		[ObservableProperty] private double  _rb  = 14.5;   // MPa - cuong do chiu nen tinh toan
		[ObservableProperty] private double  _rbt = 1.05;   // MPa - cuong do chiu keo tinh toan
		[ObservableProperty] private string? _loaiThep = "CB400-V";
		[ObservableProperty] private double  _rs  = 350;    // MPa - cuong do chiu keo cot thep

		public IReadOnlyList<string> CapBeTongOptions { get; } = new[] { "B15", "B20", "B25", "B30", "B35", "B40" };
		public IReadOnlyList<string> LoaiThepOptions  { get; } = new[] { "CB240-T", "CB300-V", "CB400-V", "CB500-V" };

		// ============================================================
		// Dialog commands
		// ============================================================
		public Action<bool?>? RequestClose { get; set; }

		[RelayCommand]
		private void Ok() => RequestClose?.Invoke(true);

		[RelayCommand]
		private void Cancel() => RequestClose?.Invoke(false);

		public FoundationResultViewModel? PendingResult { get; private set; }

		internal void ResetPendingResult() => PendingResult = null;

		[RelayCommand]
		private void Calculate()
		{
			PendingResult = new FoundationResultViewModel(_pickInfo, this, _revitDoc, _foundationIds);
			RequestClose?.Invoke(true);
		}

		partial void OnCapBeTongChanged(string? value)
		{
			(Rb, Rbt) = value switch
			{
				"B15" => (8.5,  0.75),
				"B20" => (11.5, 0.90),
				"B25" => (14.5, 1.05),
				"B30" => (17.0, 1.20),
				"B35" => (19.5, 1.35),
				"B40" => (22.0, 1.40),
				_     => (14.5, 1.05)
			};
		}

		partial void OnLoaiThepChanged(string? value)
		{
			Rs = value switch
			{
				"CB240-T" => 210,
				"CB300-V" => 270,
				"CB400-V" => 350,
				"CB500-V" => 435,
				_         => 350
			};
		}
	}
}
