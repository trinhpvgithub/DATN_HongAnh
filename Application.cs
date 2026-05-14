using FoundationDesigner.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace FoundationDesigner
{
    /// <summary>
    ///     Application entry point
    /// </summary>
    [UsedImplicitly]
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            CreateRibbon();
        }

        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Commands", "FoundationDesigner");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/FoundationDesigner;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/FoundationDesigner;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}