using Autodesk.Revit.Attributes;
using FoundationDesigner.ViewModels;
using FoundationDesigner.Views;
using Nice3point.Revit.Toolkit.External;

namespace FoundationDesigner.Commands
{
    /// <summary>
    ///     External command entry point
    /// </summary>
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new FoundationDesignerViewModel();
            var view = new FoundationDesignerView(viewModel);
            view.ShowDialog();
        }
    }
}