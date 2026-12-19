using System.Globalization;

namespace AvianBastion.Core
{
    /// <summary>
    /// Culture-safe Turkish string casing utilities so 'i' -> 'İ' and 'ı' -> 'I'
    /// never get corrupted by InvariantCulture.
    /// </summary>
    public static class TurkishText
    {
        public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("tr-TR");

        public static string ToUpper(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value.ToUpper(Culture);
        }

        public static string ToLower(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value.ToLower(Culture);
        }
    }
}
