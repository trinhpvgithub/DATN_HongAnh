using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI.Selection;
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
            // Bước 1: Pick móng trong Revit
            Reference pickedRef;
            try
            {
                pickedRef = UiDocument.Selection.PickObject(
                    ObjectType.Element,
                    new FoundationSelectionFilter(),
                    "Chọn móng đơn cần tính toán");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return;
            }

            // Bước 2: Trích xuất kích thước từ element được chọn
            var element = Document.GetElement(pickedRef);
            var pickInfo = FoundationExtractor.Extract(Document, element);

            // Bước 3: Hiển thị dialog thông tin móng và cột
            var infoVm = new FoundationInfoViewModel(pickInfo);
            var infoView = new FoundationInfoView(infoVm);
            if (infoView.ShowDialog() != true) return;

            // Lấy lại info (user có thể đã chỉnh sửa)
            var confirmedInfo = infoVm.ToPickInfo();

            // Bước 4: Hiển thị dialog nhập tải trọng
            // Truyền Document và ElementId để sau này dùng đặt thép vào Revit
            var foundationId = element.Id;
            var designerVm = new FoundationDesignerViewModel(confirmedInfo, Document, foundationId);
            var designerView = new FoundationDesignerView(designerVm);
            designerView.ShowDialog();

            // Bước 5: Nếu người dùng nhấn "Tính toán", mở kết quả sau khi designer view đã đóng
            if (designerVm.PendingResult != null)
            {
                var resultView = new FoundationResultView(designerVm.PendingResult);
                resultView.ShowDialog();
            }
        }
    }
}