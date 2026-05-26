using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FoundationDesigner.Models;

namespace FoundationDesigner.ViewModels
{
    public sealed partial class FoundationInfoViewModel : ObservableObject
    {
        // ============================================================
        // Kích thước móng (lấy từ Revit, có thể chỉnh sửa)
        // ============================================================
        [ObservableProperty] private double _foundationB;    // chiều rộng móng  (m)
        [ObservableProperty] private double _foundationL;    // chiều dài móng   (m)
        [ObservableProperty] private double _foundationH;    // chiều cao móng   (m)

        // ============================================================
        // Kích thước cột (lấy từ Revit, có thể chỉnh sửa)
        // ============================================================
        [ObservableProperty] private double _columnB;        // chiều rộng cột   (m)
        [ObservableProperty] private double _columnH;        // chiều cao cột    (m)

        // ============================================================
        // Thông tin element
        // ============================================================
        public string FamilyName   { get; }
        public string ElementIdStr { get; }

        public FoundationInfoViewModel(FoundationPickInfo info)
        {
            _foundationB  = info.FoundationB;
            _foundationL  = info.FoundationL;
            _foundationH  = info.FoundationH;
            _columnB      = info.ColumnB;
            _columnH      = info.ColumnH;
            FamilyName    = info.FamilyName;
            ElementIdStr  = info.ElementIdStr;
        }

        /// <summary>Trả về FoundationPickInfo với dữ liệu đã được chỉnh sửa bởi user</summary>
        public FoundationPickInfo ToPickInfo() => new()
        {
            FoundationB  = FoundationB,
            FoundationL  = FoundationL,
            FoundationH  = FoundationH,
            ColumnB      = ColumnB,
            ColumnH      = ColumnH,
            FamilyName   = FamilyName,
            ElementIdStr = ElementIdStr,
        };

        // ============================================================
        // Dialog commands
        // ============================================================
        public Action<bool?>? RequestClose { get; set; }

        [RelayCommand]
        private void Continue() => RequestClose?.Invoke(true);

        [RelayCommand]
        private void Cancel() => RequestClose?.Invoke(false);
    }
}
