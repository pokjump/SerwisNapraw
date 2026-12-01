using System.Text.Json;

namespace SerwisNapraw
{
	public static class SciezkiAplikacji
	{
		private static string? katalogNadpisany;

		public static string KatalogDanych
		{
			get => UtworzKatalog(katalogNadpisany ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SerwisNapraw"));
			set => katalogNadpisany = value;
		}

		public static string BazaNapraw => Path.Combine(KatalogDanych, "baza.json");
		public static string Konfiguracja => Path.Combine(KatalogDanych, "konfiguracja.json");
		public static string PlikLogu => Path.Combine(KatalogDanych, "log.txt");
		public static string KatalogPdf => UtworzKatalog(Path.Combine(KatalogDanych, "Pdf"));

		private static string UtworzKatalog(string katalog)
		{
			Directory.CreateDirectory(katalog);
			return katalog;
		}
	}

	public static class Logger
	{
		private const long MaxRozmiarBajty = 1024 * 1024;
		private static readonly object blokada = new();

		public static void Info(string wiadomosc) => Zapisz("INFO", wiadomosc, null);
		public static void Blad(string wiadomosc, Exception? wyjatek = null) => Zapisz("BŁĄD", wiadomosc, wyjatek);

		private static void Zapisz(string poziom, string wiadomosc, Exception? wyjatek)
		{
			try
			{
				lock (blokada)
				{
					var plik = new FileInfo(SciezkiAplikacji.PlikLogu);
					if (plik.Exists && plik.Length > MaxRozmiarBajty)
						File.Move(plik.FullName, Path.Combine(plik.DirectoryName!, "log.stary.txt"), overwrite: true);

					string wpis = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{poziom}] {wiadomosc}";
					if (wyjatek != null) wpis += Environment.NewLine + wyjatek;
					File.AppendAllText(plik.FullName, wpis + Environment.NewLine);
				}
			}
			catch
			{
				// logowanie nigdy nie może wywrócić aplikacji
			}
		}
	}

	/// <summary>Opcjonalny plik ustawienia.ini obok programu (SciezkaDanych=..., SerwerWww=true/false).</summary>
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
					int rownosc = wiersz.IndexOf('=');
					if (wiersz.StartsWith('#') || wiersz.StartsWith(';') || rownosc < 0) continue;

					string klucz = wiersz[..rownosc].Trim();
					string wartosc = wiersz[(rownosc + 1)..].Trim();

					if (klucz.Equals("SciezkaDanych", StringComparison.OrdinalIgnoreCase) && wartosc.Length > 0)
						SciezkaDanychNadpisana = wartosc;
					else if (klucz.Equals("SerwerWww", StringComparison.OrdinalIgnoreCase))
						SerwerWwwWlaczony = !wartosc.Equals("false", StringComparison.OrdinalIgnoreCase) && wartosc != "0";
				}
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się wczytać pliku ustawienia.ini, użyto wartości domyślnych.", wyjatek);
			}
		}
	}

	public class BazaUszkodzonaException : Exception
	{
		public string SciezkaKopii { get; }

		public BazaUszkodzonaException(string komunikat, string sciezkaKopii, Exception? wewnetrzny = null)
			: base(komunikat, wewnetrzny) => SciezkaKopii = sciezkaKopii;
	}

	public static class ObslugaDanych
	{
		private static readonly JsonSerializerOptions OpcjeSerializacji = new() { WriteIndented = true };

		public static string Serializuj<T>(T dane) => JsonSerializer.Serialize(dane, OpcjeSerializacji);

		public static void Zapisz(List<Naprawa> listaNapraw) => ZapiszAtomowo(SciezkiAplikacji.BazaNapraw, Serializuj(listaNapraw));

		/// <summary>Zapis przez plik .tmp, poprzednia wersja zostaje jako .bak.</summary>
		public static void ZapiszAtomowo(string sciezkaDocelowa, string tresc)
		{
			string tmp = sciezkaDocelowa + ".tmp";
			File.WriteAllText(tmp, tresc);

			if (File.Exists(sciezkaDocelowa)) File.Replace(tmp, sciezkaDocelowa, sciezkaDocelowa + ".bak");
			else File.Move(tmp, sciezkaDocelowa, overwrite: true);
		}

		public static List<Naprawa> Wczytaj()
		{
			string sciezka = SciezkiAplikacji.BazaNapraw;
			MigrujZeStarejLokalizacji(sciezka);
			if (!File.Exists(sciezka)) return new List<Naprawa>();

			try
			{
				return WczytajZPliku(sciezka);
			}
			catch (Exception wyjatekGlowny)
			{
				try
				{
					var zBackupu = WczytajZPliku(sciezka + ".bak");
					Logger.Blad("Główny plik bazy jest uszkodzony, przywrócono dane z kopii zapasowej.", wyjatekGlowny);
					Zapisz(zBackupu);
					return zBackupu;
				}
				catch
				{
					// brak lub uszkodzona kopia .bak, zostawiamy kopię uszkodzonego pliku
				}

				string kopia = Path.Combine(Path.GetDirectoryName(sciezka)!, $"baza.uszkodzona-{DateTime.Now:yyyyMMdd-HHmmss}.json");
				File.Copy(sciezka, kopia, overwrite: true);
				Logger.Blad("Baza danych jest uszkodzona, utworzono kopię: " + kopia, wyjatekGlowny);

				throw new BazaUszkodzonaException(
					"Baza danych jest uszkodzona i nie może zostać wczytana. Utworzono kopię pliku pod nazwą: " + Path.GetFileName(kopia),
					kopia, wyjatekGlowny);
			}
		}

		private static List<Naprawa> WczytajZPliku(string sciezka) =>
			JsonSerializer.Deserialize<List<Naprawa>>(File.ReadAllText(sciezka))
			?? throw new InvalidDataException("Deserializacja bazy napraw zwróciła null.");

		private static void MigrujZeStarejLokalizacji(string nowaSciezka)
		{
			string staraSciezka = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baza.json");
			if (staraSciezka == nowaSciezka || !File.Exists(staraSciezka) || File.Exists(nowaSciezka)) return;

			try
			{
				File.Move(staraSciezka, nowaSciezka);
				Logger.Info("Zmigrowano bazę danych ze starej lokalizacji do: " + nowaSciezka);
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się zmigrować bazy danych ze starej lokalizacji.", wyjatek);
			}
		}
	}
}
