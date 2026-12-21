using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SouthParkDublado
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class Personagem
    {
        public string Nome;
        public string Pasta;
        public int Falas;
    }

    class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        const string AppId = "213670";
        const string LocSub = @"data_en\global\audio\sound_bank\localization";
        const string Versao = "8.3.0";
        readonly string BaseDir = AppContext.BaseDirectory;
        string VozesDir { get { return Path.Combine(BaseDir, "vozes"); } }
        string gamePath = null;
        List<Personagem> personagens = new List<Personagem>();
        int totalFalas = 0;

        Panel pnlInicio, pnlDub, pnlConfig, pnlSobre;
        Label lblInicio, lblDubStatus, lblCfgStatus;
        StatusPlaque placa;
        PlankButton btnMenuDub, btnMenuCfg, btnMenuSobre;
        ProgressBar barraInicio, barraDub;
        CheckedListBox lista;
        TextBox txtJogo;
        MemoryStream iconData;

        public MainForm()
        {
            Text = "South Park Dublado - Launcher";
            Size = new Size(1024, 576);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(46, 32, 20);
            DoubleBuffered = true;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var st = asm.GetManifestResourceStream("SouthParkDublado.fundo.jpg"))
                {
                    if (st != null)
                    {
                        BackgroundImage = Image.FromStream(st);
                        BackgroundImageLayout = ImageLayout.Stretch;
                    }
                }
                using (var st = asm.GetManifestResourceStream("SouthParkDublado.icone.ico"))
                {
                    if (st != null)
                    {
                        iconData = new MemoryStream();
                        st.CopyTo(iconData);
                        iconData.Position = 0;
                        Icon = new Icon(iconData);
                    }
                }
            }
            catch { }

            if (Directory.Exists(VozesDir))
            {
                foreach (var d in Directory.GetDirectories(VozesDir).OrderBy(x => x))
                {
                    int n = Directory.GetFiles(d, "*.wem").Length;
                    if (n > 0) personagens.Add(new Personagem { Nome = Path.GetFileName(d), Pasta = d, Falas = n });
                }
            }
            totalFalas = personagens.Sum(p => p.Falas);

            BuildUi();
            string achado = FindGame();
            if (achado != null) SetGamePath(achado); else RefreshStatus();
            ShowPanel("inicio");
        }

        static string GetSteamPath()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) { var v = k == null ? null : k.GetValue("SteamPath") as string; if (!string.IsNullOrEmpty(v)) return v; } } catch { }
            try { using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam")) { var v = k == null ? null : k.GetValue("InstallPath") as string; if (!string.IsNullOrEmpty(v)) return v; } } catch { }
            return null;
        }

        static string FindGame()
        {
            var libs = new List<string>();
            string steam = GetSteamPath();
            if (steam != null)
            {
                libs.Add(steam);
                string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    string txt = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                        libs.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
                }
            }
            libs.Add(@"C:\Program Files (x86)\Steam");
            libs.Add(@"C:\Program Files\Steam");
            foreach (var lib in libs)
            {
                if (string.IsNullOrEmpty(lib)) continue;
                string dirName = "South Park - The Stick of Truth";
                string acf = Path.Combine(lib, "steamapps", "appmanifest_" + AppId + ".acf");
                if (File.Exists(acf))
                {
                    var mm = Regex.Match(File.ReadAllText(acf), "\"installdir\"\\s+\"([^\"]+)\"");
                    if (mm.Success) dirName = mm.Groups[1].Value;
                }
                string cand = Path.Combine(lib, "steamapps", "common", dirName);
                if (Directory.Exists(cand)) return cand;
            }
            return null;
        }

        static bool TestGameFolder(string p)
        {
            if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) return false;
            if (File.Exists(Path.Combine(p, "South Park - The Stick of Truth.exe"))) return true;
            if (Directory.Exists(Path.Combine(p, "data_en"))) return true;
            return false;
        }

        int CountInstalled()
        {
            if (!TestGameFolder(gamePath)) return -1;
            string dest = Path.Combine(gamePath, LocSub);
            int inst = 0;
            if (Directory.Exists(dest))
                foreach (var p in personagens)
                    foreach (var f in Directory.GetFiles(p.Pasta, "*.wem"))
                        if (File.Exists(Path.Combine(dest, Path.GetFileName(f)))) inst++;
            return inst;
        }

        void DragForm(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        }

        Button WinBtn(string txt, int x, EventHandler click)
        {
            var b = new Button { Text = txt, Location = new Point(x, 10), Size = new Size(36, 26), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(40, 48, 64), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            b.Click += click;
            Controls.Add(b);
            return b;
        }

        Panel BoardPanel()
        {
            var p = new Panel { Location = new Point(24, 100), Size = new Size(724, 400), BackColor = Color.FromArgb(243, 229, 195), Visible = false };
            var bx = new Button { Text = "X", Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(680, 8), Size = new Size(34, 28), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(160, 60, 40), ForeColor = Color.White };
            bx.Click += (s, e) => ShowPanel("inicio");
            p.Controls.Add(bx);
            Controls.Add(p);
            return p;
        }

        void BoardTitle(Panel panel, string txt)
        {
            panel.Controls.Add(new Label { Text = txt, Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Color.FromArgb(90, 60, 20), AutoSize = true, Location = new Point(20, 14) });
        }

        void ShowPanel(string qual)
        {
            pnlInicio.Visible = false;
            pnlDub.Visible = qual == "dub";
            pnlConfig.Visible = qual == "config";
            pnlSobre.Visible = qual == "sobre";
            if (qual == "sobre") TocarBundao();
            if (btnMenuDub != null)
            {
                btnMenuDub.Active = qual == "dub"; btnMenuDub.Invalidate();
                btnMenuCfg.Active = qual == "config"; btnMenuCfg.Invalidate();
                btnMenuSobre.Active = qual == "sobre"; btnMenuSobre.Invalidate();
            }
        }

        void TocarBundao()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var st = asm.GetManifestResourceStream("SouthParkDublado.cartman-bundao.wav"))
                {
                    if (st != null)
                    {
                        var player = new SoundPlayer(st);
                        player.Play();
                    }
                }
            }
            catch { }
        }

        void BuildUi()
        {
            MouseDown += DragForm;
            WinBtn("\u2013", 936, (s, e) => WindowState = FormWindowState.Minimized);
            WinBtn("\u00D7", 978, (s, e) => Close());

            // v7: o titulo, a faixa e os textos do menu ja estao pintados na arte
            // (Conceito A). Os controles abaixo sao areas clicaveis transparentes
            // sobre as tabuas e o botao verde pintados, com brilho no hover.

            // botao rapido de instalar, sobre o botao verde pintado na arte
            var btnRapido = new PlankButton { Verde = true, Location = new Point(266, 513), Size = new Size(448, 38) };
            btnRapido.Click += (s, e) => InstallSelected(personagens, barraInicio, null);
            Controls.Add(btnRapido);

            // @JhowRob clicavel -> GitHub (canto inferior direito)
            var lblGithub = new Label { Text = "@JhowRob", Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = Color.FromArgb(255, 215, 90), BackColor = Color.Transparent, AutoSize = true, Location = new Point(916, 542), Cursor = Cursors.Hand };
            lblGithub.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://github.com/jhowrob-cyber") { UseShellExecute = true }); } catch { } };
            lblGithub.MouseEnter += (s, e) => { lblGithub.ForeColor = Color.FromArgb(255, 240, 170); };
            lblGithub.MouseLeave += (s, e) => { lblGithub.ForeColor = Color.FromArgb(255, 215, 90); };
            Controls.Add(lblGithub);

            // plaquinha com a versao e o status REAIS (cobre o canto pintado da arte)
            placa = new StatusPlaque { Location = new Point(10, 496), Size = new Size(250, 70), LinhaVersao = "Versao: " + Versao, StatusText = "", StatusColor = Color.FromArgb(120, 245, 140) };
            Controls.Add(placa);

            // menu: areas clicaveis sobre as tabuas penduradas da arte
            var btnJogar = new PlankButton { Location = new Point(774, 54), Size = new Size(228, 67) };
            btnJogar.Click += BtnJogar_Click;
            Controls.Add(btnJogar);
            btnMenuDub = new PlankButton { Location = new Point(774, 134), Size = new Size(228, 62) };
            btnMenuDub.Click += (s, e) => ShowPanel("dub");
            Controls.Add(btnMenuDub);
            btnMenuCfg = new PlankButton { Location = new Point(774, 196), Size = new Size(228, 65) };
            btnMenuCfg.Click += (s, e) => ShowPanel("config");
            Controls.Add(btnMenuCfg);
            btnMenuSobre = new PlankButton { Location = new Point(774, 268), Size = new Size(228, 58) };
            btnMenuSobre.Click += (s, e) => ShowPanel("sobre");
            Controls.Add(btnMenuSobre);
            var btnSair = new PlankButton { Location = new Point(774, 338), Size = new Size(228, 61) };
            btnSair.Click += (s, e) => Close();
            Controls.Add(btnSair);

            // INICIO
            pnlInicio = BoardPanel();
            BoardTitle(pnlInicio, "Bem-vindo a South Park, dublado!");
            lblInicio = new Label { Font = new Font("Segoe UI", 11), ForeColor = Color.FromArgb(70, 55, 30), Location = new Point(20, 48), Size = new Size(660, 62) };
            pnlInicio.Controls.Add(lblInicio);
            barraInicio = new ProgressBar { Location = new Point(20, 118), Size = new Size(660, 20) };
            pnlInicio.Controls.Add(barraInicio);
            var btnInstInicio = new Button { Text = "INSTALAR VOZES DUBLADAS", Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(20, 152), Size = new Size(660, 50), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 160, 67), ForeColor = Color.White };
            btnInstInicio.Click += (s, e) => InstallSelected(personagens, barraInicio, null);
            pnlInicio.Controls.Add(btnInstInicio);
            pnlInicio.Controls.Add(new Label { Text = "Dica: em DUBLAGEM voce escolhe personagem por personagem.", Font = new Font("Segoe UI", 10, FontStyle.Italic), ForeColor = Color.FromArgb(120, 95, 50), AutoSize = true, Location = new Point(20, 216) });

            // DUBLAGEM
            pnlDub = BoardPanel();
            BoardTitle(pnlDub, "Personagens dublados");
            lista = new CheckedListBox { Location = new Point(20, 54), Size = new Size(660, 150), CheckOnClick = true, Font = new Font("Segoe UI", 11), BackColor = Color.FromArgb(255, 248, 225), ForeColor = Color.FromArgb(60, 45, 20) };
            foreach (var p in personagens)
            {
                int idx = lista.Items.Add(p.Nome + " - " + p.Falas + " falas");
                lista.SetItemChecked(idx, true);
            }
            pnlDub.Controls.Add(lista);
            barraDub = new ProgressBar { Location = new Point(20, 216), Size = new Size(660, 18) };
            pnlDub.Controls.Add(barraDub);
            lblDubStatus = new Label { Font = new Font("Segoe UI", 10), ForeColor = Color.FromArgb(70, 55, 30), AutoSize = true, Location = new Point(20, 240) };
            pnlDub.Controls.Add(lblDubStatus);
            var btnInstDub = new Button { Text = "Instalar selecionados", Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(20, 272), Size = new Size(320, 44), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 160, 67), ForeColor = Color.White };
            btnInstDub.Click += BtnInstDub_Click;
            pnlDub.Controls.Add(btnInstDub);
            var btnDes = new Button { Text = "Desinstalar (voltar ao original)", Font = new Font("Segoe UI", 11), Location = new Point(360, 272), Size = new Size(320, 44), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(140, 104, 54), ForeColor = Color.White };
            btnDes.Click += BtnDesinstalar_Click;
            pnlDub.Controls.Add(btnDes);

            // CONFIGURACOES
            pnlConfig = BoardPanel();
            BoardTitle(pnlConfig, "Configuracoes");
            pnlConfig.Controls.Add(new Label { Text = "Pasta do jogo:", Font = new Font("Segoe UI", 11), ForeColor = Color.FromArgb(70, 55, 30), AutoSize = true, Location = new Point(20, 60) });
            txtJogo = new TextBox { Location = new Point(20, 86), Size = new Size(490, 26), ReadOnly = true, Font = new Font("Segoe UI", 10) };
            pnlConfig.Controls.Add(txtJogo);
            var btnProc = new Button { Text = "Procurar...", Location = new Point(522, 84), Size = new Size(150, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(140, 104, 54), ForeColor = Color.White };
            btnProc.Click += BtnProcurar_Click;
            pnlConfig.Controls.Add(btnProc);
            var btnDet = new Button { Text = "Detectar de novo (Steam)", Location = new Point(20, 130), Size = new Size(240, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(140, 104, 54), ForeColor = Color.White };
            btnDet.Click += (s, e) => { var a = FindGame(); if (a != null) SetGamePath(a); else { RefreshStatus(); MessageBox.Show("Nao achei o jogo nas bibliotecas da Steam.", "Ops"); } };
            pnlConfig.Controls.Add(btnDet);
            lblCfgStatus = new Label { Font = new Font("Segoe UI", 10), ForeColor = Color.FromArgb(70, 55, 30), Location = new Point(20, 182), Size = new Size(660, 60) };
            pnlConfig.Controls.Add(lblCfgStatus);

            // SOBRE
            pnlSobre = BoardPanel();
            BoardTitle(pnlSobre, "Sobre");
            pnlSobre.Controls.Add(new Label
            {
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(70, 55, 30),
                Location = new Point(20, 52),
                Size = new Size(660, 300),
                Text = "Feito JhowRob e MIMO\r\n\r\n" +
                       "Este launcher instala a dublagem em portugues do South Park: The Stick of Truth, com vozes de IA clonadas das vozes classicas da serie dublada. Ja sao " + totalFalas + " falas dubladas de " + personagens.Count + " personagens - e o trabalho continua, personagem por personagem.\r\n\r\n" +
                       "IMPORTANTE: dublagem de IA NAO substitui a dublagem humana. O Joao fez esta dublagem apenas para poder jogar o jogo no seu idioma.\r\n\r\n" +
                       "Todo o agradecimento e respeito aos dubladores de verdade, que dao alma e vida a esses personagens. Obrigado!\r\n\r\n" +
                       "Projeto de fa, sem fins lucrativos."
            });
        }

        void RefreshStatus()
        {
            int inst = CountInstalled();
            if (inst >= 0)
            {
                placa.StatusText = "\u2714 Dublagem instalada! (" + inst + " de " + totalFalas + " falas)";
                placa.StatusColor = Color.FromArgb(120, 245, 140);
                placa.Invalidate();
                lblInicio.Text = "O jogo foi detectado e a dublagem esta pronta pra instalar (ou ja instalada).\r\n" + totalFalas + " falas dubladas em " + personagens.Count + " personagens te esperando.";
                barraInicio.Value = totalFalas > 0 ? (int)(inst * 100.0 / totalFalas) : 0;
                lblCfgStatus.Text = "Jogo detectado automaticamente pela Steam.";
            }
            else
            {
                placa.StatusText = "Jogo nao detectado - abra CONFIGURACOES";
                placa.StatusColor = Color.FromArgb(255, 160, 120);
                placa.Invalidate();
                lblInicio.Text = "Nao achei o jogo automaticamente. Abre CONFIGURACOES e aponta a pasta do jogo, ou instala ele pela Steam.\r\nDepois e so clicar em INSTALAR VOZES DUBLADAS aqui.";
                barraInicio.Value = 0;
                lblCfgStatus.Text = "Jogo nao detectado. Use Procurar... e aponte a pasta do jogo.";
            }
        }

        void SetGamePath(string p) { gamePath = p; txtJogo.Text = p; RefreshStatus(); }

        void InstallSelected(List<Personagem> sel, ProgressBar barra, Label lbl)
        {
            if (!TestGameFolder(gamePath)) { MessageBox.Show("Primeiro preciso achar a pasta do jogo (menu CONFIGURACOES).", "Ops"); return; }
            if (sel.Count == 0) { MessageBox.Show("Marque pelo menos um personagem.", "Ops"); return; }
            string dest = Path.Combine(gamePath, LocSub);
            Directory.CreateDirectory(dest);
            var arquivos = new List<string>();
            foreach (var p in sel) arquivos.AddRange(Directory.GetFiles(p.Pasta, "*.wem"));
            int total = arquivos.Count, i = 0;
            foreach (var f in arquivos)
            {
                File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);
                i++;
                if (i % 25 == 0 || i == total)
                {
                    barra.Value = (int)(i * 100.0 / total);
                    if (lbl != null) lbl.Text = "Instalando... " + i + " de " + total + " falas";
                    Application.DoEvents();
                }
            }
            RefreshStatus();
            MessageBox.Show("Pronto! " + total + " falas dubladas instaladas. E so clicar em JOGAR!", "Instalacao concluida");
        }

        void BtnInstDub_Click(object sender, EventArgs e)
        {
            var sel = new List<Personagem>();
            foreach (var item in lista.CheckedItems)
            {
                string nome = item.ToString().Split(new[] { " - " }, StringSplitOptions.None)[0];
                sel.AddRange(personagens.Where(p => p.Nome == nome));
            }
            InstallSelected(sel, barraDub, lblDubStatus);
        }

        void BtnDesinstalar_Click(object sender, EventArgs e)
        {
            if (!TestGameFolder(gamePath)) { MessageBox.Show("Primeiro preciso achar a pasta do jogo (menu CONFIGURACOES).", "Ops"); return; }
            string dest = Path.Combine(gamePath, LocSub);
            int rem = 0;
            if (Directory.Exists(dest))
                foreach (var p in personagens)
                    foreach (var f in Directory.GetFiles(p.Pasta, "*.wem"))
                    {
                        string alvo = Path.Combine(dest, Path.GetFileName(f));
                        if (File.Exists(alvo)) { File.Delete(alvo); rem++; }
                    }
            barraDub.Value = 0;
            lblDubStatus.Text = "Dublagem removida (" + rem + " arquivos).";
            RefreshStatus();
            MessageBox.Show("Dublagem removida (" + rem + " arquivos). O jogo voltou ao audio original.", "Desinstalado");
        }

        void BtnProcurar_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog { Description = "Selecione a pasta do South Park - The Stick of Truth" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    if (TestGameFolder(dlg.SelectedPath)) SetGamePath(dlg.SelectedPath);
                    else MessageBox.Show("Essa pasta nao parece ser a do jogo. Procure a pasta que contem o executavel do jogo.", "Pasta invalida");
                }
            }
        }

        void BtnJogar_Click(object sender, EventArgs e)
        {
            string exe = null;
            if (gamePath != null)
            {
                string cand = Path.Combine(gamePath, "South Park - The Stick of Truth.exe");
                if (File.Exists(cand)) exe = cand;
            }
            if (exe != null) { Process.Start(exe); return; }
            string steam = GetSteamPath();
            if (steam != null && File.Exists(Path.Combine(steam, "steam.exe")))
                Process.Start(Path.Combine(steam, "steam.exe"), "steam://run/" + AppId);
            else
                MessageBox.Show("Nao achei o jogo nem a Steam pra abrir.", "Ops");
        }
    }

    static class UiHelp
    {
        public static GraphicsPath RoundPath(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Area clicavel transparente sobre uma tabua (ou o botao verde) pintada na
    // arte de fundo. Nao desenha texto: o rotulo ja esta pintado. No hover (e
    // quando Active, no item do painel aberto) desenha um brilho combinando.
    class PlankButton : Control
    {
        public bool Active;
        public bool Verde;
        bool hover;

        public PlankButton()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!hover && !Active) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(2, 2, Width - 5, Height - 5);
            using (var path = UiHelp.RoundPath(rect, 10))
            {
                Color fill, border;
                if (Verde)
                {
                    fill = Color.FromArgb(hover ? 80 : 45, 140, 255, 150);
                    border = Color.FromArgb(235, 205, 255, 210);
                }
                else
                {
                    fill = Color.FromArgb(Active ? (hover ? 95 : 70) : 60, 255, 190, 70);
                    border = Color.FromArgb(240, 255, 214, 120);
                }
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var pen = new Pen(border, 3)) g.DrawPath(pen, path);
            }
        }
    }

    // Plaquinha escura translucida no canto inferior esquerdo, com a versao e
    // o status REAIS do programa (a arte tem versoes pintadas; esta cobre).
    class StatusPlaque : Control
    {
        public string LinhaVersao = "";
        public string StatusText = "";
        public Color StatusColor = Color.FromArgb(120, 245, 140);

        public StatusPlaque()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = UiHelp.RoundPath(rect, 12))
            {
                using (var b = new SolidBrush(Color.FromArgb(168, 24, 18, 10))) g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb(110, 255, 220, 150), 1.5f)) g.DrawPath(pen, path);
            }
            using (var f1 = new Font("Segoe UI", 9, FontStyle.Bold))
            using (var b1 = new SolidBrush(Color.FromArgb(235, 238, 245)))
                g.DrawString(LinhaVersao, f1, b1, new PointF(12, 8));
            using (var f2 = new Font("Segoe UI", 10, FontStyle.Bold))
            using (var b2 = new SolidBrush(StatusColor))
                g.DrawString(StatusText, f2, b2, new RectangleF(12, 29, Width - 24, Height - 35));
        }
    }
}
