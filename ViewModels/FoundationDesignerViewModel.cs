using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FoundationDesigner.Models;
using FoundationDesigner.Views;

namespace FoundationDesigner.ViewModels
{
	public sealed partial class FoundationDesignerViewModel : ObservableObject
	{
		private readonly FoundationPickInfo _pickInfo;
		private readonly Document?          _revitDoc;
		private readonly ElementId?         _foundationId;

		public FoundationDesignerViewModel(FoundationPickInfo pickInfo,
		                                   Document?          revitDoc     = null,
		                                   ElementId?         foundationId = null)
		{
			_pickInfo     = pickInfo;
			_revitDoc     = revitDoc;
			_foundationId = foundationId;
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
		[ObservableProperty] private double _hm = 1.5;           // m      - chieu sau dat mong
		[ObservableProperty] private double _gammaDat = 18.0;    // kN/m3  - dung trong dat
		[ObservableProperty] private double _linhDinh = 10.0;    // kPa    - luc dinh c
		[ObservableProperty] private double _gocMaSat = 20.0;    // do     - goc ma sat trong phi
		[ObservableProperty] private double _gammaTb = 22.0;     // kN/m3  - dung trong trung binh

		// ============================================================
		// Vat lieu
		// ============================================================
		[ObservableProperty] private string? _capBeTong = "B25";
		[ObservableProperty] private double _rb = 14.5;     // MPa - cuong do chiu nen tinh toan
		[ObservableProperty] private double _rbt = 1.05;    // MPa - cuong do chiu keo tinh toan
		[ObservableProperty] private string? _loaiThep = "CB400-V";
		[ObservableProperty] private double _rs = 350;      // MPa - cuong do chiu keo cot thep

		public IReadOnlyList<string> CapBeTongOptions { get; } = new[] { "B15", "B20", "B25", "B30", "B35", "B40" };
		public IReadOnlyList<string> LoaiThepOptions { get; } = new[] { "CB240-T", "CB300-V", "CB400-V", "CB500-V" };

		// ============================================================
		// Dialog commands
		// ============================================================
		public Action<bool?>? RequestClose { get; set; }

		[RelayCommand]
		private void Ok() => RequestClose?.Invoke(true);

		[RelayCommand]
		private void Cancel() => RequestClose?.Invoke(false);

		[RelayCommand]
		private void Calculate()
		{
			var resultVm = new FoundationResultViewModel(_pickInfo, this, _revitDoc, _foundationId);

			var resultView = new FoundationResultView(resultVm);
			resultView.ShowDialog();
		}

		partial void OnCapBeTongChanged(string? value)
		{
			(Rb, Rbt) = value switch
			{
				"B15" => (8.5, 0.75),
				"B20" => (11.5, 0.90),
				"B25" => (14.5, 1.05),
				"B30" => (17.0, 1.20),
				"B35" => (19.5, 1.35),
				"B40" => (22.0, 1.40),
				_ => (14.5, 1.05)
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
				_ => 350
			};
		}
	}
}
