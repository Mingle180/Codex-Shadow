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
                Check(!scheme.CanRestore, "Fresh profile");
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
                user.fail = 13;
                ExpectFailure(scheme.Restore);
                Check(scheme.CanRestore && user.Read(17).Value == Slots.Scheme, "Restore rollback");
                new Scheme(user, src, data).Restore();
                Check(unchanged() && !scheme.CanRestore, "Exact restore after restart");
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
