using System.Text.Json;

namespace SerwisNapraw
{
	public class BazaUszkodzonaException : Exception
	{
		public string SciezkaKopii { get; }

		public BazaUszkodzonaException(string komunikat, string sciezkaKopii, Exception? wewnetrzny = null)
			: base(komunikat, wewnetrzny)
		{
			SciezkaKopii = sciezkaKopii;
		}
	}

	public static class ObslugaDanych
	{
		private static readonly JsonSerializerOptions OpcjeSerializacji = new JsonSerializerOptions { WriteIndented = true };

		private static string SciezkaDoPliku => SciezkiAplikacji.BazaNapraw;

		public static void Zapisz(List<Naprawa> listaNapraw)
		{
			string zawartosc = JsonSerializer.Serialize(listaNapraw, OpcjeSerializacji);
			ZapiszAtomowo(SciezkaDoPliku, zawartosc);
		}

		public static void ZapiszAtomowo(string sciezkaDocelowa, string tresc)
		{
			string tmp = sciezkaDocelowa + ".tmp";
			string bak = sciezkaDocelowa + ".bak";

			File.WriteAllText(tmp, tresc);

			if (File.Exists(sciezkaDocelowa))
			{
				File.Replace(tmp, sciezkaDocelowa, bak);
			}
			else
			{
				File.Move(tmp, sciezkaDocelowa, overwrite: true);
			}
		}

		public static List<Naprawa> Wczytaj()
		{
			MigrujZeStarejLokalizacji();

			string sciezka = SciezkaDoPliku;
			if (!File.Exists(sciezka))
			{
				return new List<Naprawa>();
			}

			try
			{
				return WczytajZPliku(sciezka);
			}
			catch (Exception wyjatekGlowny)
			{
				string bak = sciezka + ".bak";
				if (File.Exists(bak))
				{
					try
					{
						var zBackupu = WczytajZPliku(bak);
						Logger.Blad("Główny plik bazy jest uszkodzony, przywrócono dane z kopii zapasowej.", wyjatekGlowny);
						Zapisz(zBackupu);
						return zBackupu;
					}
					catch
					{
					}
				}

				string kopia = Path.Combine(Path.GetDirectoryName(sciezka)!, $"baza.uszkodzona-{DateTime.Now:yyyyMMdd-HHmmss}.json");
				File.Copy(sciezka, kopia, overwrite: true);
				Logger.Blad("Baza danych jest uszkodzona, utworzono kopię: " + kopia, wyjatekGlowny);

				throw new BazaUszkodzonaException(
					"Baza danych jest uszkodzona i nie może zostać wczytana. Utworzono kopię pliku pod nazwą: " + Path.GetFileName(kopia),
					kopia, wyjatekGlowny);
			}
		}

		private static List<Naprawa> WczytajZPliku(string sciezka)
		{
			string zawartosc = File.ReadAllText(sciezka);
			var wynik = JsonSerializer.Deserialize<List<Naprawa>>(zawartosc);
			if (wynik == null)
			{
				throw new InvalidDataException("Deserializacja bazy napraw zwróciła null.");
			}
			return wynik;
		}

		private static void MigrujZeStarejLokalizacji()
		{
			string staraSciezka = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baza.json");
			string nowaSciezka = SciezkaDoPliku;

			if (staraSciezka != nowaSciezka && File.Exists(staraSciezka) && !File.Exists(nowaSciezka))
			{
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
}
