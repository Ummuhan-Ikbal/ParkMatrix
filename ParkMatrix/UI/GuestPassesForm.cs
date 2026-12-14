using ParkMatrix.Core.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.UI
{
    // Yönetici paneli: bugün düzenlenen ziyaretçi kartları + hash tablosu istatistikleri.
    // Tamamen Dock tabanlı yerleşim kullanır (ekran ölçeğinden etkilenmez).
    public class GuestPassesForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 22, 30);
        private static readonly Color Panel1 = Color.FromArgb(26, 32, 44);

        private readonly GuestPassTable table;
        private readonly AvlTree vehicles;
        private readonly DataGridView grid = new();
        private readonly Label lblStats = new();
        private readonly float k = 1f;
        public GuestPassesForm(GuestPassTable guestPasses, AvlTree activeVehicles)
        {
            table = guestPasses;
            vehicles = activeVehicles;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                k = g.DpiX / 96f;
            Text = "ParkMatrix // Ziyaretçi (Misafir) Kartları";
            // Ekran ölçeğine göre büyüt, ekrana sığmıyorsa küçült
            Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040);
            int w = Math.Min((int)(1000 * k), wa.Width - 40);
            int h = Math.Min((int)(560 * k), wa.Height - 100);
            ClientSize = new Size(w, h);
            MinimumSize = new Size(Math.Min((int)(820 * k), w), Math.Min((int)(420 * k), h));
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Bg;
            Font = new Font("Segoe UI", 9.5f);

            BuildUI();
            Reload();
        }

        private void BuildUI()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = (int)(92 * k), BackColor = Panel1, Padding = new Padding((int)(16 * k), (int)(10 * k), (int)(16 * k), (int)(8 * k)) };
            var title = new Label
            {
                Text = "GÜNLÜK ZİYARETÇİ KARTLARI",
                Dock = DockStyle.Top,
                Height = (int)(42 * k),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold)
            };
            lblStats.Dock = DockStyle.Fill;
            lblStats.AutoEllipsis = true;
            lblStats.ForeColor = Color.FromArgb(250, 204, 21);
            lblStats.Font = new Font("Consolas", 9f, FontStyle.Bold);
            header.Controls.Add(lblStats);
            header.Controls.Add(title);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = (int)(60 * k), BackColor = Panel1, Padding = new Padding((int)(16 * k), (int)(10 * k), (int)(16 * k), (int)(10 * k)) };
            var btnClose = MakeButton("KAPAT", Color.FromArgb(51, 65, 85), DockStyle.Right);
            btnClose.Click += (s, e) => Close();
            var btnRevoke = MakeButton("SEÇİLİ KARTI İPTAL ET", Color.FromArgb(225, 29, 72), DockStyle.Left);
            btnRevoke.Click += (s, e) => RevokeSelected();
            var btnRefresh = MakeButton("YENİLE", Color.FromArgb(14, 165, 233), DockStyle.Left);
            btnRefresh.Click += (s, e) => Reload();
            footer.Controls.Add(btnClose);
            footer.Controls.Add(btnRefresh);
            footer.Controls.Add(btnRevoke);

            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.FromArgb(24, 29, 40);
            grid.BorderStyle = BorderStyle.None;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(56, 189, 248);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            grid.DefaultCellStyle.BackColor = Color.FromArgb(20, 25, 34);
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(14, 165, 233);
            grid.DefaultCellStyle.Font = new Font("Consolas", 9f);

            grid.Columns.Add("Code", "Kod");
            grid.Columns.Add("Name", "Ad Soyad");
            grid.Columns.Add("Plate", "Plaka");
            grid.Columns.Add("Purpose", "Ziyaret Amacı");
            grid.Columns.Add("Issued", "Düzenlenme");
            grid.Columns.Add("Until", "Geçerlilik");
            grid.Columns.Add("State", "Durum");
            grid.Columns[grid.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;   // Son sütun kalan alanı doldurur

            // Dock sırası: önce Fill, sonra kenarlar
            Controls.Add(grid);
            Controls.Add(footer);
            Controls.Add(header);
            grid.BringToFront();
        }

        private static Button MakeButton(string text, Color back, DockStyle dock)
        {
            var b = new Button
            {
                Text = text,
                Dock = dock,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 0, 10, 0),
                Margin = new Padding(0),
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void Reload()
        {
            grid.Rows.Clear();
            GuestPass[] all = table.ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                GuestPass g = all[i];
                Vehicle inside = vehicles.Search(g.PlateNumber);
                string state = inside != null ? $"İÇERİDE ({inside.SpotCode})"
                             : g.IsValidNow ? "Geçerli - girmedi"
                             : "Süresi doldu";
                grid.Rows.Add(g.Code, g.FullName, g.PlateNumber, g.Purpose,
                              g.IssuedAt.ToString("dd.MM HH:mm"), g.ValidUntil.ToString("dd.MM HH:mm"), state);
            }

            lblStats.Text = $"Hash Tablosu -> Kart: {table.Count} | Kova: {table.BucketCount} | " +
                            $"Yük faktörü: {table.LoadFactor:F2} | Çarpışma: {table.Collisions} | Arama: O(1) ortalama";
        }

        private void RevokeSelected()
        {
            if (grid.CurrentRow == null) return;
            string plate = grid.CurrentRow.Cells["Plate"].Value?.ToString() ?? string.Empty;
            if (plate.Length == 0) return;

            if (vehicles.Search(plate) != null)
            {
                MessageBox.Show("Bu ziyaretçinin aracı şu an otoparkta. Önce araç çıkışı yapılmalı.", "Kart iptal edilemedi",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"{plate} plakalı ziyaretçi kartı iptal edilsin mi?", "Onay",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            table.Remove(plate);
            CsvManager.SaveGuestPasses(table);
            Reload();
        }
    }
}