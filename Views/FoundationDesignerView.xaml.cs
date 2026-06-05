using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using FoundationDesigner.ViewModels;
using Color = System.Windows.Media.Color;

namespace FoundationDesigner.Views
{
	public sealed partial class FoundationDesignerView
	{
		private readonly FoundationDesignerViewModel _vm;

		public FoundationDesignerView(FoundationDesignerViewModel viewModel)
		{
			_vm = viewModel;
			DataContext = viewModel;
			InitializeComponent();
			viewModel.RequestClose = result => DialogResult = result;

			Loaded += (_, __) => DrawSoilProfile();

			// Vẽ lại khi hm thay đổi
			viewModel.PropertyChanged += (_, e) =>
			{
				if (e.PropertyName is nameof(FoundationDesignerViewModel.Hm))
					DrawSoilProfile();
			};

			// Vẽ lại khi thêm/xóa lớp
			viewModel.SoilLayers.CollectionChanged += (_, e) =>
			{
				if (e.NewItems != null)
					foreach (SoilLayerViewModel layer in e.NewItems)
						layer.PropertyChanged += (_, __) => DrawSoilProfile();
				DrawSoilProfile();
			};

			// Vẽ lại khi sửa thông số lớp
			foreach (var layer in viewModel.SoilLayers)
				layer.PropertyChanged += (_, __) => DrawSoilProfile();
		}

		// ── Màu sắc các lớp đất (tông màu đất) ──────────────────────────
		private static readonly Color[] BaseColors =
		{
			Color.FromRgb(242, 224, 170),   // cát vàng nhạt
			Color.FromRgb(195, 155, 100),   // sét pha nâu
			Color.FromRgb(150, 110, 65),    // sét nâu đậm
			Color.FromRgb(170, 200, 150),   // sét xanh olive
			Color.FromRgb(215, 190, 140),   // cát pha
			Color.FromRgb(135, 100, 70),    // đất đậm
		};

		private static readonly Color[] HatchColors =
		{
			Color.FromRgb(160, 120, 50),
			Color.FromRgb(120, 80, 30),
			Color.FromRgb(90, 60, 20),
			Color.FromRgb(90, 130, 70),
			Color.FromRgb(140, 105, 55),
			Color.FromRgb(90, 65, 35),
		};

