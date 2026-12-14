using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AoAKorean
{
    /// <summary>One file entry inside an Eugen EDAT v2 archive.</summary>
    class Entry
    {
        public string Name; public int MetaPos; public long Offset; public long Length;
    }

    /// <summary>Reads an EDAT v2 archive held in memory and rebuilds it with replaced entries.</summary>
    class Edat
    {
        const int Align = 8192;
        readonly byte[] data;
        readonly int dictOff, dictLen, fileOff;
        public readonly List<Entry> Entries = new List<Entry>();

        public Edat(byte[] bytes)
        {
            data = bytes;
            if (data.Length < 0x41 || Encoding.ASCII.GetString(data, 0, 4) != "edat" || BitConverter.ToInt32(data, 4) != 2)
                throw new InvalidDataException("지원하지 않는 데이터 파일 형식입니다.");
            dictOff = BitConverter.ToInt32(data, 0x19);
            dictLen = BitConverter.ToInt32(data, 0x1d);
            fileOff = BitConverter.ToInt32(data, 0x21);
            int fileLen = BitConverter.ToInt32(data, 0x25);
            if ((long)fileOff + fileLen != data.Length || !Same(Util.Md5(data, dictOff, dictLen), data, 0x31))
                throw new InvalidDataException("데이터 파일이 손상되었습니다. Steam에서 파일 무결성 검사를 해 주세요.");
            Parse();
        }

        static bool Same(byte[] a, byte[] b, int off)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[off + i]) return false;
            return true;
        }

        void Parse()
        {
            int pos = dictOff, end = dictOff + dictLen;
            if (dictLen == 0) return;
            if (data[pos] == 0x0a) pos += 10;
            string prefix = "";
            var stack = new Stack<KeyValuePair<bool, int>>();   // (last sibling, parent prefix length)
            while (pos + 8 <= end)
            {
                int group = BitConverter.ToInt32(data, pos), size = BitConverter.ToInt32(data, pos + 4);
                pos += 8;
                int meta = pos;
                if (group == 0) pos += 32;
                int z = Array.IndexOf(data, (byte)0, pos);
                string name = Encoding.GetEncoding(28591).GetString(data, pos, z - pos);
                pos = z + 1 + (name.Length % 2 == 0 ? 1 : 0);
                if (group != 0)
                {
                    stack.Push(new KeyValuePair<bool, int>(size == 0, prefix.Length));
                    prefix += name;
                    continue;
                }
                Entries.Add(new Entry { Name = prefix + name, MetaPos = meta, Offset = BitConverter.ToInt64(data, meta), Length = BitConverter.ToInt64(data, meta + 8) });
                if (size == 0)
                    while (stack.Count > 0)
                    {
                        var top = stack.Pop();
                        prefix = prefix.Substring(0, top.Value);
                        if (!top.Key) break;
                    }
            }
        }

        public byte[] Read(Entry e)
        {
            var b = new byte[e.Length];
            Array.Copy(data, fileOff + e.Offset, b, 0, e.Length);
            return b;
        }

        /// <summary>Replaced entries are appended, so every untouched entry keeps its position.</summary>
        public byte[] Build(Dictionary<Entry, byte[]> changes)
        {
            long total = data.Length;
            foreach (var c in changes.Values) total += (c.Length + Align - 1) / Align * Align;
            var r = new byte[total];
            Array.Copy(data, r, data.Length);
            long pos = data.Length;
            foreach (var kv in changes)
            {
                byte[] c = kv.Value;
                Array.Copy(c, 0, r, pos, c.Length);
                Array.Copy(BitConverter.GetBytes(pos - fileOff), 0, r, kv.Key.MetaPos, 8);
                Array.Copy(BitConverter.GetBytes((long)c.Length), 0, r, kv.Key.MetaPos + 8, 8);
                Array.Copy(Util.Md5(c, 0, c.Length), 0, r, kv.Key.MetaPos + 16, 16);
                pos += (c.Length + Align - 1) / Align * Align;
            }
            Array.Copy(BitConverter.GetBytes((int)(total - fileOff)), 0, r, 0x25, 4);
            Array.Copy(Util.Md5(r, dictOff, dictLen), 0, r, 0x31, 16);
            return r;
        }
    }

    /// <summary>Eugen TRAD (.dic) text table: hash -> string, order preserved.</summary>
    class Dic
    {
        public readonly List<ulong> Keys = new List<ulong>();
        public readonly Dictionary<ulong, string> Text = new Dictionary<ulong, string>();

        /// <summary>This entry lists every character the table uses.</summary>
        public const ulong CharsetKey = 0x8000000000000000UL;

        public void RefreshCharset()
        {
            string cs;
            if (!Text.TryGetValue(CharsetKey, out cs)) return;
            var seen = new HashSet<char>(cs); var b = new StringBuilder(cs);
            foreach (var kv in Text)
                if (kv.Key != CharsetKey)
                    foreach (char c in kv.Value) if (c >= ' ' && seen.Add(c)) b.Append(c);
            Text[CharsetKey] = b.ToString();
        }

        public Dic(byte[] b)
        {
            if (b.Length < 8 || Encoding.ASCII.GetString(b, 0, 4) != "TRAD") throw new InvalidDataException("텍스트 표 형식 오류");
            int n = BitConverter.ToInt32(b, 4);
            for (int i = 0; i < n; i++)
            {
                int p = 8 + 16 * i;
                ulong h = BitConverter.ToUInt64(b, p);
                Keys.Add(h);
                Text[h] = Encoding.Unicode.GetString(b, BitConverter.ToInt32(b, p + 8), 2 * BitConverter.ToInt32(b, p + 12));
            }
        }

        public byte[] Save()
        {
            var head = new MemoryStream(); var pool = new MemoryStream();
            var w = new BinaryWriter(head);
            w.Write(Encoding.ASCII.GetBytes("TRAD")); w.Write(Keys.Count);
            int start = 8 + 16 * Keys.Count;
            foreach (ulong k in Keys)
            {
                byte[] s = Encoding.Unicode.GetBytes(Text[k]);
                w.Write(k); w.Write(start + (int)pool.Length); w.Write(s.Length / 2);
                pool.Write(s, 0, s.Length);
            }
            pool.WriteTo(head);
            return head.ToArray();
        }
    }

    static class Util
    {
        public static byte[] Md5(byte[] b, int o, int n) { using (var m = MD5.Create()) return m.ComputeHash(b, o, n); }
        public static string Hex(byte[] b) { return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant(); }
        public static string FileMd5(string p) { using (var m = MD5.Create()) using (var f = File.OpenRead(p)) return Hex(m.ComputeHash(f)); }
        public static string TextKey(string s)
        {
            using (var h = SHA1.Create()) return Hex(h.ComputeHash(Encoding.Unicode.GetBytes(s))).Substring(0, 16);
        }
    }

    enum PatchState { NotApplied, Applied, Outdated }

    class Patcher
    {
        const string BackupName = "_KoreanPatchBackup";
        static readonly Regex Hangul = new Regex("[가-힣]");
        static readonly Regex UsTable = new Regex(@"^pc\\localisation\\us\\(.+\.dic)$", RegexOptions.IgnoreCase);
        static readonly Regex KorTable = new Regex(@"^pc\\localisation\\kor\\(.+\.dic)$", RegexOptions.IgnoreCase);
        readonly string game, backup, manifest, version;
        readonly Dictionary<string, string> tr = new Dictionary<string, string>();

        class Record { public string Rel, Original, Patched; }

        public Patcher(string gameDir, string translation)
        {
            game = Path.GetFullPath(gameDir);
            backup = Path.Combine(game, BackupName);
            manifest = Path.Combine(backup, "manifest.txt");
            foreach (string line in translation.Split('\n'))
            {
                string l = line.TrimEnd('\r');
                int t = l.IndexOf('\t');
                if (t == 16) tr[l.Substring(0, 16)] = Unescape(l.Substring(17));
            }
            version = Util.TextKey(translation);
        }

        static string Unescape(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char c = s[++i];
                    b.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c);
                }
                else b.Append(s[i]);
            return b.ToString();
        }

        public static bool IsGame(string dir)
        {
            return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "ActOfAggression.exe")) && Directory.Exists(DataDir(dir));
        }
        static string DataDir(string dir) { return Path.Combine(dir, @"Data\ACTOFRUSE\PC"); }

        Dictionary<string, Record> LoadManifest(out string ver)
        {
            var d = new Dictionary<string, Record>(StringComparer.OrdinalIgnoreCase); ver = "";
            if (!File.Exists(manifest)) return d;
            foreach (string l in File.ReadAllLines(manifest, Encoding.UTF8))
            {
                string[] p = l.Split('|');
                if (p.Length == 2 && p[0] == "version") ver = p[1];
                else if (p.Length == 3) d[p[0]] = new Record { Rel = p[0], Original = p[1], Patched = p[2] };
            }
            return d;
        }

        void SaveManifest(Dictionary<string, Record> d, string ver)
        {
            Directory.CreateDirectory(backup);
            var b = new StringBuilder("version|" + ver + "\r\n");
            foreach (var r in d.Values) b.Append(r.Rel + "|" + r.Original + "|" + r.Patched + "\r\n");
            string tmp = manifest + ".tmp";
            File.WriteAllText(tmp, b.ToString(), Encoding.UTF8);
            Replace(tmp, manifest);
        }

        static void Replace(string from, string to)
        {
            if (File.Exists(to)) File.Replace(from, to, null); else File.Move(from, to);
        }

        public PatchState GetState()
        {
            string ver; var m = LoadManifest(out ver);
            if (m.Count == 0) return PatchState.NotApplied;
            int on = 0;
            foreach (var r in m.Values)
            {
                string p = Path.Combine(game, r.Rel);
                if (File.Exists(p) && Util.FileMd5(p) == r.Patched) on++;
            }
            if (on == 0) return PatchState.NotApplied;
            return on == m.Count && ver == version ? PatchState.Applied : PatchState.Outdated;
        }

        public void Apply(Action<int, string> progress)
        {
            string ver; var man = LoadManifest(out ver);
            string[] files = Directory.GetFiles(DataDir(game), "ZZ_Win.dat", SearchOption.AllDirectories);
            progress(0, "게임에 들어 있는 한국어 텍스트를 읽는 중");
            foreach (string f in files) LoadBuiltin(new Edat(File.ReadAllBytes(f)));
            for (int i = 0; i < files.Length; i++)
            {
                string rel = files[i].Substring(game.Length).TrimStart('\\');
                progress(i * 100 / files.Length, "적용 중: " + rel);
                string bak = Path.Combine(backup, rel);
                byte[] cur = File.ReadAllBytes(files[i]);
                string md5 = Util.Hex(Util.Md5(cur, 0, cur.Length));
                Record r; man.TryGetValue(rel, out r);
                byte[] orig = cur;
                if (r != null && md5 == r.Patched && md5 != r.Original)
                {
                    orig = File.ReadAllBytes(bak);
                    if (Util.Hex(Util.Md5(orig, 0, orig.Length)) != r.Original)
                        throw new InvalidDataException("백업 파일이 손상되었습니다. Steam에서 파일 무결성 검사 후 다시 시도해 주세요.\n" + rel);
                }
                byte[] done = Translate(orig);
                if (done == null) continue;             // no English tables in this archive
                string origMd5 = Util.Hex(Util.Md5(orig, 0, orig.Length)), newMd5 = Util.Hex(Util.Md5(done, 0, done.Length));
                if (ReferenceEquals(orig, cur))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(bak));
                    File.WriteAllBytes(bak + ".tmp", orig);
                    Replace(bak + ".tmp", bak);
                }
                if (md5 == newMd5) continue;
                string tmp = files[i] + ".kortmp";
                try
                {
                    File.WriteAllBytes(tmp, done);
                    // While replacing an older patch, the game file matches neither record for an instant; File.Replace is atomic.
                    Record old = r;
                    man[rel] = new Record { Rel = rel, Original = origMd5, Patched = newMd5 };
                    SaveManifest(man, "incomplete");
                    try { Replace(tmp, files[i]); }
                    catch { if (old != null) man[rel] = old; else man.Remove(rel); SaveManifest(man, "incomplete"); throw; }
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            SaveManifest(man, version);
            progress(100, "한글 패치를 적용했습니다.");
        }

        /// <summary>Puts originals back. Files changed by someone else since (for example a Steam update) are left alone.</summary>
        public int Restore(Action<int, string> progress)
        {
            string ver; var man = LoadManifest(out ver); int n = 0, skipped = 0;
            foreach (var r in man.Values)
            {
                progress(n++ * 100 / man.Count, "복원 중: " + r.Rel);
                string p = Path.Combine(game, r.Rel), bak = Path.Combine(backup, r.Rel);
                if (!File.Exists(p)) { skipped++; continue; }
                string now = Util.FileMd5(p);
                if (now == r.Original) continue;
                if (now != r.Patched) { skipped++; continue; }
                if (!File.Exists(bak) || Util.FileMd5(bak) != r.Original)
                    throw new InvalidDataException("백업 파일이 없거나 손상되었습니다. Steam에서 파일 무결성 검사를 해 주세요.\n" + r.Rel);
                string tmp = p + ".kortmp";
                try { File.Copy(bak, tmp, true); Replace(tmp, p); }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
            }
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            progress(100, "원본으로 복원했습니다.");
            return skipped;
        }

        byte[] Translate(byte[] archive)
        {
            var a = new Edat(archive);
            var changes = new Dictionary<Entry, byte[]>();
            bool any = false;
            foreach (var e in a.Entries)
            {
                var m = UsTable.Match(e.Name);
                if (!m.Success || e.Name.IndexOf("unitnames", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                any = true;
                var us = new Dic(a.Read(e));
                bool changed = false;
                foreach (ulong k in us.Keys)
                {
                    if (k == Dic.CharsetKey) continue;
                    string v = us.Text[k], t;
                    if (tr.TryGetValue(Util.TextKey(v), out t) || builtin.TryGetValue(m.Groups[1].Value + k, out t))
                        if (t != v) { us.Text[k] = t; changed = true; }
                }
                if (changed) { us.RefreshCharset(); changes[e] = us.Save(); }
            }
            return any && changes.Count > 0 ? a.Build(changes) : null;
        }
        /// <summary>The game ships an unfinished official Korean table; its finished lines are reused.</summary>
        void LoadBuiltin(Edat a)
        {
            foreach (var e in a.Entries)
            {
                var m = KorTable.Match(e.Name);
                if (!m.Success || e.Name.IndexOf("unitnames", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                foreach (var kv in new Dic(a.Read(e)).Text)
                    if (Hangul.IsMatch(kv.Value) && kv.Key != Dic.CharsetKey) builtin[m.Groups[1].Value + kv.Key] = kv.Value;
            }
        }
        readonly Dictionary<string, string> builtin = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
