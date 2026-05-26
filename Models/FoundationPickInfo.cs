namespace FoundationDesigner.Models
{
    public class FoundationPickInfo
    {
        public double FoundationB  { get; set; } = 1.5;  // chiều rộng móng  (m)
        public double FoundationL  { get; set; } = 1.5;  // chiều dài móng   (m)
        public double FoundationH  { get; set; } = 0.5;  // chiều cao móng   (m)
        public double ColumnB      { get; set; } = 0.3;  // chiều rộng cột   (m)
        public double ColumnH      { get; set; } = 0.3;  // chiều cao cột    (m)
        public string FamilyName   { get; set; } = "";
        public string ElementIdStr { get; set; } = "";
    }
}
