using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace CodexTilt {
    internal sealed class Scheme {
        readonly IProfile profile;
        readonly string source, target, backup;
        static readonly DataContractJsonSerializer Json = new DataContractJsonSerializer(typeof(Setting[]));
        internal bool CanRestore { get { return File.Exists(backup); } }
        internal ArrowSize InitialSize {
            get {
                var path = Environment.ExpandEnvironmentVariables(profile.Read(0).Value ?? "");
                return string.Equals(Path.GetFileName(path), Slots.FileName(0,ArrowSize.Small),
                    StringComparison.OrdinalIgnoreCase) && Arrows.Identify(path) == ArrowSize.Small
                    ? ArrowSize.Small : ArrowSize.Large;
            }
        }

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
        string InstallFile(string name, string hash) {
            string from = Path.Combine(source, name);
            string to = Path.Combine(target, name);
            Verify(from, hash);
            if (!File.Exists(to)) File.Copy(from, to, false);
            Verify(to, hash);
            return to;
        }
        Setting[] Prepare(ArrowSize size) {
            if (target.Contains(",")) throw new InvalidOperationException(
                Language.Pick("Windows pointer scheme paths cannot contain commas.", "Windows 指针方案路径不能含有英文逗号。"));
            Directory.CreateDirectory(target);
            var wanted = new Setting[Slots.Count];
            for (int i = 0; i < Slots.Roles.Length; i++) {
                string path = InstallFile(Slots.FileName(i), CursorManifest.Hashes[i]);
                if (Slots.HasArrow(i)) {
                    string small = InstallFile(Slots.FileName(i, ArrowSize.Small), CursorManifest.SmallHashes[i]);
                    if (size == ArrowSize.Small) path = small;
                }
                wanted[i] = new Setting(RegistryValueKind.ExpandString, path);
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
        // 1.1 used no suffixes. 1.2 had size suffixes on Normal Select alone.
        // Check every path before upgrading a saved scheme with our name.
        bool IsOwnScheme(Setting saved, Setting next) {
            if (saved.Value == null || saved.Same(next)) return true;
            string[] paths = saved.Value.Split(',');
            var versions = new[] { ArrowSize.Unknown, ArrowSize.Large, ArrowSize.Small };
            return paths.Length == Slots.Roles.Length && Enumerable.Range(0, paths.Length).All(i =>
                versions.Any(size => string.Equals(paths[i], Path.Combine(target, Slots.FileName(i,size)),
                                                   StringComparison.OrdinalIgnoreCase)));
        }
        internal void Apply() { Apply(ArrowSize.Large); }
        internal void Apply(ArrowSize size) {
            if (size != ArrowSize.Large && size != ArrowSize.Small) throw new ArgumentOutOfRangeException("size");
            Setting[] before = Snapshot(), wanted = Prepare(size);
            if (Same(before, wanted)) { profile.Refresh(); return; }
            if (!IsOwnScheme(before[Slots.Saved], wanted[Slots.Saved]))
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
