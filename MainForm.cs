using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace OdhengExamBro;

public sealed class MainForm : Form
{
    // =========================================================================
    // PENGATURAN UTAMA (BISA LANGSUNG DIEDIT LEWAT GITHUB WEB EDITOR)
    // =========================================================================
    private const string EXAM_URL = "https://odheng.pages.dev/";
    private const string EXIT_PIN = "ODH123"; // PIN Pengawas untuk keluar (Ctrl + Shift + Q)
    private const string DEV_CREDIT = "Pengembang Aplikasi : Yoyon Sugiyono, S.Pd., M.Pd., Gr. (Kepala UPTD SDN Margantoko 2)";
    private static readonly string[] ALLOWED_HOSTS =
    {
        "odheng.pages.dev",
        "odheng-8ad21.firebaseapp.com",
        "odheng-8ad21.web.app",
        "pages.dev",
        "sdnmargantoko2.sch.id",
        "firebaseapp.com",
        "web.app",
        "googleapis.com",
        "gstatic.com",
        "firebaseio.com",
        "jsdelivr.net",
        "cdnjs.cloudflare.com"
    };
    // =========================================================================

    // Win32 Anti-Screenshot & Low-Level Keyboard Hook
    private const uint WDA_MONITOR = 0x00000001;
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public int vkCode;
        public int scanCode;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private readonly WebView2 _webView;
    private readonly Panel _topBar;
    private readonly Panel _splashPanel;
    private readonly Panel _offlinePanel;
    private readonly Label _offlineDescLabel;
    private readonly LowLevelKeyboardProc _keyboardProc;
    private IntPtr _keyboardHookId = IntPtr.Zero;
    private bool _allowExit = false;
    private bool _exitDialogOpen = false;

    public MainForm()
    {
        Text = "ODHÈNG ExamBro";
        BackColor = Color.FromArgb(15, 23, 42);
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        TopMost = true;
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(15, 23, 42)
        };

        _topBar = BuildTopKioskBar();
        _splashPanel = BuildSplashPanel();
        (_offlinePanel, _offlineDescLabel) = BuildOfflinePanel();
        _offlinePanel.Visible = false;

        // Urutan Dock WinForms: Fill dulu, lalu Top agar Top Bar selalu terlihat di atas WebView2
        Controls.Add(_webView);
        Controls.Add(_topBar);
        Controls.Add(_offlinePanel);
        Controls.Add(_splashPanel);

        _splashPanel.BringToFront();

        _keyboardProc = KeyboardHookCallback;

