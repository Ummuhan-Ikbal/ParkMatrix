# ParkMatrix — Üniversite Kampüs Otoparkı Yönetim Sistemi

İstanbul Medeniyet Üniversitesi Bilgisayar Mühendisliği Bölümü final projesi kapsamında geliştirilmiş **.NET 8.0 Windows Forms** masaüstü uygulaması.

- **Hazırlayan:** Ümmühan İkbal Ş.
- **Demo Videosu:** https://youtu.be/WeGnCY5WtZY

## Öne Çıkan Özellikler
- **Ünvan ve Numara Doğrulaması:** 8 haneli kurum/okul numarası (`MA`, `ME`, `MM`, `MO`, `MG` + 6 rakam) ile giriş ve rol kontrolü.
- **Açık ve Kapalı Otopark Ayrımı:** 3 katlı kapalı otoparkta (1. kat akademisyen/engelli + taşma, 2. kat memur, 3. kat öğrenci/ziyaretçi) ve 50 araçlık açık otoparkta yönlendirme.
- **Şifremi Unuttum:** Kayıtlı kurum numarasına 6 haneli doğrulama kodu üretme.
- **Rezervasyon Sistemi:** `RZ` + 6 haneli kod, 1–4 saatlik süre, 24 saat ileri sınır, 15 dakika tolerans ve simüle saatle (`btnTimeSkip`) otomatik iptal.
- **Ziyaretçi Kartları ve Fişler:** `GuestPassTable`, çıkış fişi penceresi ve sıralama/arama raporları.

## Veri Yapıları ve Algoritmalar
- `AvlTree` & `MemberAvlTree`: Aktif araç ve üye kayıtları
- `Trie`: Plaka ön ek önerileri
- `ParkingGraph`: A\* rota ve kat maliyeti hesabı
- `GuestPassTable`: Ziyaretçi kartı hash tablosu
- `ReservationMinHeap` & `ReservationManager`: Tolerans dolumu ve çakışma kontrolü
- `QuickSort`, `MergeSort`, `BinarySearchByReceiptId`: Geçmiş fiş sıralama ve arama

## Çalıştırma
1. Depoyu klonla veya zip'ten çıkar.
2. `ParkMatrix.csproj` dosyasını Visual Studio ile aç.
3. Eski CSV çakışması varsa `bin` / `Data` kalıntılarını temizleyip **F5** ile çalıştır.
4. Kalıcı veriler `Data/` altında (`members.csv`, `active_vehicles.csv`, `history.csv`, `guest_passes.csv`, `reservations.csv`) tutulur.
