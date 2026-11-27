using System.Drawing;
using System.Windows.Forms;

namespace ParkMatrix.UI
{
    public class ComplexityReportForm : Form
    {
        public ComplexityReportForm()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            this.Text = "ParkMatrix // Zaman ve Uzay Karmaşıklığı (Big-O) Analiz Tablosu";
            this.ClientSize = new Size(1060, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(18, 22, 30);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.AutoScaleMode = AutoScaleMode.None;

            Label lblTitle = new Label
            {
                Text = "VERİ YAPILARI VE ALGORİTMALAR — ZAMAN / UZAY KARMAŞIKLIĞI ANALİZİ",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Location = new Point(22, 16),
                AutoSize = true
            };
            this.Controls.Add(lblTitle);

            Label lblSub = new Label
            {
                Text = "n: Aktif Araç Sayısı  |  m: Kayıtlı Üye Sayısı  |  L: Plaka Uzunluğu  |  V: Graf Düğüm Sayısı  |  E: Graf Kenar Sayısı  |  k: Geçmiş Fiş Sayısı",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
                Location = new Point(24, 46),
                AutoSize = true
            };
            this.Controls.Add(lblSub);

            DataGridView dgv = new DataGridView
            {
                Location = new Point(22, 78),
                Size = new Size(1016, 458),
                BackgroundColor = Color.FromArgb(24, 29, 40),
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false
            };

            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(56, 189, 248);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;

            dgv.DefaultCellStyle.BackColor = Color.FromArgb(20, 25, 34);
            dgv.DefaultCellStyle.ForeColor = Color.White;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(14, 165, 233);
            dgv.DefaultCellStyle.Font = new Font("Consolas", 8.8f, FontStyle.Regular);
            dgv.RowTemplate.Height = 31;

            dgv.Columns.Add("DS", "Veri Yapısı / Algoritma");
            dgv.Columns.Add("Op", "Operasyon");
            dgv.Columns.Add("Best", "En İyi (Best)");
            dgv.Columns.Add("Avg", "Ortalama (Avg)");
            dgv.Columns.Add("Worst", "En Kötü (Worst)");
            dgv.Columns.Add("Space", "Uzay (Space)");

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

            this.Controls.Add(dgv);
        }
    }
}