using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace CodexTilt {
    internal enum ArrowSize { Unknown = 0, Large = 1, Small = 2 }

    internal static class Arrows {
        internal static ArrowSize Identify(string path, int slot = 0) {
            if (!Slots.HasArrow(slot) || string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return ArrowSize.Unknown;
            string hash;
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (hash == CursorManifest.Hashes[slot]) return ArrowSize.Large;
            if (hash == CursorManifest.SmallHashes[slot]) return ArrowSize.Small;
            return ArrowSize.Unknown;
        }
        internal static string CachePath {
            get {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "CodexShadow", "Cursors-v1");
            }
        }

        // The other size can be missing after a manual installation or upgrade.
        // Extract only a verified resource for that role, never overwrite a file.
        internal static string Resolve(int slot, string current, ArrowSize size, string cache) {
            string name = Slots.FileName(slot,size);
            string peer = Path.Combine(Path.GetDirectoryName(current), name);
            if (!peer.Contains(",") && Identify(peer,slot) == size) return peer;
            if (cache.Contains(",")) throw new InvalidOperationException(Language.Pick(
                "The cursor cache path contains a comma.", "光标缓存路径中含有英文逗号。"));
            string copy = Path.Combine(cache, name);
            if (!File.Exists(copy)) {
                Directory.CreateDirectory(cache);
                string temp = copy + "." + Guid.NewGuid().ToString("N");
                try {
                    string resource = "arrow." + slot + "." + size;
                    using (var data = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                    using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) {
                        if (data == null) throw new InvalidDataException(name);
                        data.CopyTo(file);
                    }
                    if (Identify(temp,slot) != size) throw new InvalidDataException(name);
                    File.Move(temp, copy);
                } finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            if (Identify(copy,slot) != size) throw new InvalidDataException(copy);
            return copy;
        }

        internal static bool Select(ArrowSize requested, bool installedOnly = false) {
            var current = new WindowsProfile();
            var name = current.Read(Slots.Name).Value;
            if (name == "Codex Shadow B2") current = new WindowsProfile(name);
            else if (installedOnly && name != Slots.Scheme) return false;
            bool changed = Select(current, requested, CachePath);
            if (!changed && (name == Slots.Scheme || name == "Codex Shadow B2"))
                current.RefreshPerson(requested);
            return changed;
        }

        static IOException Changed() {
            return new IOException(Language.Pick("The active scheme changed. Try again.", "当前方案已更改，请重试。"));
        }
        internal static bool Select(IProfile profile, ArrowSize requested, string cache) {
            if (requested != ArrowSize.Large && requested != ArrowSize.Small)
                throw new ArgumentOutOfRangeException("requested");
            var before = new Setting[Slots.Count];
            var after = new Setting[Slots.Count];
            var changes = new List<int>();
            var name = profile.Read(Slots.Name);
            var saved = profile.Read(Slots.Saved);
            bool own = name.Value == Slots.Scheme || name.Value == "Codex Shadow B2";
            string[] paths = own && !string.IsNullOrEmpty(saved.Value) ? saved.Value.Split(',') : null;
            bool save = false;

            // Match the actual bytes for each slot. Leave non-theme cursors and
            // independently edited entries in the named scheme alone.
            for (int i = 0; i < Slots.Roles.Length; i++) {
                if (!Slots.HasArrow(i)) continue;
                before[i] = profile.Read(i);
                string old = Environment.ExpandEnvironmentVariables(before[i].Value ?? "");
                var size = Identify(old,i);
                if (i == 0 && size == ArrowSize.Unknown) throw new InvalidOperationException(Language.Pick(
                    "Apply Codex Shadow before choosing a size.", "请先应用 Codex Shadow 光标方案。"));
                if (size == ArrowSize.Unknown || size == requested) continue;
                string path = Resolve(i, old, requested, cache);
                after[i] = new Setting(RegistryValueKind.ExpandString, path);
                changes.Add(i);
                if (paths != null && paths.Length == Slots.Roles.Length &&
                    string.Equals(Environment.ExpandEnvironmentVariables(paths[i]), old, StringComparison.OrdinalIgnoreCase)) {
                    paths[i] = path;
                    save = true;
                }
            }
            if (changes.Count == 0) return false;
            if (save) {
                before[Slots.Saved] = saved;
                after[Slots.Saved] = new Setting(saved.Kind, string.Join(",",paths));
                changes.Add(Slots.Saved);
            }
            if (!name.Same(profile.Read(Slots.Name)) || !before[0].Same(profile.Read(0))) throw Changed();
            int written = 0;
            try {
                foreach (int i in changes) {
                    if (!before[i].Same(profile.Read(i))) throw Changed();
                    profile.Write(i, after[i]);
                    written++;
                }
                foreach (int i in changes)
                    if (!after[i].Same(profile.Read(i))) throw Changed();
                // Reload once for the whole set, including every animated frame.
                profile.Refresh();
                return true;
            } catch (Exception failure) {
                try {
                    for (int j = written-1; j >= 0; j--) {
                        int i = changes[j];
                        if (after[i].Same(profile.Read(i))) profile.Write(i, before[i]);
                    }
                    if (written != 0) profile.Refresh();
                } catch (Exception rollback) { throw new AggregateException(failure,rollback); }
                throw;
            }
        }
    }
}
