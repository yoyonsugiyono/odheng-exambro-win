using System;
using System.Threading;
using System.Windows.Forms;

namespace OdhengExamBro;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, "ODHENG_ExamBro_Windows_SingleInstance", out bool isNewInstance);
        if (!isNewInstance)
        {
            MessageBox.Show(
                "ODHÈNG ExamBro sudah sedang berjalan.",
                "ODHÈNG ExamBro",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
