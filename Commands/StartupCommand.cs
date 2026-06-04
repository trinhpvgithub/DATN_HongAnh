using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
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
            // Bước 1: Pick nhiều móng trong Revit
            IList<Reference> pickedRefs;
            try
            {
                pickedRefs = UiDocument.Selection.PickObjects(
                    ObjectType.Element,
                    new FoundationSelectionFilter(),
                    "Chọn các móng đơn cần tính toán (nhấn Finish khi xong)");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return;
            }

            if (pickedRefs.Count == 0) return;

            // Bước 2: Trích xuất kích thước từ móng đầu tiên để làm đại diện
            var firstElement = Document.GetElement(pickedRefs[0]);
            var pickInfo = FoundationExtractor.Extract(Document, firstElement);

            // Bước 3: Hiển thị dialog thông tin móng và cột
            var infoVm = new FoundationInfoViewModel(pickInfo);
            var infoView = new FoundationInfoView(infoVm);
            if (infoView.ShowDialog() != true) return;

            // Lấy lại info (user có thể đã chỉnh sửa)
            var confirmedInfo = infoVm.ToPickInfo();

            // Bước 4 & 5: Vòng lặp designer → kết quả.
            // Nếu kết quả không đạt và người dùng nhấn Hủy → mở lại form thiết kế để sửa.
            var foundationIds = pickedRefs.Select(r => r.ElementId).ToList();
            var designerVm = new FoundationDesignerViewModel(confirmedInfo, Document, foundationIds);

            while (true)
            {
                designerVm.ResetPendingResult();

                var designerView = new FoundationDesignerView(designerVm);
                designerView.ShowDialog();

                if (designerVm.PendingResult == null) break;   // người dùng đóng/hủy designer

                var resultView = new FoundationResultView(designerVm.PendingResult);
                resultView.ShowDialog();

                if (!designerVm.PendingResult.ReturnToDesigner) break;  // kết quả đạt hoặc người dùng OK
                // Ngược lại: kết quả không đạt + nhấn Hủy → lặp lại, mở lại form thiết kế
            }
        }
    }
}