using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using ParkMatrix.Core.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;
using ParkMatrix.UI;
namespace ParkMatrix
{
    public partial class Form1 : Form
    {
        private const int TotalFloors = 3;
        private const int Rows = 8;
        private const int Cols = 10;
        private const double HourlyRate = 50.0;

        private readonly char[,] mapGrid = new char[Rows, Cols];
        private readonly ParkingSpot[] spots = new ParkingSpot[60];
        private int spotCount = 0;
        private int currentViewFloor = 1;

        private GridPoint entrancePoint;
        private ParkingGraph parkingGraph;

        // Kendi yazdığımız Veri Yapıları
        private readonly AvlTree activeVehiclesAvl = new AvlTree();
        private readonly Trie plateTrie = new Trie();
        private readonly CustomQueue waitingQueue = new CustomQueue();
        private readonly CustomStack undoStack = new CustomStack();
        private readonly CustomStack redoStack = new CustomStack();
        private readonly MemberDirectory memberDirectory = new MemberDirectory();

        // Geçmiş Fiş Dizisi
        private ParkingRecord[] historyRecords = new ParkingRecord[64];
        private int historyCount = 0;
        private int nextReceiptId = 1006;

        // Oturum ve Zaman Simülasyonu
        private bool isAdminMode = true;
        private Member currentMember = null;
        private double simulatedExtraHours = 0.0;

        // Animasyon ve Görsel Durum
        private GridPoint[] activePath = null;
        private int animatedStep = 0;
        private ParkingSpot pendingSpot = null;
        private string pendingPlate = string.Empty;
        private string highlightedSpotCode = string.Empty;
        private int hoveredRow = -1, hoveredCol = -1;
        private System.Windows.Forms.Timer pathAnimTimer;

        // Arayüz Bileşenleri
        private BufferedPanel mapCanvas;
        private Button[] btnFloors = new Button[TotalFloors];
        private Label lblSessionBadge;
        private TextBox txtPlate;
        private ListBox lstTrieSuggestions;
        private Button btnUndo, btnRedo, btnTimeSkip, btnDemoFill, btnHistoryReport,btnBigO;
        private Panel queueCard, memberStatusCard;
        private Label lblMemberInfo, lblMemberLiveFee;
        private Label lblTotalVal, lblFreeVal, lblOccupiedVal;
        private Label lblQueueStatus, lblQueueList;
        private Label lblAlgoStats, lblTreeStats;
        private ListBox lstActivityLog;

        public Form1()
        {
            InitializeComponent();
            this.AutoScaleMode = AutoScaleMode.None;
            this.DoubleBuffered = true;

            CsvManager.LoadMembers(memberDirectory);
            LoadThreeFloorMapFromCsv();
            parkingGraph = new ParkingGraph(mapGrid, Rows, Cols);
            LoadPersistentState();

            if (!ShowLoginPortal())
            {
                Environment.Exit(0);
                return;
            }

            BuildModernUI();
            ApplyRolePermissions();
            UpdateStats();
        }

        private bool ShowLoginPortal()
        {
            using (LoginForm login = new LoginForm(memberDirectory))
            {
                if (login.ShowDialog() == DialogResult.OK)
                {
                    isAdminMode = login.IsAdminLogin;
                    currentMember = login.LoggedInMember;
                    return true;
                }
                return false;
            }
        }


        private void LoadThreeFloorMapFromCsv()
        {
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "map.csv");
            if (!File.Exists(filePath))
            {
                MessageBox.Show("Data/map.csv bulunamadı!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string[] lines = File.ReadAllLines(filePath);
            for (int r = 0; r < Rows && r < lines.Length; r++)
            {
                string[] cells = lines[r].Split(',');
                for (int c = 0; c < Cols && c < cells.Length; c++)
                {
                    char ch = cells[c].Trim()[0];
                    mapGrid[r, c] = ch;
                    if (ch == 'E') entrancePoint = new GridPoint(r, c);
                }
            }

            spotCount = 0;
            for (int floor = 1; floor <= TotalFloors; floor++)
            {
                int floorSpotIdx = 1;
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Cols; c++)
                    {
                        if (mapGrid[r, c] == 'P')
                        {
                            string code = $"K{floor}-P{floorSpotIdx:D2}";
                            spots[spotCount++] = new ParkingSpot(floor, code, r, c);
                            floorSpotIdx++;
                        }
                    }
                }
            }
        }

        private void LoadPersistentState()
        {
            Vehicle[] savedVehicles = CsvManager.LoadActiveVehicles();
            for (int i = 0; i < savedVehicles.Length; i++)
            {
                Vehicle v = savedVehicles[i];
                for (int s = 0; s < spotCount; s++)
                {
                    if (spots[s].SpotCode == v.SpotCode)
                    {
                        spots[s].IsOccupied = true;
                        spots[s].PlateNumber = v.PlateNumber;
                        activeVehiclesAvl.Insert(v);
                        plateTrie.Insert(v.PlateNumber, v.SpotCode);
                        break;
                    }
                }
            }

            ParkingRecord[] loadedHistory = CsvManager.LoadHistory();
            for (int i = 0; i < loadedHistory.Length; i++)
            {
                AddHistoryRecordInternal(loadedHistory[i]);
                if (loadedHistory[i].ReceiptId >= nextReceiptId)
                    nextReceiptId = loadedHistory[i].ReceiptId + 1;
            }
        }

        private void SaveAllPersistentData()
        {
            CsvManager.SaveActiveVehicles(activeVehiclesAvl.GetAllSorted());
            CsvManager.SaveHistory(historyRecords, historyCount);
        }

        private void AddHistoryRecordInternal(ParkingRecord rec)
        {
            if (historyCount >= historyRecords.Length)
            {
                ParkingRecord[] bigger = new ParkingRecord[historyRecords.Length * 2];
                Array.Copy(historyRecords, bigger, historyRecords.Length);
                historyRecords = bigger;
            }
            historyRecords[historyCount++] = rec;
        }

