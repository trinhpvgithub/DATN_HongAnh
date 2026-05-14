using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FoundationDesigner.ViewModels
{
    public sealed partial class FoundationResultViewModel : ObservableObject
    {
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

        // ---- Kiem tra dieu kien nen ----
        public bool CheckQtb  => QTb  <= R;
        public bool CheckQmax => QMax <= 1.2 * R;
        public bool CheckQmin => QMin >= 0;

        partial void OnRChanged(double value)
        {
            OnPropertyChanged(nameof(CheckQtb));
            OnPropertyChanged(nameof(CheckQmax));
        }
        partial void OnQTbChanged(double value)  => OnPropertyChanged(nameof(CheckQtb));
        partial void OnQMaxChanged(double value)  => OnPropertyChanged(nameof(CheckQmax));
        partial void OnQMinChanged(double value)  => OnPropertyChanged(nameof(CheckQmin));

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
        [ObservableProperty] private string? _diaX = "φ12";
        [ObservableProperty] private double  _spacingX = 150;   // mm
        [ObservableProperty] private double  _asxActual;        // mm2/m (tu tinh)

        // ---- Phuong Y ----
        [ObservableProperty] private string? _diaY = "φ12";
        [ObservableProperty] private double  _spacingY = 150;
        [ObservableProperty] private double  _asyActual;

        public bool CheckAsx => AsxActual >= AsxRequired;
        public bool CheckAsy => AsyActual >= AsyRequired;

        partial void OnDiaXChanged(string? value)    => UpdateAsxActual();
        partial void OnSpacingXChanged(double value)  => UpdateAsxActual();
        partial void OnDiaYChanged(string? value)    => UpdateAsyActual();
        partial void OnSpacingYChanged(double value)  => UpdateAsyActual();
        partial void OnAsxRequiredChanged(double value) => OnPropertyChanged(nameof(CheckAsx));
        partial void OnAsyRequiredChanged(double value) => OnPropertyChanged(nameof(CheckAsy));

        private void UpdateAsxActual()
        {
            if (DiaX is not null && BarArea.TryGetValue(DiaX, out var a) && SpacingX > 0)
                AsxActual = Math.Round(a / SpacingX * 1000, 1);
            OnPropertyChanged(nameof(CheckAsx));
        }

        private void UpdateAsyActual()
        {
            if (DiaY is not null && BarArea.TryGetValue(DiaY, out var a) && SpacingY > 0)
                AsyActual = Math.Round(a / SpacingY * 1000, 1);
            OnPropertyChanged(nameof(CheckAsy));
        }

        // ============================================================
        // Dialog commands
        // ============================================================
        public Action<bool?>? RequestClose { get; set; }

        [RelayCommand]
        private void Ok() => RequestClose?.Invoke(true);

        [RelayCommand]
        private void Cancel() => RequestClose?.Invoke(false);
    }
}
