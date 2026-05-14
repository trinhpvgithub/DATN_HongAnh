using FoundationDesigner.ViewModels;

namespace FoundationDesigner.Views
{
    public sealed partial class FoundationDesignerView
    {
        public FoundationDesignerView(FoundationDesignerViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
            viewModel.RequestClose = result => DialogResult = result;
        }
    }
}