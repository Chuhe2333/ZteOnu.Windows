using System.Globalization;

namespace ZteOnuWindows
{
    internal enum UiLang
    {
        Zh,
        En
    }

    internal static class I18n
    {
        public static UiLang Current = CultureInfo.CurrentUICulture.Name.StartsWith("zh")
            ? UiLang.Zh
            : UiLang.En;

        public static string T(string zh, string en)
        {
            return Current == UiLang.Zh ? zh : en;
        }
    }
}
