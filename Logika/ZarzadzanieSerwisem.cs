using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SerwisNapraw
{
	public class KomunikatEventArgs : EventArgs
	{
		public string Tresc { get; }
		public KomunikatEventArgs(string tresc)
		{
			Tresc = tresc;
		}
	}

	public class PytanieEventArgs : EventArgs
	{
		public string Pytanie { get; }
		public bool Odpowiedz { get; set; }
		public PytanieEventArgs(string pytanie)
		{
			Pytanie = pytanie;
		}
	}

	public class ZarzadzanieSerwisem
	{
		private const string PrefiksSerwisanta = "Serwisant:";

		public event EventHandler<KomunikatEventArgs>? ZglosKomunikat;
		public event EventHandler<KomunikatEventArgs>? ZglosBlad;
		public event EventHandler<PytanieEventArgs>? ZadajPytanie;
		public event EventHandler? ZmianaDanych;
		public event EventHandler<Naprawa>? ZlecenieDodane;
		public event EventHandler<Naprawa>? NaprawaRozliczona;

		private List<Naprawa> bazaNapraw;

		public bool BladWczytywania { get; private set; }
		public string? KomunikatBleduWczytywania { get; private set; }

		public ZarzadzanieSerwisem()
		{
			try
			{
				bazaNapraw = ObslugaDanych.Wczytaj();
			}
			catch (BazaUszkodzonaException wyjatek)
			{
				bazaNapraw = new List<Naprawa>();
				BladWczytywania = true;
				KomunikatBleduWczytywania = wyjatek.Message;
			}
			catch (IOException wyjatek)
			{
				bazaNapraw = new List<Naprawa>();
				BladWczytywania = true;
				KomunikatBleduWczytywania = "Nie udało się odczytać bazy danych: " + wyjatek.Message;
				Logger.Blad("Błąd wejścia/wyjścia podczas wczytywania bazy napraw.", wyjatek);
			}
		}

		public bool Zapisz()
		{
			try
			{
				ObslugaDanych.Zapisz(bazaNapraw);
				ZmianaDanych?.Invoke(this, EventArgs.Empty);
				return true;
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się zapisać danych.", wyjatek);
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nie udało się zapisać danych. Sprawdź uprawnienia do pliku i spróbuj ponownie."));
				return false;
			}
		}

		public string[] DajTypySprzetu() => KonfiguracjaSystemu.DajNazwyTypow();

		public List<string> DajUsterkiDlaTypu(string typ) => KonfiguracjaSystemu.DajCzynnosci(typ);

		public string NazwaSerwisu => KonfiguracjaSystemu.NazwaSerwisu;

		public string TelefonSerwisu => KonfiguracjaSystemu.TelefonSerwisu;

		public void UstawDaneSerwisu(string nazwa, string telefon)
		{
			KonfiguracjaSystemu.UstawDaneSerwisu(nazwa, telefon);
			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Zapisano dane serwisu."));
		}

		public void DodajNowyTypSprzetu(string nazwa)
		{
			if (string.IsNullOrWhiteSpace(nazwa))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nazwa typu sprzętu nie może być pusta."));
				return;
			}

			if (KonfiguracjaSystemu.DajNazwyTypow().Contains(nazwa))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Taki typ sprzętu już istnieje."));
				return;
			}

			KonfiguracjaSystemu.ZarejestrujNowyTyp(nazwa);
			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Pomyślnie dodano typ: " + nazwa));
			ZmianaDanych?.Invoke(this, EventArgs.Empty);
		}

		public void UsunTypSprzetu(string nazwa)
		{
			if (string.IsNullOrWhiteSpace(nazwa)) return;

			var pyt = new PytanieEventArgs("Czy na pewno usunąć typ sprzętu: " + nazwa + "?");
			ZadajPytanie?.Invoke(this, pyt);
			if (!pyt.Odpowiedz) return;

			KonfiguracjaSystemu.UsunTyp(nazwa);
			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Usunięto typ sprzętu: " + nazwa));
			ZmianaDanych?.Invoke(this, EventArgs.Empty);
		}

		public void DodajCzynnosc(string typ, string nazwa)
		{
			if (string.IsNullOrEmpty(typ))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nie wybrano typu sprzętu."));
				return;
			}
			if (string.IsNullOrWhiteSpace(nazwa))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nazwa czynności nie może być pusta."));
				return;
			}

			KonfiguracjaSystemu.DodajCzynnosc(typ, nazwa);
			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Dodano czynność do: " + typ));
			ZmianaDanych?.Invoke(this, EventArgs.Empty);
		}

		public void UsunCzynnosc(string typ, string nazwa)
		{
			if (string.IsNullOrEmpty(typ) || string.IsNullOrEmpty(nazwa)) return;

			var pyt = new PytanieEventArgs("Czy usunąć czynność: " + nazwa + "?");
			ZadajPytanie?.Invoke(this, pyt);
			if (!pyt.Odpowiedz) return;

			KonfiguracjaSystemu.UsunCzynnosc(typ, nazwa);
			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Usunięto czynność: " + nazwa));
			ZmianaDanych?.Invoke(this, EventArgs.Empty);
		}

		public void DodajSerwisanta(string imie, List<string> kwalifikacje)
		{
			if (string.IsNullOrWhiteSpace(imie))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Imię i nazwisko serwisanta jest wymagane."));
				return;
			}

			if (kwalifikacje == null || kwalifikacje.Count == 0)
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Serwisant musi posiadać przynajmniej jedną kwalifikację."));
				return;
			}

			Serwisant s = new Serwisant(imie);
			s.Kwalifikacje = kwalifikacje;

			if (!KonfiguracjaSystemu.DodajSerwisantaObiekt(s))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Serwisant o takim imieniu i nazwisku już istnieje."));
				return;
			}

			ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Zarejestrowano nowego serwisanta."));
			ZmianaDanych?.Invoke(this, EventArgs.Empty);
		}

		public void UsunSerwisanta(string imie)
		{
			var s = KonfiguracjaSystemu.DajSerwisantow().FirstOrDefault(x => x.Imie == imie);
			if (s != null)
			{
				var pyt = new PytanieEventArgs("Czy na pewno usunąć serwisanta: " + imie + "?");
				ZadajPytanie?.Invoke(this, pyt);
				if (!pyt.Odpowiedz) return;

				KonfiguracjaSystemu.UsunSerwisanta(s);
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Usunięto serwisanta z systemu."));
				ZmianaDanych?.Invoke(this, EventArgs.Empty);
			}
		}

		public string RozpoznajTypSprzetu(Sprzet? sprzet)
		{
			if (sprzet == null) return "Nieznany";
			return sprzet.NazwaTypu;
		}

		public Dictionary<string, bool> PrzygotujCzynnosciDoWeryfikacji(Naprawa naprawa)
		{
			var wynik = new Dictionary<string, bool>();
			string typ = RozpoznajTypSprzetu(naprawa.Urzadzenie);
			var standardowe = DajUsterkiDlaTypu(typ);
			string opis = naprawa.OpisUsterki ?? "";

			foreach (var usterka in standardowe)
			{
				wynik.Add(usterka, opis.Contains(usterka));
			}
			return wynik;
		}

		public List<Naprawa> PobierzAktywne() => bazaNapraw.Where(n => !n.CzyZakonczona).ToList();

		public List<Naprawa> PobierzAktywneDlaSerwisanta(Serwisant s)
		{
			return bazaNapraw.Where(n => !n.CzyZakonczona && n.Wykonawca != null && n.Wykonawca.Imie == s.Imie).ToList();
		}

		public List<Naprawa> PrzeszukajHistorie(bool zakonczone, bool aktywne, string tekst)
		{
			string szukaj = tekst ?? "";

			return bazaNapraw
				.Where(n => (n.CzyZakonczona && zakonczone) || (!n.CzyZakonczona && aktywne))
				.Where(n => string.IsNullOrEmpty(szukaj)
					|| (n.Urzadzenie?.Model ?? "").Contains(szukaj, StringComparison.OrdinalIgnoreCase)
					|| (n.Wlasciciel?.ImieNazwisko ?? "").Contains(szukaj, StringComparison.OrdinalIgnoreCase)
					|| (n.Urzadzenie?.NumerSeryjny ?? "").Contains(szukaj, StringComparison.OrdinalIgnoreCase))
				.ToList();
		}

		public void WyswietlSzczegolyNaprawy(Naprawa naprawa)
		{
			if (naprawa != null)
			{
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs(naprawa.PobierzSzczegoly()));
			}
		}

		public void DodajZlecenie(NoweZlecenieDane dane)
		{
			if (string.IsNullOrWhiteSpace(dane.Model))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Musisz podać model urządzenia!"));
				return;
			}
			if (string.IsNullOrWhiteSpace(dane.NumerSeryjny))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Numer seryjny jest wymagany!"));
				return;
			}

			string nip = "";
			if (dane.CzyFirma)
			{
				if (string.IsNullOrWhiteSpace(dane.Imie))
				{
					ZglosBlad?.Invoke(this, new KomunikatEventArgs("Dla firmy wymagana jest nazwa i NIP."));
					return;
				}

				nip = (dane.Nip ?? "").Replace("-", "").Trim();
				if (!CzyNipPoprawny(nip))
				{
					ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nieprawidłowy numer NIP."));
					return;
				}
			}
			else
			{
				if (string.IsNullOrWhiteSpace(dane.Imie) || string.IsNullOrWhiteSpace(dane.Nazwisko))
				{
					ZglosBlad?.Invoke(this, new KomunikatEventArgs("Podaj imię i nazwisko klienta."));
					return;
				}
			}

			if (!SprobujZnormalizowacTelefon(dane.Telefon, out string telefonZnormalizowany))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Nieprawidłowy numer telefonu."));
				return;
			}

			string czynnosci = string.Join(", ", dane.Czynnosci.Where(c => !string.IsNullOrWhiteSpace(c)));
			string opis = czynnosci;
			if (!string.IsNullOrWhiteSpace(dane.Uwagi))
			{
				opis = string.IsNullOrWhiteSpace(opis) ? dane.Uwagi.Trim() : opis + " | Uwagi: " + dane.Uwagi;
			}

			if (string.IsNullOrWhiteSpace(opis) || opis.Length < 3)
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Opis usterki jest wymagany - zaznacz przynajmniej jedną czynność lub wpisz opis w polu \"Uwagi / opis\"."));
				return;
			}

			Sprzet? sprzet = KonfiguracjaSystemu.StworzSprzet(dane.Typ);
			if (sprzet == null)
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Błąd krytyczny: Nieznany typ sprzętu."));
				return;
			}

			sprzet.Model = dane.Model;
			sprzet.NumerSeryjny = dane.NumerSeryjny;

			Klient k = new Klient { Telefon = telefonZnormalizowany, CzyFirma = dane.CzyFirma };
			if (dane.CzyFirma) { k.ImieNazwisko = dane.Imie; k.Nip = nip; }
			else { k.ImieNazwisko = dane.Imie + " " + dane.Nazwisko; k.Nip = ""; }

			Serwisant? wykonawca = WybierzSerwisanta(dane.Typ);
			if (wykonawca == null)
			{
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Uwaga: brak dostępnych serwisantów - zlecenie przyjęto bez przypisania wykonawcy."));
			}

			var nowaNaprawa = new Naprawa
			{
				Kod = WygenerujKodZlecenia(),
				Urzadzenie = sprzet,
				Wlasciciel = k,
				Wykonawca = wykonawca,
				OpisUsterki = opis,
				Data = DateTime.Now
			};
			bazaNapraw.Add(nowaNaprawa);

			if (Zapisz())
			{
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Zlecenie przyjęte. Numer: " + nowaNaprawa.Kod));
				ZlecenieDodane?.Invoke(this, nowaNaprawa);
			}
		}

		private string WygenerujKodZlecenia()
		{
			string sufiks = "/" + DateTime.Now.Year;
			int numer = bazaNapraw.Count(n => n.Kod.EndsWith(sufiks, StringComparison.Ordinal)) + 1;
			return numer.ToString("D4") + sufiks;
		}

		private Serwisant? WybierzSerwisanta(string typSprzetu)
		{
			var wszyscy = KonfiguracjaSystemu.DajSerwisantow();
			if (wszyscy.Count == 0) return null;

			var wykwalifikowani = wszyscy.Where(s => s.Kwalifikacje.Contains(typSprzetu)).ToList();
			var kandydaci = wykwalifikowani.Count > 0 ? wykwalifikowani : wszyscy;

			return kandydaci.OrderBy(s => PobierzAktywneDlaSerwisanta(s).Count).First();
		}

		private static bool CzyNipPoprawny(string nip)
		{
			if (!Regex.IsMatch(nip, @"^\d{10}$")) return false;

			int[] wagi = { 6, 5, 7, 2, 3, 4, 5, 6, 7 };
			int suma = 0;
			for (int i = 0; i < 9; i++)
			{
				suma += (nip[i] - '0') * wagi[i];
			}

			int kontrolna = suma % 11;
			if (kontrolna == 10) return false;

			return kontrolna == (nip[9] - '0');
		}

		private static bool SprobujZnormalizowacTelefon(string telefon, out string wynik)
		{
			wynik = "";
			if (string.IsNullOrWhiteSpace(telefon)) return false;

			string oczyszczony = telefon.Replace(" ", "").Replace("-", "").TrimStart('+');

			if (Regex.IsMatch(oczyszczony, @"^\d{9}$") || Regex.IsMatch(oczyszczony, @"^48\d{9}$"))
			{
				wynik = oczyszczony;
				return true;
			}

			return false;
		}

		public void RozliczNaprawe(Naprawa naprawa, decimal robocizna, decimal czesci, string opisCzesci, string czynnosci)
		{
			if (naprawa == null) return;
			if (robocizna < 0 || czesci < 0)
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Koszty nie mogą być ujemne."));
				return;
			}
			if (czesci > 0 && string.IsNullOrWhiteSpace(opisCzesci))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Podaj wykaz użytych części."));
				return;
			}
			if (robocizna == 0)
			{
				var pyt = new PytanieEventArgs("Zamykasz zlecenie z kosztem robocizny 0 zł. Kontynuować?");
				ZadajPytanie?.Invoke(this, pyt);
				if (!pyt.Odpowiedz) return;
			}

			naprawa.OpisUsterki = czynnosci.TrimEnd(',', ' ');
			naprawa.KosztRobocizny = robocizna;
			naprawa.KosztCzesci = czesci;
			naprawa.UzyteCzesciOpis = string.IsNullOrWhiteSpace(opisCzesci) ? "Brak" : opisCzesci;
			naprawa.CzyZakonczona = true;
			naprawa.DataZakonczenia = DateTime.Now;

			if (Zapisz())
			{
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Zlecenie zamknięte."));
				NaprawaRozliczona?.Invoke(this, naprawa);
			}
		}

		public bool EdytujZlecenie(Naprawa naprawa, string opisUsterki, decimal robocizna, decimal czesci, string opisCzesci)
		{
			if (naprawa == null) return false;
			if (robocizna < 0 || czesci < 0)
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Koszty nie mogą być ujemne."));
				return false;
			}
			if (string.IsNullOrWhiteSpace(opisUsterki))
			{
				ZglosBlad?.Invoke(this, new KomunikatEventArgs("Opis usterki nie może być pusty."));
				return false;
			}

			naprawa.OpisUsterki = opisUsterki.Trim();
			naprawa.KosztRobocizny = robocizna;
			naprawa.KosztCzesci = czesci;
			naprawa.UzyteCzesciOpis = string.IsNullOrWhiteSpace(opisCzesci) ? "Brak" : opisCzesci;

			if (Zapisz())
			{
				ZglosKomunikat?.Invoke(this, new KomunikatEventArgs("Zaktualizowano zlecenie " + naprawa.Kod + "."));
				return true;
			}
			return false;
		}

		public List<Naprawa> DajWszystkie() => bazaNapraw.ToList();

		public Naprawa? ZnajdzPoId(Guid id) => bazaNapraw.FirstOrDefault(n => n.Id == id);

		public bool DodajNotatkeWWW(Guid id, string tresc)
		{
			var naprawa = ZnajdzPoId(id);
			if (naprawa == null || string.IsNullOrWhiteSpace(tresc)) return false;

			naprawa.OpisUsterki += $"\n[{DateTime.Now:dd.MM.yyyy HH:mm}] (dopisano przez przeglądarkę): {tresc.Trim()}";
			return Zapisz();
		}

		public Dictionary<string, int> DajStatystykiSerwisantow()
		{
			return bazaNapraw
				.Where(n => n.CzyZakonczona && n.Wykonawca != null)
				.GroupBy(n => n.Wykonawca!.Imie)
				.ToDictionary(g => g.Key, g => g.Count());
		}

		public Dictionary<string, int> DajStatystykiSprzetu()
		{
			return bazaNapraw
				.GroupBy(n => RozpoznajTypSprzetu(n.Urzadzenie))
				.ToDictionary(g => g.Key, g => g.Count());
		}

		public Dictionary<int, int> DajDaneWykresu(int rok, string kategoria)
		{
			var w = new Dictionary<int, int>();
			for (int i = 1; i <= 12; i++) w[i] = 0;

			bool liczoneZDatyZakonczenia = kategoria == "Zakończone" || kategoria.StartsWith(PrefiksSerwisanta);

			foreach (var n in bazaNapraw)
			{
				if (liczoneZDatyZakonczenia)
				{
					if (!n.CzyZakonczona || !n.DataZakonczenia.HasValue || n.DataZakonczenia.Value.Year != rok) continue;

					int m = n.DataZakonczenia.Value.Month;
					if (kategoria == "Zakończone") w[m]++;
					else if (n.Wykonawca?.Imie == kategoria[PrefiksSerwisanta.Length..]) w[m]++;
				}
				else
				{
					if (n.Data.Year != rok) continue;

					int m = n.Data.Month;
					if (kategoria == "Nowe") w[m]++;
					else if (RozpoznajTypSprzetu(n.Urzadzenie) == kategoria) w[m]++;
				}
			}
			return w;
		}

		public List<Serwisant> DajSerwisantow() => KonfiguracjaSystemu.DajSerwisantow();
	}
}
