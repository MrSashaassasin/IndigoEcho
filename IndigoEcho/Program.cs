using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace IndigoEcho
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string? screenshotPath = null;
            string scene = "menu";
            bool runTests = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--tests":
                        runTests = true;
                        break;
                    case "--screenshot":
                        if (i + 1 < args.Length) screenshotPath = args[++i];
                        break;
                    case "--scene":
                        if (i + 1 < args.Length) scene = args[++i];
                        break;
                }
            }

            if (runTests)
                return RunTestsCli();

            Application.Run(screenshotPath != null
                ? new GameForm(screenshotPath, scene)
                : new GameForm());
            return 0;
        }

        /// <summary>Запуск юнит-тестов из командной строки: IndigoEcho.exe --tests</summary>
        private static int RunTestsCli()
        {
            string results = TestRunner.RunAllTests();

            try
            {
                string outPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test_results.txt");
                File.WriteAllText(outPath, results, new UTF8Encoding(false));
            }
            catch { /* вывод в файл не должен влиять на код возврата */ }

            int passed = TestRunner.Passed;
            int failed = TestRunner.Failed;
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine($"Пройдено: {passed}, провалено: {failed}");
            return failed == 0 ? 0 : 1;
        }
    }
}
