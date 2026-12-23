using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace CodexTilt {
    internal enum ArrowSize { Unknown = 0, Large = 1, Small = 2 }

    internal static class Arrows {
        internal static string FileName(ArrowSize size) {
            if (size != ArrowSize.Large && size != ArrowSize.Small)
                throw new ArgumentOutOfRangeException("size");
            return "01-Arrow-" + size + ".cur";
        }
        internal static ArrowSize Identify(string path) {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return ArrowSize.Unknown;
            string hash;
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            if (hash == CursorManifest.Hashes[0]) return ArrowSize.Large;
            if (hash == CursorManifest.Small) return ArrowSize.Small;
            return ArrowSize.Unknown;
        }
        internal static string CachePath {
            get {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "CodexShadow", "Cursors-v1");
            }
        }
        // Prefer the pair that came with the active scheme. A manual or 1.1
        // installation may have only one file. Never edit that file in place.
        internal static string Resolve(string current, ArrowSize size, string cache) {
            string name = FileName(size);
            string peer = Path.Combine(Path.GetDirectoryName(current), name);
            if (Identify(peer) == size && !peer.Contains(",")) return peer;
            if (cache.Contains(",")) throw new InvalidOperationException(Language.Pick(
                "The cursor cache path contains a comma.", "光标缓存路径中含有英文逗号。"));
            string copy = Path.Combine(cache, name);
            if (!File.Exists(copy)) {
                Directory.CreateDirectory(cache);
                string temp = copy + "." + Guid.NewGuid().ToString("N");
                try {
                    using (var data = Assembly.GetExecutingAssembly().GetManifestResourceStream("arrow." + size))
                    using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) {
                        if (data == null) throw new InvalidDataException(name);
                        data.CopyTo(file);
                    }
                    if (Identify(temp) != size) throw new InvalidDataException(name);
                    File.Move(temp, copy);
                } finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            if (Identify(copy) != size) throw new InvalidDataException(copy);
            return copy;
        }

        internal static void Select(ArrowSize requested) {
            var current = new WindowsProfile();
            var name = current.Read(Slots.Name).Value;
            if (name == "Codex Shadow B2") current = new WindowsProfile(name);
            Select(current, requested, CachePath, WindowsProfile.ActivateArrow);
        }
        internal static void Select(IProfile profile, ArrowSize requested, string cache, Action<string> activate) {
            var previous = profile.Read(0);
            string oldPath = Environment.ExpandEnvironmentVariables(previous.Value ?? "");
            var oldSize = Identify(oldPath);
            if (oldSize == ArrowSize.Unknown) throw new InvalidOperationException(Language.Pick(
                "Apply Codex Shadow before choosing a size.", "请先应用 Codex Shadow 光标方案。"));
            if (oldSize == requested) return;
            string newPath = Resolve(oldPath, requested, cache);
            var wanted = new Setting(RegistryValueKind.ExpandString, newPath);
            string name = profile.Read(Slots.Name).Value;
            var saved = profile.Read(Slots.Saved);
            Setting savedNew = null;
            // Leave manually created schemes alone. For our own saved schemes
            // replace the first slot only, preserving all 16 other role paths.
            if ((name == Slots.Scheme || name == "Codex Shadow B2") &&
                !string.IsNullOrEmpty(saved.Value)) {
                int split = saved.Value.IndexOf(',');
                if (split > 0 && string.Equals(Environment.ExpandEnvironmentVariables(saved.Value.Substring(0,split)),
                                             oldPath, StringComparison.OrdinalIgnoreCase))
                    savedNew = new Setting(saved.Kind, newPath + saved.Value.Substring(split));
            }
            if (!previous.Same(profile.Read(0)) ||
                (savedNew != null && !saved.Same(profile.Read(Slots.Saved))))
                throw new IOException(Language.Pick("The active scheme changed. Try again.", "当前方案已更改，请重试。"));
            try {
                profile.Write(0, wanted);
                if (savedNew != null) profile.Write(Slots.Saved, savedNew);
                if (!wanted.Same(profile.Read(0)) ||
                    (savedNew != null && !savedNew.Same(profile.Read(Slots.Saved))))
                    throw new IOException(Language.Pick("Could not save the new size.", "无法保存所选尺寸。"));
                activate(newPath);
            } catch {
                if (savedNew != null && savedNew.Same(profile.Read(Slots.Saved)))
                    profile.Write(Slots.Saved, saved);
                if (wanted.Same(profile.Read(0))) profile.Write(0, previous);
                if (previous.Same(profile.Read(0))) activate(oldPath);
                throw;
            }
        }
    }
}
