namespace SerwisNapraw
{
	public static class Ustawienia
	{
		public static string? SciezkaDanychNadpisana { get; private set; }

		public static bool SerwerWwwWlaczony { get; private set; } = true;

		internal static void ResetujDlaTestow()
		{
			SciezkaDanychNadpisana = null;
			SerwerWwwWlaczony = true;
		}

		public static void Wczytaj()
		{
			try
			{
				string sciezka = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ustawienia.ini");
				if (!File.Exists(sciezka)) return;

				foreach (var linia in File.ReadAllLines(sciezka))
				{
					string wiersz = linia.Trim();
					if (wiersz.Length == 0 || wiersz.StartsWith('#') || wiersz.StartsWith(';')) continue;

					int rownosc = wiersz.IndexOf('=');
					if (rownosc < 0) continue;

					string klucz = wiersz[..rownosc].Trim();
					string wartosc = wiersz[(rownosc + 1)..].Trim();

					if (string.Equals(klucz, "SciezkaDanych", StringComparison.OrdinalIgnoreCase) && wartosc.Length > 0)
					{
						SciezkaDanychNadpisana = wartosc;
					}
					else if (string.Equals(klucz, "SerwerWww", StringComparison.OrdinalIgnoreCase))
					{
						SerwerWwwWlaczony = !string.Equals(wartosc, "false", StringComparison.OrdinalIgnoreCase) && wartosc != "0";
					}
				}
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się wczytać pliku ustawienia.ini, użyto wartości domyślnych.", wyjatek);
			}
		}
	}
}
