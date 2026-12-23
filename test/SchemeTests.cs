using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace CodexTilt {
    // No real registry writes or SetSystemCursor calls in this suite.
    internal static class SchemeTests {
        sealed class MemoryProfile : IProfile {
            internal Setting[] entries = Enumerable.Range(0, Slots.Count)
                .Select(i => new Setting(RegistryValueKind.Unknown, null)).ToArray();
            internal int fail = -1, writes, refreshes;
            internal bool failRefresh;
            public Setting Read(int i) { return entries[i]; }
            public void Write(int i, Setting v) {
                if (fail == i) { fail = -1; throw new IOException("interrupted"); }
                entries[i] = v;
                writes++;
            }
            public void Refresh() {
                refreshes++;
                if (failRefresh) { failRefresh = false; throw new IOException("refresh interrupted"); }
            }
        }

        static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
        static void ExpectFailure(Action action) {
            try { action(); }
            catch (IOException) { return; }
            catch (InvalidOperationException) { return; }
            catch (InvalidDataException) { return; }
            throw new Exception("Missing error");
        }
        internal static int Main() {
            string src = Path.GetFullPath("cursors");
            string data = Path.Combine(Path.GetTempPath(), "CodexShadow test " + Guid.NewGuid().ToString("N"));
            var user = new MemoryProfile();
            user.entries[0] = new Setting(RegistryValueKind.ExpandString, @"%SystemRoot%\cursors\aero_arrow.cur");
            user.entries[1] = new Setting(RegistryValueKind.String, @"D:\示例文件\help.cur");
            user.entries[5] = new Setting(RegistryValueKind.ExpandString, "");
            user.entries[Slots.Name] = new Setting(RegistryValueKind.String, "Windows Aero");
            user.entries[Slots.Source] = new Setting(RegistryValueKind.DWord, "2");
            var scheme = new Scheme(user, src, data);
            var original = scheme.Snapshot();
            Func<bool> unchanged = () => Enumerable.Range(0,Slots.Count).All(i => user.entries[i].Same(original[i]));
            try {
                Check(!scheme.CanRestore && scheme.InitialSize == ArrowSize.Large, "Large by default");
                user.fail = 6;
                ExpectFailure(scheme.Apply);
                Check(unchanged(), "Partial write rollback");
                user.failRefresh = true;
                ExpectFailure(scheme.Apply);
                Check(unchanged(), "Refresh rollback");
                scheme.Apply();
                Check(scheme.CanRestore, "Backup");
                Check(user.Read(19).Value.Split(',').Length == 17, "Named scheme");
                for (int i = 0; i < 17; i++)
                    Check(File.Exists(user.Read(i).Value) && user.Read(i).Value.EndsWith(Slots.FileName(i)), "Role " + i);
                int writes = user.writes;
                scheme.Apply();
                Check(user.writes == writes, "Idempotent reapplication");
                var first = scheme.Snapshot();
                string large = first[0].Value, cache = Path.GetDirectoryName(large);
                string small = Path.Combine(cache, Arrows.FileName(ArrowSize.Small));
                string originalBackup = File.ReadAllText(Path.Combine(data,"Previous.json"));
                Check(Arrows.Identify(large) == ArrowSize.Large && Arrows.Identify(small) == ArrowSize.Small, "Both sizes installed");
                string applied = null;
                Arrows.Select(user, ArrowSize.Small, cache, p => applied = p);
                Check(applied == small && user.Read(0).Value == small && user.Read(19).Value.Split(',')[0] == small, "Tray size switch");
                Check(Enumerable.Range(1,18).All(i => user.Read(i).Same(first[i])), "Only the normal role changes");
                Check(new Scheme(user, src, data).InitialSize == ArrowSize.Small, "Size persists after restart");
                user.fail = Slots.Saved;
                ExpectFailure(() => Arrows.Select(user, ArrowSize.Large, cache, p => applied = p));
                Check(applied == small && user.Read(0).Value == small, "Undo partial size switch");
                ExpectFailure(() => Arrows.Select(user, ArrowSize.Large, cache, p => {
                    if (p == large) throw new IOException("Display failure"); applied = p;
                }));
                Check(applied == small && user.Read(19).Value.Split(',')[0] == small, "Undo display failure");
                scheme.Apply(ArrowSize.Large);
                Check(Enumerable.Range(0,Slots.Count).All(i => user.Read(i).Same(first[i])), "Back to Large in setup");
                var legacy = Path.Combine(cache, "01-Arrow.cur");
                File.Copy(small, legacy);
                user.entries[0] = new Setting(RegistryValueKind.ExpandString,legacy);
                user.entries[19] = new Setting(RegistryValueKind.String,user.Read(19).Value.Replace(large,legacy));
                Check(scheme.InitialSize == ArrowSize.Large && Arrows.Identify(legacy) == ArrowSize.Small, "Legacy upgrade");
                scheme.Apply(ArrowSize.Small);
                Check(user.Read(0).Value == small && File.ReadAllText(Path.Combine(data,"Previous.json")) == originalBackup,
                     "Upgrade preserves the original backup");
                Arrows.Select(user, ArrowSize.Large, cache, p => applied = p);
                Check(applied == large && scheme.InitialSize == ArrowSize.Large, "Tray large");
                var standalone = Path.Combine(data, "standalone");
                Directory.CreateDirectory(standalone);
                var manual = Path.Combine(standalone, "manual.cur");
                File.Copy(small,manual);
                var cache2 = Path.Combine(data, "portable");
                Check(Arrows.Identify(Arrows.Resolve(manual, ArrowSize.Large, cache2)) == ArrowSize.Large, "Embedded large");
                Check(Arrows.Identify(Arrows.Resolve(manual, ArrowSize.Small, cache2)) == ArrowSize.Small, "Embedded small");
                Check(Arrows.Identify(manual) == ArrowSize.Small, "Manual file unmodified");
                user.fail = 13;
                ExpectFailure(scheme.Restore);
                Check(scheme.CanRestore && user.Read(17).Value == Slots.Scheme, "Restore rollback");
                new Scheme(user, src, data).Restore();
                Check(unchanged() && !scheme.CanRestore, "Exact restore after restart");
                ExpectFailure(() => Arrows.Select(user, ArrowSize.Small, cache, p => applied = p));
                Check(unchanged(), "Unrelated arrow protected");
                Console.WriteLine("Arrow sizes: fresh Large, legacy upgrade, Small, tray, persistence, manual fallback and rollback passed.");
                user.entries[19] = new Setting(RegistryValueKind.String, "another scheme");
                ExpectFailure(scheme.Apply);
                Check(user.Read(19).Value == "another scheme" && !scheme.CanRestore, "Name conflict guard");
                user.entries[19] = original[19];
                File.WriteAllBytes(Path.Combine(data, "Cursors-v1", Slots.FileName(0)), new byte[]{1});
                ExpectFailure(scheme.Apply);
                Check(unchanged() && !scheme.CanRestore, "Corrupt file guard");
                Console.WriteLine("Setup: apply, refresh, rollback, repeat, restore and integrity tests passed.");
                return 0;
            } finally {
                if (Directory.Exists(data)) Directory.Delete(data, true);
            }
        }
    }
}
