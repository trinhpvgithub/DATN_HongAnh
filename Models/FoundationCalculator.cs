using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Models
{
	/// <summary>
	/// Tính toán móng đơn theo TCVN 9362:2012 / TCXD 45-78.
	/// Đơn vị làm việc: kN, m, MPa.
	/// </summary>
	public static class FoundationCalculator
	{
		private const double NfSteel = 1.15;  // hệ số vượt tải trung bình (tải trọng tính toán)
		private const double CoverM = 0.05;  // lớp bảo vệ bê tông đáy móng = 50 mm

		// ── Bảng hệ số sức chịu tải nền TCXD 45-78 ──────────────────────
		// R = A·b·γ_II  +  Bq·hm·γ_II  +  D·c_II
		private static readonly double[] PhiDeg =
			{  0,   2,   4,   6,   8,  10,  12,  14,  16,  18,
			  20,  22,  24,  26,  28,  30,  32,  34,  36,  38,  40,  45 };

		private static readonly double[] TableA =
			{ 0.00, 0.03, 0.06, 0.10, 0.14, 0.18, 0.23, 0.29, 0.36, 0.43,
			  0.51, 0.61, 0.72, 0.84, 0.98, 1.15, 1.34, 1.55, 1.81, 2.11, 2.46, 3.66 };

		private static readonly double[] TableBq =
			{  1.00, 1.12, 1.25, 1.39, 1.55, 1.73, 1.94, 2.17, 2.43, 2.72,
			   3.06, 3.44, 3.87, 4.37, 4.93, 5.59, 6.35, 7.21, 8.32, 9.44, 10.84, 15.32 };

		private static readonly double[] TableD =
			{  3.14, 3.32, 3.51, 3.71, 3.93, 4.17, 4.42, 4.69, 5.00, 5.31,
			   5.66, 6.04, 6.45, 6.90, 7.40, 7.95, 8.55, 9.21, 9.98, 10.80, 11.73, 14.64 };

		// ─────────────────────────────────────────────────────────────────
		/// <summary>
		/// Thực hiện toàn bộ tính toán và ghi kết quả vào <paramref name="res"/>.
		/// </summary>
		public static void Calculate(FoundationPickInfo pick,
									 FoundationDesignerViewModel inp,
									 FoundationResultViewModel res)
		{
			// ── Đọc thông số đầu vào ─────────────────────────────────────
			double phi = inp.GocMaSat;   // độ
			double c = inp.LinhDinh;   // kPa
			double hm = inp.Hm;         // m
			double gII = inp.GammaDat;   // kN/m³
			double gtb = inp.GammaTb;    // kN/m³
			double N0 = inp.No;         // kN   (tiêu chuẩn)
			double Mx0 = inp.Mxo;        // kN.m
			double My0 = inp.Myo;        // kN.m
			double Qx0 = inp.Qxo;        // kN
			double Qy0 = inp.Qyo;        // kN
			double Rb = inp.Rb;         // MPa
			double Rs = inp.Rs;         // MPa

			double bc = pick.ColumnB > 0 ? pick.ColumnB : 0.30;  // m
			double hc = pick.ColumnH > 0 ? pick.ColumnH : 0.30;  // m
			double H0 = pick.FoundationH > 0 ? pick.FoundationH : 0.50; // m (đề xuất)

			// ── Hệ số sức chịu tải (nội suy theo phi) ───────────────────
			double cA = Interp(TableA, phi);
			double cBq = Interp(TableBq, phi);
			double cD = Interp(TableD, phi);

			// ── Xác định kích thước móng bằng lặp ───────────────────────
			// Khởi đầu từ diện tích sơ bộ (dùng B=1.5m để tính R_0)
			double R0 = CalcR(cA, cBq, cD, 1.5, hm, gII, c);
			double denom = Math.Max(R0 - gtb * hm, 1.0);
			double F_sb = N0 / denom;

			double B = RoundUp(Math.Max(Math.Sqrt(F_sb), 0.5), 0.1);
			double L = B;  // bắt đầu với móng vuông

			double R = 0, qtb = 0, qmax = 0, qmin = 0;

			for (int iter = 0; iter < 40; iter++)
			{
				R = CalcR(cA, cBq, cD, B, hm, gII, c);

				// Tổng lực dọc tại đáy móng (tiêu chuẩn)
				double G = gtb * B * L * hm;
				double N = N0 + G;

				// Mô men tại đáy móng (cộng thêm Qx, Qy × chiều cao móng)
				double Mx = Mx0 + Qy0 * H0;
				double My = My0 + Qx0 * H0;

				// Mô men kháng tiết diện đáy móng
				double Wx = B * L * L / 6.0;   // quanh trục x (biến thiên theo L)
				double Wy = L * B * B / 6.0;   // quanh trục y (biến thiên theo B)

				qtb = N / (B * L);
				qmax = qtb + (Wx > 0 ? Mx / Wx : 0) + (Wy > 0 ? My / Wy : 0);
				qmin = qtb - (Wx > 0 ? Mx / Wx : 0) - (Wy > 0 ? My / Wy : 0);

				bool ok = qtb <= R && qmax <= 1.2 * R && qmin >= 0;
				if (ok) break;

				// Chưa thỏa → tăng kích thước lên 0.1 m
				B = RoundUp(B + 0.1, 0.1);
				L = RoundUp(L + 0.1, 0.1);
			}

			// ── Chiều cao móng (kiểm tra chọc thủng sơ bộ) ───────────────
			// h0_min ≈ max((B-bc)/4, (L-hc)/4)  (quy tắc ngón tay cái)
			double h0_req = Math.Max((B - bc) / 4.0, (L - hc) / 4.0);
			double H = Math.Max(RoundUp(h0_req + CoverM, 0.05), Math.Max(H0, 0.30));

			// ── Ghi kết quả kiểm tra nền ─────────────────────────────────
			res.ColumnB = bc;
			res.ColumnH = hc;
			res.Hm      = hm;

			res.R = Math.Round(R, 2);
			res.QTb = Math.Round(qtb, 2);
			res.QMax = Math.Round(qmax, 2);
			res.QMin = Math.Round(qmin, 2);
			res.FoundationB = Math.Round(B, 2);
			res.FoundationL = Math.Round(L, 2);
			res.FoundationH = Math.Round(H, 2);

			// ── Tính cốt thép (tải trọng tính toán = NfSteel × tiêu chuẩn) ──
			double h0 = H - CoverM;                // m (chiều cao làm việc)
			double qtt = NfSteel * qtb;             // áp lực tính toán (kPa)

			// Cánh tay đòn nhô ra của móng so với mép cột
			double cx = Math.Max((B - bc) / 2.0, 0.0); // nhô ra theo B → thép Asx
			double cy = Math.Max((L - hc) / 2.0, 0.0); // nhô ra theo L → thép Asy

			// Mô men uốn tại mép cột (kN.m/m), phân bố đều = áp lực trung bình
			double mI_Asx = qtt * cx * cx / 2.0;
			double mI_Asy = qtt * cy * cy / 2.0;

			res.AsxRequired = Math.Round(CalcAs(mI_Asx, h0, Rb, Rs), 1);
			res.AsyRequired = Math.Round(CalcAs(mI_Asy, h0, Rb, Rs), 1);
		}

		// ─────────────────────────────────────────────────────────────────
		// Helpers
		// ─────────────────────────────────────────────────────────────────

		/// <summary>Sức chịu tải nền R (kPa) theo TCXD 45-78.</summary>
		private static double CalcR(double A, double Bq, double D,
									double width, double hm, double gII, double c)
			=> A * width * gII + Bq * hm * gII + D * c;

		/// <summary>
		/// Diện tích cốt thép yêu cầu [mm²/m] theo TCVN 5574-2018.
		/// </summary>
		/// <param name="m">Mô men đơn vị [kN.m/m].</param>
		/// <param name="h0">Chiều cao làm việc [m].</param>
		/// <param name="Rb_MPa">Cường độ chịu nén bê tông [MPa].</param>
		/// <param name="Rs_MPa">Cường độ cốt thép [MPa].</param>
		private static double CalcAs(double m, double h0, double Rb_MPa, double Rs_MPa)
		{
			if (m <= 0 || h0 <= 0) return AsMim(h0);

			double Rb = Rb_MPa * 1000.0;   // MPa → kN/m²
			double Rs = Rs_MPa * 1000.0;   // MPa → kN/m²

			// alpha_m = M / (Rb · b · h0²),  b = 1 m
			double alpha_m = m / (Rb * h0 * h0);
			if (alpha_m >= 0.5) alpha_m = 0.499;   // giới hạn xi < 1

			double xi = 1.0 - Math.Sqrt(1.0 - 2.0 * alpha_m);
			double As = xi * Rb * h0 / Rs;         // m²/m

			return Math.Max(As * 1.0e6, AsMim(h0));  // mm²/m
		}

		/// <summary>Hàm lượng thép tối thiểu ρ_min = 0.1 % → Asmin [mm²/m].</summary>
		private static double AsMim(double h0)
			=> 0.001 * 1000.0 * (h0 * 1000.0);   // = h0[m] × 1 000 [mm²/m]

		/// <summary>Nội suy tuyến tính theo góc ma sát phi (độ).</summary>
		private static double Interp(double[] table, double phi)
		{
			int n = PhiDeg.Length;
			if (phi <= PhiDeg[0]) return table[0];
			if (phi >= PhiDeg[n - 1]) return table[n - 1];
			for (int i = 1; i < n; i++)
			{
				if (phi <= PhiDeg[i])
				{
					double t = (phi - PhiDeg[i - 1]) / (PhiDeg[i] - PhiDeg[i - 1]);
					return table[i - 1] + t * (table[i] - table[i - 1]);
				}
			}
			return table[n - 1];
		}

		/// <summary>Làm tròn lên bội số của <paramref name="step"/>.</summary>
		private static double RoundUp(double value, double step)
			=> Math.Round(Math.Ceiling(Math.Round(value / step, 8)) * step, 6);
	}
}
