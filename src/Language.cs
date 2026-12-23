using System.Globalization;

namespace CodexTilt {
    internal static class Language {
        internal static readonly bool Chinese =
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        internal static string Pick(string en, string zh) {
            return Chinese ? zh : en;
        }

        internal static string PausedForPerformance {
            get {
                return Pick("Tilt paused because Windows took too long to redraw the cursor. Click the tray icon to resume.",
                            "Windows 连续更新过慢，倾斜已暂停。单击托盘图标可恢复。");
            }
        }
    }
}
