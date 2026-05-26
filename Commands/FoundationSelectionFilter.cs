using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;

namespace FoundationDesigner.Commands
{
    /// <summary>
    /// Chỉ cho phép chọn các phần tử thuộc category Structural Foundations
    /// </summary>
    public class FoundationSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem.Category?.Id.IntegerValue == (int)BuiltInCategory.OST_StructuralFoundation;
        }

        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}
