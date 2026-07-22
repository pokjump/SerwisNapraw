using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("SerwisNapraw.Tests")]

namespace SerwisNapraw
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += ObslugaWyjatkuWatku;
            AppDomain.CurrentDomain.UnhandledException += ObslugaWyjatkuDomeny;

            Ustawienia.Wczytaj();
            ZastosujSciezkeDanych();

            WczytajKonfiguracje();

            Application.Run(new Form1());
        }

        private static void ZastosujSciezkeDanych()
        {
            if (Ustawienia.SciezkaDanychNadpisana == null) return;

            try
            {
                Directory.CreateDirectory(Ustawienia.SciezkaDanychNadpisana);
                SciezkiAplikacji.KatalogDanych = Ustawienia.SciezkaDanychNadpisana;
            }
            catch (Exception wyjatek)
            {
                Logger.Blad("Nieprawidłowa ścieżka danych w ustawienia.ini, użyto domyślnej lokalizacji.", wyjatek);
            }
        }

        private static void WczytajKonfiguracje()
        {
            if (!KonfiguracjaSystemu.Wczytaj())
            {
                KonfiguracjaSystemu.Zapisz();
            }
        }

        private static void ObslugaWyjatkuWatku(object? sender, ThreadExceptionEventArgs e)
        {
            Logger.Blad("Nieobsłużony wyjątek wątku UI.", e.Exception);
            MessageBox.Show("Wystąpił nieoczekiwany błąd. Szczegóły zapisano w dzienniku zdarzeń.", "Błąd",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void ObslugaWyjatkuDomeny(object? sender, UnhandledExceptionEventArgs e)
        {
            Logger.Blad("Nieobsłużony wyjątek domeny aplikacji.", e.ExceptionObject as Exception);
        }
    }
}
