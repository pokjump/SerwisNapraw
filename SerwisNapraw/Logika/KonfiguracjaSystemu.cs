using System.Text.Json;

namespace SerwisNapraw
{
	/// <summary>Format pliku konfiguracja.json.</summary>
	public class KonfiguracjaZapis
	{
		public List<string> TypyNiestandardowe { get; set; } = new();
		public Dictionary<string, List<string>> Usterki { get; set; } = new();
		public List<Serwisant> Serwisanci { get; set; } = new();
		public string NazwaSerwisu { get; set; } = "";
		public string TelefonSerwisu { get; set; } = "";
	}

	/// <summary>Typy sprzętu (z listą czynności), serwisanci i dane serwisu. Każda zmiana od razu trafia na dysk.</summary>
	public static class KonfiguracjaSystemu
	{
		private static readonly Dictionary<string, List<string>> czynnosciDlaTypu = new();
		private static List<Serwisant> serwisanci = new();

		public static string NazwaSerwisu { get; private set; } = "";
		public static string TelefonSerwisu { get; private set; } = "";

		public static string[] DajNazwyTypow() => czynnosciDlaTypu.Keys.ToArray();
		public static List<string> DajCzynnosci(string typ) => czynnosciDlaTypu.TryGetValue(typ, out var lista) ? new(lista) : new();
		public static List<Serwisant> DajSerwisantow() => new(serwisanci);
		public static Sprzet? StworzSprzet(string typ) => czynnosciDlaTypu.ContainsKey(typ) ? new SprzetGeneryczny(typ) : null;

		public static void UstawDaneSerwisu(string nazwa, string telefon)
		{
			NazwaSerwisu = (nazwa ?? "").Trim();
			TelefonSerwisu = (telefon ?? "").Trim();
			Zapisz();
		}

		public static void ZarejestrujNowyTyp(string nazwa)
		{
			if (czynnosciDlaTypu.TryAdd(nazwa, new List<string>())) Zapisz();
		}

		public static void UsunTyp(string nazwa)
		{
			if (czynnosciDlaTypu.Remove(nazwa)) Zapisz();
		}

		public static void DodajCzynnosc(string typ, string nazwa)
		{
			if (czynnosciDlaTypu.TryGetValue(typ, out var lista) && !lista.Contains(nazwa))
			{
				lista.Add(nazwa);
				Zapisz();
			}
		}

		public static void UsunCzynnosc(string typ, string nazwa)
		{
			if (czynnosciDlaTypu.TryGetValue(typ, out var lista))
			{
				lista.Remove(nazwa);
				Zapisz();
			}
		}

		public static bool DodajSerwisantaObiekt(Serwisant s)
		{
			if (serwisanci.Any(x => x.Imie == s.Imie)) return false;

			serwisanci.Add(s);
			Zapisz();
			return true;
		}

		public static void UsunSerwisanta(Serwisant s)
		{
			if (serwisanci.RemoveAll(x => x.Imie == s.Imie) > 0) Zapisz();
		}

		internal static void ResetujDlaTestow()
		{
			czynnosciDlaTypu.Clear();
			serwisanci.Clear();
			NazwaSerwisu = "";
			TelefonSerwisu = "";
		}

		public static bool Wczytaj()
		{
			string sciezka = SciezkiAplikacji.Konfiguracja;
			if (!File.Exists(sciezka)) return false;

			try
			{
				var dane = JsonSerializer.Deserialize<KonfiguracjaZapis>(File.ReadAllText(sciezka));
				if (dane == null) return false;

				foreach (var typ in dane.TypyNiestandardowe)
					czynnosciDlaTypu.TryAdd(typ, new List<string>(dane.Usterki.GetValueOrDefault(typ) ?? new()));

				serwisanci = new List<Serwisant>(dane.Serwisanci);
				NazwaSerwisu = dane.NazwaSerwisu ?? "";
				TelefonSerwisu = dane.TelefonSerwisu ?? "";
				return true;
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się wczytać konfiguracji, zostaną użyte wartości domyślne.", wyjatek);
				return false;
			}
		}

		public static void Zapisz()
		{
			try
			{
				var dane = new KonfiguracjaZapis
				{
					TypyNiestandardowe = czynnosciDlaTypu.Keys.ToList(),
					Usterki = czynnosciDlaTypu.ToDictionary(w => w.Key, w => new List<string>(w.Value)),
					Serwisanci = serwisanci,
					NazwaSerwisu = NazwaSerwisu,
					TelefonSerwisu = TelefonSerwisu
				};
				ObslugaDanych.ZapiszAtomowo(SciezkiAplikacji.Konfiguracja, ObslugaDanych.Serializuj(dane));
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się zapisać konfiguracji.", wyjatek);
			}
		}
	}
}