        Load += MainForm_Load;
        FormClosing += MainForm_FormClosing;
        FormClosed += MainForm_FormClosed;
    }

    private Panel BuildTopKioskBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(12, 4, 10, 4)
        };

        var lblBrand = new Label
        {
            Text = "ODHÈNG ExamBro v1.3  •  Mode Ujian Aman",
            ForeColor = Color.FromArgb(251, 191, 36),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 4, 0, 0)
        };

        var rightPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            BackColor = Color.Transparent
        };

        var btnReload = new Button
        {
            Text = "Muat Ulang",
            BackColor = Color.FromArgb(30, 41, 59),
            ForeColor = Color.FromArgb(226, 232, 240),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Height = 26,
            Width = 92,
            Margin = new Padding(0, 1, 8, 0),
            Cursor = Cursors.Hand
        };
        btnReload.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
        btnReload.FlatAppearance.BorderSize = 1;
        btnReload.Click += (_, _) =>
        {
            if (_webView.CoreWebView2 != null)
            {
                _webView.CoreWebView2.Reload();
            }
        };

        var btnExit = new Button
        {
            Text = "Keluar (PIN)",
            BackColor = Color.FromArgb(153, 27, 27),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Height = 26,
            Width = 96,
            Margin = new Padding(0, 1, 0, 0),
            Cursor = Cursors.Hand
        };
        btnExit.FlatAppearance.BorderSize = 0;
        btnExit.Click += (_, _) => ShowExitPinDialog();

        rightPanel.Controls.Add(btnReload);
        rightPanel.Controls.Add(btnExit);

        var bottomBorder = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 2,
            BackColor = Color.FromArgb(217, 119, 6)
        };

        bar.Controls.Add(lblBrand);
        bar.Controls.Add(rightPanel);
        bar.Controls.Add(bottomBorder);
        return bar;
    }

    private Panel BuildSplashPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(15, 23, 42)
        };

        var centerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        centerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

        var midFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = false
        };

        var titleLbl = new Label
        {
            Text = "ODHÈNG ExamBro",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 28, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 56,
            Width = 600
        };

        var subLbl = new Label
        {
            Text = "Olah Data Hasil Evaluasi Nilai Guru",
            ForeColor = Color.FromArgb(251, 191, 36),
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 32,
            Width = 600
        };

        var loadLbl = new Label
        {
            Text = "Memuat ruang ujian... (Tekan Ctrl + Shift + Q untuk keluar dengan PIN Pengawas)",
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Segoe UI", 10, FontStyle.Regular),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Height = 36,
            Width = 600,
            Margin = new Padding(0, 18, 0, 0)
        };

        var midContainer = new Panel { Dock = DockStyle.Fill };
        midFlow.Size = new Size(600, 160);
        midFlow.Controls.Add(titleLbl);
        midFlow.Controls.Add(subLbl);
        midFlow.Controls.Add(loadLbl);
        midContainer.Controls.Add(midFlow);
        midContainer.Resize += (_, _) =>
        {
            midFlow.Left = Math.Max(0, (midContainer.Width - midFlow.Width) / 2);
            midFlow.Top = Math.Max(0, (midContainer.Height - midFlow.Height) / 2);
        };

        var creditLbl = new Label
        {
            Text = DEV_CREDIT,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(16)
        };

        centerLayout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 0);
        centerLayout.Controls.Add(midContainer, 0, 1);
        centerLayout.Controls.Add(creditLbl, 0, 2);

        panel.Controls.Add(centerLayout);
        return panel;
    }

    private (Panel panel, Label descLabel) BuildOfflinePanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(15, 23, 42)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

        var box = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Size = new Size(540, 220)
        };

        var title = new Label
        {
            Text = "Koneksi Terputus",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Width = 540,
            Height = 46
        };

        var desc = new Label
        {
            Text = "Pastikan koneksi internet aktif lalu tekan tombol Muat Ulang Ujian di bawah.",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 11, FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleCenter,
            Width = 540,
            Height = 52
        };

        var btnRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            Width = 540,
            Height = 54,
            Padding = new Padding(115, 10, 0, 0)
        };

        var btnRetry = new Button
        {
            Text = "Muat Ulang Ujian",
            BackColor = Color.FromArgb(139, 30, 36),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Width = 155,
            Height = 38,
            Cursor = Cursors.Hand
        };
        btnRetry.FlatAppearance.BorderSize = 0;
        btnRetry.Click += (_, _) =>
        {
            _offlinePanel.Visible = false;
            _splashPanel.Visible = true;
            _splashPanel.BringToFront();
            if (_webView.CoreWebView2 != null)
            {
                _webView.CoreWebView2.Navigate(EXAM_URL);
            }
        };

        var btnExit = new Button
        {
            Text = "Keluar (PIN)",
            BackColor = Color.FromArgb(51, 65, 85),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Width = 135,
            Height = 38,
            Margin = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        btnExit.FlatAppearance.BorderSize = 0;
        btnExit.Click += (_, _) => ShowExitPinDialog();

        btnRow.Controls.Add(btnRetry);
        btnRow.Controls.Add(btnExit);

        box.Controls.Add(title);
        box.Controls.Add(desc);
        box.Controls.Add(btnRow);

        var midContainer = new Panel { Dock = DockStyle.Fill };
        midContainer.Controls.Add(box);
        midContainer.Resize += (_, _) =>
        {
            box.Left = Math.Max(0, (midContainer.Width - box.Width) / 2);
            box.Top = Math.Max(0, (midContainer.Height - box.Height) / 2);
        };

        var creditLbl = new Label
        {
            Text = DEV_CREDIT,
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };

        layout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 0);
        layout.Controls.Add(midContainer, 0, 1);
        layout.Controls.Add(creditLbl, 0, 2);

        panel.Controls.Add(layout);
        return (panel, desc);
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        // 1. Aktifkan Blokir Screenshot & Screen Recording (Win32)
        if (!SetWindowDisplayAffinity(Handle, WDA_EXCLUDEFROMCAPTURE))
        {
            SetWindowDisplayAffinity(Handle, WDA_MONITOR);
        }

        // 2. Aktifkan Keyboard Hook (Blokir Alt+Tab, Win, Alt+F4, PrintScreen, dll.)
        InstallKeyboardHook();

        // 3. Inisialisasi WebView2 dengan folder data lokal aman
        try
        {
            string userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ODHENG-ExamBro",
                "WebView2Data"
            );
            Directory.CreateDirectory(userDataDir);

            var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
            await _webView.EnsureCoreWebView2Async(env);

            var settings = _webView.CoreWebView2.Settings;
            settings.AreDefaultContextMenusEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.IsStatusBarEnabled = false;
            settings.IsZoomControlEnabled = false;
            settings.AreBrowserAcceleratorKeysEnabled = false;
            settings.UserAgent = $"{settings.UserAgent} ODHENG-ExamBro/1.3";

            _webView.CoreWebView2.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
            };

            // Izinkan mikrofon otomatis untuk soal Respon Audio khusus domain resmi
            _webView.CoreWebView2.PermissionRequested += (_, args) =>
            {
                bool isAllowedOrigin = false;
                if (Uri.TryCreate(args.Uri, UriKind.Absolute, out var permUri))
                {
                    string host = permUri.Host.ToLowerInvariant();
                    isAllowedOrigin = ALLOWED_HOSTS.Any(h => host == h || host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
                }

                if (isAllowedOrigin && args.PermissionKind == CoreWebView2PermissionKind.Microphone)
                {
                    args.State = CoreWebView2PermissionState.Allow;
                }
                else
                {
                    args.State = CoreWebView2PermissionState.Deny;
                }
                args.Handled = true;
            };

            _webView.CoreWebView2.NavigationStarting += (_, args) =>
            {
                if (string.IsNullOrWhiteSpace(args.Uri)) return;
                if (args.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase) ||
                    args.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri))
                {
                    string host = uri.Host.ToLowerInvariant();
                    bool allowed = ALLOWED_HOSTS.Any(h => host == h || host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
                    if (!allowed)
                    {
                        args.Cancel = true;
                    }
                }
            };

            _webView.CoreWebView2.NavigationCompleted += (_, args) =>
            {
                _splashPanel.Visible = false;
                if (!args.IsSuccess && args.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                {
                    _offlineDescLabel.Text = $"Tidak dapat memuat ruang ujian ({args.WebErrorStatus}). Pastikan internet aktif lalu klik Muat Ulang.";
                    _offlinePanel.Visible = true;
                    _offlinePanel.BringToFront();
                }
                else
                {
                    _offlinePanel.Visible = false;
                }
            };

            _webView.CoreWebView2.Navigate(EXAM_URL);
        }
        catch (Exception ex)
        {
            _splashPanel.Visible = false;
            _offlineDescLabel.Text = $"Microsoft Edge WebView2 Runtime belum siap: {ex.Message}";
            _offlinePanel.Visible = true;
            _offlinePanel.BringToFront();
        }
    }

    private void InstallKeyboardHook()
    {
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        _keyboardHookId = SetWindowsHookEx(
            WH_KEYBOARD_LL,
            _keyboardProc,
            GetModuleHandle(curModule?.ModuleName),
            0
        );
    }

    private void UninstallKeyboardHook()
    {
        if (_keyboardHookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHookId);
            _keyboardHookId = IntPtr.Zero;
        }
    }

    private static bool IsKeyPressed(Keys key) => (GetAsyncKeyState((int)key) & 0x8000) != 0;

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            var key = (Keys)kb.vkCode;
            bool alt = (kb.flags & 0x20) != 0 || IsKeyPressed(Keys.Menu);
            bool ctrl = IsKeyPressed(Keys.ControlKey) || IsKeyPressed(Keys.LControlKey) || IsKeyPressed(Keys.RControlKey);
            bool shift = IsKeyPressed(Keys.ShiftKey) || IsKeyPressed(Keys.LShiftKey) || IsKeyPressed(Keys.RShiftKey);

            // Pintasan rahasia Pengawas untuk keluar: Ctrl + Shift + Q
            if (ctrl && shift && key == Keys.Q)
            {
                BeginInvoke(ShowExitPinDialog);
                return (IntPtr)1;
            }

            // Blokir tombol Windows, PrintScreen, F12
            if (key == Keys.LWin || key == Keys.RWin || key == Keys.PrintScreen || key == Keys.F12)
            {
                return (IntPtr)1;
            }

            // Blokir Alt+Tab, Alt+Esc, Alt+F4, Ctrl+Esc
            if ((alt && (key == Keys.Tab || key == Keys.Escape || key == Keys.F4)) ||
                (ctrl && key == Keys.Escape))
            {
                return (IntPtr)1;
            }

            // Blokir pintasan DevTools & Copy/Paste/Print
            if ((ctrl && shift && (key == Keys.I || key == Keys.J || key == Keys.C)) ||
                (ctrl && (key == Keys.U || key == Keys.P || key == Keys.S)))
            {
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
    }

    private void ShowExitPinDialog()
    {
        if (_exitDialogOpen) return;
        _exitDialogOpen = true;

        try
        {
            using var dlg = new Form
            {
                Text = "Keluar ODHÈNG ExamBro",
                Size = new Size(430, 255),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen,
                MaximizeBox = false,
                MinimizeBox = false,
                TopMost = true,
                BackColor = Color.White
            };

            var lblMsg = new Label
            {
                Text = "Masukkan PIN Pengawas untuk menutup aplikasi ujian.",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(20, 18),
                Size = new Size(375, 24)
            };

            var txtPin = new TextBox
            {
                Location = new Point(20, 52),
                Size = new Size(375, 32),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                UseSystemPasswordChar = true
            };

            var lblErr = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(220, 38, 38),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(20, 88),
                Size = new Size(375, 20)
            };

            var lblCredit = new Label
            {
                Text = DEV_CREDIT,
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                Location = new Point(20, 114),
                Size = new Size(375, 34)
            };

            var btnCancel = new Button
            {
                Text = "Batal",
                Location = new Point(205, 162),
                Size = new Size(90, 34),
                DialogResult = DialogResult.Cancel
            };

            var btnOk = new Button
            {
                Text = "Keluar",
                Location = new Point(305, 162),
                Size = new Size(90, 34),
                BackColor = Color.FromArgb(139, 30, 36),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOk.FlatAppearance.BorderSize = 0;

            btnOk.Click += (_, _) =>
            {
                if (txtPin.Text.Trim().Equals(EXIT_PIN, StringComparison.OrdinalIgnoreCase))
                {
                    _allowExit = true;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                }
                else
                {
                    lblErr.Text = "PIN Pengawas salah!";
                    txtPin.Clear();
                    txtPin.Focus();
                }
            };

            dlg.Controls.AddRange(new Control[] { lblMsg, txtPin, lblErr, lblCredit, btnCancel, btnOk });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) == DialogResult.OK && _allowExit)
            {
                UninstallKeyboardHook();
                Application.Exit();
            }
        }
        finally
        {
            _exitDialogOpen = false;
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowExit)
        {
            e.Cancel = true;
            ShowExitPinDialog();
        }
    }

    private void MainForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        UninstallKeyboardHook();
    }
}
