using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;

namespace GestionApp
{
    static class Program
    {
        public static List<User> RegisteredUsers = new List<User>();

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // L'API ne démarre plus ici, elle est sur Render !
            Application.Run(new LoginForm());
        }
    }

    public class User
    {
        public string Nom { get; set; }
        public string Email { get; set; }
        public string MotDePasse { get; set; }
    }

    public static class ApiConfig
    {
        // ⚠️ REMPLACEZ CECI PAR VOTRE URL RENDER (ex: https://inptic-api.onrender.com)
        public const string Url = "https://VOTRE_URL_RENDER.onrender.com"; 
    }

    class DrawPanel : Panel
    {
        public Action<Graphics, Rectangle> Painter;
        public DrawPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            if (Painter != null) Painter(e.Graphics, ClientRectangle);
        }
    }

    class ModernTextBox : Panel
    {
        public TextBox Txt { get; private set; }
        private string _placeholder;
        private bool _isPlaceholderActive;

        public ModernTextBox(string placeholder)
        {
            _placeholder = placeholder;
            Size = new Size(320, 45);
            BackColor = Color.FromArgb(245, 247, 250);
            Txt = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 12f),
                Location = new Point(15, 12),
                Size = new Size(290, 25),
                ForeColor = Color.FromArgb(110, 118, 135)
            };
            Reset();
            Txt.Enter += (s, e) => { if (_isPlaceholderActive) { Txt.Text = ""; Txt.ForeColor = Color.FromArgb(30, 35, 50); _isPlaceholderActive = false; } };
            Txt.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(Txt.Text)) Reset(); };
            Controls.Add(Txt);
        }
        public void Reset() { Txt.Text = _placeholder; Txt.ForeColor = Color.FromArgb(110, 118, 135); _isPlaceholderActive = true; }
        public override string Text { get { return _isPlaceholderActive ? "" : Txt.Text; } set { Txt.Text = value; _isPlaceholderActive = false; } }
        public bool UseSystemPasswordChar { get { return Txt.UseSystemPasswordChar; } set { Txt.UseSystemPasswordChar = value; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Color.FromArgb(220, 226, 236), 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    class LoginForm : Form
    {
        static readonly Color MainBg = Color.FromArgb(240, 243, 248);
        static readonly Color Accent = Color.FromArgb(0, 150, 255);
        static readonly Color TextDark = Color.FromArgb(30, 35, 50);
        static readonly Color TextMuted = Color.FromArgb(110, 118, 135);

        DrawPanel cardPanel; 
        ModernTextBox txtNom, txtEmail, txtPassword;
        Label lblTitle, lblSubtitle, lblSwitch;
        Button btnAction;
        bool isRegisterMode = false;

        public LoginForm()
        {
            Text = "Connexion - Club Logiciel INPTIC";
            Size = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = MainBg;
            Font = new Font("Segoe UI", 10f);
            BuildUI();
        }

        void BuildUI()
        {
            var background = new DrawPanel { Dock = DockStyle.Fill, BackColor = MainBg };
            background.Painter = (g, r) =>
            {
                using (var b = new LinearGradientBrush(r, Color.FromArgb(24, 28, 40), Color.FromArgb(40, 45, 60), 45f))
                    g.FillRectangle(b, r);
                using (var b = new SolidBrush(Color.FromArgb(30, 0, 150, 255)))
                    g.FillEllipse(b, -100, -100, 400, 400);
                using (var b = new SolidBrush(Color.FromArgb(20, 46, 204, 113)))
                    g.FillEllipse(b, r.Width - 200, r.Height - 200, 300, 300);
            };
            Controls.Add(background);

            cardPanel = new DrawPanel { Size = new Size(400, 500), BackColor = Color.Transparent };
            cardPanel.Painter = (g, r) =>
            {
                using (var b = new SolidBrush(Color.White))
                using (var path = RoundRect(new Rectangle(0, 0, r.Width - 1, r.Height - 1), 20))
                    g.FillPath(b, path);
            };
            cardPanel.Location = new Point((ClientSize.Width - cardPanel.Width) / 2, (ClientSize.Height - cardPanel.Height) / 2);
            background.Controls.Add(cardPanel);

            lblTitle = new Label { Text = "Connexion", Font = new Font("Segoe UI", 22f, FontStyle.Bold), ForeColor = TextDark, AutoSize = true, Location = new Point(40, 40) };
            cardPanel.Controls.Add(lblTitle);
            lblSubtitle = new Label { Text = "Bienvenue sur le portail INPTIC", Font = new Font("Segoe UI", 10f), ForeColor = TextMuted, AutoSize = true, Location = new Point(40, 80) };
            cardPanel.Controls.Add(lblSubtitle);

            txtNom = new ModernTextBox("Nom complet"); txtNom.Location = new Point(40, 130); txtNom.Visible = false;
            cardPanel.Controls.Add(txtNom);
            txtEmail = new ModernTextBox("Adresse Gmail / Email"); txtEmail.Location = new Point(40, 130); 
            cardPanel.Controls.Add(txtEmail);
            txtPassword = new ModernTextBox("Mot de passe"); txtPassword.UseSystemPasswordChar = true; txtPassword.Location = new Point(40, 210);
            cardPanel.Controls.Add(txtPassword);

            btnAction = new Button
            {
                Text = "Se connecter", Location = new Point(40, 310), Size = new Size(320, 45),
                BackColor = Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            btnAction.FlatAppearance.BorderSize = 0;
            btnAction.Click += BtnAction_Click;
            cardPanel.Controls.Add(btnAction);

            lblSwitch = new Label
            {
                Text = "Pas encore de compte ? S'inscrire", Font = new Font("Segoe UI", 9.5f, FontStyle.Underline),
                ForeColor = Accent, AutoSize = true, Cursor = Cursors.Hand, Location = new Point(110, 380)
            };
            lblSwitch.Click += LblSwitch_Click;
            cardPanel.Controls.Add(lblSwitch);
            ToggleMode(); ToggleMode(); 
        }

        async void BtnAction_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string nom = txtNom.Text.Trim();

            if (string.IsNullOrEmpty(email) || !email.Contains("@")) { MessageBox.Show("Veuillez entrer une adresse email valide.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (string.IsNullOrEmpty(password) || password.Length < 4) { MessageBox.Show("Le mot de passe doit contenir au moins 4 caractères.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(60); // Délai augmenté pour le "cold start" de Render

                    if (isRegisterMode)
                    {
                        if (string.IsNullOrEmpty(nom)) { MessageBox.Show("Veuillez entrer votre nom.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                        var registerReq = new { Nom = nom, Email = email, MotDePasse = password };
                        var response = await client.PostAsJsonAsync($"{ApiConfig.Url}/api/auth/register", registerReq);

                        if (response.IsSuccessStatusCode) { MessageBox.Show("Inscription réussie !", "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information); ToggleMode(); }
                        else { MessageBox.Show("Erreur lors de l'inscription.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    }
                    else
                    {
                        var loginReq = new { Email = email, MotDePasse = password };
                        var response = await client.PostAsJsonAsync($"{ApiConfig.Url}/api/auth/login", loginReq);

                        if (response.IsSuccessStatusCode)
                        {
                            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                            MessageBox.Show("Connexion réussie. Bienvenue " + result.utilisateur.Nom + " !", "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.Hide();
                            var mainForm = new MainForm(result.utilisateur);
                            mainForm.ShowDialog();
                            this.Show();
                            txtEmail.Reset(); txtPassword.Reset(); txtNom.Reset();
                        }
                        else { MessageBox.Show("Email ou mot de passe incorrect.", "Erreur d'authentification", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Le serveur met du temps à répondre (Réveil de Render). Veuillez réessayer.\n\n" + ex.Message, "Connexion", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        class LoginResponse { public string token { get; set; } public User utilisateur { get; set; } }

        void LblSwitch_Click(object sender, EventArgs e) { ToggleMode(); }
        void ToggleMode()
        {
            isRegisterMode = !isRegisterMode;
            if (isRegisterMode)
            {
                lblTitle.Text = "Inscription"; lblSubtitle.Text = "Créer un nouveau compte";
                txtNom.Visible = true; txtEmail.Location = new Point(40, 210); txtPassword.Location = new Point(40, 290);
                btnAction.Text = "S'inscrire"; btnAction.Location = new Point(40, 390);
                lblSwitch.Text = "Déjà un compte ? Se connecter"; lblSwitch.Location = new Point(115, 460);
                cardPanel.Size = new Size(400, 520);
            }
            else
            {
                lblTitle.Text = "Connexion"; lblSubtitle.Text = "Bienvenue sur le portail INPTIC";
                txtNom.Visible = false; txtEmail.Location = new Point(40, 130); txtPassword.Location = new Point(40, 210);
                btnAction.Text = "Se connecter"; btnAction.Location = new Point(40, 310);
                lblSwitch.Text = "Pas encore de compte ? S'inscrire"; lblSwitch.Location = new Point(110, 380);
                cardPanel.Size = new Size(400, 500);
            }
            cardPanel.Location = new Point((ClientSize.Width - cardPanel.Width) / 2, (ClientSize.Height - cardPanel.Height) / 2);
        }

        static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }

    class MainForm : Form
    {
        static readonly Color SideBg = Color.FromArgb(24, 28, 40);
        static readonly Color SideHover = Color.FromArgb(38, 44, 62);
        static readonly Color SideActive = Color.FromArgb(52, 60, 86);
        static readonly Color Accent = Color.FromArgb(0, 150, 255);
        static readonly Color MainBg = Color.FromArgb(240, 243, 248);
        static readonly Color TextDark = Color.FromArgb(30, 35, 50);
        static readonly Color TextMuted = Color.FromArgb(110, 118, 135);

        Panel sidebar;
        Panel content;
        Button[] navButtons;
        int currentPage = -1;
        User currentUser;
        bool isAdmin;

        static readonly string[] Logiciels = { "Gestion de Stock", "Facturation", "Gestion de Paie", "CRM Clients", "Gestion des Ventes", "Gestion Scolaire", "Gestion Hôtelière", "Gestion de Pharmacie", "Gestion de Bibliothèque", "Gestion de Petite Entreprise", "Gestion Universitaire", "Gestion de Clinique", "Gestion de Garage Automobile", "Gestion de Flotte Automobile", "Gestion des Ressources Humaines", "Gestion Comptable", "Gestion d'Entreprise de BTP", "Gestion de Restaurant", "Gestion de Cabinet Comptable", "ERP — Gestion complète d'entreprise" };
        static readonly Color[] Palette = { Color.FromArgb(0, 150, 255), Color.FromArgb(46, 204, 113), Color.FromArgb(155, 89, 182), Color.FromArgb(241, 136, 5), Color.FromArgb(231, 76, 60), Color.FromArgb(26, 188, 156), Color.FromArgb(52, 73, 94), Color.FromArgb(233, 30, 99) };

        public MainForm(User user)
        {
            currentUser = user;
            isAdmin = (user.Email.ToLower() == "admin@inptic.ga");
            
            Text = "Club Logiciel INPTIC - GestionApp";
            Size = new Size(1150, 720);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = MainBg;
            Font = new Font("Segoe UI", 10f);

            content = new Panel { Dock = DockStyle.Fill, BackColor = MainBg };
            Controls.Add(content);
            sidebar = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = SideBg };
            Controls.Add(sidebar);

            BuildSidebar();
            ShowPage(0);
        }

        void BuildSidebar()
        {
            var logo = new DrawPanel { Location = new Point(0, 0), Size = new Size(230, 90), BackColor = SideBg };
            logo.Painter = (g, r) =>
            {
                using (var b = new SolidBrush(Accent)) using (var p = RoundRect(new Rectangle(20, 25, 40, 40), 10)) g.FillPath(b, p);
                using (var f = new Font("Segoe UI", 14f, FontStyle.Bold)) TextRenderer.DrawText(g, "C#", f, new Rectangle(20, 25, 40, 40), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold)) TextRenderer.DrawText(g, "GestionApp", f, new Point(70, 28), Color.White);
                using (var f = new Font("Segoe UI", 8.5f)) TextRenderer.DrawText(g, "Portail INPTIC", f, new Point(72, 50), Color.FromArgb(150, 160, 180));
            };
            sidebar.Controls.Add(logo);

            var navLabels = new List<string> { "⌂   Accueil", "▣   Logiciel C#", "★   Mon Niveau" };
            if (isAdmin) navLabels.Add("👥   Utilisateurs");

            navButtons = new Button[navLabels.Count];
            for (int i = 0; i < navLabels.Count; i++)
            {
                int index = i;
                var btn = new Button
                {
                    Text = navLabels[i], Location = new Point(12, 110 + i * 56), Size = new Size(206, 46),
                    FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(200, 208, 225), BackColor = SideBg,
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(14, 0, 0, 0), Cursor = Cursors.Hand, TabStop = false
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = SideHover;
                btn.FlatAppearance.MouseDownBackColor = SideActive;
                btn.Click += (s, e) => ShowPage(index);
                navButtons[i] = btn;
                sidebar.Controls.Add(btn);
            }

            var userPanel = new Panel { Dock = DockStyle.Bottom, Height = 110, BackColor = Color.FromArgb(20, 24, 35) };
            var lblUserInfo = new Label { Text = "👤 " + currentUser.Nom, ForeColor = Color.White, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Location = new Point(15, 15), Size = new Size(200, 25) };
            var btnLogout = new Button
            {
                Text = "Déconnexion", Location = new Point(12, 50), Size = new Size(206, 40),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(255, 107, 107), BackColor = Color.FromArgb(20, 24, 35),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0), Cursor = Cursors.Hand, TabStop = false
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 30, 30);
            btnLogout.Click += (s, e) => { this.Close(); };

            userPanel.Controls.Add(lblUserInfo);
            userPanel.Controls.Add(btnLogout);
            sidebar.Controls.Add(userPanel);
        }

        void ShowPage(int page)
        {
            if (page == currentPage) return;
            currentPage = page;

            for (int i = 0; i < navButtons.Length; i++)
            {
                bool active = i == page;
                navButtons[i].BackColor = active ? SideActive : SideBg;
                navButtons[i].ForeColor = active ? Color.White : Color.FromArgb(200, 208, 225);
            }

            content.SuspendLayout();
            foreach (Control c in content.Controls) c.Dispose();
            content.Controls.Clear();

            if (page == 0) content.Controls.Add(BuildAccueil());
            else if (page == 1) content.Controls.Add(BuildLogiciel());
            else if (page == 2) content.Controls.AddRange(BuildNiveau());
            else if (page == 3 && isAdmin) content.Controls.Add(BuildListeUtilisateurs());

            content.ResumeLayout();
        }

        Control BuildAccueil()
        {
            var p = new DrawPanel { Dock = DockStyle.Fill, BackColor = MainBg };
            p.Painter = (g, r) =>
            {
                int s = Math.Min(r.Width, r.Height) / 2;
                int cx = r.Width / 2; int cy = r.Height / 2 - 40;
                DrawPcIcon(g, cx, cy, s);
                using (var f = new Font("Segoe UI", 22f, FontStyle.Bold)) DrawCentered(g, "Bienvenue au club de logiciel de l'INPTIC", f, TextDark, r.Width, cy + s / 2 + 40);
                using (var f = new Font("Segoe UI", 12f)) DrawCentered(g, "Votre espace de travail et d'innovation", f, TextMuted, r.Width, cy + s / 2 + 85);
            };
            return p;
        }

        static void DrawPcIcon(Graphics g, int cx, int cy, int s)
        {
            int mw = s, mh = (int)(s * 0.62);
            var monitor = new Rectangle(cx - mw / 2, cy - mh / 2 - s / 8, mw, mh);
            using (var sh = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillEllipse(sh, cx - mw / 2, cy + mh / 2 + s / 6, mw, s / 10);
            var neck = new Point[] { new Point(cx - s / 14, monitor.Bottom - 2), new Point(cx + s / 14, monitor.Bottom - 2), new Point(cx + s / 9, monitor.Bottom + s / 7), new Point(cx - s / 9, monitor.Bottom + s / 7) };
            using (var b = new SolidBrush(Color.FromArgb(150, 158, 175))) g.FillPolygon(b, neck);
            using (var b = new SolidBrush(Color.FromArgb(120, 128, 145))) using (var path = RoundRect(new Rectangle(cx - s / 4, monitor.Bottom + s / 7 - 2, s / 2, s / 22 + 4), 6)) g.FillPath(b, path);
            using (var b = new SolidBrush(Color.FromArgb(40, 45, 60))) using (var path = RoundRect(monitor, s / 20)) g.FillPath(b, path);
            var screen = Rectangle.Inflate(monitor, -s / 28, -s / 28); screen.Height -= s / 30;
            using (var b = new LinearGradientBrush(screen, Color.FromArgb(0, 170, 255), Color.FromArgb(60, 60, 200), 45f)) using (var path = RoundRect(screen, s / 40)) g.FillPath(b, path);
            using (var w = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                var win = new Rectangle(screen.X + screen.Width / 8, screen.Y + screen.Height / 6, screen.Width / 2, screen.Height / 2);
                using (var path = RoundRect(win, 6)) g.FillPath(w, path);
                using (var t = new SolidBrush(Color.FromArgb(0, 120, 215))) g.FillRectangle(t, win.X, win.Y + 3, win.Width, win.Height / 7);
                using (var l = new Pen(Color.FromArgb(160, 170, 190), Math.Max(2, s / 80))) for (int i = 1; i <= 3; i++) { int y = win.Y + win.Height / 7 + i * win.Height / 5; g.DrawLine(l, win.X + 10, y, win.X + win.Width - 10 - i * 12, y); }
                var win2 = new Rectangle(screen.X + screen.Width * 11 / 20, screen.Y + screen.Height * 2 / 5, screen.Width / 3, screen.Height * 2 / 5);
                using (var path = RoundRect(win2, 6)) g.FillPath(w, path);
                using (var t = new SolidBrush(Color.FromArgb(46, 204, 113))) g.FillRectangle(t, win2.X, win2.Y + 3, win2.Width, win2.Height / 6);
            }
            using (var b = new SolidBrush(Color.FromArgb(0, 200, 120))) g.FillEllipse(b, cx - 4, monitor.Bottom - s / 32 - 4, 8, 8);
        }

        Control BuildLogiciel()
        {
            var p = new DrawPanel { Dock = DockStyle.Fill, BackColor = MainBg };
            p.Painter = (g, r) =>
            {
                int s = Math.Min(r.Width, r.Height) / 2;
                int cx = r.Width / 2; int cy = r.Height / 2 - 80; 
                DrawBusinessIcon(g, cx, cy, s);
                using (var f = new Font("Segoe UI", 22f, FontStyle.Bold)) DrawCentered(g, "Logiciel de Gestion d'Entreprise", f, TextDark, r.Width, cy + s / 2 + 20);
                using (var f = new Font("Segoe UI", 11.5f)) DrawCentered(g, "Stock  •  Ventes  •  Clients  •  Factures  •  Employés  •  Rapports", f, TextMuted, r.Width, cy + s / 2 + 60);
            };

            if (isAdmin)
            {
                var btnEnvoyerPdf = new Button
                {
                    Text = "📄 Envoyer un PDF aux utilisateurs",
                    Size = new Size(320, 45), BackColor = Accent, ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    Cursor = Cursors.Hand, Anchor = AnchorStyles.Bottom
                };
                btnEnvoyerPdf.FlatAppearance.BorderSize = 0;
                btnEnvoyerPdf.Click += async (s, e) => await BtnEnvoyerPdf_Click(s, e);
                
                Action positionButton = () => { btnEnvoyerPdf.Left = (p.Width - btnEnvoyerPdf.Width) / 2; btnEnvoyerPdf.Top = p.Height - 100; };
                p.Resize += (s, e) => positionButton();
                p.HandleCreated += (s, e) => positionButton();
                p.Controls.Add(btnEnvoyerPdf);
            }
            else
            {
                var flowPdfs = new FlowLayoutPanel
                {
                    Location = new Point(50, p.Height - 150), Size = new Size(p.Width - 100, 100),
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                    AutoScroll = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false
                };
                p.Controls.Add(flowPdfs);
                p.HandleCreated += async (s, e) => await LoadPdfsForUser(flowPdfs);
            }
            return p;
        }

        async Task BtnEnvoyerPdf_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Fichiers PDF (*.pdf)|*.pdf", Title = "Sélectionnez le fichier PDF à envoyer" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (var client = new HttpClient())
                        using (var form = new MultipartFormDataContent())
                        using (var fileStream = File.OpenRead(ofd.FileName))
                        {
                            var fileContent = new StreamContent(fileStream);
                            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
                            form.Add(fileContent, "file", Path.GetFileName(ofd.FileName));

                            var response = await client.PostAsync($"{ApiConfig.Url}/api/documents/upload", form);
                            
                            if (response.IsSuccessStatusCode)
                                MessageBox.Show("Le fichier a été envoyé au serveur cloud avec succès !", "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            else
                                MessageBox.Show("Erreur lors de l'envoi au serveur.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    catch (Exception ex) { MessageBox.Show("Erreur de connexion : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                }
            }
        }

        async Task LoadPdfsForUser(FlowLayoutPanel container)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    var pdfFiles = await client.GetFromJsonAsync<string[]>($"{ApiConfig.Url}/api/documents");
                    container.Controls.Clear();

                    if (pdfFiles != null && pdfFiles.Length > 0)
                    {
                        foreach (var fileName in pdfFiles)
                        {
                            var btnPdf = new Button
                            {
                                Text = $"📥 {fileName}", Size = new Size(220, 40),
                                BackColor = Color.FromArgb(46, 204, 113), ForeColor = Color.White,
                                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                                Cursor = Cursors.Hand, Margin = new Padding(10)
                            };
                            btnPdf.FlatAppearance.BorderSize = 0;
                            btnPdf.Click += async (s, e) => await DownloadAndOpenPdf(fileName);
                            container.Controls.Add(btnPdf);
                        }
                    }
                    else container.Controls.Add(new Label { Text = "Aucun document disponible pour le moment.", Font = new Font("Segoe UI", 11f, FontStyle.Italic), ForeColor = TextMuted, AutoSize = true, Margin = new Padding(10) });
                }
            }
            catch { container.Controls.Add(new Label { Text = "Impossible de contacter le serveur (Le serveur Render est peut-être en train de démarrer).", ForeColor = Color.Red, AutoSize = true }); }
        }

        async Task DownloadAndOpenPdf(string fileName)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    byte[] fileBytes = await client.GetByteArrayAsync($"{ApiConfig.Url}/api/documents/{fileName}");
                    string tempPath = Path.Combine(Path.GetTempPath(), fileName);
                    File.WriteAllBytes(tempPath, fileBytes);
                    Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
                }
            }
            catch (Exception ex) { MessageBox.Show("Erreur lors du téléchargement du PDF : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        static void DrawBusinessIcon(Graphics g, int cx, int cy, int s)
        {
            var win = new Rectangle(cx - s / 2, cy - (int)(s * 0.38), s, (int)(s * 0.76));
            using (var sh = new SolidBrush(Color.FromArgb(25, 0, 0, 0))) using (var path = RoundRect(new Rectangle(win.X + 8, win.Y + 12, win.Width, win.Height), s / 18)) g.FillPath(sh, path);
            using (var b = new SolidBrush(Color.White)) using (var path = RoundRect(win, s / 18)) g.FillPath(b, path);
            int th = s / 9;
            using (var path = RoundRect(new Rectangle(win.X, win.Y, win.Width, th + s / 18), s / 18))
            using (var b = new LinearGradientBrush(new Rectangle(win.X, win.Y, win.Width, th), Color.FromArgb(0, 110, 220), Color.FromArgb(0, 170, 255), 0f))
            { g.SetClip(new Rectangle(win.X, win.Y, win.Width, th)); g.FillPath(b, path); g.ResetClip(); }
            int d = th / 3;
            Color[] dots = { Color.FromArgb(255, 95, 86), Color.FromArgb(255, 189, 46), Color.FromArgb(39, 201, 63) };
            for (int i = 0; i < 3; i++) using (var b = new SolidBrush(dots[i])) g.FillEllipse(b, win.X + d + i * (d + d / 2) * 1, win.Y + th / 2 - d / 2, d, d);
            var side = new Rectangle(win.X, win.Y + th, win.Width / 5, win.Height - th);
            using (var b = new SolidBrush(Color.FromArgb(235, 240, 248))) g.FillRectangle(b, side.X + 1, side.Y, side.Width, side.Height - s / 18);
            using (var b = new SolidBrush(Color.FromArgb(180, 190, 210))) for (int i = 0; i < 5; i++) g.FillRectangle(b, side.X + side.Width / 5, side.Y + s / 20 + i * s / 11, side.Width * 3 / 5, s / 45 + 2);
            var chart = new Rectangle(side.Right + s / 20, win.Y + th + s / 16, win.Width * 9 / 20, win.Height - th - s / 7);
            int[] vals = { 40, 65, 50, 85, 70, 95 };
            int bw = chart.Width / (vals.Length * 2);
            for (int i = 0; i < vals.Length; i++)
            {
                int bh = chart.Height * vals[i] / 100;
                var bar = new Rectangle(chart.X + i * bw * 2 + bw / 2, chart.Bottom - bh, bw + bw / 3, bh);
                using (var b = new LinearGradientBrush(bar, Color.FromArgb(0, 180, 255), Color.FromArgb(0, 100, 210), 90f)) g.FillRectangle(b, bar);
            }
            using (var pen = new Pen(Color.FromArgb(200, 205, 215), 2)) g.DrawLine(pen, chart.X, chart.Bottom, chart.Right, chart.Bottom);
            using (var pen = new Pen(Color.FromArgb(241, 136, 5), Math.Max(2, s / 70)))
            {
                var pts = new Point[vals.Length];
                for (int i = 0; i < vals.Length; i++) pts[i] = new Point(chart.X + i * bw * 2 + bw, chart.Bottom - chart.Height * vals[i] / 100 - 8);
                g.DrawCurve(pen, pts);
            }
            int pie = Math.Min(win.Right - chart.Right - s / 10, (win.Height - th) / 2);
            var pieR = new Rectangle(chart.Right + s / 20, win.Y + th + s / 14, pie, pie);
            float[] parts = { 140, 90, 70, 60 };
            Color[] pc = { Color.FromArgb(46, 204, 113), Color.FromArgb(155, 89, 182), Color.FromArgb(241, 136, 5), Color.FromArgb(231, 76, 60) };
            float start = -90;
            for (int i = 0; i < parts.Length; i++) { using (var b = new SolidBrush(pc[i])) g.FillPie(b, pieR, start, parts[i]); start += parts[i]; }
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, Rectangle.Inflate(pieR, -pie / 4, -pie / 4));
            using (var b = new SolidBrush(Color.FromArgb(220, 226, 236))) for (int i = 0; i < 3; i++) g.FillRectangle(b, pieR.X, pieR.Bottom + s / 18 + i * s / 16, win.Right - pieR.X - s / 20, s / 40 + 2);
            int bs = s / 4;
            var badge = new Rectangle(win.Right - bs / 2 - 6, win.Bottom - bs / 2 - 6, bs, bs);
            using (var b = new SolidBrush(Color.FromArgb(241, 136, 5))) g.FillEllipse(b, badge);
            using (var pen = new Pen(Color.White, 4)) g.DrawEllipse(pen, badge);
            var bag = new Rectangle(badge.X + bs / 4, badge.Y + bs * 2 / 5, bs / 2, bs * 3 / 10);
            using (var b = new SolidBrush(Color.White)) using (var path = RoundRect(bag, 3)) g.FillPath(b, path);
            using (var pen = new Pen(Color.White, Math.Max(2, bs / 18))) g.DrawRectangle(pen, badge.X + bs * 2 / 5, badge.Y + bs * 3 / 10, bs / 5, bs / 10);
            using (var pen = new Pen(Color.FromArgb(241, 136, 5), 2)) g.DrawLine(pen, bag.X, bag.Y + bag.Height / 2, bag.Right, bag.Y + bag.Height / 2);
        }

        Control[] BuildNiveau()
        {
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(25, 10, 25, 25), BackColor = MainBg };
            for (int i = 0; i < Logiciels.Length; i++) flow.Controls.Add(BuildCard(i));

            int completedCount = isAdmin ? Logiciels.Length : 0;
            Color badgeColor1 = isAdmin ? Color.FromArgb(255, 193, 7) : Color.FromArgb(180, 185, 195);
            Color badgeColor2 = isAdmin ? Color.FromArgb(241, 136, 5) : Color.FromArgb(120, 125, 135);
            string badgeText = isAdmin ? "★ EXPERT" : "DÉBUTANT";

            var header = new DrawPanel { Dock = DockStyle.Top, Height = 130, BackColor = MainBg };
            header.Painter = (g, r) =>
            {
                using (var f = new Font("Segoe UI", 22f, FontStyle.Bold)) TextRenderer.DrawText(g, "Mon Niveau", f, new Point(28, 18), TextDark);
                using (var f = new Font("Segoe UI", 11.5f)) TextRenderer.DrawText(g, completedCount + " logiciel(s) C# réalisé(s) avec succès", f, new Point(31, 62), TextMuted);
                int bw = Math.Max(200, r.Width - 330);
                var bar = new Rectangle(31, 96, bw, 12);
                using (var b = new SolidBrush(Color.FromArgb(220, 226, 236))) using (var path = RoundRect(bar, 6)) g.FillPath(b, path);
                if (completedCount > 0)
                {
                    using (var b = new LinearGradientBrush(bar, Color.FromArgb(0, 200, 120), Color.FromArgb(0, 150, 255), 0f))
                    using (var path = RoundRect(bar, 6)) g.FillPath(b, path);
                }
                using (var f = new Font("Segoe UI", 9f, FontStyle.Bold)) TextRenderer.DrawText(g, completedCount + " / " + Logiciels.Length, f, new Point(bar.Right + 10, 91), TextDark);
                var badge = new Rectangle(r.Width - 200, 28, 170, 64);
                using (var b = new LinearGradientBrush(badge, badgeColor1, badgeColor2, 45f)) using (var path = RoundRect(badge, 16)) g.FillPath(b, path);
                using (var f = new Font("Segoe UI", 9f, FontStyle.Bold)) TextRenderer.DrawText(g, "NIVEAU", f, new Rectangle(badge.X, badge.Y + 6, badge.Width, 20), Color.White, TextFormatFlags.HorizontalCenter);
                using (var f = new Font("Segoe UI", 16f, FontStyle.Bold)) TextRenderer.DrawText(g, badgeText, f, new Rectangle(badge.X, badge.Y + 24, badge.Width, 34), Color.White, TextFormatFlags.HorizontalCenter);
            };
            return new Control[] { flow, header };
        }

        Control BuildCard(int i)
        {
            string name = Logiciels[i];
            Color col = Palette[i % Palette.Length];
            var card = new DrawPanel { Size = new Size(205, 150), Margin = new Padding(8), BackColor = MainBg, Cursor = Cursors.Hand };
            bool hover = false;
            card.MouseEnter += (s, e) => { hover = true; card.Invalidate(); };
            card.MouseLeave += (s, e) => { hover = false; card.Invalidate(); };
            card.Click += (s, e) => MessageBox.Show("Logiciel n°" + (i + 1) + " : " + name + "\n\nStatut : " + (isAdmin ? "Terminé ✔" : "Non commencé") + "\nLangage : C# (.NET WinForms)", name, MessageBoxButtons.OK, MessageBoxIcon.Information);

            card.Painter = (g, r) =>
            {
                var box = new Rectangle(3, 3, r.Width - 8, r.Height - 8);
                using (var sh = new SolidBrush(Color.FromArgb(hover ? 40 : 18, 0, 0, 0))) using (var path = RoundRect(new Rectangle(box.X + 2, box.Y + 3, box.Width, box.Height), 14)) g.FillPath(sh, path);
                using (var b = new SolidBrush(Color.White)) using (var path = RoundRect(box, 14)) g.FillPath(b, path);
                if (hover) using (var pen = new Pen(col, 2)) using (var path = RoundRect(box, 14)) g.DrawPath(pen, path);
                var ic = new Rectangle(box.X + 16, box.Y + 16, 44, 44);
                using (var b = new SolidBrush(isAdmin ? col : Color.FromArgb(200, 205, 215))) using (var path = RoundRect(ic, 10)) g.FillPath(b, path);
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                {
                    g.FillRectangle(b, ic.X + 9, ic.Y + 10, 26, 4);
                    g.FillRectangle(b, ic.X + 9, ic.Y + 26, 5, 9);
                    g.FillRectangle(b, ic.X + 17, ic.Y + 21, 5, 14);
                    g.FillRectangle(b, ic.X + 25, ic.Y + 17, 5, 18);
                }
                using (var f = new Font("Segoe UI", 18f, FontStyle.Bold)) TextRenderer.DrawText(g, "#" + (i + 1).ToString("00"), f, new Rectangle(box.Right - 80, box.Y + 18, 66, 36), Color.FromArgb(205, 212, 225), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                using (var f = new Font("Segoe UI", 10.5f, FontStyle.Bold)) TextRenderer.DrawText(g, name, f, new Rectangle(box.X + 16, box.Y + 70, box.Width - 30, 24), TextDark, TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
                if (isAdmin)
                {
                    using (var f = new Font("Segoe UI", 9f, FontStyle.Bold)) TextRenderer.DrawText(g, "✔ Terminé", f, new Point(box.X + 16, box.Y + 96), Color.FromArgb(39, 174, 96));
                    var bar = new Rectangle(box.X + 16, box.Bottom - 18, box.Width - 32, 6);
                    using (var b = new SolidBrush(col)) using (var path = RoundRect(bar, 3)) g.FillPath(b, path);
                }
                else
                {
                    using (var f = new Font("Segoe UI", 9f, FontStyle.Bold)) TextRenderer.DrawText(g, "⏳ En attente", f, new Point(box.X + 16, box.Y + 96), Color.FromArgb(150, 150, 150));
                    var bar = new Rectangle(box.X + 16, box.Bottom - 18, box.Width - 32, 6);
                    using (var b = new SolidBrush(Color.FromArgb(230, 235, 240))) using (var path = RoundRect(bar, 3)) g.FillPath(b, path);
                }
            };
            return card;
        }

        Control BuildListeUtilisateurs()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = MainBg };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(25, 10, 25, 25), BackColor = MainBg, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            
            try
            {
                using (var client = new HttpClient())
                {
                    var users = client.GetFromJsonAsync<List<User>>($"{ApiConfig.Url}/api/users").Result;
                    if (users != null) foreach (var u in users) flow.Controls.Add(BuildUserCard(u));
                }
            }
            catch { flow.Controls.Add(new Label { Text = "Impossible de charger les utilisateurs.", ForeColor = Color.Red }); }

            var header = new DrawPanel { Dock = DockStyle.Top, Height = 100, BackColor = MainBg };
            header.Painter = (g, r) =>
            {
                using (var f = new Font("Segoe UI", 22f, FontStyle.Bold)) TextRenderer.DrawText(g, "Gestion des Utilisateurs", f, new Point(28, 18), TextDark);
                using (var f = new Font("Segoe UI", 11.5f)) TextRenderer.DrawText(g, flow.Controls.Count + " membre(s) inscrit(s) dans le club", f, new Point(31, 62), TextMuted);
            };
            p.Controls.Add(flow);
            p.Controls.Add(header);
            return p;
        }

        Control BuildUserCard(User u)
        {
            bool isUserAdmin = (u.Email.ToLower() == "admin@inptic.ga");
            Color col = isUserAdmin ? Color.FromArgb(241, 136, 5) : Color.FromArgb(0, 150, 255);
            var card = new DrawPanel { Size = new Size(900, 80), Margin = new Padding(0, 0, 0, 10), BackColor = MainBg };
            card.Painter = (g, r) =>
            {
                var box = new Rectangle(3, 3, r.Width - 8, r.Height - 8);
                using (var sh = new SolidBrush(Color.FromArgb(18, 0, 0, 0))) using (var path = RoundRect(new Rectangle(box.X + 2, box.Y + 3, box.Width, box.Height), 14)) g.FillPath(sh, path);
                using (var b = new SolidBrush(Color.White)) using (var path = RoundRect(box, 14)) g.FillPath(b, path);
                var avatarRect = new Rectangle(box.X + 15, box.Y + 15, 50, 50);
                using (var b = new SolidBrush(col)) g.FillEllipse(b, avatarRect);
                string initial = string.IsNullOrEmpty(u.Nom) ? "?" : u.Nom.Substring(0, 1).ToUpper();
                using (var f = new Font("Segoe UI", 20f, FontStyle.Bold)) TextRenderer.DrawText(g, initial, f, avatarRect, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                using (var f = new Font("Segoe UI", 12f, FontStyle.Bold)) TextRenderer.DrawText(g, u.Nom, f, new Point(box.X + 80, box.Y + 15), TextDark);
                using (var f = new Font("Segoe UI", 9.5f)) TextRenderer.DrawText(g, u.Email, f, new Point(box.X + 80, box.Y + 40), TextMuted);
                string role = isUserAdmin ? "ADMINISTRATEUR" : "MEMBRE";
                int roleWidth = isUserAdmin ? 110 : 70;
                var roleRect = new Rectangle(box.Right - roleWidth - 20, box.Y + 25, roleWidth, 20);
                using (var b = new SolidBrush(isUserAdmin ? Color.FromArgb(255, 240, 220) : Color.FromArgb(230, 240, 255))) using (var path = RoundRect(roleRect, 6)) g.FillPath(b, path);
                using (var f = new Font("Segoe UI", 8f, FontStyle.Bold)) TextRenderer.DrawText(g, role, f, roleRect, isUserAdmin ? Color.FromArgb(241, 136, 5) : Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return card;
        }

        static void DrawCentered(Graphics g, string text, Font f, Color c, int width, int y)
        {
            TextRenderer.DrawText(g, text, f, new Rectangle(0, y, width, (int)(f.Height * 1.5)), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
        }

        static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }
}