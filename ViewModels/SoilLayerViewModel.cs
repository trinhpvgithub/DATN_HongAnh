using CommunityToolkit.Mvvm.ComponentModel;

namespace FoundationDesigner.ViewModels
{
	public sealed partial class SoilLayerViewModel : ObservableObject
	{
		[ObservableProperty] private int    _soThuTu;
		[ObservableProperty] private double _chieuDay;   // m        - chiều dày lớp
		[ObservableProperty] private double _gamma;      // kN/m³    - dung trọng tự nhiên
		[ObservableProperty] private double _linhDinh;   // kPa      - lực dính c
		[ObservableProperty] private double _gocMaSat;   // °        - góc ma sát trong φ
	}
}
