using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CodexTilt {
    // Fixed order used by the Pointers tab. The last three slots hold the selected
    // scheme name, its source and the user's named scheme entry respectively.
    internal static class Slots {
        internal const string Scheme = "Codex Shadow";
        internal static readonly string[] Roles = (
            "Arrow Help AppStarting Wait Crosshair IBeam NWPen No SizeNS SizeWE " +
            "SizeNWSE SizeNESW SizeAll UpArrow Hand Pin Person").Split(' ');
        internal const int Name = 17, Source = 18, Saved = 19, Count = 20;
        internal static string Key(int i) {
            return i == Name ? "" : i == Source ? "Scheme Source" : i == Saved ? Scheme : Roles[i];
        }
        internal static bool HasArrow(int i) { return CursorManifest.SmallHashes[i] != null; }
        internal static string FileName(int i, ArrowSize size = ArrowSize.Large) {
            string variant = HasArrow(i) && size != ArrowSize.Unknown ? "-" + size : "";
            return (i + 1).ToString("00", CultureInfo.InvariantCulture) + "-" + Roles[i] + variant +
                (i == 2 || i == 3 ? ".ani" : ".cur");
        }
    }

    [Serializable]
    internal sealed class Setting {
        public RegistryValueKind Kind;
        public string Value;
        public Setting(RegistryValueKind kind, string value) { Kind = kind; Value = value; }
        public bool Same(Setting other) {
            return other != null && Kind == other.Kind && Value == other.Value;
        }
    }

    internal interface IProfile {
        Setting Read(int i);
        void Write(int i, Setting setting);
        void Refresh();
    }

    internal sealed class WindowsProfile : IProfile {
        const string Root = @"Control Panel\Cursors";
        static string PathFor(int i) { return i == Slots.Saved ? Root + @"\Schemes" : Root; }

        readonly string savedName;
        internal WindowsProfile(string savedName = Slots.Scheme) { this.savedName = savedName; }
        string Key(int i) { return i == Slots.Saved ? savedName : Slots.Key(i); }

        public Setting Read(int i) {
            using (var key = Registry.CurrentUser.OpenSubKey(PathFor(i))) {
                object value = key == null ? null :
                    key.GetValue(Key(i), null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (value == null) return new Setting(RegistryValueKind.Unknown, null);
                return new Setting(key.GetValueKind(Key(i)), Convert.ToString(value, CultureInfo.InvariantCulture));
            }
        }
        public void Write(int i, Setting setting) {
            using (var key = Registry.CurrentUser.CreateSubKey(PathFor(i))) {
                if (setting.Value == null) key.DeleteValue(Key(i), false);
                else if (setting.Kind == RegistryValueKind.DWord)
                    key.SetValue(Key(i), int.Parse(setting.Value, CultureInfo.InvariantCulture), setting.Kind);
                else key.SetValue(Key(i), setting.Value, setting.Kind);
            }
        }
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool SystemParametersInfoW(uint action, uint param, IntPtr data, uint flags);
        [DllImport("user32.dll", SetLastError=true, CharSet=CharSet.Unicode)]
        static extern IntPtr LoadImageW(IntPtr instance, string file, uint type, int w, int h, uint flags);
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool SetSystemCursor(IntPtr cursor, uint id);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int id);

        public void Refresh() {
            if (!SystemParametersInfoW(0x57, 0, IntPtr.Zero, 0))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            RefreshPerson();
        }
        // Some Windows builds leave Person unchanged after SPI_SETCURSORS
        // or reload the system default at sign-in. Never replace a custom icon
        // when repairing a previously saved Codex Shadow selection.
        internal void RefreshPerson(ArrowSize expected = ArrowSize.Unknown) {
            string person = Read(16).Value;
            if (string.IsNullOrWhiteSpace(person)) return;
            string path = Environment.ExpandEnvironmentVariables(person);
            if (!File.Exists(path)) return;
            if (expected != ArrowSize.Unknown && Arrows.Identify(path,16) != expected) return;
            int n = GetSystemMetrics(13);
            IntPtr copy = LoadImageW(IntPtr.Zero, path, 2, n, n, 16);
            if (copy == IntPtr.Zero || !SetSystemCursor(copy, 32672))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
