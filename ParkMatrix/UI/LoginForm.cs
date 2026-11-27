using ParkMatrix.Core.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.UI
{
    internal class LoginForm : Form
    {
        private enum Mode { Member = 0, Admin = 1, Register = 2 }

        // Yönetici bilgileri (istediğiniz gibi değiştirin)
        private const string AdminUser = "admin";
        private const string AdminPass = "admin123";
        private const int ContentW = 380;

        static readonly Color Bg = Color.FromArgb(18, 22, 30);
        static readonly Color Field = Color.FromArgb(34, 42, 58);
        static readonly Color Accent = Color.FromArgb(14, 165, 233);
        static readonly Color TextMain = Color.FromArgb(226, 232, 240);
        static readonly Color TextDim = Color.FromArgb(148, 163, 184);

        public bool IsAdminLogin { get; private set; }
        public Member? LoggedInMember { get; private set; }

        private readonly MemberDirectory directory;
        private Mode mode = Mode.Member;

        private readonly TextBox txtUser = new(), txtPass = new(), txtName = new(), txtPlate = new();
        private readonly ComboBox cmbTier = new();
        private readonly CheckBox chkShow = new();
        private readonly Button btnMain = new();
        private readonly Button[] tabs = new Button[3];
        private readonly Label lblTitle = new(), lblSub = new(), lblMsg = new(), lblHint = new();
        private Control blkName = null!, blkPlate = null!, blkTier = null!;

        public LoginForm(MemberDirectory memberDirectory)
        {
            directory = memberDirectory;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;

            Text = "ParkMatrix - Giriş";
            ClientSize = new Size(900, 700);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Bg;
            Font = new Font("Segoe UI", 10f);

            BuildRightSide();   // Fill olan panel önce eklenmeli
            BuildLeftPanel();
            ApplyMode();

            ResumeLayout(false);
        }

        private void BuildLeftPanel()
        {
            var left = new Panel
            {
                Dock = DockStyle.Left,
                Width = 300,
                BackColor = Color.FromArgb(0, 98, 155),
                Padding = new Padding(32, 48, 24, 24)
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
                Margin = new Padding(0, 0, 0, 8)
            });
            stack.Controls.Add(new Label
            {
                Text = "Akıllı otopark yönetimi",
                AutoSize = true,
                ForeColor = Color.FromArgb(200, 225, 245),
                Font = new Font("Segoe UI", 11f),
                Margin = new Padding(0, 0, 0, 32)
            });
            foreach (var line in new[] { "A* en yakın boş yer", "AVL üye dizini", "Trie plaka önerisi", "Undo / Redo", "Bekleme kuyruğu" })
            {
                stack.Controls.Add(new Label
                {
                    Text = "•  " + line,
                    AutoSize = true,
                    ForeColor = Color.FromArgb(225, 238, 250),
                    Font = new Font("Segoe UI", 10f),
                    Margin = new Padding(0, 0, 0, 10)
                });
            }

            left.Controls.Add(stack);
            Controls.Add(left);
        }

        // Etiket + giriş kutusu: sabit genişlikte, üstte etiket, altta kutu
        private Control Block(string caption, Control input)
        {
            var p = new Panel { Size = new Size(ContentW, 64), Margin = new Padding(0, 0, 0, 6) };

            input.BackColor = Field;
            input.ForeColor = TextMain;
            input.Font = new Font("Segoe UI", 11f);
            input.Dock = DockStyle.Top;
            if (input is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            if (input is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
            p.Controls.Add(input);   // önce kutu

            p.Controls.Add(new Label  // sonra etiket (üstte görünür)
            {
                Text = caption,
                ForeColor = TextDim,
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 9f)
            });
            return p;
        }

        private void BuildRightSide()
        {
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(44, 28, 20, 16) };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            // Sekmeler
            var tabBar = new TableLayoutPanel
            {
                Size = new Size(ContentW, 40),
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 18)
            };
            for (int i = 0; i < 3; i++) tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            string[] names = { "ÜYE GİRİŞİ", "YÖNETİCİ", "ÜYE OL" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Text = names[i],
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, 4, 0),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => { mode = (Mode)idx; ApplyMode(); };
                tabs[i] = b;
                tabBar.Controls.Add(b, i, 0);
            }
            flow.Controls.Add(tabBar);

            lblTitle.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            lblTitle.ForeColor = TextMain;
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, 2);
            flow.Controls.Add(lblTitle);

            lblSub.ForeColor = TextDim;
            lblSub.AutoSize = true;
            lblSub.Margin = new Padding(2, 0, 0, 16);
            flow.Controls.Add(lblSub);

            cmbTier.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTier.Items.AddRange(new object[] { "Standart (%25 indirim)", "VIP (%40 indirim)" });
            cmbTier.SelectedIndex = 0;

            txtPass.UseSystemPasswordChar = true;

            blkName = Block("Ad soyad", txtName);
            blkPlate = Block("Plaka", txtPlate);
            blkTier = Block("Üyelik tipi", cmbTier);

            flow.Controls.Add(blkName);
            flow.Controls.Add(blkPlate);
            flow.Controls.Add(Block("Kullanıcı adı", txtUser));
            flow.Controls.Add(Block("Şifre", txtPass));
            flow.Controls.Add(blkTier);

            chkShow.Text = "Şifreyi göster";
            chkShow.ForeColor = TextDim;
            chkShow.AutoSize = true;
            chkShow.Margin = new Padding(0, 0, 0, 4);
            chkShow.CheckedChanged += (s, e) => txtPass.UseSystemPasswordChar = !chkShow.Checked;
            flow.Controls.Add(chkShow);

            lblMsg.ForeColor = Color.FromArgb(248, 113, 113);
            lblMsg.Size = new Size(ContentW, 26);
            lblMsg.TextAlign = ContentAlignment.MiddleLeft;
            lblMsg.Margin = new Padding(0, 0, 0, 4);
            flow.Controls.Add(lblMsg);

            btnMain.Size = new Size(ContentW, 46);
            btnMain.FlatStyle = FlatStyle.Flat;
            btnMain.FlatAppearance.BorderSize = 0;
            btnMain.BackColor = Accent;
            btnMain.ForeColor = Color.White;
            btnMain.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnMain.Cursor = Cursors.Hand;
            btnMain.Margin = new Padding(0, 0, 0, 10);
            btnMain.Click += (s, e) => Submit();
            flow.Controls.Add(btnMain);

            lblHint.ForeColor = TextDim;
            lblHint.AutoSize = true;
            lblHint.Font = new Font("Segoe UI", 9f);
            flow.Controls.Add(lblHint);

            right.Controls.Add(flow);
            Controls.Add(right);
            AcceptButton = btnMain;   // Enter tuşu ile giriş
        }

        private void ApplyMode()
        {
            for (int i = 0; i < 3; i++)
            {
                bool active = i == (int)mode;
                tabs[i].BackColor = active ? Accent : Field;
                tabs[i].ForeColor = active ? Color.White : TextDim;
            }

            bool reg = mode == Mode.Register;
            blkName.Visible = blkPlate.Visible = blkTier.Visible = reg;

            switch (mode)
            {
                case Mode.Member:
                    lblTitle.Text = "Üye girişi";
                    lblSub.Text = "Hesabınla otoparka eriş";
                    btnMain.Text = "GİRİŞ YAP";
                    lblHint.Text = "Demo üye: ahmet / 1234";
                    break;
                case Mode.Admin:
                    lblTitle.Text = "Yönetici girişi";
                    lblSub.Text = "Operatör paneline eriş";
                    btnMain.Text = "YÖNETİCİ OLARAK GİR";
                    lblHint.Text = $"Yönetici: {AdminUser} / {AdminPass}";
                    break;
                default:
                    lblTitle.Text = "Üye ol";
                    lblSub.Text = "Bilgilerini girerek hesap oluştur";
                    btnMain.Text = "ÜYELİK OLUŞTUR";
                    lblHint.Text = "Virgül (,) karakteri kullanılamaz.";
                    break;
            }
            txtPass.Clear();
            lblMsg.Text = "";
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

            if (mode == Mode.Register)
            {
                string name = txtName.Text.Trim();
                string plate = txtPlate.Text.Trim().ToUpperInvariant();

                if (name.Length == 0 || plate.Length == 0) { lblMsg.Text = "Ad soyad ve plaka boş bırakılamaz."; return; }
                if (user.Length < 3) { lblMsg.Text = "Kullanıcı adı en az 3 karakter olmalı."; return; }
                if (pass.Length < 4) { lblMsg.Text = "Şifre en az 4 karakter olmalı."; return; }
                if ((user + pass + name + plate).Contains(',')) { lblMsg.Text = "Virgül (,) karakteri kullanılamaz."; return; }
                if (directory.FindByUsername(user) != null) { lblMsg.Text = "Bu kullanıcı adı zaten alınmış."; return; }
                if (directory.FindByPlate(plate) != null) { lblMsg.Text = "Bu plaka başka bir üyeye kayıtlı."; return; }

                string tier = cmbTier.SelectedIndex == 1 ? "VIP" : "Standart";
                directory.RegisterMember(new Member(user, pass, name, plate, tier));
                CsvManager.SaveMembers(directory);
            }

            Member? m = directory.Authenticate(user, pass);
            if (m == null)
            {
                lblMsg.Text = "Kullanıcı adı veya şifre hatalı.";
                return;
            }

            IsAdminLogin = false;
            LoggedInMember = m;
            DialogResult = DialogResult.OK;
        }
    }
}