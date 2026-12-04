using System.Globalization;

namespace unlockfps_nc.Service
{
    public static class L10n
    {
        public const string LangAuto = "auto";
        public const string LangZhCn = "zh-CN";
        public const string LangEnUs = "en-US";

        public static string CurrentSetting { get; private set; } = LangAuto;
        public static bool IsChinese { get; private set; } = DetectSystemChinese();

        public static event Action? LanguageChanged;

        public static void SetLanguage(string? setting)
        {
            var normalized = Normalize(setting);
            var newIsChinese = normalized switch
            {
                LangZhCn => true,
                LangEnUs => false,
                _ => DetectSystemChinese()
            };

            var changed = CurrentSetting != normalized || IsChinese != newIsChinese;
            CurrentSetting = normalized;
            IsChinese = newIsChinese;

            if (changed)
                LanguageChanged?.Invoke();
        }

        public static string Normalize(string? setting)
        {
            if (string.Equals(setting, LangZhCn, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(setting, "zh", StringComparison.OrdinalIgnoreCase))
                return LangZhCn;

            if (string.Equals(setting, LangEnUs, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(setting, "en", StringComparison.OrdinalIgnoreCase))
                return LangEnUs;

            return LangAuto;
        }

        public static int ToIndex(string? setting) => Normalize(setting) switch
        {
            LangZhCn => 1,
            LangEnUs => 2,
            _ => 0
        };

        public static string FromIndex(int index) => index switch
        {
            1 => LangZhCn,
            2 => LangEnUs,
            _ => LangAuto
        };

        public static string T(string en, string zh) => IsChinese ? zh : en;

        private static bool DetectSystemChinese()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .Equals("zh", StringComparison.OrdinalIgnoreCase);
        }
    }
}
