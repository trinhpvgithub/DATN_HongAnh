using System;
using System.Text;
using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Models
{
	/// <summary>
	/// Tính toán móng đơn theo TCVN 9362:2012 / TCXD 45-78.
	/// Đơn vị làm việc: kN, m, MPa.
	/// </summary>
	public static class FoundationCalculator
	{
		private const double NfSteel = 1.15;   // hệ số vượt tải trung bình
		private const double CoverM  = 0.05;   // lớp bảo vệ bê tông đáy móng = 50 mm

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
		/// Kích thước B, L, H được lấy trực tiếp từ Revit. Nếu không đủ sức
		/// chịu tải thì ghi cảnh báo vào <see cref="FoundationResultViewModel.WarningText"/>.
		/// </summary>
		public static void Calculate(FoundationPickInfo pick,
									 FoundationDesignerViewModel inp,
									 FoundationResultViewModel res)
		{
			// ── Đọc thông số đầu vào ─────────────────────────────────────
			double phi = inp.GocMaSat;   // °
			double c   = inp.LinhDinh;   // kPa
			double hm  = inp.Hm;         // m
			double gII = inp.GammaDat;   // kN/m³
			double gtb = inp.GammaTb;    // kN/m³
			double N0  = inp.No;         // kN
			double Mx0 = inp.Mxo;        // kN.m
			double My0 = inp.Myo;        // kN.m
			double Qx0 = inp.Qxo;        // kN
			double Qy0 = inp.Qyo;        // kN
			double Rb  = inp.Rb;         // MPa
			double Rs  = inp.Rs;         // MPa

			double bc = pick.ColumnB     > 0 ? pick.ColumnB     : 0.30;
			double hc = pick.ColumnH     > 0 ? pick.ColumnH     : 0.30;

			// ── Hệ số sức chịu tải (nội suy theo phi) ───────────────────
			double cA  = Interp(TableA,  phi);
			double cBq = Interp(TableBq, phi);
			double cD  = Interp(TableD,  phi);

			// ── Kích thước sơ bộ tối thiểu (chỉ dùng cho cảnh báo) ──────
			double R0    = CalcR(cA, cBq, cD, 1.5, hm, gII, c);
			double denom = Math.Max(R0 - gtb * hm, 1.0);
			double F_sb  = N0 / denom;
			double B_min = RoundUp(Math.Max(Math.Sqrt(F_sb), 0.5), 0.1);

			// ── Kích thước thật lấy từ Revit ─────────────────────────────
			bool hasRevitB = pick.FoundationB > 0.1;
			bool hasRevitL = pick.FoundationL > 0.1;
			bool hasRevitH = pick.FoundationH > 0.1;

			double B = hasRevitB ? pick.FoundationB : B_min;
			double L = hasRevitL ? pick.FoundationL : B;
			double H = hasRevitH ? pick.FoundationH : 0.50;

			// ── Mô men tại đáy móng ──────────────────────────────────────
			double Mx = Mx0 + Qy0 * H;
			double My = My0 + Qx0 * H;

			// ── Tính toán áp lực nền với kích thước Revit ────────────────
			double R    = CalcR(cA, cBq, cD, B, hm, gII, c);
			double G    = gtb * B * L * hm;
			double N    = N0 + G;
			double Wx   = B * L * L / 6.0;
			double Wy   = L * B * B / 6.0;
			double qtb  = N  / (B * L);
			double qmax = qtb + (Wx > 0 ? Mx / Wx : 0) + (Wy > 0 ? My / Wy : 0);
			double qmin = qtb - (Wx > 0 ? Mx / Wx : 0) - (Wy > 0 ? My / Wy : 0);

			// ── Chiều cao móng tối thiểu yêu cầu ─────────────────────────
			double h0_min = Math.Max((B - bc) / 4.0, (L - hc) / 4.0);
			double H_min  = Math.Max(RoundUp(h0_min + CoverM, 0.05), 0.30);

			// ── Kiểm tra và tạo cảnh báo ─────────────────────────────────
			var sb = new StringBuilder();

			bool sizeOk = qtb <= R && qmax <= 1.2 * R && qmin >= 0;
			if (!sizeOk && (hasRevitB || hasRevitL))
			{
				// Tính kích thước tối thiểu để hiển thị trong cảnh báo
				double reqB = B_min, reqL = B_min;
				for (int i = 0; i < 50; i++)
				{
					double rr    = CalcR(cA, cBq, cD, reqB, hm, gII, c);
					double Gr    = gtb * reqB * reqL * hm;
					double Nr    = N0 + Gr;
					double Wxr   = reqB * reqL * reqL / 6.0;
					double Wyr   = reqL * reqB * reqB / 6.0;
					double qtbr  = Nr / (reqB * reqL);
					double qmaxr = qtbr + (Wxr > 0 ? Mx / Wxr : 0) + (Wyr > 0 ? My / Wyr : 0);
					double qminr = qtbr - (Wxr > 0 ? Mx / Wxr : 0) - (Wyr > 0 ? My / Wyr : 0);
					if (qtbr <= rr && qmaxr <= 1.2 * rr && qminr >= 0) break;
					reqB = RoundUp(reqB + 0.1, 0.1);
					reqL = RoundUp(reqL + 0.1, 0.1);
				}
				sb.AppendLine($"Kích thước móng trong Revit (B×L = {B:N2}×{L:N2} m) KHÔNG ĐỦ khả năng chịu lực.");
				sb.AppendLine($"Kích thước tối thiểu yêu cầu: B×L ≥ {reqB:N2}×{reqL:N2} m.");
			}

			if (hasRevitH && H < H_min)
			{
				sb.AppendLine($"Chiều cao móng trong Revit (h = {H:N2} m) nhỏ hơn yêu cầu tối thiểu ({H_min:N2} m).");
			}

			// ── Chiều cao móng (kiểm tra chọc thủng sơ bộ) ───────────────
			// h0_min ≈ max((B-bc)/4, (L-hc)/4)  (quy tắc ngón tay cái)
			H = Math.Max(RoundUp(h0_min + CoverM, 0.05), Math.Max(H, 0.30));

			// ── Ghi kết quả ──────────────────────────────────────────────
			res.ColumnB = bc;
			res.ColumnH = hc;
			res.Hm      = hm;
			res.R           = Math.Round(R,    2);
			res.QTb         = Math.Round(qtb,  2);
			res.QMax        = Math.Round(qmax, 2);
			res.QMin        = Math.Round(qmin, 2);
			res.FoundationB = Math.Round(B, 2);
			res.FoundationL = Math.Round(L, 2);
			res.FoundationH = Math.Round(H, 2);
			res.HasWarning  = sb.Length > 0;
			res.WarningText = sb.ToString().TrimEnd();

			// ── Cốt thép ─────────────────────────────────────────────────
			double h0     = Math.Max(H - CoverM, 0.1);
			double qtt    = NfSteel * qtb;
			double cx     = Math.Max((B - bc) / 2.0, 0.0);
			double cy     = Math.Max((L - hc) / 2.0, 0.0);
			double mI_Asx = qtt * cx * cx / 2.0;
			double mI_Asy = qtt * cy * cy / 2.0;
			res.AsxRequired = Math.Round(CalcAs(mI_Asx, h0, Rb, Rs), 1);
			res.AsyRequired = Math.Round(CalcAs(mI_Asy, h0, Rb, Rs), 1);

			// ── Kiểm tra chọc thủng (TCVN 5574:2018) ─────────────────────
			// Đáy tháp chọc thủng (mở rộng h0 mỗi phía từ mép cột)
			double bp      = Math.Min(bc + 2.0 * h0, B);
			double lp      = Math.Min(hc + 2.0 * h0, L);
			// Lực chọc thủng: phản lực nền trên phần diện tích ngoài tháp
			double fPunch  = qtt * Math.Max(B * L - bp * lp, 0.0);
			// Chu vi tiết diện kiểm tra (tại h0/2 tính từ mép cột)
			double uM      = 2.0 * ((bc + h0) + (hc + h0));
			// Sức kháng chọc thủng: Rbt (MPa) × 1000 = kN/m²; × u_m × h0
			double Rbt     = inp.Rbt;
			double fResist = Rbt * 1000.0 * uM * h0;
			res.PunchingForce  = Math.Round(fPunch,  2);
			res.PunchingResist = Math.Round(fResist, 2);
		}

		// ─────────────────────────────────────────────────────────────────
		// Helpers
		// ─────────────────────────────────────────────────────────────────

		/// <summary>Sức chịu tải nền R (kPa) theo TCXD 45-78.</summary>
		private static double CalcR(double A, double Bq, double D,
									double width, double hm, double gII, double c)
			=> A * width * gII + Bq * hm * gII + D * c;

		/// <summary>Diện tích cốt thép yêu cầu [mm²/m] theo TCVN 5574-2018.</summary>
		private static double CalcAs(double m, double h0, double Rb_MPa, double Rs_MPa)
		{
			if (m <= 0 || h0 <= 0) return AsMim(h0);

			double Rb = Rb_MPa * 1000.0;
			double Rs = Rs_MPa * 1000.0;

			double alpha_m = m / (Rb * h0 * h0);
			if (alpha_m >= 0.5) alpha_m = 0.499;

			double xi = 1.0 - Math.Sqrt(1.0 - 2.0 * alpha_m);
			double As = xi * Rb * h0 / Rs;

			return Math.Max(As * 1.0e6, AsMim(h0));
		}

		/// <summary>Hàm lượng thép tối thiểu ρ_min = 0.1 %.</summary>
		private static double AsMim(double h0)
			=> 0.001 * 1000.0 * (h0 * 1000.0);

		/// <summary>Nội suy tuyến tính theo góc ma sát phi (độ).</summary>
		private static double Interp(double[] table, double phi)
		{
			int n = PhiDeg.Length;
			if (phi <= PhiDeg[0])     return table[0];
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
