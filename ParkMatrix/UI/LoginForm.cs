using ParkMatrix.Core.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;
using System.Numerics;
using System.Xml.Linq;

namespace ParkMatrix.UI
{
    internal class LoginForm : Form
    {
        private enum Mode { Member = 0, Admin = 1, Register = 2, Guest = 3 }
        // Yönetici bilgileri (istediğiniz gibi değiştirin)
        private const string AdminUser = "admin";
        private const string AdminPass = "admin123";
        private const int ContentW = 440;
        private readonly Button btnForgot = new();

        static readonly Color Bg = Color.FromArgb(18, 22, 30);
        static readonly Color Field = Color.FromArgb(34, 42, 58);
        static readonly Color Accent = Color.FromArgb(14, 165, 233);
        static readonly Color TextMain = Color.FromArgb(226, 232, 240);
        static readonly Color TextDim = Color.FromArgb(148, 163, 184);

        public bool IsAdminLogin { get; private set; }
        public Member? LoggedInMember { get; private set; }
        public GuestPass? LoggedInGuest { get; private set; }


        private readonly MemberDirectory directory;
        private readonly GuestPassTable guestPasses;
        // Misafir (ziyaretçi) girişi
       private readonly ComboBox cmbPurpose = new();       private readonly TextBox txtGuestCode = new();
        private readonly Button btnGetCode = new();
       private readonly Label lblGuestCode = new();
        private Control blkPurpose = null!, blkGuestCode = null!, blkUser = null!, blkPass = null!;
        private Mode mode = Mode.Member;

        private readonly TextBox txtUser = new(), txtPass = new(), txtName = new(), txtPlate = new(), txtInstId = new();
        private readonly ComboBox cmbTier = new();
        private readonly CheckBox chkShow = new();
        private readonly Button btnMain = new();
        private readonly Button[] tabs = new Button[4];
        private readonly Label lblTitle = new(), lblSub = new(), lblMsg = new(), lblHint = new();
        private Control blkName = null!, blkPlate = null!, blkTier = null!, blkInstId = null!;
        private FlowLayoutPanel flowPanel = null!;
        private Panel rightPanel = null!;

        public LoginForm(MemberDirectory memberDirectory, GuestPassTable guestPassTable)
            {
            directory = memberDirectory;
            guestPasses = guestPassTable;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;

            Text = "ParkMatrix - Üniversite Otopark Girişi";
            ClientSize = new Size(900, 700);
            MinimumSize = new Size(900, 700);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            WindowState = FormWindowState.Maximized;
            BackColor = Bg;
            Font = new Font("Segoe UI", 10f);

            BuildRightSide();   // Fill olan panel önce eklenmeli
            BuildLeftPanel();
            ApplyMode();
            Shown += (s, e) => CenterFlow();
            ResumeLayout(false);
        }

        private void BuildLeftPanel()
        {
            var left = new Panel
            {
                Dock = DockStyle.Left,
                Width = 310,
                BackColor = Color.FromArgb(0, 98, 155),
                Padding = new Padding(30, 44, 22, 24)
            };

            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            stack.Controls.Add(new Label
            {
                Text = "PARKMATRIX",
                ForeColor = Color.White,
                AutoSize = true,
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 6)
            });
            stack.Controls.Add(new Label
            {
                Text = "İstanbul Medeniyet Üniversitesi\nKampüs Otoparkı",
                AutoSize = true,
                ForeColor = Color.FromArgb(200, 225, 245),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 26)
            });

            foreach (var line in new[]
            {
                "1. Kat: Akademisyen && Engelli",
                "   (Doluysa 2. ve 3. kata taşabilir)",
                "   1. Kat'ta 5 alan engelli bireylere özel",
                "2. Kat: Üniversite Memurları",
                "3. Kat: Öğrenciler",
                "Misafir (kampüs dışı): sadece 3. Kat",
              "   Günlük, ücretsiz kart - okul kodu ile giriş",
                "Kurum sicil / okul no doğrulaması",
                "İndirim: Engelli ücretsiz, Akademisyen %40, Memur %25, Öğrenci %15"
            })
            {
                bool isSub = line.StartsWith("   ");
                stack.Controls.Add(new Label
                {
                    Text = isSub ? line : "•  " + line,
                    AutoSize = true,
                    ForeColor = isSub ? Color.FromArgb(180, 215, 240) : Color.FromArgb(230, 240, 252),
                    Font = new Font("Segoe UI", isSub ? 8.8f : 9.8f),
                    Margin = new Padding(0, 0, 0, isSub ? 10 : 8)
                });
            }