        private void BuildModernUI()
        {
            this.Controls.Clear();
            this.Text = "ParkMatrix // 3 Katlı Akıllı Otopark, Üyelik & Veri Yapıları Sistemi";
            this.ClientSize = new Size(1240, 680);
            this.MinimumSize = new Size(1060, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 22, 30);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;

            // --- 1. ÜST BAŞLIK BANDI (Çakışmasız FlowLayout) ---
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(24, 29, 40),
                Padding = new Padding(14, 0, 14, 0)
            };
            headerPanel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(42, 50, 66), 1))
                    e.Graphics.DrawLine(p, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            };
            this.Controls.Add(headerPanel);

            FlowLayoutPanel topLeftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 11, 0, 0),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(topLeftFlow);

            Label lblBrand = new Label
            {
                Text = "PARKMATRIX",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 0, 14, 0)
            };
            topLeftFlow.Controls.Add(lblBrand);

            lblSessionBadge = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 0)
            };
            topLeftFlow.Controls.Add(lblSessionBadge);

            FlowLayoutPanel topRightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(topRightFlow);

            btnBigO = CreateFlowButton("BIG-O ANALİZ", Color.FromArgb(13, 148, 136), 125, 30);
            btnBigO.Click += (s, e) =>
            {
                using (ComplexityReportForm bigOForm = new ComplexityReportForm())
                    bigOForm.ShowDialog();
            };
            topRightFlow.Controls.Add(btnBigO);

            btnHistoryReport = CreateFlowButton("GEÇMİŞ FİŞLER & SORT/SEARCH", Color.FromArgb(99, 102, 241), 215, 30);
            btnHistoryReport.Click += (s, e) =>
            {
                ParkingRecord[] currentList = new ParkingRecord[historyCount];
                Array.Copy(historyRecords, currentList, historyCount);
                using (HistoryReportForm report = new HistoryReportForm(currentList))
                    report.ShowDialog();
            };
            topRightFlow.Controls.Add(btnHistoryReport);

            Button btnSwitchAccount = CreateFlowButton("HESAP DEĞİŞTİR", Color.FromArgb(51, 65, 85), 140, 30);
            btnSwitchAccount.Margin = new Padding(0);
            btnSwitchAccount.Click += (s, e) =>
            {
                if (ShowLoginPortal())
                {
                    highlightedSpotCode = currentMember != null ? activeVehiclesAvl.Search(currentMember.PlateNumber)?.SpotCode ?? "" : "";
                    ApplyRolePermissions();
                    UpdateStats();
                    mapCanvas.Invalidate();
                }
            };
            topRightFlow.Controls.Add(btnSwitchAccount);

            // --- 2. ANA İÇERİK ALANI ---
            Panel mainBody = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(18, 22, 30)
            };
            this.Controls.Add(mainBody);
            mainBody.BringToFront();

            // Sağ Kontrol Sütunu (Ekrana tam oturan 432px genişlik)
            Panel rightColumn = new Panel
            {
                Dock = DockStyle.Right,
                Width = 432,
                Padding = new Padding(10, 0, 0, 0),
                BackColor = Color.Transparent
            };
            mainBody.Controls.Add(rightColumn);

            // Sol Harita Konteyneri
            Panel mapWrapper = CreateCardPanel(0, 0, 760, 600);
            mapWrapper.Dock = DockStyle.Fill;
            mainBody.Controls.Add(mapWrapper);
            mapWrapper.BringToFront();

            // Harita Üst Araç Çubuğu
            Panel mapToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(10, 8, 10, 6),
                BackColor = Color.Transparent
            };
            mapWrapper.Controls.Add(mapToolbar);

            FlowLayoutPanel floorFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            mapToolbar.Controls.Add(floorFlow);

            for (int f = 0; f < TotalFloors; f++)
            {
                int floorNum = f + 1;
                btnFloors[f] = CreateFlowButton($"KAT {floorNum} (20/20)", Color.FromArgb(30, 38, 52), 132, 30);
                btnFloors[f].Click += (s, e) =>
                {
                    currentViewFloor = floorNum;
                    activePath = null;
                    UpdateFloorButtons();
                    mapCanvas.Invalidate();
                };
                floorFlow.Controls.Add(btnFloors[f]);
            }

            btnTimeSkip = CreateActionButton("+1 SAAT İLERİ SAR", Color.FromArgb(217, 119, 6), 0, 0, 162, 30);
            btnTimeSkip.Dock = DockStyle.Right;
            btnTimeSkip.Click += (s, e) =>
            {
                simulatedExtraHours += 1.0;
                UpdateStats();
                AddLog($"[ZAMAN] Sistem saati +1 saat ilerletildi (+{simulatedExtraHours:F0} sa).");
            };
            mapToolbar.Controls.Add(btnTimeSkip);

            // Harita Çizim Tuvali
            Panel canvasHolder = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 2, 10, 10),
                BackColor = Color.Transparent
            };
            mapWrapper.Controls.Add(canvasHolder);
            canvasHolder.BringToFront();

            mapCanvas = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 25, 34),
                Cursor = Cursors.Hand
            };
            mapCanvas.Paint += MapCanvas_Paint;
            mapCanvas.MouseMove += MapCanvas_MouseMove;
            mapCanvas.MouseLeave += (s, e) => { hoveredRow = -1; hoveredCol = -1; mapCanvas.Invalidate(); };
            mapCanvas.MouseClick += MapCanvas_MouseClick;
            canvasHolder.Controls.Add(mapCanvas);

            // --- SAĞ PANEL (içeriğe göre kendi boyutunu ayarlar) ---
            TableLayoutPanel rightRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            rightRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // istatistik
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // araç operasyonu
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // kuyruk (yönetici)
            rightRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // üye durumu (üye)
            rightRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // algoritma + log
            rightColumn.Controls.Add(rightRoot);

            // 1) İstatistik satırı
            TableLayoutPanel kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 10)
            };
            for (int i = 0; i < 3; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            kpiRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            lblTotalVal = MakeKpi(kpiRow, 0, "TOPLAM", "60", Color.FromArgb(56, 189, 248));
            lblFreeVal = MakeKpi(kpiRow, 1, "BOŞ", "60", Color.FromArgb(52, 211, 153));
            lblOccupiedVal = MakeKpi(kpiRow, 2, "DOLU", "0", Color.FromArgb(248, 113, 113));
            rightRoot.Controls.Add(kpiRow, 0, 0);

            // 2) Araç operasyonu
            TableLayoutPanel opsCard = NewCard();
            AddRow(opsCard, new Label
            {
                Text = "ARAÇ OPERASYONU",
                AutoSize = true,
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 8)
            });

            txtPlate = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                BackColor = Color.FromArgb(18, 22, 30),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                CharacterCasing = CharacterCasing.Upper,
                Text = "34 IST 2026",
                Margin = new Padding(0, 0, 0, 6)
            };
            txtPlate.TextChanged += TxtPlate_TextChanged;
            AddRow(opsCard, txtPlate);

            lstTrieSuggestions = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 19, 26),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false
            };
            lstTrieSuggestions.SelectedIndexChanged += LstTrieSuggestions_SelectedIndexChanged;
            Panel trieHolder = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
            trieHolder.Height = lstTrieSuggestions.ItemHeight * 3 + 8;
            trieHolder.Controls.Add(lstTrieSuggestions);
            AddRow(opsCard, trieHolder);

            Button btnParkAuto = NewButton("EN YAKIN YERE PARK ET (A* + AVL)", Color.FromArgb(14, 165, 233));
            btnParkAuto.Click += (s, e) => StartParkProcess(null);
            AddRow(opsCard, btnParkAuto);

            Button btnExitVehicle = NewButton("ARAÇ ÇIKIŞI YAP & ÜCRET KES", Color.FromArgb(225, 29, 72));
            btnExitVehicle.Click += BtnExitVehicle_Click;
            AddRow(opsCard, btnExitVehicle);

            TableLayoutPanel undoRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            undoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            undoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            undoRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnUndo = NewButton("GERİ AL (UNDO: 0)", Color.FromArgb(71, 85, 105));
            btnUndo.Margin = new Padding(0, 0, 4, 0);
            btnUndo.Click += BtnUndo_Click;
            btnRedo = NewButton("YİNELE (REDO: 0)", Color.FromArgb(71, 85, 105));
            btnRedo.Margin = new Padding(4, 0, 0, 0);
            btnRedo.Click += BtnRedo_Click;
            undoRow.Controls.Add(btnUndo, 0, 0);
            undoRow.Controls.Add(btnRedo, 1, 0);
            AddRow(opsCard, undoRow);
            rightRoot.Controls.Add(opsCard, 0, 1);

            // 3A) Bekleme kuyruğu (yönetici)
            TableLayoutPanel qCard = NewCard();
            queueCard = qCard;
            lblQueueStatus = new Label
            {
                Text = "BEKLEME KUYRUĞU: 0 ARAÇ",
                AutoSize = true,
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(qCard, lblQueueStatus);
            lblQueueList = new Label
            {
                Text = "Kuyruk boş. 3 kat (60 yer) dolduğunda gelen araçlar sıraya alınır.",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.5f),
                Margin = new Padding(0, 0, 0, 8)
            };
            AddRow(qCard, lblQueueList);
            btnDemoFill = NewButton("59/60 TEST DOLDUR", Color.FromArgb(99, 102, 241));
            btnDemoFill.Margin = new Padding(0);
            btnDemoFill.Click += BtnDemoFill_Click;
            AddRow(qCard, btnDemoFill);
            rightRoot.Controls.Add(qCard, 0, 2);

            // 3B) Üye durum kartı (üye)
            TableLayoutPanel mCard = NewCard();
            memberStatusCard = mCard;
            memberStatusCard.Visible = false;
            lblMemberInfo = new Label
            {
                Text = "",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(mCard, lblMemberInfo);
            lblMemberLiveFee = new Label
            {
                Text = "",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            AddRow(mCard, lblMemberLiveFee);
            rightRoot.Controls.Add(mCard, 0, 3);

            // 4) Algoritma bilgisi + etkinlik günlüğü
            TableLayoutPanel logCard = NewCard();
            logCard.AutoSize = false;
            logCard.Margin = new Padding(0);
            lblAlgoStats = new Label
            {
                Text = "A* -> Hedef: -  |  Maliyet: -  |  Süre: -",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            AddRow(logCard, lblAlgoStats);
            lblTreeStats = new Label
            {
                Text = "AVL -> Araç: 0 | Yükseklik: 0 | Üye AVL: 0",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 8)
            };
            AddRow(logCard, lblTreeStats);
            lstActivityLog = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(18, 22, 30),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.5f),
                BorderStyle = BorderStyle.None,
                IntegralHeight = false
            };
            logCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            logCard.RowCount = logCard.RowStyles.Count;
            logCard.Controls.Add(lstActivityLog, 0, logCard.RowCount - 1);
            rightRoot.Controls.Add(logCard, 0, 4);

            UpdateFloorButtons();
            RefreshTrieSuggestions();
            AddLog($"Sistem hazır. Kalıcı CSV yüklendi ({activeVehiclesAvl.Count} aktif araç).");

            pathAnimTimer = new System.Windows.Forms.Timer { Interval = 70 };
            pathAnimTimer.Tick += PathAnimTimer_Tick;
        }

        private void ApplyRolePermissions()
        {
            if (isAdminMode)
            {
                lblSessionBadge.Text = "OTURUM: YÖNETİCİ / OPERATÖR MODU";
                lblSessionBadge.ForeColor = Color.FromArgb(250, 204, 21);

                txtPlate.ReadOnly = false;
                btnUndo.Visible = true;
                btnRedo.Visible = true;
                btnTimeSkip.Visible = true;
                btnHistoryReport.Visible = true;
                btnBigO.Visible = true;
                queueCard.Visible = true;
                memberStatusCard.Visible = false;
            }
            else if (currentMember != null)
            {
                int discPct = (int)(currentMember.GetDiscountRate() * 100);
                lblSessionBadge.Text = $"ÜYE: {currentMember.FullName.ToUpperInvariant()} ({currentMember.Tier} - %{discPct} İndirim)";
                lblSessionBadge.ForeColor = Color.FromArgb(52, 211, 153);

                txtPlate.Text = currentMember.PlateNumber;
                txtPlate.ReadOnly = true;
                btnUndo.Visible = false;
                btnRedo.Visible = false;
                btnTimeSkip.Visible = false;
                btnHistoryReport.Visible = false;
                btnBigO.Visible = false;
                queueCard.Visible = false;
                memberStatusCard.Visible = true;

                Vehicle parked = activeVehiclesAvl.Search(currentMember.PlateNumber);
                if (parked != null)
                {
                    currentViewFloor = parked.Floor;
                    highlightedSpotCode = parked.SpotCode;
                    UpdateFloorButtons();
                }
            }
        }

        private void CalculateFeeDetails(Vehicle v, out double hours, out double baseFee, out double discount, out double finalFee)
        {
            double rawHours = (DateTime.Now - v.EntryTime).TotalHours + simulatedExtraHours;
            hours = Math.Max(1.0, Math.Round(rawHours, 1));
            baseFee = hours * HourlyRate;

            Member m = memberDirectory.FindByPlate(v.PlateNumber);
            double rate = m != null ? m.GetDiscountRate() : 0.0;
            discount = baseFee * rate;
            finalFee = baseFee - discount;
        }

        private void StartParkProcess(ParkingSpot chosenSpot)
        {
            if (pathAnimTimer.Enabled) return;

            string plate = isAdminMode ? txtPlate.Text.Trim().ToUpperInvariant() : currentMember.PlateNumber;
            if (string.IsNullOrWhiteSpace(plate))
            {
                MessageBox.Show("Lütfen geçerli bir plaka girin.", "Uyarı");
                return;
            }

            Vehicle existing = activeVehiclesAvl.Search(plate);
            if (existing != null)
            {
                currentViewFloor = existing.Floor;
                highlightedSpotCode = existing.SpotCode;
                UpdateFloorButtons();
                mapCanvas.Invalidate();
                MessageBox.Show($"{plate} plakalı araç zaten {existing.SpotCode} (Kat {existing.Floor}) noktasında park halinde!", "Uyarı");
                return;
            }

            if (waitingQueue.Contains(plate))
            {
                MessageBox.Show($"{plate} plakalı araç zaten giriş bekleme kuyruğunda!", "Uyarı");
                return;
            }

            if (activeVehiclesAvl.Count >= spotCount)
            {
                waitingQueue.Enqueue(plate);
                UpdateStats();
                AddLog($"[QUEUE] 3 kat tamamen dolu! {plate} bekleme kuyruğuna alındı.");
                if (isAdminMode) GenerateNextPlate();
                return;
            }

            Stopwatch sw = Stopwatch.StartNew();
            GridPoint[] bestPath = null;
            ParkingSpot targetSpot = null;
            int minEffectiveCost = int.MaxValue;

            if (chosenSpot != null)
            {
                if (chosenSpot.IsOccupied)
                {
                    MessageBox.Show($"{chosenSpot.SpotCode} şu anda dolu!", "Uyarı");
                    return;
                }
                bestPath = parkingGraph.FindShortestPathAStar(entrancePoint, new GridPoint(chosenSpot.Row, chosenSpot.Col), out _);
                targetSpot = chosenSpot;
            }
            else
            {
                for (int i = 0; i < spotCount; i++)
                {
                    if (!spots[i].IsOccupied)
                    {
                        GridPoint[] candidatePath = parkingGraph.FindShortestPathAStar(
                            entrancePoint,
                            new GridPoint(spots[i].Row, spots[i].Col),
                            out _);

                        if (candidatePath != null)
                        {
                            int rampPenalty = (spots[i].Floor - 1) * 6;
                            int totalCost = (candidatePath.Length - 1) + rampPenalty;
                            if (totalCost < minEffectiveCost)
                            {
                                minEffectiveCost = totalCost;
                                bestPath = candidatePath;
                                targetSpot = spots[i];
                            }
                        }
                    }
                }
            }

            sw.Stop();
            if (bestPath == null || targetSpot == null) return;

            currentViewFloor = targetSpot.Floor;
            UpdateFloorButtons();

            int totalDist = (bestPath.Length - 1) + (targetSpot.Floor - 1) * 6;
            lblAlgoStats.Text = $"A* -> Kat {targetSpot.Floor} ({targetSpot.SpotCode})  |  Maliyet: {totalDist} br  |  {sw.Elapsed.TotalMilliseconds:F2} ms";
            AddLog($"[A*] {plate} -> Kat {targetSpot.Floor} / {targetSpot.SpotCode} yönlendiriliyor...");

            highlightedSpotCode = targetSpot.SpotCode;
            activePath = bestPath;
            animatedStep = 0;
            pendingSpot = targetSpot;
            pendingPlate = plate;
            pathAnimTimer.Start();
        }

        private void PathAnimTimer_Tick(object sender, EventArgs e)
        {
            if (activePath == null)
            {
                pathAnimTimer.Stop();
                return;
            }

            animatedStep++;
            mapCanvas.Invalidate();

            if (animatedStep >= activePath.Length - 1)
            {
                pathAnimTimer.Stop();
                pendingSpot.IsOccupied = true;
                pendingSpot.PlateNumber = pendingPlate;

                Member m = memberDirectory.FindByPlate(pendingPlate);
                string tier = m != null ? m.Tier : "Misafir";
                int totalDist = (activePath.Length - 1) + (pendingSpot.Floor - 1) * 6;

                Vehicle newVehicle = new Vehicle(pendingPlate, pendingSpot.Floor, pendingSpot.SpotCode, totalDist, tier);
                activeVehiclesAvl.Insert(newVehicle);
                plateTrie.Insert(pendingPlate, pendingSpot.SpotCode);

                undoStack.Push(new ParkAction(ActionType.Park, newVehicle));
                redoStack.Clear();

                SaveAllPersistentData();
                UpdateStats();
                AddLog($"[PARK] {pendingPlate} ({tier}) -> {pendingSpot.SpotCode} yerleşti.");

                if (isAdminMode) GenerateNextPlate();
                RefreshTrieSuggestions();
                mapCanvas.Invalidate();
            }
        }

        private void BtnExitVehicle_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled) return;

            string plate = isAdminMode ? txtPlate.Text.Trim().ToUpperInvariant() : currentMember.PlateNumber;
            Vehicle vehicle = activeVehiclesAvl.Search(plate);
            if (vehicle == null)
            {
                MessageBox.Show($"'{plate}' plakalı araç otoparkta bulunamadı.", "Bulunamadı");
                return;
            }

            CalculateFeeDetails(vehicle, out double hours, out double baseFee, out double discount, out double finalFee);
            ExecuteVehicleExit(vehicle, recordUndo: true);

            ParkingRecord receipt = new ParkingRecord(
                nextReceiptId++,
                vehicle.PlateNumber,
                vehicle.SpotCode,
                vehicle.MemberTier,
                hours,
                baseFee,
                discount,
                finalFee,
                DateTime.Now
            );
            AddHistoryRecordInternal(receipt);
            SaveAllPersistentData();

            MessageBox.Show(
                $"Fiş No: #{receipt.ReceiptId}\n" +
                $"Plaka: {receipt.PlateNumber} ({receipt.MemberTier})\n" +
                $"Park Yeri: {receipt.SpotCode}\n" +
                $"Kalış Süresi: {receipt.DurationHours:F1} Saat\n" +
                $"Ham Tutar: {receipt.BaseFee:F2} ₺\n" +
                $"Üyelik İndirimi: -{receipt.DiscountAmount:F2} ₺\n" +
                $"---------------------------------\n" +
                $"ÖDENEN NET TUTAR: {receipt.FinalFee:F2} ₺",
                "Otopark Çıkış Fişi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            ProcessNextInQueueIfAvailable();
        }

        private void ExecuteVehicleExit(Vehicle vehicle, bool recordUndo)
        {
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].SpotCode == vehicle.SpotCode)
                {
                    spots[i].IsOccupied = false;
                    spots[i].PlateNumber = string.Empty;
                    break;
                }
            }

            activeVehiclesAvl.Delete(vehicle.PlateNumber);
            plateTrie.Remove(vehicle.PlateNumber);

            if (recordUndo)
            {
                undoStack.Push(new ParkAction(ActionType.Exit, vehicle));
                redoStack.Clear();
            }

            if (highlightedSpotCode == vehicle.SpotCode)
                highlightedSpotCode = string.Empty;

            activePath = null;
            SaveAllPersistentData();
            UpdateStats();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
            AddLog($"[ÇIKIŞ] {vehicle.PlateNumber} ayrıldı ({vehicle.SpotCode}).");
        }

        private void ProcessNextInQueueIfAvailable()
        {
            if (waitingQueue.Count > 0 && activeVehiclesAvl.Count < spotCount)
            {
                string nextPlate = waitingQueue.Dequeue();
                UpdateStats();
                AddLog($"[QUEUE] Sıradaki {nextPlate} içeri alınıyor...");
                if (isAdminMode) txtPlate.Text = nextPlate;
                StartParkProcess(null);
            }
        }

        private void BtnDemoFill_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled) return;

            string[] cities = { "34", "06", "35", "16", "07", "41", "01" };
            string[] codes = { "ABC", "KLM", "XYZ", "DEF", "PRS", "VYZ", "MNO" };
            Random rnd = new Random();
            int added = 0;

            for (int i = 0; i < spotCount && activeVehiclesAvl.Count < spotCount - 1; i++)
            {
                if (!spots[i].IsOccupied)
                {
                    string plate;
                    do
                    {
                        plate = $"{cities[rnd.Next(cities.Length)]} {codes[rnd.Next(codes.Length)]} {rnd.Next(100, 999)}";
                    } while (activeVehiclesAvl.Search(plate) != null);

                    spots[i].IsOccupied = true;
                    spots[i].PlateNumber = plate;

                    Vehicle v = new Vehicle(plate, spots[i].Floor, spots[i].SpotCode, 5, "Misafir");
                    activeVehiclesAvl.Insert(v);
                    plateTrie.Insert(plate, spots[i].SpotCode);
                    added++;
                }
            }

            SaveAllPersistentData();
            UpdateStats();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
            AddLog($"[DEMO] {added} araç yerleştirildi (3 katta 1 boş yer kaldı).");
        }

        private void BtnUndo_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled || undoStack.Count == 0) return;

            ParkAction lastAction = undoStack.Pop();
            redoStack.Push(lastAction);

            if (lastAction.Type == ActionType.Park)
            {
                Vehicle v = activeVehiclesAvl.Search(lastAction.VehicleData.PlateNumber);
                if (v != null)
                {
                    ExecuteVehicleExit(v, recordUndo: false);
                    AddLog($"[UNDO] {v.PlateNumber} park işlemi geri alındı.");
                }
            }
            else if (lastAction.Type == ActionType.Exit)
            {
                RestoreVehicleToSpot(lastAction.VehicleData);
                AddLog($"[UNDO] {lastAction.VehicleData.PlateNumber} çıkışı geri alındı.");
            }

            SaveAllPersistentData();
            UpdateStats();
        }

        private void BtnRedo_Click(object sender, EventArgs e)
        {
            if (pathAnimTimer.Enabled || redoStack.Count == 0) return;

            ParkAction action = redoStack.Pop();
            undoStack.Push(action);

            if (action.Type == ActionType.Park)
            {
                RestoreVehicleToSpot(action.VehicleData);
                AddLog($"[REDO] {action.VehicleData.PlateNumber} tekrar park edildi.");
            }
            else if (action.Type == ActionType.Exit)
            {
                Vehicle v = activeVehiclesAvl.Search(action.VehicleData.PlateNumber);
                if (v != null)
                {
                    ExecuteVehicleExit(v, recordUndo: false);
                    AddLog($"[REDO] {v.PlateNumber} çıkışı yinelendi.");
                }
            }

            SaveAllPersistentData();
            UpdateStats();
        }

        private void RestoreVehicleToSpot(Vehicle v)
        {
            ParkingSpot target = null;
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].SpotCode == v.SpotCode && !spots[i].IsOccupied)
                {
                    target = spots[i];
                    break;
                }
            }

            if (target == null)
            {
                for (int i = 0; i < spotCount; i++)
                {
                    if (!spots[i].IsOccupied)
                    {
                        target = spots[i];
                        v.Floor = target.Floor;
                        v.SpotCode = target.SpotCode;
                        break;
                    }
                }
            }

            if (target == null) return;

            target.IsOccupied = true;
            target.PlateNumber = v.PlateNumber;
            activeVehiclesAvl.Insert(v);
            plateTrie.Insert(v.PlateNumber, target.SpotCode);
            currentViewFloor = target.Floor;
            highlightedSpotCode = target.SpotCode;

            UpdateFloorButtons();
            RefreshTrieSuggestions();
            mapCanvas.Invalidate();
        }

        private void GenerateNextPlate()
        {
            string[] cities = { "34", "06", "35", "16", "07" };
            string[] letters = { "IST", "ANK", "IZM", "MRX", "KOD" };
            Random rnd = new Random();
            txtPlate.Text = $"{cities[rnd.Next(cities.Length)]} {letters[rnd.Next(letters.Length)]} {rnd.Next(100, 999)}";
        }

        private void TxtPlate_TextChanged(object sender, EventArgs e)
        {
            if (isAdminMode) RefreshTrieSuggestions();
        }

        private void RefreshTrieSuggestions()
        {
            lstTrieSuggestions.Items.Clear();

            if (!isAdminMode && currentMember != null)
            {
                lstTrieSuggestions.Items.Add($" [Üye Plakası] {currentMember.PlateNumber} ({currentMember.Tier})");
                return;
            }

            string query = txtPlate.Text.Trim();
            if (activeVehiclesAvl.Count == 0)
            {
                lstTrieSuggestions.Items.Add(" [Trie] Henüz içeride aktif araç yok.");
                return;
            }

            string[] matches = plateTrie.GetSuggestions(query, 5);
            if (matches.Length == 0)
            {
                lstTrieSuggestions.Items.Add($" [Trie] '{query}' ile eşleşen araç yok.");
            }
            else
            {
                for (int i = 0; i < matches.Length; i++)
                    lstTrieSuggestions.Items.Add($" [Trie Eşleşme] {matches[i]}");
            }
        }

        private void LstTrieSuggestions_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!isAdminMode || lstTrieSuggestions.SelectedItem == null) return;
            string item = lstTrieSuggestions.SelectedItem.ToString();
            if (!item.StartsWith(" [Trie Eşleşme] ")) return;

            string content = item.Replace(" [Trie Eşleşme] ", "");
            int bracketIdx = content.IndexOf('[');
            if (bracketIdx > 0)
            {
                string selectedPlate = content.Substring(0, bracketIdx).Trim();
                Vehicle found = activeVehiclesAvl.Search(selectedPlate);
                if (found != null)
                {
                    txtPlate.TextChanged -= TxtPlate_TextChanged;
                    txtPlate.Text = found.PlateNumber;
                    txtPlate.TextChanged += TxtPlate_TextChanged;

                    currentViewFloor = found.Floor;
                    highlightedSpotCode = found.SpotCode;
                    UpdateFloorButtons();
                    mapCanvas.Invalidate();
                }
            }
        }

        private void MapCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            GetCellAtPoint(e.Location, out int r, out int c);
            if (r != hoveredRow || c != hoveredCol)
            {
                hoveredRow = r;
                hoveredCol = c;
                mapCanvas.Invalidate();
            }
        }

        private void MapCanvas_MouseClick(object sender, MouseEventArgs e)
        {
            GetCellAtPoint(e.Location, out int r, out int c);
            if (r < 0 || c < 0) return;

            ParkingSpot clickedSpot = GetSpotAt(currentViewFloor, r, c);
            if (clickedSpot != null)
            {
                if (clickedSpot.IsOccupied)
                {
                    if (!isAdminMode && currentMember != null && clickedSpot.PlateNumber != currentMember.PlateNumber)
                        return;

                    txtPlate.Text = clickedSpot.PlateNumber;
                    highlightedSpotCode = clickedSpot.SpotCode;
                    mapCanvas.Invalidate();
                }
                else
                {
                    StartParkProcess(clickedSpot);
                }
            }
        }

        private void GetCellAtPoint(Point pt, out int row, out int col)
        {
            int padX = 14, padY = 14, gap = 6;
            int cellW = (mapCanvas.Width - padX * 2 - gap * (Cols - 1)) / Cols;
            int cellH = (mapCanvas.Height - padY * 2 - gap * (Rows - 1)) / Rows;

            col = (pt.X - padX) / (cellW + gap);
            row = (pt.Y - padY) / (cellH + gap);

            if (row < 0 || row >= Rows || col < 0 || col >= Cols)
            {
                row = -1;
                col = -1;
            }
        }

        private ParkingSpot GetSpotAt(int floor, int r, int c)
        {
            for (int i = 0; i < spotCount; i++)
            {
                if (spots[i].Floor == floor && spots[i].Row == r && spots[i].Col == c)
                    return spots[i];
            }
            return null;
        }

        private string MaskPlateIfNeeded(string plate)
        {
            if (isAdminMode) return plate;
            if (currentMember != null && plate == currentMember.PlateNumber) return plate;
            if (plate.Length <= 4) return "****";
            return $"{plate.Substring(0, 2)} *** {plate.Substring(plate.Length - 2)}";
        }
        private void MapCanvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int padX = 14, padY = 14, gap = 6;
            int cellW = (mapCanvas.Width - padX * 2 - gap * (Cols - 1)) / Cols;
            int cellH = (mapCanvas.Height - padY * 2 - gap * (Rows - 1)) / Rows;

            using Font gateFont = new Font("Segoe UI", 8f, FontStyle.Bold);
            using Font spotFont = new Font("Segoe UI", 7.6f, FontStyle.Bold);

            // Yazılar rotadan sonra çizilecek, bu yüzden önce listeye alıyoruz
            var labels = new List<(string Text, Rectangle Rect, Font Font)>();

            // 1) HÜCRELER
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int x = padX + c * (cellW + gap);
                    int y = padY + r * (cellH + gap);
                    Rectangle rect = new Rectangle(x, y, cellW, cellH);

                    char cell = mapGrid[r, c];
                    bool isHover = (r == hoveredRow && c == hoveredCol);

                    using (GraphicsPath path = CreateRoundedRect(rect, 8))
                    {
                        if (cell == 'W')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(30, 36, 48)))
                                g.FillPath(b, path);
                        }
                        else if (cell == 'E')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(2, 132, 199)))
                                g.FillPath(b, path);
                            string label = currentViewFloor == 1 ? "GİRİŞ" : $"RAMPA K{currentViewFloor}";
                            labels.Add((label, rect, gateFont));
                        }
                        else if (cell == 'R')
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(44, 52, 68)))
                                g.FillPath(b, path);
                            using (SolidBrush dot = new SolidBrush(Color.FromArgb(90, 102, 125)))
                                g.FillEllipse(dot, x + cellW / 2 - 2, y + cellH / 2 - 2, 4, 4);
                        }
                        else if (cell == 'P')
                        {
                            ParkingSpot spot = GetSpotAt(currentViewFloor, r, c);
                            bool isSelected = spot.SpotCode == highlightedSpotCode;

                            Color fill = spot.IsOccupied
                                ? Color.FromArgb(190, 38, 65)
                                : (isHover ? Color.FromArgb(16, 185, 129) : Color.FromArgb(13, 148, 102));

                            using (SolidBrush b = new SolidBrush(fill))
                                g.FillPath(b, path);

                            Color borderColor = isSelected
                                ? Color.FromArgb(56, 189, 248)
                                : (isHover ? Color.White : Color.FromArgb(60, 255, 255, 255));
                            float borderWidth = isSelected ? 2.6f : (isHover ? 1.8f : 1f);

                            using (Pen border = new Pen(borderColor, borderWidth))
                                g.DrawPath(border, path);

                            string line2 = spot.IsOccupied ? MaskPlateIfNeeded(spot.PlateNumber) : "BOŞ";
                            labels.Add(($"{spot.SpotCode}\n{line2}", rect, spotFont));
                        }
                    }
                }
            }

            // 2) ROTA (hücrelerin üstünde, yazıların altında)
            if (activePath != null && activePath.Length > 1)
            {
                int limit = Math.Min(animatedStep, activePath.Length - 1);
                using (Pen glowPen = new Pen(Color.FromArgb(70, 250, 204, 21), 8f))
                using (Pen linePen = new Pen(Color.FromArgb(235, 250, 204, 21), 3f))
                {
                    glowPen.StartCap = glowPen.EndCap = LineCap.Round;
                    linePen.StartCap = linePen.EndCap = LineCap.Round;

                    for (int i = 0; i < limit; i++)
                    {
                        Point p1 = GetCellCenter(activePath[i], padX, padY, cellW, cellH, gap);
                        Point p2 = GetCellCenter(activePath[i + 1], padX, padY, cellW, cellH, gap);
                        g.DrawLine(glowPen, p1, p2);
                        g.DrawLine(linePen, p1, p2);
                    }
                }
            }

            // 3) YAZILAR (rotanın üstünde, okunaklı)
            foreach (var (text, rect, font) in labels)
                DrawCenteredText(g, text, rect, font, Color.White);

            // 4) ARAÇ İŞARETİ (en üstte)
            if (activePath != null && activePath.Length > 1)
            {
                int limit = Math.Min(animatedStep, activePath.Length - 1);
                Point carPos = GetCellCenter(activePath[limit], padX, padY, cellW, cellH, gap);
                using (SolidBrush carBrush = new SolidBrush(Color.White))
                using (Pen carRing = new Pen(Color.FromArgb(250, 204, 21), 3f))
                {
                    g.FillEllipse(carBrush, carPos.X - 8, carPos.Y - 8, 16, 16);
                    g.DrawEllipse(carRing, carPos.X - 8, carPos.Y - 8, 16, 16);
                }
            }
        }

        private void UpdateFloorButtons()
        {
            for (int f = 0; f < TotalFloors; f++)
            {
                int floorNum = f + 1;
                int freeOnFloor = 0;
                for (int i = 0; i < spotCount; i++)
                    if (spots[i].Floor == floorNum && !spots[i].IsOccupied) freeOnFloor++;

                btnFloors[f].Text = $"KAT {floorNum} ({freeOnFloor}/20)";
                btnFloors[f].BackColor = (floorNum == currentViewFloor)
                    ? Color.FromArgb(14, 165, 233)
                    : Color.FromArgb(30, 38, 52);
            }
        }

        private void UpdateStats()
        {
            int occupied = activeVehiclesAvl.Count;
            lblTotalVal.Text = spotCount.ToString();
            lblFreeVal.Text = (spotCount - occupied).ToString();
            lblOccupiedVal.Text = occupied.ToString();

            UpdateFloorButtons();
            lblTreeStats.Text = $"AVL -> Araç: {activeVehiclesAvl.Count} | h: {activeVehiclesAvl.GetTreeHeight()} | Üye AVL: {memberDirectory.Count}";

            if (isAdminMode)
            {
                btnUndo.Text = $"GERİ AL (UNDO: {undoStack.Count})";
                btnUndo.BackColor = undoStack.Count > 0 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(51, 65, 85);

                btnRedo.Text = $"YİNELE (REDO: {redoStack.Count})";
                btnRedo.BackColor = redoStack.Count > 0 ? Color.FromArgb(13, 148, 136) : Color.FromArgb(51, 65, 85);

                lblQueueStatus.Text = $"BEKLEME KUYRUĞU: {waitingQueue.Count} ARAÇ";
                if (waitingQueue.Count == 0)
                {
                    lblQueueList.Text = "Kuyruk boş. 3 kat (60 yer) dolduğunda gelen araçlar sıraya alınır.";
                }
                else
                {
                    string[] qItems = waitingQueue.ToArray();
                    string formatted = "";
                    for (int i = 0; i < qItems.Length; i++)
                    {
                        formatted += $"[{i + 1}. {qItems[i]}]";
                        if (i < qItems.Length - 1) formatted += " -> ";
                    }
                    lblQueueList.Text = formatted;
                }
            }
            else if (currentMember != null)
            {
                Vehicle parked = activeVehiclesAvl.Search(currentMember.PlateNumber);
                if (parked != null)
                {
                    CalculateFeeDetails(parked, out double hrs, out double baseFee, out double disc, out double finalFee);
                    lblMemberInfo.Text = $"PARK HALİNDE -> {parked.SpotCode} (KAT {parked.Floor})";
                    lblMemberLiveFee.Text = $"Süre: {hrs:F1} sa | Ham: {baseFee:F0} ₺ | İndirim: -{disc:F0} ₺\nGüncel Net Tutar: {finalFee:F2} ₺";
                }
                else
                {
                    lblMemberInfo.Text = $"HOŞ GELDİNİZ, {currentMember.FullName.ToUpperInvariant()}";
                    lblMemberLiveFee.Text = $"{currentMember.PlateNumber} şu an otoparkta değil.\nYukarıdan tek tıkla park edebilir veya katları gezebilirsiniz.";
                }
            }
        }

        private Point GetCellCenter(GridPoint gp, int padX, int padY, int cellW, int cellH, int gap)
        {
            int x = padX + gp.Col * (cellW + gap) + cellW / 2;
            int y = padY + gp.Row * (cellH + gap) + cellH / 2;
            return new Point(x, y);
        }

        private void DrawCenteredText(Graphics g, string text, Rectangle rect, Font font, Color color)
        {
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush brush = new SolidBrush(color))
                g.DrawString(text, font, brush, rect, sf);
        }

        private GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private Panel CreateCardPanel(int x, int y, int w, int h)
        {
            Panel card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(45, 55, 72), 1))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Label CreateKpiCell(TableLayoutPanel table, int col, string title, string initialVal, Color accent)
        {
            Panel box = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(3),
                BackColor = Color.FromArgb(20, 25, 34)
            };
            table.Controls.Add(box, col, 0);

            Label lblTitle = new Label
            {
                Text = title,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 20,
                Padding = new Padding(6, 4, 0, 0)
            };
            box.Controls.Add(lblTitle);

            Label lblVal = new Label
            {
                Text = initialVal,
                ForeColor = accent,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Padding = new Padding(6, 0, 0, 0)
            };
            box.Controls.Add(lblVal);
            lblVal.BringToFront();
            return lblVal;
        }

        private Button CreateFlowButton(string text, Color backColor, int w, int h)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(w, h),
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(0, 0, 8, 0),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button CreateActionButton(string text, Color backColor, int x, int y, int w, int h)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }
        private static void AddRow(TableLayoutPanel t, Control c)
        {
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowCount = t.RowStyles.Count;
            t.Controls.Add(c, 0, t.RowCount - 1);
        }

        private TableLayoutPanel NewCard()
        {
            TableLayoutPanel card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 0, 10),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(45, 55, 72), 1))
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Button NewButton(string text, Color back)
        {
            Button b = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(6, 8, 6, 8),
                Margin = new Padding(0, 0, 0, 6),
                BackColor = back,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private Label MakeKpi(TableLayoutPanel parent, int col, string title, string val, Color accent)
        {
            TableLayoutPanel cell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Padding = new Padding(10, 8, 10, 8),
                Margin = new Padding(col == 0 ? 0 : 4, 0, col == 2 ? 0 : 4, 0),
                BackColor = Color.FromArgb(26, 32, 44)
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddRow(cell, new Label
            {
                Text = title,
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            });
            Label v = new Label
            {
                Text = val,
                AutoSize = true,
                ForeColor = accent,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold)
            };
            AddRow(cell, v);
            parent.Controls.Add(cell, col, 0);
            return v;
        }
        private void AddLog(string msg)
        {
            lstActivityLog.Items.Insert(0, $"{DateTime.Now:HH:mm:ss} {msg}");
        }
    }

    public class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
        }
    }
}