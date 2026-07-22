using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SerwisNapraw
{
	public class KonfiguracjaZapis
	{
		public List<string> TypyNiestandardowe { get; set; } = new List<string>();
		public Dictionary<string, List<string>> Usterki { get; set; } = new Dictionary<string, List<string>>();
		public List<Serwisant> Serwisanci { get; set; } = new List<Serwisant>();
		public string NazwaSerwisu { get; set; } = "";
		public string TelefonSerwisu { get; set; } = "";
	}

	public static class KonfiguracjaSystemu
	{
		private static readonly JsonSerializerOptions OpcjeSerializacji = new JsonSerializerOptions { WriteIndented = true };

		private static Dictionary<string, Func<Sprzet>> fabrykaSprzetu = new Dictionary<string, Func<Sprzet>>();
		private static HashSet<string> typyNiestandardowe = new HashSet<string>();
		private static Dictionary<string, List<string>> usterkiDlaTypu = new Dictionary<string, List<string>>();
		private static List<Serwisant> dostepniSerwisanci = new List<Serwisant>();
		private static string nazwaSerwisu = "";
		private static string telefonSerwisu = "";

		public static string NazwaSerwisu => nazwaSerwisu;
		public static string TelefonSerwisu => telefonSerwisu;

		public static void UstawDaneSerwisu(string nazwa, string telefon)
		{
			nazwaSerwisu = (nazwa ?? "").Trim();
			telefonSerwisu = (telefon ?? "").Trim();
			Zapisz();
		}

		public static void ZarejestrujNowyTyp(string nazwa)
		{
			if (!fabrykaSprzetu.ContainsKey(nazwa))
			{
				fabrykaSprzetu.Add(nazwa, () => new SprzetGeneryczny(nazwa));
				typyNiestandardowe.Add(nazwa);
				InicjalizujListeUsterek(nazwa);
				Zapisz();
			}
		}

		private static void InicjalizujListeUsterek(string nazwa)
		{
			if (!usterkiDlaTypu.ContainsKey(nazwa))
			{
				usterkiDlaTypu.Add(nazwa, new List<string>());
			}
		}

		public static void UsunTyp(string nazwa)
		{
			if (fabrykaSprzetu.ContainsKey(nazwa))
			{
				fabrykaSprzetu.Remove(nazwa);
				usterkiDlaTypu.Remove(nazwa);
				typyNiestandardowe.Remove(nazwa);
				Zapisz();
			}
		}

		public static void DodajSerwisanta(string imie, params string[] kwalifikacje)
		{
			var s = new Serwisant(imie);
			foreach (var k in kwalifikacje) s.Kwalifikacje.Add(k);
			dostepniSerwisanci.Add(s);
		}

		public static bool DodajSerwisantaObiekt(Serwisant s)
		{
			if (dostepniSerwisanci.Any(x => x.Imie == s.Imie))
			{
				return false;
			}

			dostepniSerwisanci.Add(s);
			Zapisz();
			return true;
		}

		public static void UsunSerwisanta(Serwisant s)
		{
			var doUsuniecia = dostepniSerwisanci.FirstOrDefault(x => x.Imie == s.Imie);
			if (doUsuniecia != null)
			{
				dostepniSerwisanci.Remove(doUsuniecia);
				Zapisz();
			}
		}

		public static void DodajCzynnosc(string typ, string nazwa)
		{
			if (usterkiDlaTypu.ContainsKey(typ))
			{
				if (!usterkiDlaTypu[typ].Contains(nazwa))
				{
					usterkiDlaTypu[typ].Add(nazwa);
					Zapisz();
				}
			}
		}

		public static void UsunCzynnosc(string typ, string nazwa)
		{
			if (usterkiDlaTypu.ContainsKey(typ))
			{
				usterkiDlaTypu[typ].Remove(nazwa);
				Zapisz();
			}
		}

		public static string[] DajNazwyTypow()
		{
			return fabrykaSprzetu.Keys.ToArray();
		}

		public static Sprzet? StworzSprzet(string nazwa)
		{
			if (fabrykaSprzetu.ContainsKey(nazwa))
			{
				return fabrykaSprzetu[nazwa]();
			}
			return null;
		}

		public static List<Serwisant> DajSerwisantow()
		{
			return new List<Serwisant>(dostepniSerwisanci);
		}

		public static List<string> DajCzynnosci(string typ)
		{
			if (usterkiDlaTypu.ContainsKey(typ))
			{
				return new List<string>(usterkiDlaTypu[typ]);
			}
			return new List<string>();
		}

		internal static void ResetujDlaTestow()
		{
			fabrykaSprzetu.Clear();
			typyNiestandardowe.Clear();
			usterkiDlaTypu.Clear();
			dostepniSerwisanci.Clear();
			nazwaSerwisu = "";
			telefonSerwisu = "";
		}

		public static bool Wczytaj()
		{
			string sciezka = SciezkiAplikacji.Konfiguracja;
			if (!File.Exists(sciezka))
			{
				return false;
			}

			try
			{
				string zawartosc = File.ReadAllText(sciezka);
				var dane = JsonSerializer.Deserialize<KonfiguracjaZapis>(zawartosc);
				if (dane == null)
				{
					return false;
				}

				foreach (var typ in dane.TypyNiestandardowe)
				{
					if (!fabrykaSprzetu.ContainsKey(typ))
					{
						fabrykaSprzetu.Add(typ, () => new SprzetGeneryczny(typ));
						typyNiestandardowe.Add(typ);
						InicjalizujListeUsterek(typ);
					}
				}

				foreach (var wpis in dane.Usterki)
				{
					usterkiDlaTypu[wpis.Key] = new List<string>(wpis.Value);
				}

				dostepniSerwisanci = new List<Serwisant>(dane.Serwisanci);
				nazwaSerwisu = dane.NazwaSerwisu ?? "";
				telefonSerwisu = dane.TelefonSerwisu ?? "";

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
					TypyNiestandardowe = typyNiestandardowe.ToList(),
					Usterki = usterkiDlaTypu.ToDictionary(w => w.Key, w => new List<string>(w.Value)),
					Serwisanci = dostepniSerwisanci,
					NazwaSerwisu = nazwaSerwisu,
					TelefonSerwisu = telefonSerwisu
				};

				string json = JsonSerializer.Serialize(dane, OpcjeSerializacji);
				ObslugaDanych.ZapiszAtomowo(SciezkiAplikacji.Konfiguracja, json);
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się zapisać konfiguracji.", wyjatek);
			}
		}
	}
}
