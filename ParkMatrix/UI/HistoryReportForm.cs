using System;
using System.Drawing;
using System.Windows.Forms;
using ParkMatrix.Core.Algorithms;
using ParkMatrix.Core.Models;

namespace ParkMatrix.UI
{
    public class HistoryReportForm : Form
    {
        private readonly ParkingRecord[] records;
        private DataGridView dgvRecords;
        private Label lblSortTelemetry;
        private Label lblSearchTelemetry;
        private TextBox txtSearchReceiptId;
        private float dpiScale = 1f;

        public HistoryReportForm(ParkingRecord[] historyRecords)
        {
            this.records = new ParkingRecord[historyRecords.Length];
            Array.Copy(historyRecords, this.records, historyRecords.Length);
            this.AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                dpiScale = g.DpiX / 96f;
            BuildReportUI();
            BindGrid(this.records, -1);
        }

        private void BuildReportUI()
        {
            this.Text = "ParkMatrix // Geçmiş Fişler, Sıralama Analizi (QuickSort/MergeSort) & Binary Search";
            this.ClientSize = new Size(1020, 600);
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(18, 22, 30);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            Label lblHeader = new Label
            {
                Text = "GEÇMİŞ ÇIKIŞ FİŞLERİ, SIRALAMA & İKİLİ ARAMA ANALİZ MERKEZİ",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                Location = new Point(22, 18),
                AutoSize = true
            };
            this.Controls.Add(lblHeader);

            // Sıralama Kontrol Paneli
            Panel sortPanel = new Panel
            {
                Location = new Point(22, 58),
                Size = new Size(976, 84),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            this.Controls.Add(sortPanel);

            Button btnQuickFee = CreateBtn("QUICKSORT: ÜCRETE GÖRE", Color.FromArgb(14, 165, 233), 16, 14, 215, 34);
            btnQuickFee.Click += (s, e) => RunSort(useQuickSort: true, SortCriterion.FinalFeeDesc);
            sortPanel.Controls.Add(btnQuickFee);

            Button btnMergeFee = CreateBtn("MERGESORT: ÜCRETE GÖRE", Color.FromArgb(99, 102, 241), 240, 14, 215, 34);
            btnMergeFee.Click += (s, e) => RunSort(useQuickSort: false, SortCriterion.FinalFeeDesc);
            sortPanel.Controls.Add(btnMergeFee);

            Button btnQuickDur = CreateBtn("QUICKSORT: SÜREYE GÖRE", Color.FromArgb(16, 185, 129), 464, 14, 215, 34);
            btnQuickDur.Click += (s, e) => RunSort(useQuickSort: true, SortCriterion.DurationDesc);
            sortPanel.Controls.Add(btnQuickDur);

            Button btnMergeDur = CreateBtn("MERGESORT: SÜREYE GÖRE", Color.FromArgb(13, 148, 136), 688, 14, 215, 34);
            btnMergeDur.Click += (s, e) => RunSort(useQuickSort: false, SortCriterion.DurationDesc);
            sortPanel.Controls.Add(btnMergeDur);

            lblSortTelemetry = new Label
            {
                Text = "Sıralama Telemetrisi: Bir sıralama algoritması seçin (Karşılaştırma sayısı ve süre ölçülür).",
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(16, 56),
                AutoSize = true
            };
            sortPanel.Controls.Add(lblSortTelemetry);

            // Binary Search Paneli
            Panel searchPanel = new Panel
            {
                Location = new Point(22, 152),
                Size = new Size(976, 56),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            this.Controls.Add(searchPanel);

            Label lblSearchTitle = new Label
            {
                Text = "FİŞ NO İLE BINARY SEARCH (O(log n)):",
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(16, 18),
                AutoSize = true
            };
            searchPanel.Controls.Add(lblSearchTitle);

            txtSearchReceiptId = new TextBox
            {
                Location = new Point(300, 13),
                Size = new Size(100, 28),
                BackColor = Color.FromArgb(18, 22, 30),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Text = "1003"
            };
            searchPanel.Controls.Add(txtSearchReceiptId);

            Button btnBinarySearch = CreateBtn("FİŞ ARA (BINARY SEARCH)", Color.FromArgb(225, 29, 72), 414, 11, 200, 34);
            btnBinarySearch.Click += BtnBinarySearch_Click;
            searchPanel.Controls.Add(btnBinarySearch);

            lblSearchTelemetry = new Label
            {
                Text = "Durum: Arama bekleniyor...",
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Consolas", 8.8f, FontStyle.Bold),
                Location = new Point(628, 18),
                Size = new Size(336, 22),
                AutoEllipsis = true
            };
            searchPanel.Controls.Add(lblSearchTelemetry);

            // Tablo (DataGridView)
            dgvRecords = new DataGridView
            {
                Location = new Point(22, 220),
                Size = new Size(976, 356),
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

            dgvRecords.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
            dgvRecords.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(56, 189, 248);
            dgvRecords.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgvRecords.ColumnHeadersHeight = 36;

            dgvRecords.DefaultCellStyle.BackColor = Color.FromArgb(20, 25, 34);
            dgvRecords.DefaultCellStyle.ForeColor = Color.White;
            dgvRecords.DefaultCellStyle.SelectionBackColor = Color.FromArgb(14, 165, 233);
            dgvRecords.DefaultCellStyle.Font = new Font("Consolas", 9f, FontStyle.Regular);
            dgvRecords.RowTemplate.Height = 30;

            dgvRecords.Columns.Add("Id", "Fiş No");
            dgvRecords.Columns.Add("Plate", "Plaka");
            dgvRecords.Columns.Add("Spot", "Park Yeri");
            dgvRecords.Columns.Add("Tier", "Üyelik Tipi");
            dgvRecords.Columns.Add("Hours", "Süre (Saat)");
            dgvRecords.Columns.Add("BaseFee", "Ham Tutar");
            dgvRecords.Columns.Add("Discount", "Üye İndirimi");
            dgvRecords.Columns.Add("FinalFee", "Ödenen Tutar");

            this.Controls.Add(dgvRecords);

            ApplyDpiScale();
        }

        // Tasarım 96 DPI pikselleriyle yazıldı; yazılar DPI ile büyüdüğü için yerleşimi aynı oranda büyütür
        private void ApplyDpiScale()
        {
            float k = dpiScale;
            if (k > 1.001f)
            {
                ScaleChildren(this, k);
                dgvRecords.ColumnHeadersHeight = (int)(36 * k);
                dgvRecords.RowTemplate.Height = (int)(30 * k);
                this.ClientSize = new Size((int)(1020 * k), (int)(600 * k));
            }

            // Ekrana sığmıyorsa tabloyu kısalt (ekran dışına taşmasın)
            Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1040);
            int maxClientH = wa.Height - 80;
            int maxClientW = wa.Width - 20;
            int bottomPad = (int)(24 * k);
            if (this.ClientSize.Height > maxClientH)
            {
                dgvRecords.Height = Math.Max(120, maxClientH - dgvRecords.Top - bottomPad);
                this.ClientSize = new Size(this.ClientSize.Width, maxClientH);
            }
            if (this.ClientSize.Width > maxClientW)
            {
                this.ClientSize = new Size(maxClientW, this.ClientSize.Height);
                dgvRecords.Width = maxClientW - dgvRecords.Left * 2;
            }
        }

        private static void ScaleChildren(Control parent, float k)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is DataGridView)
                {
                    c.Bounds = new Rectangle((int)(c.Left * k), (int)(c.Top * k), (int)(c.Width * k), (int)(c.Height * k));
                    continue;
                }
                c.Bounds = new Rectangle((int)(c.Left * k), (int)(c.Top * k), (int)(c.Width * k), (int)(c.Height * k));
                if (c.HasChildren) ScaleChildren(c, k);
            }
        }

