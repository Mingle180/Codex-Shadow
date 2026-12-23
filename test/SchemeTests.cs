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
                string cache = Path.GetDirectoryName(first[0].Value);
                string originalBackup = File.ReadAllText(Path.Combine(data,"Previous.json"));
                int[] paired = {0,1,2,13,15,16};
                Check(Enumerable.Range(0,17).Where(Slots.HasArrow).SequenceEqual(paired), "Arrow roles");
                Func<Setting[],bool> matches = snapshot => Enumerable.Range(0,Slots.Count)
                    .All(i => snapshot[i].Same(user.Read(i)));
                Action<ArrowSize> verify = size => {
                    var named = user.Read(Slots.Saved).Value.Split(',');
                    Check(named.Length==17, "Saved role count");
                    for (int i=0; i<17; i++) {
                        Check(user.Read(i).Value == named[i], "Wrong saved path for "+i);
                        if (Slots.HasArrow(i)) {
                            Check(Arrows.Identify(named[i],i)==size, "Mismatched arrow at "+i);
                            Check(Path.GetFileName(named[i])==Slots.FileName(i,size), "Wrong file name for "+i);
                        } else Check(user.Read(i).Same(first[i]), "Changed non-arrow slot "+i);
                    }
                    Check(user.Read(Slots.Name).Same(first[Slots.Name]) && user.Read(Slots.Source).Same(first[Slots.Source]), "Scheme changed");
                    Check(File.ReadAllText(Path.Combine(data,"Previous.json"))==originalBackup, "Original backup changed");
                };
                verify(ArrowSize.Large);
                int reloads=user.refreshes;
                Check(Arrows.Select(user, ArrowSize.Small, cache), "No tray switch");
                verify(ArrowSize.Small);
                Check(user.refreshes==reloads+1, "Refresh only once");
                writes=user.writes;
                Check(!Arrows.Select(user,ArrowSize.Small,cache) && user.writes==writes && user.refreshes==reloads+1,"Redundant switch");
                Check(new Scheme(user,src,data).InitialSize==ArrowSize.Small, "Size persists");
                var selectedSmall=scheme.Snapshot();
                foreach(int failure in paired.Concat(new[]{Slots.Saved})){
                    user.fail=failure;
                    ExpectFailure(()=>Arrows.Select(user,ArrowSize.Large,cache));
                    Check(matches(selectedSmall),"Partial switch rollback "+failure);
                }
                user.failRefresh=true;
                ExpectFailure(()=>Arrows.Select(user,ArrowSize.Large,cache));
                Check(matches(selectedSmall),"Display rollback");
                scheme.Apply(ArrowSize.Large);
                verify(ArrowSize.Large);
                Check(matches(first),"Return to Large in setup");

                // Simulate 1.2 with an already-large primary and unsuffixed small companions.
                foreach(int i in paired){
                    string legacyFile=Path.Combine(cache,Slots.FileName(i,ArrowSize.Unknown));
                    File.Copy(selectedSmall[i].Value,legacyFile);
                    if(i!=0)user.entries[i]=new Setting(RegistryValueKind.ExpandString,legacyFile);
                }
                Action saveCurrent=()=>user.entries[Slots.Saved]=new Setting(RegistryValueKind.String,
                    string.Join(",",user.entries.Take(17).Select(v=>v.Value)));
                saveCurrent();
                var legacy12=scheme.Snapshot();
                Check(Arrows.Select(user,ArrowSize.Large,cache),"Reselecting Large must fix old companions");
                verify(ArrowSize.Large);
                Check(matches(first),"Upgraded by tray");
                user.entries=(Setting[])legacy12.Clone();
                scheme.Apply(ArrowSize.Small);
                verify(ArrowSize.Small);
                user.entries=(Setting[])legacy12.Clone();
                user.entries[0]=new Setting(RegistryValueKind.ExpandString,Path.Combine(cache,"01-Arrow.cur"));
                saveCurrent();
                Check(scheme.InitialSize==ArrowSize.Large && Arrows.Identify(user.Read(0).Value)==ArrowSize.Small,"1.1 default");
                scheme.Apply(ArrowSize.Large);
                verify(ArrowSize.Large);

                // A mixed scheme may include another theme, a different saved role or an empty path.
                var savedCustom=user.Read(Slots.Saved).Value.Split(',');
                savedCustom[15]="external-pin.cur";
                user.entries[Slots.Saved]=new Setting(RegistryValueKind.String,string.Join(",",savedCustom));
                user.entries[1]=original[1];
                user.entries[2]=original[5];
                user.entries[13]=first[0];
                Arrows.Select(user,ArrowSize.Small,cache);
                Check(user.Read(1).Same(original[1]) && user.Read(2).Same(original[5]) && user.Read(13).Same(first[0]),"Custom active roles");
                Check(user.Read(Slots.Saved).Value.Split(',')[15]=="external-pin.cur","Custom saved role");
                Check(user.Read(15).Same(selectedSmall[15]) && user.Read(16).Same(selectedSmall[16]),"Other linked roles");
                user.entries=(Setting[])first.Clone();
                user.entries[Slots.Name]=new Setting(RegistryValueKind.String,"My theme");
                Arrows.Select(user,ArrowSize.Small,cache);
                Check(user.Read(Slots.Saved).Same(first[Slots.Saved]),"Foreign scheme untouched");
                user.entries=(Setting[])first.Clone();

                string standalone=Path.Combine(data,"standalone");
                Directory.CreateDirectory(standalone);
                string cache2=Path.Combine(data,"portable");
                foreach(int i in paired){
                    string manual=Path.Combine(standalone,"custom"+i+Path.GetExtension(first[i].Value));
                    File.Copy(selectedSmall[i].Value,manual);
                    foreach(var size in new[]{ArrowSize.Large,ArrowSize.Small}){
                        var copy=Arrows.Resolve(i,manual,size,cache2);
                        Check(Arrows.Identify(copy,i)==size,"Embedded alternate "+i);
                    }
                    Check(Arrows.Identify(manual,i)==ArrowSize.Small,"Manual file unmodified");
                }
                Console.WriteLine("Six arrow roles synchronized, 11 roles preserved, 1.1/1.2 migration, reselect, custom roles, all rollback paths and 12 embedded resources passed.");
                user.fail = 13;
                ExpectFailure(scheme.Restore);
                Check(scheme.CanRestore && user.Read(17).Value == Slots.Scheme, "Restore rollback");
                new Scheme(user, src, data).Restore();
                Check(unchanged() && !scheme.CanRestore, "Exact restore after restart");
                ExpectFailure(() => Arrows.Select(user, ArrowSize.Small, cache));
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
