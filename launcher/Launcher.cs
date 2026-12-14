using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Act of Aggression 한글 패치 런처")]
[assembly: AssemblyVersion("0.1.0.0")]

namespace AoAKorean
{
    class LauncherForm : Form
    {
        const string AppId = "318020";
        readonly TextBox path = new TextBox();
        readonly Label state = new Label(), message = new Label();
        readonly ProgressBar bar = new ProgressBar();
        readonly Button browse, apply, restore, play;
        readonly string translation;
        bool busy;

        public LauncherForm(string translation)
        {
            this.translation = translation;
            Text = "Act of Aggression 한글 패치 런처";
            Font = new Font("Malgun Gothic", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 318);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 28, 34); ForeColor = Color.FromArgb(230, 233, 238);

            Controls.Add(new Label { Text = "ACT OF AGGRESSION", Font = new Font("Malgun Gothic", 18f, FontStyle.Bold), Location = new Point(20, 16), AutoSize = true });
            Controls.Add(new Label { Text = "한글 패치 런처", ForeColor = Color.FromArgb(242, 170, 60), Location = new Point(23, 54), AutoSize = true });
            Controls.Add(new Label { Text = "게임 폴더", Location = new Point(23, 92), AutoSize = true });
            path.SetBounds(24, 116, 414, 26); path.ReadOnly = true; path.TabStop = false; Controls.Add(path);
            browse = MakeButton("찾아보기", 446, 114, 90, 29); browse.Click += delegate { Browse(); };
            state.SetBounds(23, 154, 513, 24); state.Font = new Font(Font, FontStyle.Bold); Controls.Add(state);
            message.SetBounds(23, 180, 513, 40); message.ForeColor = Color.FromArgb(165, 172, 182); message.AutoEllipsis = true; Controls.Add(message);
            bar.SetBounds(24, 224, 512, 10); Controls.Add(bar);
            apply = MakeButton("한글 패치 적용", 24, 250, 160, 46); apply.Click += delegate { Work(true); };
            restore = MakeButton("원본 복원", 200, 250, 160, 46); restore.Click += delegate { Work(false); };
            play = MakeButton("게임 실행", 376, 250, 160, 46); play.BackColor = Color.FromArgb(190, 110, 20); play.Click += delegate { Play(); };
            path.Text = FindGame();
            Shown += delegate { RefreshState(); };
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (busy) { e.Cancel = true; message.Text = "작업이 끝난 뒤 닫아 주세요."; } };
        }

        Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 54, 66), ForeColor = Color.White };
            b.FlatAppearance.BorderSize = 0; b.SetBounds(x, y, w, h); Controls.Add(b); return b;
        }

        static string FindGame()
        {
            string here = AppDomain.CurrentDomain.BaseDirectory;
            if (Patcher.IsGame(here)) return here;
            var libs = new List<string>();
            foreach (string k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath" })
            {
                string v = Registry.GetValue(k.Split('|')[0], k.Split('|')[1], null) as string;
                if (!string.IsNullOrEmpty(v)) libs.Add(v.Replace('/', '\\'));
            }
            foreach (string steam in libs.ToArray())
            {
                string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            foreach (string l in libs)
            {
                string g = Path.Combine(l, @"steamapps\common\Act of Aggression");
                if (Patcher.IsGame(g)) return g;
            }
            return "";
        }

        void Browse()
        {
            using (var d = new FolderBrowserDialog { Description = "Act of Aggression이 설치된 폴더를 선택하세요." })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!Patcher.IsGame(d.SelectedPath)) { MessageBox.Show(this, "선택한 폴더에서 게임을 찾지 못했습니다.", Text); return; }
                path.Text = d.SelectedPath; RefreshState();
            }
        }

        static bool GameRunning()
        {
            return Process.GetProcessesByName("ActOfAggression").Length + Process.GetProcessesByName("ActOfAggressionRE").Length > 0;
        }

        void SetBusy(bool b)
        {
            busy = b; bool ok = !b && Patcher.IsGame(path.Text);
            browse.Enabled = !b; apply.Enabled = ok; restore.Enabled = ok; play.Enabled = ok;
        }

        void Background(Func<string> job)
        {
            SetBusy(true);
            var t = new Thread(delegate()
            {
                string text; PatchState st = PatchState.NotApplied; bool known = false;
                try { text = job(); }
                catch (UnauthorizedAccessException) { text = "게임 폴더에 쓸 권한이 없습니다. 런처를 마우스 오른쪽 버튼으로 눌러 관리자 권한으로 실행해 주세요."; }
                catch (Exception e) { text = "오류: " + e.Message; }
                try { st = new Patcher(path.Text, translation).GetState(); known = true; } catch (Exception e) { text = "오류: " + e.Message; }
                BeginInvoke((Action)delegate
                {
                    if (text != null) message.Text = text;
                    state.Text = "상태: " + (!known ? "확인할 수 없음" : st == PatchState.Applied ? "한글 패치 적용됨" : st == PatchState.Outdated ? "패치를 다시 적용해야 합니다" : "원본 (패치 안 됨)");
                    state.ForeColor = known && st == PatchState.Applied ? Color.FromArgb(120, 205, 130) : Color.FromArgb(242, 170, 60);
                    SetBusy(false);
                });
            });
            t.IsBackground = true; t.Start();
        }

        void RefreshState()
        {
            if (!Patcher.IsGame(path.Text))
            {
                state.Text = "상태: 게임을 찾지 못했습니다"; message.Text = "'찾아보기'로 게임 폴더를 지정해 주세요."; SetBusy(false); return;
            }
            state.Text = "상태: 확인 중"; Background(delegate { return null; });
        }

        void Work(bool on)
        {
            if (GameRunning()) { message.Text = "게임을 종료한 뒤 다시 시도해 주세요."; return; }
            string dir = path.Text;
            Background(delegate
            {
                var p = new Patcher(dir, translation);
                Action<int, string> report = delegate(int n, string s) { BeginInvoke((Action)delegate { bar.Value = Math.Min(100, n); message.Text = s; }); };
                if (on) { p.Apply(report); return "한글 패치를 적용했습니다. 게임 언어는 English로 두세요."; }
                int skipped = p.Restore(report);
                return skipped == 0 ? "원본으로 복원했습니다." : "복원했습니다. Steam이 바꾼 파일 " + skipped + "개는 그대로 두었습니다.";
            });
        }

        void Play()
        {
            try { Process.Start("steam://rungameid/" + AppId); message.Text = "Steam으로 게임을 실행합니다."; }
            catch (Exception e) { message.Text = "Steam을 실행하지 못했습니다: " + e.Message; }
        }
    }

    static class Program
    {
        static string Translation()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ko.tsv"))
            using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }

        /// <summary>Without arguments the window opens. For tests: --apply|--restore|--state &lt;game folder&gt; &lt;log file&gt;</summary>
        [STAThread]
        static int Main(string[] a)
        {
            if (a.Length == 3)
            {
                try
                {
                    var p = new Patcher(a[1], Translation());
                    if (a[0] == "--apply") p.Apply(delegate { });
                    else if (a[0] == "--restore") p.Restore(delegate { });
                    File.WriteAllText(a[2], p.GetState().ToString()); return 0;
                }
                catch (Exception e) { File.WriteAllText(a[2], e.ToString()); return 1; }
            }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm(Translation())); return 0;
        }
    }
}
