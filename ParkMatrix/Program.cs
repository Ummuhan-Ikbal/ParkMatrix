namespace ParkMatrix
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Beklenmeyen bir hata oluştu:\n" + e.Exception.Message,
                                "ParkMatrix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            bool again;
            do
            {
                Form1 main = new Form1();      // kurucu önce giriş ekranını gösterir
                Application.Run(main);
                again = main.SwitchAccountRequested;
                main.Dispose();
            } while (again);
        }
    }
}