using System.Drawing;
using System.Windows.Forms;

namespace ParkMatrix.UI
{
    public class ComplexityReportForm : Form
    {
        private float k = 1f;   // Ekran ölçeği (DPI / 96)
        private Label lblTitle = null!, lblSub = null!;
        private DataGridView dgv = null!;

        public ComplexityReportForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                k = g.DpiX / 96f;
            BuildUI();
        }

        private void BuildUI()
        {
            this.Text = "ParkMatrix // Zaman ve Uzay Karmaşıklığı (Big-O) Analiz Tablosu";
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(18, 22, 30);
            this.FormBorderStyle = FormBorderStyle.Sizable;   // Kullanıcı isterse büyütebilir
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.AutoScaleMode = AutoScaleMode.None;

            // Pencere boyutu: ekran ölçeğine göre büyür, ekrana sığmıyorsa küçülür
            Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040);
            int w = Math.Min((int)(1100 * k), wa.Width - 40);
            int h = Math.Min((int)(580 * k), wa.Height - 100);
            this.ClientSize = new Size(w, h);
            this.MinimumSize = new Size(Math.Min((int)(800 * k), w), Math.Min((int)(400 * k), h));

            int pad = (int)(22 * k);

            lblTitle = new Label
            {
                Text = "VERİ YAPILARI VE ALGORİTMALAR — ZAMAN / UZAY KARMAŞIKLIĞI ANALİZİ",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Location = new Point(pad, (int)(14 * k)),
                Size = new Size(w - pad * 2, (int)(36 * k)),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            this.Controls.Add(lblTitle);

            lblSub = new Label
            {
                Text = "n: Aktif Araç Sayısı  |  m: Kayıtlı Üye Sayısı  |  L: Plaka Uzunluğu  |  V: Graf Düğüm Sayısı  |  E: Graf Kenar Sayısı  |  k: Geçmiş Fiş Sayısı",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                Location = new Point(pad, (int)(52 * k)),
                Size = new Size(w - pad * 2, (int)(40 * k)),   // Uzunsa ikinci satıra geçer
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            this.Controls.Add(lblSub);

            int gridTop = (int)(96 * k);
            dgv = new DataGridView
            {
                Location = new Point(pad, gridTop),
                Size = new Size(w - pad * 2, h - gridTop - pad),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackgroundColor = Color.FromArgb(24, 29, 40),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,   // Metin kesilmesin
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false
            };

            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(56, 189, 248);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;

            dgv.DefaultCellStyle.BackColor = Color.FromArgb(20, 25, 34);
            dgv.DefaultCellStyle.ForeColor = Color.White;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(14, 165, 233);
            dgv.DefaultCellStyle.Font = new Font("Consolas", 8.8f, FontStyle.Regular);
            dgv.RowTemplate.Height = (int)(31 * k);

            dgv.Columns.Add("DS", "Veri Yapısı / Algoritma");
            dgv.Columns.Add("Op", "Operasyon");
            dgv.Columns.Add("Best", "En İyi (Best)");
            dgv.Columns.Add("Avg", "Ortalama (Avg)");
            dgv.Columns.Add("Worst", "En Kötü (Worst)");
            dgv.Columns.Add("Space", "Uzay (Space)");
            dgv.Columns[dgv.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;   // Son sütun kalan alanı doldurur

            dgv.Rows.Add("AVL Ağacı (Araç & Üye)", "Insert (Ekleme)", "O(log n)", "O(log n)", "O(log n)", "O(n)");
            dgv.Rows.Add("AVL Ağacı (Araç & Üye)", "Search (Plaka/Üye Sorgu)", "O(1)", "O(log n)", "O(log n)", "O(1)");
            dgv.Rows.Add("AVL Ağacı (Araç)", "Delete (Çıkış & Rotasyon)", "O(log n)", "O(log n)", "O(log n)", "O(1)");
            dgv.Rows.Add("Trie (Ön Ek Ağacı)", "Insert / Remove", "O(L)", "O(L)", "O(L)", "O(n * L)");
            dgv.Rows.Add("Trie (Ön Ek Ağacı)", "Prefix Search (Tamamlama)", "O(L)", "O(L + sonuç)", "O(L + sonuç)", "O(1)");
            dgv.Rows.Add("Graf + Min-Heap (A*)", "En Kısa Park Rotası Bulma", "O(E)", "O(E log V)", "O(E log V)", "O(V + E)");
            dgv.Rows.Add("FIFO Queue (Bağlı Liste)", "Enqueue (Sıraya Alma)", "O(1)", "O(1)", "O(1)", "O(q)");
            dgv.Rows.Add("FIFO Queue (Bağlı Liste)", "Dequeue (Sıradan Alma)", "O(1)", "O(1)", "O(1)", "O(1)");
            dgv.Rows.Add("LIFO Stack (Bağlı Liste)", "Push / Pop (Undo - Redo)", "O(1)", "O(1)", "O(1)", "O(u)");
            dgv.Rows.Add("QuickSort", "Fiş Sıralama (Ücret/Süre)", "O(k log k)", "O(k log k)", "O(k²)", "O(log k)");
            dgv.Rows.Add("MergeSort", "Fiş Sıralama (Ücret/Süre)", "O(k log k)", "O(k log k)", "O(k log k)", "O(k)");
            dgv.Rows.Add("Binary Search", "Fiş No ile İkili Arama", "O(1)", "O(log k)", "O(log k)", "O(1)");
            dgv.Rows.Add("Hash Tablosu (Misafir Kartı)", "Put / Find / Remove (Plaka)", "O(1)", "O(1)", "O(n)", "O(n)");
            dgv.Rows.Add("Rezervasyon Min-Heap", "Push / Peek / Pop", "O(log n)", "O(log n)", "O(log n)", "O(n)");
            dgv.Rows.Add("Rezervasyon Yöneticisi", "Çakışma / CanUseSpot", "O(1)", "O(log n)", "O(n)", "O(r)");
            this.Controls.Add(dgv);
        }
    }
}