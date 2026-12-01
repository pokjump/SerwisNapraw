namespace SerwisNapraw
{
	internal static class Program
	{
		[STAThread]
		static void Main()
		{
			ApplicationConfiguration.Initialize();

			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			Application.ThreadException += (s, e) =>
			{
				Logger.Blad("Nieobsłużony wyjątek wątku UI.", e.Exception);
				MessageBox.Show("Wystąpił nieoczekiwany błąd. Szczegóły zapisano w dzienniku zdarzeń.", "Błąd",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
			};
			AppDomain.CurrentDomain.UnhandledException += (s, e) =>
				Logger.Blad("Nieobsłużony wyjątek domeny aplikacji.", e.ExceptionObject as Exception);

			Ustawienia.Wczytaj();
			if (Ustawienia.SciezkaDanychNadpisana != null)
			{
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

			if (!KonfiguracjaSystemu.Wczytaj()) KonfiguracjaSystemu.Zapisz();

			Application.Run(new Form1());
		}
	}
}
