using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FoundationDesigner.Views;

namespace FoundationDesigner.ViewModels
{
	public sealed partial class FoundationDesignerViewModel : ObservableObject
	{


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
			// --- Cac he so kha nang chiu tai (Nq, Nc, Ngamma) theo Meyerhof ---
			double phiRad = GocMaSat * Math.PI / 180.0;
			double Nq = Math.Exp(Math.PI * Math.Tan(phiRad))
			            * Math.Pow(Math.Tan(Math.PI / 4.0 + phiRad / 2.0), 2);
			double Nc = GocMaSat > 0 ? (Nq - 1.0) / Math.Tan(phiRad) : 5.14;
			double Ngamma = 2.0 * (Nq - 1.0) * Math.Tan(phiRad);

			const double m1 = 1.1, m2 = 1.0, ktc = 1.0;

			// --- Uoc tinh R ban dau (bo qua so hang phu thuoc B) ---
			double R0 = m1 * m2 / ktc * (Nq * Hm * GammaTb + Nc * LinhDinh);
			double denominator = R0 - GammaTb * Hm;
			if (denominator <= 0) denominator = R0;

			double F = No / denominator;
			if (F <= 0 || double.IsNaN(F) || double.IsInfinity(F)) F = 4.0;

			double B = Math.Ceiling(Math.Sqrt(F) * 10.0) / 10.0;
			double L = B;

			// --- Lap lai 1 lan de chinh xac hon ---
			double R = m1 * m2 / ktc * (0.5 * Ngamma * B * GammaDat + Nq * Hm * GammaTb + Nc * LinhDinh);
			denominator = R - GammaTb * Hm;
			if (denominator <= 0) denominator = R;
			F = No / denominator;
			if (F <= 0 || double.IsNaN(F) || double.IsInfinity(F)) F = 4.0;
			B = Math.Ceiling(Math.Sqrt(F) * 10.0) / 10.0;
			L = B;
			R = m1 * m2 / ktc * (0.5 * Ngamma * B * GammaDat + Nq * Hm * GammaTb + Nc * LinhDinh);

			// --- Ap luc tai day mong ---
			double G = GammaTb * Hm * B * L;
			double N_total = No + G;
			double qtb = N_total / (B * L);
			double Mx_total = Mxo + Qyo * Hm;
			double My_total = Myo + Qxo * Hm;
			double Wx = B * L * L / 6.0;
			double Wy = L * B * B / 6.0;
			double qmax = qtb + Mx_total / Wx + My_total / Wy;
			double qmin = qtb - Mx_total / Wx - My_total / Wy;

			// --- Chieu cao mong (don gian: h0 >= 0.2B, lam tron len 0.1m) ---
			double h0 = Math.Ceiling(0.2 * B * 10.0) / 10.0;
			if (h0 < 0.25) h0 = 0.25;
			double H = h0 + 0.05; // cong them lop bao ve 50mm

			// --- Dien tich cot thep yeu cau (mo hinh consol tu mat cot) ---
			const double bc = 0.3, lc = 0.3; // gia thiet tiet dien cot 300x300 mm
			double armX = (B - bc) / 2.0;
			double armY = (L - lc) / 2.0;
			double Mfnd_x = qmax * armX * armX / 2.0; // kN.m/m
			double Mfnd_y = qmax * armY * armY / 2.0;
			double Rs_kNm2 = Rs * 1000.0;             // MPa -> kN/m2
			double asxReq = Mfnd_x / (0.9 * h0 * Rs_kNm2) * 1e6; // mm2/m
			double asyReq = Mfnd_y / (0.9 * h0 * Rs_kNm2) * 1e6;

			var resultVm = new FoundationResultViewModel
			{
				R            = Math.Round(R,    2),
				QMax         = Math.Round(qmax, 2),
				QMin         = Math.Round(qmin, 2),
				QTb          = Math.Round(qtb,  2),
				FoundationB  = B,
				FoundationL  = L,
				FoundationH  = H,
				AsxRequired  = Math.Round(asxReq, 1),
				AsyRequired  = Math.Round(asyReq, 1),
			};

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
