namespace ParkMatrix.UI
{
    // Girişten sonra açılan "Kapalı mı, açık otopark mı?" seçim penceresi.
    // Sabit tasarım boyutu (860x540) ekran ölçeğine (DPI) göre büyütülür; içerik Dock/TableLayout ile yerleşir.
    internal class LotChoiceDialog : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 22, 30);
        private static readonly Color Card = Color.FromArgb(26, 32, 44);
        private static readonly Color Accent = Color.FromArgb(14, 165, 233);
        private static readonly Color Green = Color.FromArgb(16, 185, 129);
        private static readonly Color TextMain = Color.FromArgb(226, 232, 240);
        private static readonly Color TextDim = Color.FromArgb(148, 163, 184);

        private readonly float k;

        public bool ChoseOpen { get; private set; }

        public LotChoiceDialog(string fullName, int freeClosed, int freeOpen,
                               string closedPrice, string openPrice, string closedNote, string openNote)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                k = Math.Max(1f, g.DpiX / 96f);

            AutoScaleMode = AutoScaleMode.None;
            Text = "Otopark Seçimi";
            Font = new Font("Segoe UI", 10f);
            BackColor = Bg;
            ForeColor = TextMain;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;

            // Tasarım boyutu * ölçek, ekranın çalışma alanını aşamaz
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min((int)(860 * k), wa.Width - 40);
            int h = Math.Min((int)(540 * k), wa.Height - 40);
            ClientSize = new Size(w, h);

            int pad = (int)(28 * k);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(pad),
                ColumnCount = 2,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var title = new Label
            {
                Text = "Aracını nereye park etmek istersin?",
                AutoSize = true,
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = TextMain,
                Margin = new Padding(0, 0, 0, (int)(4 * k))
            };
            root.Controls.Add(title, 0, 0);
            root.SetColumnSpan(title, 2);

            Control c1 = MakeCard("KAPALI OTOPARK", "3 katlı, çatılı, güvenlikli", freeClosed,
                                  closedPrice, closedNote, "KAPALI OTOPARKA GİR", false);
            c1.Margin = new Padding(0, (int)(12 * k), (int)(10 * k), (int)(12 * k));
            Control c2 = MakeCard("AÇIK OTOPARK", "Tek katlı, 50 araç kapasiteli", freeOpen,
                                  openPrice, openNote, "AÇIK OTOPARKA GİR", true);
            c2.Margin = new Padding((int)(10 * k), (int)(12 * k), 0, (int)(12 * k));
            root.Controls.Add(c1, 0, 1);
            root.Controls.Add(c2, 1, 1);

            var hint = new Label
            {
                Text = $"{fullName} · Seçimini daha sonra haritanın üstündeki KAPALI / AÇIK düğmeleriyle değiştirebilirsin.",
                AutoSize = true,
                ForeColor = TextDim,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0)
            };
            root.Controls.Add(hint, 0, 2);
            root.SetColumnSpan(hint, 2);

            Controls.Add(root);
        }

        private Control MakeCard(string name, string subtitle, int free, string price, string note,
                                 string buttonText, bool isOpen)
        {
            int p = (int)(22 * k);

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Card,
                Padding = new Padding(p),
                ColumnCount = 1,
                RowCount = 6
            };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // ad
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // alt başlık
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // boş yer sayısı (esner)
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // ücret
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // tavan
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // düğme

            card.Controls.Add(MakeLabel(name, 14f, FontStyle.Bold, Accent), 0, 0);
            card.Controls.Add(MakeLabel(subtitle, 9.5f, FontStyle.Regular, TextDim), 0, 1);

            var lblFree = MakeLabel(free > 0 ? $"{free} boş yer" : "DOLU", 26f, FontStyle.Bold,
                                    free > 0 ? Color.FromArgb(52, 211, 153) : Color.FromArgb(248, 113, 113));
            lblFree.Dock = DockStyle.Fill;
            lblFree.TextAlign = ContentAlignment.MiddleLeft;
            lblFree.AutoSize = false;
            card.Controls.Add(lblFree, 0, 2);

            card.Controls.Add(MakeLabel("Ücretin: " + price, 12f, FontStyle.Bold, TextMain), 0, 3);
            card.Controls.Add(MakeLabel(note, 9.5f, FontStyle.Regular, TextDim), 0, 4);

            var btn = new Button
            {
                Text = buttonText,
                Dock = DockStyle.Top,
                Height = (int)(50 * k),
                Margin = new Padding(0, (int)(16 * k), 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = isOpen ? Green : Accent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = free > 0
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                ChoseOpen = isOpen;
                DialogResult = DialogResult.OK;
            };
            card.Controls.Add(btn, 0, 5);
            return card;
        }

        private static Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                Margin = new Padding(0, 0, 0, 3)
            };
        }
    }
}