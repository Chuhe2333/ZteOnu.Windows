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
        public static UiLang Current = UiLang.Zh;

        public static string T(string zh, string en)
        {
            return Current == UiLang.Zh ? zh : en;
        }
    }
}