		// ─────────────────────────────────────────────────────────────────
		private void DrawSoilProfile()
		{
			SoilCanvas.Children.Clear();

			double cw = SoilCanvas.Width;    // 278
			double ch = SoilCanvas.Height;   // 400

			const double leftAxis  = 38.0;
			const double rightPad  =  6.0;
			const double topOff    = 22.0;
			const double botPad    = 14.0;

			double drawW = cw - leftAxis - rightPad;
			double drawH = ch - topOff - botPad;

			var layers = _vm.SoilLayers;
			double hm  = _vm.Hm;

			if (layers.Count == 0) return;

			double totalDepth = Math.Max(layers.Sum(l => l.ChieuDay), Math.Max(hm + 0.5, 1.0));
			double scale      = drawH / totalDepth;   // px / m

			// ── Tiêu đề ────────────────────────────────────────────────
			PutText("Địa tầng", leftAxis, 3, 11, FontWeights.SemiBold,
					Color.FromRgb(21, 101, 192));

			// ── Trục độ sâu (đường dọc) ────────────────────────────────
			PutLine(leftAxis, topOff, leftAxis, topOff + drawH, Colors.DimGray, 1.0);

			// ── Mặt đất ────────────────────────────────────────────────
			PutLine(leftAxis, topOff, cw - rightPad, topOff, Colors.Black, 2.0);
			PutDepthTick("0.00", leftAxis, topOff);

			// ── Vẽ từng lớp đất ────────────────────────────────────────
			double cumDepth = 0;
			for (int i = 0; i < layers.Count; i++)
			{
				var layer  = layers[i];
				double yT  = topOff + cumDepth           * scale;
				double yB  = topOff + (cumDepth + layer.ChieuDay) * scale;
				yB         = Math.Min(yB, topOff + drawH);
				double lh  = yB - yT;
				if (yT >= topOff + drawH || lh < 0.5) break;

				// Hình chữ nhật lớp đất (fill + gạch chéo)
				var rect = new System.Windows.Shapes.Rectangle
				{
					Width           = drawW,
					Height          = Math.Max(lh, 1),
					Fill            = MakeHatchBrush(BaseColors[i % BaseColors.Length],
					                                HatchColors[i % HatchColors.Length], i),
					Stroke          = new SolidColorBrush(Color.FromRgb(110, 70, 30)),
					StrokeThickness = 0.5
				};
				Canvas.SetLeft(rect, leftAxis);
				Canvas.SetTop(rect,  yT);
				SoilCanvas.Children.Add(rect);

				// Tên lớp + chiều dày
				if (lh >= 18)
					PutText($"Lớp {layer.SoThuTu}   h = {layer.ChieuDay:N1} m",
							leftAxis + 5, yT + 3, 10, FontWeights.SemiBold,
							Color.FromRgb(40, 20, 5));

				// Thông số địa chất
				if (lh >= 34)
					PutText($"γ = {layer.Gamma:N1}   c = {layer.LucDinh:N0}   φ = {layer.GocMaSat:N0}°",
							leftAxis + 5, yT + 18, 9, FontWeights.Normal,
							Color.FromRgb(75, 45, 15));

				// Đường ranh giới lớp (nét đứt)
				cumDepth += layer.ChieuDay;
				double yBound = topOff + cumDepth * scale;
				yBound = Math.Min(yBound, topOff + drawH);

				if (i < layers.Count - 1 && yBound < topOff + drawH)
				{
					var sep = new System.Windows.Shapes.Line
					{
						X1 = leftAxis, Y1 = yBound,
						X2 = cw - rightPad, Y2 = yBound,
						Stroke          = new SolidColorBrush(Color.FromRgb(100, 60, 20)),
						StrokeThickness = 1.0,
						StrokeDashArray = new DoubleCollection { 5, 2.5 }
					};
					SoilCanvas.Children.Add(sep);
				}

				PutDepthTick($"{cumDepth:N2}", leftAxis, Math.Min(yBound, topOff + drawH));
				if (cumDepth >= totalDepth) break;
			}

			// ── Đường độ sâu đặt móng hm (nét đứt đỏ) ─────────────────
			double yHm = topOff + hm * scale;
			if (yHm > topOff + 4 && yHm <= topOff + drawH)
			{
				var hmLine = new System.Windows.Shapes.Line
				{
					X1 = leftAxis, Y1 = yHm,
					X2 = cw - rightPad, Y2 = yHm,
					Stroke          = new SolidColorBrush(Color.FromRgb(198, 40, 40)),
					StrokeThickness = 1.5,
					StrokeDashArray = new DoubleCollection { 7, 3 }
				};
				SoilCanvas.Children.Add(hmLine);

				// Nhãn hm (góc phải)
				PutText($"hm = {hm:N2} m",
						cw - rightPad - 58, yHm + 3, 9,
						FontWeights.SemiBold, Color.FromRgb(198, 40, 40));

				// ── Vẽ móng đơn ───────────────────────────────────────
				double fndH  = Math.Max(scale * 0.4, 12);
				double fndW  = drawW * 0.52;
				double colW  = drawW * 0.16;
				double fndX  = leftAxis + (drawW - fndW) / 2.0;
				double colX  = leftAxis + (drawW - colW) / 2.0;
				double colH  = Math.Max(yHm - fndH - topOff, 0);

				// Cột bê tông (trên móng)
				if (colH > 1)
				{
					var col = new System.Windows.Shapes.Rectangle
					{
						Width           = colW,
						Height          = colH,
						Fill            = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
						Stroke          = new SolidColorBrush(Color.FromRgb(70, 70, 70)),
						StrokeThickness = 1.0
					};
					Canvas.SetLeft(col, colX);
					Canvas.SetTop(col,  yHm - fndH - colH);
					SoilCanvas.Children.Add(col);
				}

				// Bản móng
				var fnd = new System.Windows.Shapes.Rectangle
				{
					Width           = fndW,
					Height          = fndH,
					Fill            = new SolidColorBrush(Color.FromRgb(185, 185, 185)),
					Stroke          = new SolidColorBrush(Color.FromRgb(50, 50, 50)),
					StrokeThickness = 1.2
				};
				Canvas.SetLeft(fnd, fndX);
				Canvas.SetTop(fnd,  yHm - fndH);
				SoilCanvas.Children.Add(fnd);

				// Gạch chéo bê tông trên móng
				var clip = new RectangleGeometry(new Rect(fndX, yHm - fndH, fndW, fndH));
				for (double x = fndX - fndH; x < fndX + fndW + fndH; x += 8)
				{
					var hl = new System.Windows.Shapes.Line
					{
						X1 = x, Y1 = yHm - fndH,
						X2 = x + fndH, Y2 = yHm,
						Stroke          = new SolidColorBrush(Color.FromArgb(70, 60, 60, 60)),
						StrokeThickness = 0.7,
						Clip            = clip
					};
					SoilCanvas.Children.Add(hl);
				}
			}
		}