        private void RunSort(bool useQuickSort, SortCriterion criterion)
        {
            SortMetrics metrics = useQuickSort
                ? SortingAlgorithms.QuickSort(records, criterion)
                : SortingAlgorithms.MergeSort(records, criterion);

            lblSortTelemetry.Text = $"[{metrics.AlgorithmName}] Tamamlandı -> Kayıt: {records.Length}  |  Karşılaştırma: {metrics.Comparisons}  |  Süre: {metrics.ElapsedMs:F4} ms";
            BindGrid(records, -1);
        }

        private void BtnBinarySearch_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtSearchReceiptId.Text.Trim(), out int targetId))
            {
                MessageBox.Show("Lütfen geçerli bir sayısal Fiş No girin (Örn: 1003).", "Uyarı");
                return;
            }

            // Binary Search ön koşulu: Dizi Fiş ID'sine göre artan sırada olmalıdır
            SortingAlgorithms.MergeSort(records, SortCriterion.ReceiptIdAsc);
            ParkingRecord found = SearchAlgorithms.BinarySearchByReceiptId(records, targetId, out int steps);

            BindGrid(records, found != null ? targetId : -1);

            if (found != null)
            {
                lblSearchTelemetry.ForeColor = Color.FromArgb(52, 211, 153);
                lblSearchTelemetry.Text = $"BULUNDU! Fiş #{found.ReceiptId} ({found.PlateNumber} - {found.FinalFee:F2} ₺) -> {steps} adımda!";
            }
            else
            {
                lblSearchTelemetry.ForeColor = Color.FromArgb(248, 113, 113);
                lblSearchTelemetry.Text = $"Fiş #{targetId} bulunamadı ({steps} adımda tarandı).";
            }
        }

        private void BindGrid(ParkingRecord[] list, int highlightReceiptId)
        {
            dgvRecords.Rows.Clear();
            for (int i = 0; i < list.Length; i++)
            {
                ParkingRecord r = list[i];
                int rowIdx = dgvRecords.Rows.Add(
                    $"#{r.ReceiptId}",
                    r.PlateNumber,
                    r.SpotCode,
                    r.MemberTier,
                    $"{r.DurationHours:F1} sa",
                    $"{r.BaseFee:F2} ₺",
                    $"-{r.DiscountAmount:F2} ₺",
                    $"{r.FinalFee:F2} ₺"
                );

                if (r.ReceiptId == highlightReceiptId)
                {
                    dgvRecords.Rows[rowIdx].Selected = true;
                    dgvRecords.FirstDisplayedScrollingRowIndex = rowIdx;
                }
            }
        }

        private Button CreateBtn(string text, Color back, int x, int y, int w, int h)
        {
            Button b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}