using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Views
{
    public sealed partial class SteelStatisticsView
    {
        public SteelStatisticsView(SteelStatisticsViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
        }
    }
}
