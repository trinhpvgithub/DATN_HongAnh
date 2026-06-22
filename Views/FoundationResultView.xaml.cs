using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Views
{
    public sealed partial class FoundationResultView
    {
        public FoundationResultView(FoundationResultViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
            viewModel.RequestClose        = result => DialogResult = result;
            viewModel.ShowStatisticsAction = (vm, count) =>
            {
                var statsVm   = new SteelStatisticsViewModel(vm, count);
                var statsView = new SteelStatisticsView(statsVm) { Owner = this };
                statsView.ShowDialog();
            };
        }
    }
}
