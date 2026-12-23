using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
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
        internal static string FileName(int i) {
            return (i + 1).ToString("00", CultureInfo.InvariantCulture) + "-" + Roles[i] +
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

        public Setting Read(int i) {
            using (var key = Registry.CurrentUser.OpenSubKey(PathFor(i))) {
                object value = key == null ? null :
                    key.GetValue(Slots.Key(i), null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (value == null) return new Setting(RegistryValueKind.Unknown, null);
                return new Setting(key.GetValueKind(Slots.Key(i)), Convert.ToString(value, CultureInfo.InvariantCulture));
            }
        }
        public void Write(int i, Setting setting) {
            using (var key = Registry.CurrentUser.CreateSubKey(PathFor(i))) {
                if (setting.Value == null) key.DeleteValue(Slots.Key(i), false);
                else if (setting.Kind == RegistryValueKind.DWord)
                    key.SetValue(Slots.Key(i), int.Parse(setting.Value, CultureInfo.InvariantCulture), setting.Kind);
                else key.SetValue(Slots.Key(i), setting.Value, setting.Kind);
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
            // Some Windows builds leave Person unchanged after SPI_SETCURSORS.
            string person = Read(16).Value;
            if (string.IsNullOrWhiteSpace(person)) return;
            string path = Environment.ExpandEnvironmentVariables(person);
            if (!File.Exists(path)) return;
            int n = GetSystemMetrics(13);
            IntPtr copy = LoadImageW(IntPtr.Zero, path, 2, n, n, 16);
            if (copy == IntPtr.Zero || !SetSystemCursor(copy, 32672))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    internal sealed class Scheme {
        readonly IProfile profile;
        readonly string source, target, backup;
        static readonly DataContractJsonSerializer Json = new DataContractJsonSerializer(typeof(Setting[]));
        internal bool CanRestore { get { return File.Exists(backup); } }

        internal Scheme(IProfile profile, string source, string data) {
            this.profile = profile;
            this.source = source;
            target = Path.Combine(data, "Cursors-v1");
            backup = Path.Combine(data, "Previous.json");
        }
        internal static Scheme ForUser() {
            return new Scheme(new WindowsProfile(),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cursors"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexShadow"));
        }

        static void Validate(Setting[] values) {
            if (values == null || values.Length != Slots.Count) throw new InvalidDataException();
            for (int i = 0; i < values.Length; i++) {
                Setting v = values[i];
                if (v == null) throw new InvalidDataException();
                if (v.Kind == RegistryValueKind.Unknown && v.Value == null) continue;
                if (v.Value == null || v.Value.IndexOf('\0') >= 0) throw new InvalidDataException();
                if (v.Kind == RegistryValueKind.String || v.Kind == RegistryValueKind.ExpandString) continue;
                int source;
                if (i == Slots.Source && v.Kind == RegistryValueKind.DWord &&
                    int.TryParse(v.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out source)) continue;
                throw new InvalidDataException(Language.Pick("Unsupported pointer setting. ", "不支持的指针设置。") + Slots.Key(i));
            }
        }
        internal Setting[] Snapshot() {
            var values = Enumerable.Range(0, Slots.Count).Select(profile.Read).ToArray();
            Validate(values);
            return values;
        }
        static bool Same(Setting[] a, Setting[] b) {
            return Enumerable.Range(0, Slots.Count).All(i => a[i].Same(b[i]));
        }
        Setting[] LoadBackup() {
            using (var f = File.OpenRead(backup)) {
                var values = (Setting[])Json.ReadObject(f);
                Validate(values);
                return values;
            }
        }
        void SaveOnce(Setting[] current) {
            if (CanRestore) { LoadBackup(); return; }
            string temp = backup + "." + Guid.NewGuid().ToString("N");
            try {
                using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                    Json.WriteObject(f, current);
                File.Move(temp, backup);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
            if (!Same(LoadBackup(), current)) throw new InvalidDataException("Previous.json");
        }

        static void Verify(string path, string expected) {
            using (var file = File.OpenRead(path))
            using (var sha = SHA256.Create()) {
                string hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                if (hash != expected)
                    throw new InvalidDataException(Language.Pick("Unexpected cursor file. ", "光标文件与发行版不一致。") + path);
            }
        }
        Setting[] Prepare() {
            if (target.Contains(",")) throw new InvalidOperationException(
                Language.Pick("Windows pointer scheme paths cannot contain commas.", "Windows 指针方案路径不能含有英文逗号。"));
            Directory.CreateDirectory(target);
            var wanted = new Setting[Slots.Count];
            for (int i = 0; i < Slots.Roles.Length; i++) {
                string name = Slots.FileName(i);
                string from = Path.Combine(source, name);
                string to = Path.Combine(target, name);
                Verify(from, CursorManifest.Hashes[i]);
                if (!File.Exists(to)) File.Copy(from, to, false);
                Verify(to, CursorManifest.Hashes[i]);
                wanted[i] = new Setting(RegistryValueKind.ExpandString, to);
            }
            wanted[Slots.Name] = new Setting(RegistryValueKind.String, Slots.Scheme);
            wanted[Slots.Source] = new Setting(RegistryValueKind.DWord, "1");
            wanted[Slots.Saved] = new Setting(RegistryValueKind.String,
                string.Join(",", wanted.Take(Slots.Roles.Length).Select(v => v.Value)));
            return wanted;
        }
        void Switch(Setting[] wanted, Setting[] before) {
            Action<Setting[]> write = values => {
                for (int i = 0; i < Slots.Count; i++) {
                    if (!values[i].Same(profile.Read(i))) profile.Write(i, values[i]);
                }
                profile.Refresh();
                if (!Same(values, Snapshot())) throw new IOException(
                    Language.Pick("Could not verify the saved pointers.", "未能验证保存的指针。"));
            };
            try { write(wanted); }
            catch (Exception failure) {
                try { write(before); }
                catch (Exception rollback) { throw new AggregateException(failure, rollback); }
                throw;
            }
        }
        internal void Apply() {
            Setting[] before = Snapshot(), wanted = Prepare();
            if (Same(before, wanted)) { profile.Refresh(); return; }
            if (before[Slots.Saved].Value != null && !before[Slots.Saved].Same(wanted[Slots.Saved]))
                throw new InvalidOperationException(Language.Pick(
                    "A different scheme already uses the name Codex Shadow. Rename it in Mouse Properties first.",
                    "已有其他方案使用 Codex Shadow 名称。请先在鼠标属性中另存并更名。"));
            SaveOnce(before);
            Switch(wanted, before);
        }
        internal void Restore() {
            Setting[] old = LoadBackup();
            Switch(old, Snapshot());
            File.Delete(backup);
        }
    }
}
