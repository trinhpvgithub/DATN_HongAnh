using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Binding = System.Windows.Data.Binding;

namespace FoundationDesigner.Views.Converters
{
    /// <summary>
    /// Cho phép nhập số thập phân dùng cả dấu chấm "." lẫn dấu phẩy ",".
    /// Convert: double → string (dùng dấu chấm, không định dạng thêm)
    /// ConvertBack: string → double, nếu chuỗi chưa hợp lệ (đang gõ dở) thì giữ nguyên giá trị cũ.
    /// </summary>
    public class DoubleToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d)
                return d.ToString("G", CultureInfo.InvariantCulture);
            return value?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string s) return Binding.DoNothing;

            // Chuẩn hóa: cho phép cả dấu chấm lẫn dấu phẩy làm dấu thập phân
            s = s.Trim().Replace(",", ".");

            // Nếu đang gõ dở (ví dụ "1." hay "-") thì không cập nhật, giữ nguyên
            if (s == "-" || s.EndsWith(".")) return Binding.DoNothing;

            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double result))
                return result;

            return Binding.DoNothing;
        }
    }
}
