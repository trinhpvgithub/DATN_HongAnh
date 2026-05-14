using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Views
{
    public sealed partial class FoundationResultView
    {
        public FoundationResultView(FoundationResultViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
            viewModel.RequestClose = result => DialogResult = result;
        }
    }
}
