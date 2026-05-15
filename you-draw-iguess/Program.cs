using System;
using System.Windows.Forms;
using YouDrawIGuess.Forms;

namespace YouDrawIGuess
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); // 这里必须创建并运行 MainForm
        }
    }
}