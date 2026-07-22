using System;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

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
            if (Ustawienia.SciezkaDanychNadpisana != null)
            {
                SciezkiAplikacji.KatalogDanych = Ustawienia.SciezkaDanychNadpisana;
            }

            WczytajKonfiguracje();

            Application.Run(new Form1());
        }

        private static void WczytajKonfiguracje()
        {
            if (!KonfiguracjaSystemu.Wczytaj())
            {
                KonfiguracjaSystemu.Zapisz();
            }
        }

        private static void ObslugaWyjatkuWatku(object? sender, System.Threading.ThreadExceptionEventArgs e)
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