		// ─────────────────────────────────────────────────────────────────
		// Helpers vẽ
		// ─────────────────────────────────────────────────────────────────

		/// <summary>Tạo DrawingBrush gạch chéo cho lớp đất.</summary>
		private static Brush MakeHatchBrush(Color baseColor, Color lineColor, int layerIndex)
		{
			var dg = new DrawingGroup();

			// Nền
			dg.Children.Add(new GeometryDrawing(
				new SolidColorBrush(baseColor), null,
				new RectangleGeometry(new Rect(0, 0, 10, 10))));

			// Gạch chéo (lớp chẵn: /, lớp lẻ: \)
			string path = layerIndex % 2 == 0
				? "M 0,10 L 10,0 M -1,1 L 1,-1 M 9,11 L 11,9"
				: "M 0,0 L 10,10 M -1,9 L 1,11 M 9,-1 L 11,1";

			var pen = new Pen(new SolidColorBrush(
				Color.FromArgb(90, lineColor.R, lineColor.G, lineColor.B)), 0.8);
			dg.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(path)));

			return new DrawingBrush
			{
				Drawing       = dg,
				TileMode      = TileMode.Tile,
				Viewport      = new Rect(0, 0, 10, 10),
				ViewportUnits = BrushMappingMode.Absolute
			};
		}

		/// <summary>Vạch dấu độ sâu + nhãn số trên trục bên trái.</summary>
		private void PutDepthTick(string text, double axisX, double y)
		{
			// Vạch tick
			PutLine(axisX - 4, y, axisX, y, Colors.DimGray, 1.0);

			// Nhãn (căn phải trước trục)
			var tb = new TextBlock
			{
				Text          = text,
				FontSize      = 8.5,
				Foreground    = new SolidColorBrush(Color.FromRgb(70, 70, 70)),
				TextAlignment = TextAlignment.Right,
				Width         = axisX - 6
			};
			Canvas.SetLeft(tb, 0);
			Canvas.SetTop(tb,  y - 7);
			SoilCanvas.Children.Add(tb);
		}

		private void PutText(string text, double x, double y,
							 double size, FontWeight weight, Color color)
		{
			var tb = new TextBlock
			{
				Text       = text,
				FontSize   = size,
				FontWeight = weight,
				Foreground = new SolidColorBrush(color)
			};
			Canvas.SetLeft(tb, x);
			Canvas.SetTop(tb,  y);
			SoilCanvas.Children.Add(tb);
		}

		private void PutLine(double x1, double y1, double x2, double y2,
							 Color color, double thickness)
		{
			SoilCanvas.Children.Add(new System.Windows.Shapes.Line
			{
				X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
				Stroke          = new SolidColorBrush(color),
				StrokeThickness = thickness
			});
		}
	}
}
