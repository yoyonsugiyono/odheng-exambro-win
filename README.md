# ODHÈNG ExamBro Windows v1.2 (.EXE via GitHub Actions)

Aplikasi Exam Browser resmi untuk **Windows 10 / Windows 11 (64-bit)** bagi ekosistem **ODHÈNG CBT** (`https://odheng.pages.dev/`) tanpa perlu menginstal Visual Studio.

**Pengembang Aplikasi :** Yoyon Sugiyono, S.Pd., M.Pd., Gr. (Kepala UPTD SDN Margantoko 2)

## Fitur Keamanan
- **Terverifikasi Otomatis:** Mengirim User-Agent `ODHENG-ExamBro/1.1` sehingga lolos kebijakan *Wajib ODHÈNG ExamBro*.
- **Mode Kiosk Layar Penuh:** Menutupi taskbar Windows dan selalu di depan (*Always on Top*).
- **Anti-Screenshot & Anti-Screen Recording:** Memanfaatkan Win32 `SetWindowDisplayAffinity` (layar tampil hitam saat dicoba *PrintScreen*, *Snipping Tool*, atau OBS).
- **Blokir Pintasan Berbahaya:** Menonaktifkan `Alt+Tab`, `Alt+F4`, tombol `Windows`, `F12`, klik kanan, serta memblokir tautan di luar domain ODHÈNG & Firebase.
- **Keluar Khusus Pengawas:** Klik tombol **`Keluar (PIN)`** di pojok kanan atas atau tekan **`Ctrl + Shift + Q`**, lalu masukkan **PIN Pengawas** (bawaan: `ODH123`).

## Cara Build .EXE di GitHub (Gratis)
1. Buat repositori baru di GitHub (misal `odheng-exambro-win`).
2. Ekstrak file ZIP ini dan unggah seluruh isi folder (termasuk folder `.github`) ke repositori GitHub Anda.
3. (Opsional) Ubah `EXAM_URL` atau `EXIT_PIN` langsung di file `MainForm.cs` melalui editor web GitHub.
4. Buka tab **Actions** di GitHub → pilih workflow **Build ODHENG ExamBro Windows EXE** → klik **Run workflow**.
5. Tunggu ~1–2 menit hingga centang hijau, lalu unduh **ODHENG-ExamBro-Windows-EXE** di bagian **Artifacts** paling bawah.
6. Ekstrak hasil unduhan dan bagikan `ODHENG-ExamBro.exe` ke komputer lab / laptop Windows siswa (langsung klik ganda tanpa perlu instalasi tambahan).
