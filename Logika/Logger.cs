using System;
using System.IO;

namespace SerwisNapraw
{
	public static class Logger
	{
		private const long MaxRozmiarBajty = 1024 * 1024;
		private static readonly object blokada = new object();

		public static void Info(string wiadomosc) => Zapisz("INFO", wiadomosc, null);

		public static void Blad(string wiadomosc, Exception? wyjatek = null) => Zapisz("BŁĄD", wiadomosc, wyjatek);

		private static void Zapisz(string poziom, string wiadomosc, Exception? wyjatek)
		{
			try
			{
				lock (blokada)
				{
					string sciezka = SciezkiAplikacji.PlikLogu;
					ObrocJesliZbytDuzy(sciezka);

					string wpis = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{poziom}] {wiadomosc}";
					if (wyjatek != null)
					{
						wpis += Environment.NewLine + wyjatek;
					}

					File.AppendAllText(sciezka, wpis + Environment.NewLine);
				}
			}
			catch
			{
				// Logowanie nigdy nie może wywrócić aplikacji.
			}
		}

		private static void ObrocJesliZbytDuzy(string sciezka)
		{
			var plik = new FileInfo(sciezka);
			if (plik.Exists && plik.Length > MaxRozmiarBajty)
			{
				string stary = Path.Combine(plik.DirectoryName!, "log.stary.txt");
				File.Copy(sciezka, stary, overwrite: true);
				File.Delete(sciezka);
			}
		}
	}
}
