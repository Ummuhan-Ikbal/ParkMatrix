using System.Security.Cryptography;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.UI
{
    // Şifremi Unuttum: Kurum/Okul numarası -> 6 haneli kod -> doğrulama -> hesaba giriş.
    // LoginForm ile aynı renk paleti ve DPI tabanlı ölçekleme kullanır.
    internal class ForgotPasswordDialog : Form
    {
        // ---- Yerleşim sabitleri (px, 96 DPI) ----
        private const int FormW = 520;
        private const int FormH = 540;
        private const int Margin = 40;
        private const int ContentW = FormW - Margin * 2;   // 440

        private const int CodeLifetimeSec = 120;   // Kod geçerlilik süresi
        private const int ResendCooldownSec = 30;  // Tekrar gönderme bekleme süresi
        private const int MaxAttempts = 3;         // Yanlış kod hakkı

        // ---- Renkler (LoginForm ile aynı) ----
        private static readonly Color Bg = Color.FromArgb(18, 22, 30);
        private static readonly Color Card = Color.FromArgb(24, 30, 42);
        private static readonly Color Field = Color.FromArgb(34, 42, 58);
        private static readonly Color Accent = Color.FromArgb(14, 165, 233);
        private static readonly Color Success = Color.FromArgb(16, 185, 129);
        private static readonly Color Danger = Color.FromArgb(248, 113, 113);
        private static readonly Color TextMain = Color.FromArgb(226, 232, 240);
        private static readonly Color TextDim = Color.FromArgb(148, 163, 184);

        private readonly MemberDirectory directory;
        private readonly System.Windows.Forms.Timer clock = new() { Interval = 1000 };

        private readonly float dpiScale = 1f;
        private Member? matchedMember;
        private string activeCode = string.Empty;
        private DateTime codeExpiresAt = DateTime.MinValue;
        private DateTime resendAvailableAt = DateTime.MinValue;
        private int failedAttempts;

        private readonly TextBox txtInstId = new();
        private readonly TextBox txtCode = new();
        private readonly Label lblHint = new();
        private readonly Label lblDelivery = new();
        private readonly Label lblStatus = new();
        private readonly Button btnSend = new();
        private readonly Button btnVerify = new();
        private readonly Button btnCancel = new();

        public Member? VerifiedMember { get; private set; }

        public ForgotPasswordDialog(MemberDirectory memberDirectory)
        {
            directory = memberDirectory;

            // Otomatik ölçekleme kapalı: yazılar DPI ile büyüdüğü için piksel yerleşimini
            // kendimiz aynı oranda büyütüyoruz (ScaleLayout). Böylece her ekran ölçeğinde uyumlu kalır.
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 10f);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                dpiScale = g.DpiX / 96f;

            Text = "Şifremi Unuttum — Hesap Doğrulama";
            ClientSize = new Size((int)(FormW * dpiScale), (int)(FormH * dpiScale));
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Card;
            ForeColor = TextMain;

            BuildUI();

            clock.Tick += OnClockTick;
            clock.Start();
            Shown += (_, _) => txtInstId.Focus();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) clock.Dispose();
            base.Dispose(disposing);
        }

        // ================= ARAYÜZ =================

        private void BuildUI()
        {
            SuspendLayout();

            // Üst renkli şerit
            Controls.Add(new Panel { Bounds = new Rectangle(0, 0, FormW, 4), BackColor = Accent });

            Controls.Add(MakeLabel("Şifremi Unuttum", Margin, 24, ContentW, 38, 17f, FontStyle.Bold, TextMain));
            Controls.Add(MakeLabel("Kayıtlı kurum / okul numaranla doğrulama kodu al.", Margin, 62, ContentW, 22, 9.5f, FontStyle.Regular, TextDim));

            // --- 1. adım: numara ---
            Controls.Add(MakeLabel("KURUM / OKUL NUMARASI", Margin, 102, ContentW, 20, 8.5f, FontStyle.Bold, TextDim));
            Controls.Add(WrapInput(txtInstId, 124, 8, false, "Örn: MO123456"));
            txtInstId.TextChanged += (_, _) => UpdateHint();

            lblHint.SetBounds(Margin, 172, ContentW, 20);
            lblHint.Font = new Font("Segoe UI", 8.5f);
            lblHint.ForeColor = TextDim;
            lblHint.Text = "8 hane: MA / ME / MM / MO + 6 rakam";
            Controls.Add(lblHint);

            StyleButton(btnSend, "KOD GÖNDER", Accent, Margin, 200, ContentW, 44);
            btnSend.Click += OnSendCode;
            Controls.Add(btnSend);

            // --- Kodun gösterildiği kutu (SMS simülasyonu) ---
            lblDelivery.SetBounds(Margin, 258, ContentW, 56);
            lblDelivery.BackColor = Color.FromArgb(24, 38, 52);
            lblDelivery.ForeColor = Color.FromArgb(125, 211, 252);
            lblDelivery.Font = new Font("Consolas", 11f, FontStyle.Bold);
            lblDelivery.TextAlign = ContentAlignment.MiddleCenter;
            lblDelivery.AutoEllipsis = true;
            lblDelivery.Text = "Numaranı girip KOD GÖNDER'e bas.";
            Controls.Add(lblDelivery);

            // --- 2. adım: kod ---
            Controls.Add(MakeLabel("6 HANELİ DOĞRULAMA KODU", Margin, 330, ContentW, 20, 8.5f, FontStyle.Bold, TextDim));
            Controls.Add(WrapInput(txtCode, 352, 6, false, "••••••"));
            txtCode.TextAlign = HorizontalAlignment.Center;
            txtCode.KeyPress += (_, e) =>
            {
                // Sadece rakam
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };

            lblStatus.SetBounds(Margin, 404, ContentW, 38);
            lblStatus.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(lblStatus);

            StyleButton(btnVerify, "KODU DOĞRULA VE HESABA GİR", Success, Margin, 450, ContentW, 48);
            btnVerify.Enabled = false;
            btnVerify.Click += OnVerifyCode;
            Controls.Add(btnVerify);

            // Vazgeç
            btnCancel.SetBounds(Margin, 504, ContentW, 26);
            btnCancel.Text = "Vazgeç ve girişe dön";
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.BackColor = Color.Transparent;
            btnCancel.ForeColor = TextDim;
            btnCancel.Font = new Font("Segoe UI", 9f, FontStyle.Underline);
            btnCancel.Cursor = Cursors.Hand;
            btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(btnCancel);

            AcceptButton = btnSend;      // Numara kutusundayken Enter = kod gönder
            CancelButton = btnCancel;    // Esc = vazgeç

            txtCode.Enter += (_, _) => { if (btnVerify.Enabled) AcceptButton = btnVerify; };
            txtInstId.Enter += (_, _) => AcceptButton = btnSend;

            ScaleLayout();
            ResumeLayout(false);
        }

        // Tasarım (96 DPI) piksel yerleşimini ekran ölçeğine göre büyütür
        private void ScaleLayout()
        {
            if (dpiScale <= 1.001f) return;

            foreach (Control c in Controls)
            {
                c.Bounds = new Rectangle(
                    (int)(c.Left * dpiScale), (int)(c.Top * dpiScale),
                    (int)(c.Width * dpiScale), (int)(c.Height * dpiScale));

                // Giriş kutusu paneli: içindeki TextBox'ı yeniden ortala
                if (c is Panel host && host.Controls.Count == 1 && host.Controls[0] is TextBox box)
                {
                    box.Width = host.Width - (int)(24 * dpiScale);
                    box.Location = new Point((int)(12 * dpiScale), (host.Height - box.PreferredHeight) / 2);
                }
            }
        }

        private static Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color) =>
            new()
            {
                Text = text,
                Bounds = new Rectangle(x, y, w, h),
                ForeColor = color,
                Font = new Font("Segoe UI", size, style),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

        // TextBox'ı sabit yükseklikli, ortalanmış bir "alan" paneline koyar
        private static Panel WrapInput(TextBox box, int y, int maxLength, bool password, string placeholder)
        {
            var host = new Panel
            {
                Bounds = new Rectangle(Margin, y, ContentW, 44),
                BackColor = Field
            };

            box.BorderStyle = BorderStyle.None;
            box.BackColor = Field;
            box.ForeColor = TextMain;
            box.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            box.MaxLength = maxLength;
            box.PlaceholderText = placeholder;
            box.UseSystemPasswordChar = password;
            box.CharacterCasing = CharacterCasing.Upper;
            box.Width = ContentW - 24;
            box.Location = new Point(12, (host.Height - box.PreferredHeight) / 2);

            host.Controls.Add(box);
            host.Click += (_, _) => box.Focus();
            return host;
        }

        private static void StyleButton(Button b, string text, Color back, int x, int y, int w, int h)
        {
            b.Bounds = new Rectangle(x, y, w, h);
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        // ================= MANTIK =================

        private static bool LooksLikeInstId(string id)
        {
            if (id.Length != 8) return false;
            string prefix = id.Substring(0, 2);
            if (prefix != "MA" && prefix != "ME" && prefix != "MM" && prefix != "MO") return false;
            for (int i = 2; i < 8; i++)
                if (!char.IsDigit(id[i])) return false;
            return true;
        }

        private void UpdateHint()
        {
            string id = txtInstId.Text.Trim().ToUpperInvariant();
            if (id.Length == 0)
            {
                lblHint.ForeColor = TextDim;
                lblHint.Text = "8 hane: MA / ME / MM / MO + 6 rakam";
            }
            else if (LooksLikeInstId(id))
            {
                lblHint.ForeColor = Success;
                lblHint.Text = "Format geçerli.";
            }
            else
            {
                lblHint.ForeColor = TextDim;
                lblHint.Text = $"{id.Length}/8 — MA / ME / MM / MO + 6 rakam";
            }
        }

        private void SetStatus(string text, bool ok)
        {
            lblStatus.ForeColor = ok ? Color.FromArgb(52, 211, 153) : Danger;
            lblStatus.Text = text;
        }

        private void OnSendCode(object? sender, EventArgs e)
        {
            string id = txtInstId.Text.Trim().ToUpperInvariant();

            if (!LooksLikeInstId(id))
            {
                SetStatus("Geçersiz format. Örnek: MO123456", false);
                return;
            }

            matchedMember = directory.GetAllMembers()
                .FirstOrDefault(m => string.Equals(m.InstitutionalId, id, StringComparison.OrdinalIgnoreCase));

            if (matchedMember == null)
            {
                btnVerify.Enabled = false;
                lblDelivery.Text = "Kayıt bulunamadı.";
                SetStatus("Bu numara sistemde kayıtlı değil.", false);
                return;
            }

            activeCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            codeExpiresAt = DateTime.Now.AddSeconds(CodeLifetimeSec);
            resendAvailableAt = DateTime.Now.AddSeconds(ResendCooldownSec);
            failedAttempts = 0;

            txtCode.Clear();
            btnVerify.Enabled = true;
            btnSend.Enabled = false;
            AcceptButton = btnVerify;

            lblDelivery.Text = $"{matchedMember.FullName}\nDoğrulama kodun: {activeCode}";
            SetStatus($"Kod gönderildi. {CodeLifetimeSec} sn geçerli.", true);
            txtCode.Focus();
            OnClockTick(null, EventArgs.Empty);
        }

        private void OnClockTick(object? sender, EventArgs e)
        {
            // Tekrar gönder geri sayımı
            if (!btnSend.Enabled && activeCode.Length > 0)
            {
                int wait = (int)Math.Ceiling((resendAvailableAt - DateTime.Now).TotalSeconds);
                if (wait > 0)
                {
                    btnSend.Text = $"TEKRAR GÖNDER ({wait})";
                }
                else
                {
                    btnSend.Text = "TEKRAR GÖNDER";
                    btnSend.Enabled = true;
                }
            }

            // Kod süresi doldu mu?
            if (activeCode.Length > 0 && DateTime.Now >= codeExpiresAt)
            {
                activeCode = string.Empty;
                btnVerify.Enabled = false;
                btnSend.Enabled = true;
                btnSend.Text = "YENİ KOD GÖNDER";
                lblDelivery.Text = "Kodun süresi doldu.";
                SetStatus("Süre doldu. Yeni kod iste.", false);
            }
            else if (activeCode.Length > 0 && btnVerify.Enabled)
            {
                int left = (int)Math.Ceiling((codeExpiresAt - DateTime.Now).TotalSeconds);
                if (lblStatus.ForeColor != Danger)
                    lblStatus.Text = $"Kod gönderildi. Kalan süre: {left} sn";
            }
        }

        private void OnVerifyCode(object? sender, EventArgs e)
        {
            if (matchedMember == null || activeCode.Length == 0)
            {
                SetStatus("Önce kod gönder.", false);
                return;
            }

            if (txtCode.Text.Trim() != activeCode)
            {
                failedAttempts++;
                int left = MaxAttempts - failedAttempts;
                if (left <= 0)
                {
                    activeCode = string.Empty;
                    btnVerify.Enabled = false;
                    btnSend.Enabled = true;
                    btnSend.Text = "YENİ KOD GÖNDER";
                    lblDelivery.Text = "Çok fazla hatalı deneme.";
                    SetStatus("3 hatalı deneme. Yeni kod iste.", false);
                }
                else
                {
                    SetStatus($"Kod hatalı. Kalan hak: {left}", false);
                    txtCode.SelectAll();
                    txtCode.Focus();
                }
                return;
            }

            VerifiedMember = matchedMember;
            DialogResult = DialogResult.OK;
        }
    }
}