            left.Controls.Add(stack);
            Controls.Add(left);
        }

        // Etiket + giriş kutusu: sabit genişlikte, üstte etiket, altta kutu
        private Control Block(string caption, Control input)
        {
            var p = new Panel { Size = new Size(ContentW, 58), Margin = new Padding(0, 0, 0, 4) };

            input.BackColor = Field;
            input.ForeColor = TextMain;
            input.Font = new Font("Segoe UI", 10.5f);
            input.Dock = DockStyle.Top;
            if (input is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            if (input is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
            p.Controls.Add(input);   // önce kutu

            p.Controls.Add(new Label  // sonra etiket (üstte görünür)
            {
                Text = caption,
                ForeColor = TextDim,
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Segoe UI", 9f)
            });
            return p;
        }
        private void CenterFlow()
        {
            if (flowPanel == null || rightPanel == null) return;

            flowPanel.PerformLayout();   // AutoSize yüksekliği güncellensin

            int x = Math.Max(0, (rightPanel.ClientSize.Width - flowPanel.Width) / 2);

            // Gerçek yüksekliğe göre ortala, gözün daha rahat algılaması için biraz yukarı kaydır
            int y = (rightPanel.ClientSize.Height - flowPanel.Height) / 2
                    - rightPanel.ClientSize.Height / 24;
            y = Math.Max(10, y);

            flowPanel.Location = new Point(x, y);
        }

        private void BuildRightSide()
        {
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(44, 22, 20, 12) };
            rightPanel = right;
            var flow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            // Sekmeler
            var tabBar = new TableLayoutPanel
            {
                Size = new Size(ContentW, 40),
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 12)
            };
            for (int i = 0; i < 4; i++) tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            string[] names = { "ÜNİVERSİTE GİRİŞİ", "YÖNETİCİ", "KAYIT OL", "MİSAFİR" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Text = names[i],
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 4, 0),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => { mode = (Mode)idx; ApplyMode(); };
                tabs[i] = b;
                tabBar.Controls.Add(b, i, 0);
            }
            flow.Controls.Add(tabBar);

            lblTitle.Font = new Font("Segoe UI", 19f, FontStyle.Bold);
            lblTitle.ForeColor = TextMain;
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, 2);
            flow.Controls.Add(lblTitle);

            lblSub.ForeColor = TextDim;
            lblSub.AutoSize = true;
            lblSub.Margin = new Padding(2, 0, 0, 10);
            flow.Controls.Add(lblSub);

            cmbTier.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTier.Items.AddRange(new object[]
            {
                "— Ünvanını seç —",
                "Akademisyen (1. Kat + Taşma, %40 İndirim)",
                "Engelli Birey (1. Kat + Taşma, Ücretsiz)",
                "Memur (Sadece 2. Kat, %25 İndirim)",
                "Öğrenci (Sadece 3. Kat, %15 İndirim)"
            });
            cmbTier.SelectedIndex = 0;

            txtInstId.MaxLength = 8;
            txtInstId.CharacterCasing = CharacterCasing.Upper;
            txtPass.UseSystemPasswordChar = true;

            blkTier = Block("Ünvan / Rol", cmbTier);
            blkInstId = Block("Kurum / Okul Numarası", txtInstId);
            blkName = Block("Ad soyad", txtName);
            blkPlate = Block("Plaka", txtPlate);
            // --- Misafir girişi alanları ---
            cmbPurpose.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPurpose.Items.AddRange(new object[]
                        {
                "— Ziyaret amacını seç —",
"Toplantı / Randevu",
"Etkinlik / Seminer",
"Sınav / Mülakat",
"Teslimat / Diğer"
           });
            cmbPurpose.SelectedIndex = 0;
            blkPurpose = Block("Ziyaret amacı", cmbPurpose);
            
            btnGetCode.Text = "ZİYARET KODU AL";
            btnGetCode.Size = new Size(ContentW, 42);
            btnGetCode.FlatStyle = FlatStyle.Flat;
            btnGetCode.FlatAppearance.BorderSize = 0;
            btnGetCode.BackColor = Color.FromArgb(99, 102, 241);
            btnGetCode.ForeColor = Color.White;
            btnGetCode.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            btnGetCode.Cursor = Cursors.Hand;
            btnGetCode.Margin = new Padding(0, 4, 0, 6);
            btnGetCode.Click += (s, e) => IssueGuestCode();
            
            lblGuestCode.Size = new Size(ContentW, 58);
            lblGuestCode.BackColor = Color.FromArgb(24, 38, 52);
            lblGuestCode.ForeColor = Color.FromArgb(125, 211, 252);
            lblGuestCode.Font = new Font("Consolas", 11.5f, FontStyle.Bold);
            lblGuestCode.TextAlign = ContentAlignment.MiddleCenter;
            lblGuestCode.Margin = new Padding(0, 0, 0, 8);
            lblGuestCode.Text = "Bilgilerini gir, ardından ziyaret kodunu al.";
            
            txtGuestCode.MaxLength = 8;
            txtGuestCode.CharacterCasing = CharacterCasing.Upper;
            blkGuestCode = Block("Okulun verdiği ziyaret kodu", txtGuestCode);
            
            blkUser = Block("Kullanıcı adı", txtUser);
            blkPass = Block("Şifre", txtPass);

            flow.Controls.Add(blkTier);
            flow.Controls.Add(blkInstId);
            flow.Controls.Add(blkName);
            flow.Controls.Add(blkPlate);
            flow.Controls.Add(blkPurpose);
            flow.Controls.Add(btnGetCode);
            flow.Controls.Add(lblGuestCode);
            flow.Controls.Add(blkGuestCode);
            flow.Controls.Add(blkUser);
            flow.Controls.Add(blkPass);

            chkShow.Text = "Şifreyi göster";
            chkShow.ForeColor = TextDim;
            chkShow.AutoSize = true;
            chkShow.Margin = new Padding(0, 0, 0, 4);
            chkShow.CheckedChanged += (s, e) => txtPass.UseSystemPasswordChar = !chkShow.Checked;
            flow.Controls.Add(chkShow);
            btnForgot.Text = "Şifremi unuttum";
            btnForgot.FlatStyle = FlatStyle.Flat;
            btnForgot.FlatAppearance.BorderSize = 0;
            btnForgot.ForeColor = Color.FromArgb(56, 189, 248);
            btnForgot.BackColor = Color.Transparent;
            btnForgot.Font = new Font("Segoe UI", 9.2f, FontStyle.Underline);
            btnForgot.Cursor = Cursors.Hand;
            btnForgot.Size = new Size(130, 26);
            btnForgot.Click += (s, e) =>
            {
                using var dlg = new ForgotPasswordDialog(directory);
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.VerifiedMember != null)
                {
                    IsAdminLogin = false;
                    LoggedInMember = dlg.VerifiedMember;
                    DialogResult = DialogResult.OK;
                }
            };
            flow.Controls.Add(btnForgot);

            lblMsg.ForeColor = Color.FromArgb(248, 113, 113);
            lblMsg.Size = new Size(ContentW, 36);
            lblMsg.TextAlign = ContentAlignment.MiddleLeft;
            lblMsg.Font = new Font("Segoe UI", 9f);
            lblMsg.Margin = new Padding(0, 0, 0, 4);
            flow.Controls.Add(lblMsg);

            btnMain.Size = new Size(ContentW, 44);
            btnMain.FlatStyle = FlatStyle.Flat;
            btnMain.FlatAppearance.BorderSize = 0;
            btnMain.BackColor = Accent;
            btnMain.ForeColor = Color.White;
            btnMain.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnMain.Cursor = Cursors.Hand;
            btnMain.Margin = new Padding(0, 0, 0, 6);
            btnMain.Click += (s, e) => Submit();
            flow.Controls.Add(btnMain);

            lblHint.ForeColor = TextDim;
            lblHint.AutoSize = true;
            lblHint.MaximumSize = new Size(ContentW, 0);
            lblHint.Font = new Font("Segoe UI", 8.8f);
            flow.Controls.Add(lblHint);
            flowPanel = flow;
            right.Resize += (s, e) => CenterFlow();
            right.Controls.Add(flow);
            Controls.Add(right);
            AcceptButton = btnMain;   // Enter tuşu ile giriş
        }

        private string GetSelectedRoleKey()
        {
            return cmbTier.SelectedIndex switch
            {
                1 => "Akademisyen",
                2 => "Engelli",
                3 => "Memur",
                4 => "Öğrenci",
                _ => ""
            };
        }

        private void ApplyMode()
        {
            for (int i = 0; i < 4; i++)
            {
                bool active = i == (int)mode;
                tabs[i].BackColor = active ? Accent : Field;
                tabs[i].ForeColor = active ? Color.White : TextDim;
            }

            bool reg = mode == Mode.Register;
            bool isAdmin = mode == Mode.Admin;
            bool guest = mode == Mode.Guest;
            blkName.Visible = blkPlate.Visible = reg || guest;
            blkTier.Visible = blkInstId.Visible = !isAdmin && !guest;
            blkPurpose.Visible = btnGetCode.Visible = lblGuestCode.Visible = blkGuestCode.Visible = guest;
            blkUser.Visible = blkPass.Visible = chkShow.Visible = !guest;
            btnForgot.Visible = mode == Mode.Member;
            AcceptButton = guest ? btnGetCode : btnMain;   // Misafirde Enter: önce kod al

            switch (mode)
            {
                case Mode.Member:
                    lblTitle.Text = "Üniversite girişi";
                    lblSub.Text = "Ünvanını, kurum numaranı ve hesap bilgilerini gir";
                    btnMain.Text = "GİRİŞ YAP";
                    lblHint.Text = "";
                    break;
                case Mode.Admin:
                    lblTitle.Text = "Yönetici girişi";
                    lblSub.Text = "Operatör ve sistem yönetim paneline eriş";
                    btnMain.Text = "YÖNETİCİ OLARAK GİR";
                    lblHint.Text = "";
                    break;
                case Mode.Guest:
                    lblTitle.Text = "Misafir girişi";
                    lblSub.Text = "Kampüs dışından gelen ziyaretçiler için günlük ücretsiz kart";
                    btnMain.Text = "ZİYARETİ BAŞLAT";
                    lblHint.Text = "Kart sadece bugün (23:59'a kadar) geçerlidir. Yalnızca 3. kata park edilebilir; ücret alınmaz.";
                                        break;
                default:
                    lblTitle.Text = "Yeni kayıt";
                    lblSub.Text = "Ünvan ve kurum numaran ile kayıt oluştur";
                    btnMain.Text = "KAYIT OLUŞTUR";
                    lblHint.Text = "Virgül (,) karakteri kullanılamaz.";
                    break;
            }
            txtPass.Clear();
            lblMsg.Text = "";
            CenterFlow();
        }

        // ===== MİSAFİR (ZİYARETÇİ) GİRİŞİ =====

        private static string CollapseSpaces(string s)
        {
            return string.Join(" ", s.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static bool IsValidGuestName(string name)
        {
            string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length< 2) return false;
            foreach (string part in parts)
            {
                if (part.Length< 2) return false;
                foreach (char ch in part)
                    if (!char.IsLetter(ch) && ch != '\'' && ch != '-' && ch != '.') return false;
            }
            return true;
        }

        private static bool IsValidPlate(string plate)
        {
                if (plate.Length < 5 || plate.Length > 12) return false;
    bool hasLetter = false, hasDigit = false;
                foreach (char ch in plate)
                    {
                        if (char.IsLetter(ch)) hasLetter = true;
                        else if (char.IsDigit(ch)) hasDigit = true;
                        else if (ch != ' ') return false;
                    }
                return hasLetter && hasDigit;
            }

        private bool ReadGuestInputs(out string name, out string plate, out string purpose)
        {
    name = CollapseSpaces(txtName.Text.Trim());
    plate = CollapseSpaces(txtPlate.Text.Trim().ToUpperInvariant());
    purpose = cmbPurpose.SelectedIndex > 0 ? cmbPurpose.SelectedItem?.ToString() ?? "" : "";
    lblMsg.Text = "";
    
                if (!IsValidGuestName(name)) { lblMsg.Text = "Lütfen ad ve soyadını eksiksiz yaz (en az iki kelime)."; return false; }
                if (!IsValidPlate(plate)) { lblMsg.Text = "Geçerli bir plaka gir. Örn: 34 ABC 123"; return false; }
                if (purpose.Length == 0) { lblMsg.Text = "Lütfen ziyaret amacını seç."; return false; }
                if (directory.FindByPlate(plate) != null)
                    {
        lblMsg.Text = "Bu plaka kayıtlı bir üyeye ait. Lütfen 'ÜYE GİRİŞİ' sekmesini kullan.";
                        return false;
                    }
             return true;
            }

        // Bilgiler doğruysa okul kodunu üretir (aynı gün aynı kişiye aynı kod; başka isimle ikinci kart verilmez)
        private void IssueGuestCode()
        {
                if (!ReadGuestInputs(out string name, out string plate, out string purpose)) return;
    
    GuestPass ? existing = guestPasses.Find(plate);
    GuestPass pass;
                if (existing != null && existing.IsValidNow)
                    {
                        if (!string.Equals(existing.FullName, name, StringComparison.OrdinalIgnoreCase))
                            {
            lblMsg.Text = "Bu plaka için bugün başka bir isimle ziyaretçi kartı düzenlenmiş.";
                                return;
                            }
        pass = existing;
                    }
             else
                    {
        pass = GuestPass.Issue(name, plate, purpose);
        guestPasses.Put(pass);
        CsvManager.SaveGuestPasses(guestPasses);
                    }
    
    lblGuestCode.Text = $"ZİYARET KODUN:  {pass.Code}\nGeçerlilik: bugün {pass.ValidUntil:HH:mm}'a kadar";
    txtGuestCode.Clear();
    txtGuestCode.Focus();
    AcceptButton = btnMain;   // Kod alındıktan sonra Enter = giriş
            }

        private void SubmitGuest()
        {
                if (!ReadGuestInputs(out string name, out string plate, out _)) return;
    
    GuestPass ? pass = guestPasses.Find(plate);
                if (pass == null || !string.Equals(pass.FullName, name, StringComparison.OrdinalIgnoreCase))
                    {
        lblMsg.Text = "Bu bilgilerle düzenlenmiş bir ziyaret kodu yok. Önce 'ZİYARET KODU AL' butonuna bas.";
                        return;
                    }
             if (!pass.IsValidNow)
                    {
        lblMsg.Text = "Kartın süresi dolmuş (kartlar sadece düzenlendiği gün geçerlidir). Yeni kod al.";
                        return;
                   }
    
    string code = txtGuestCode.Text.Trim().ToUpperInvariant();
                if (code.Length == 0) { lblMsg.Text = "Okulun verdiği ziyaret kodunu gir."; return; }
                if (code != pass.Code) { lblMsg.Text = "Ziyaret kodu hatalı."; return; }
    
    IsAdminLogin = false;
    LoggedInGuest = pass;
    LoggedInMember = pass.ToSessionMember();
    DialogResult = DialogResult.OK;
            }

private bool IsInstitutionalIdTaken(string instId)
        {
            Member[] all = directory.GetAllMembers();
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].InstitutionalId, instId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void Submit()
        {
            string user = txtUser.Text.Trim();
            string pass = txtPass.Text;
            lblMsg.Text = "";

            if (mode == Mode.Admin)
            {
                if (user.ToLowerInvariant() == AdminUser && pass == AdminPass)
                {
                    IsAdminLogin = true;
                    LoggedInMember = null;
                    DialogResult = DialogResult.OK;
                }
                else lblMsg.Text = "Yönetici bilgileri hatalı.";
                return;
            }
            if (mode == Mode.Guest)
                            {
                SubmitGuest();
                                return;
                           }

            string selectedRole = GetSelectedRoleKey();
            if (selectedRole.Length == 0)
            {
                lblMsg.Text = "Lütfen ünvanınızı seçin.";
                return;
            }
            string instId = txtInstId.Text.Trim().ToUpperInvariant();

            if (!Member.IsValidInstitutionalId(selectedRole, instId))
            {
                lblMsg.Text = "Geçersiz kurum/okul numarası veya ünvan bilgisi.";
                return;
            }

            if (mode == Mode.Register)
            {
                string name = txtName.Text.Trim();
                string plate = txtPlate.Text.Trim().ToUpperInvariant();

                if (name.Length == 0 || plate.Length == 0) { lblMsg.Text = "Ad soyad ve plaka boş bırakılamaz."; return; }
                if (user.Length < 3) { lblMsg.Text = "Kullanıcı adı en az 3 karakter olmalı."; return; }
                if (pass.Length < 4) { lblMsg.Text = "Şifre en az 4 karakter olmalı."; return; }
                if ((user + pass + name + plate + instId).Contains(',')) { lblMsg.Text = "Virgül (,) karakteri kullanılamaz."; return; }
                if (directory.FindByUsername(user) != null) { lblMsg.Text = "Bu kullanıcı adı zaten alınmış."; return; }
                if (directory.FindByPlate(plate) != null) { lblMsg.Text = "Bu plaka başka bir üyeye kayıtlı."; return; }
                if (IsInstitutionalIdTaken(instId)) { lblMsg.Text = "Bu kurum/okul numarası zaten kayıtlı."; return; }

                directory.RegisterMember(new Member(user, pass, name, plate, selectedRole, instId));
                CsvManager.SaveMembers(directory);
            }

            Member? m = directory.Authenticate(user, pass);
            if (m == null)
            {
                lblMsg.Text = "Kullanıcı adı veya şifre hatalı.";
                return;
            }

            if (!string.Equals(m.Tier, selectedRole, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(m.InstitutionalId) && !string.Equals(m.InstitutionalId, instId, StringComparison.OrdinalIgnoreCase)))
            {
                lblMsg.Text = "Ünvan veya kurum/okul numarası hesapla uyuşmuyor.";
                return;
            }

            IsAdminLogin = false;
            LoggedInGuest = null;
            LoggedInMember = m;
            DialogResult = DialogResult.OK;
        }
    }
}