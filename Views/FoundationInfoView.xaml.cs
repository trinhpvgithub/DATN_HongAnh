using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Views
{
    public sealed partial class FoundationInfoView
    {
        public FoundationInfoView(FoundationInfoViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
            viewModel.RequestClose = result => DialogResult = result;
        }
    }
}
