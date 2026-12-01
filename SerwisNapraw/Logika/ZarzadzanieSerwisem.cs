using System.Text.RegularExpressions;

namespace SerwisNapraw
{
	public class KomunikatEventArgs : EventArgs
	{
		public KomunikatEventArgs(string tresc) => Tresc = tresc;
		public string Tresc { get; }
	}

	public class PytanieEventArgs : EventArgs
	{
		public PytanieEventArgs(string pytanie) => Pytanie = pytanie;
		public string Pytanie { get; }
		public bool Odpowiedz { get; set; }
	}

	/// <summary>
	/// Cała logika serwisu. Nie zna okienek: komunikaty, błędy i pytania wysyła zdarzeniami,
	/// a warstwa wyglądu (Formularze) decyduje, jak je pokazać.
	/// </summary>
	public class ZarzadzanieSerwisem
	{
		private const string PrefiksSerwisanta = "Serwisant:";

		public event EventHandler<KomunikatEventArgs>? ZglosKomunikat;
		public event EventHandler<KomunikatEventArgs>? ZglosBlad;
		public event EventHandler<PytanieEventArgs>? ZadajPytanie;
		public event EventHandler? ZmianaDanych;
		public event EventHandler<Naprawa>? ZlecenieDodane;
		public event EventHandler<Naprawa>? NaprawaRozliczona;

		private readonly List<Naprawa> bazaNapraw = new();

		public bool BladWczytywania => KomunikatBleduWczytywania != null;
		public string? KomunikatBleduWczytywania { get; }

		public ZarzadzanieSerwisem()
		{
			try
			{
				bazaNapraw = ObslugaDanych.Wczytaj();
			}
			catch (BazaUszkodzonaException wyjatek)
			{
				KomunikatBleduWczytywania = wyjatek.Message;
			}
			catch (IOException wyjatek)
			{
				KomunikatBleduWczytywania = "Nie udało się odczytać bazy danych: " + wyjatek.Message;
				Logger.Blad("Błąd wejścia/wyjścia podczas wczytywania bazy napraw.", wyjatek);
			}
		}

		private void Info(string tresc) => ZglosKomunikat?.Invoke(this, new KomunikatEventArgs(tresc));

		private bool Blad(string tresc)
		{
			ZglosBlad?.Invoke(this, new KomunikatEventArgs(tresc));
			return false;
		}

		private bool Pytaj(string pytanie)
		{
			var pyt = new PytanieEventArgs(pytanie);
			ZadajPytanie?.Invoke(this, pyt);
			return pyt.Odpowiedz;
		}

		private void Zmieniono() => ZmianaDanych?.Invoke(this, EventArgs.Empty);

		public bool Zapisz()
		{
			try
			{
				ObslugaDanych.Zapisz(bazaNapraw);
				Zmieniono();
				return true;
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się zapisać danych.", wyjatek);
				return Blad("Nie udało się zapisać danych. Sprawdź uprawnienia do pliku i spróbuj ponownie.");
			}
		}

		// ---------- Konfiguracja ----------

		public string[] DajTypySprzetu() => KonfiguracjaSystemu.DajNazwyTypow();
		public List<string> DajUsterkiDlaTypu(string typ) => KonfiguracjaSystemu.DajCzynnosci(typ);
		public List<Serwisant> DajSerwisantow() => KonfiguracjaSystemu.DajSerwisantow();
		public string NazwaSerwisu => KonfiguracjaSystemu.NazwaSerwisu;
		public string TelefonSerwisu => KonfiguracjaSystemu.TelefonSerwisu;

		public void UstawDaneSerwisu(string nazwa, string telefon)
		{
			KonfiguracjaSystemu.UstawDaneSerwisu(nazwa, telefon);
			Info("Zapisano dane serwisu.");
		}

		public void DodajNowyTypSprzetu(string nazwa)
		{
			if (string.IsNullOrWhiteSpace(nazwa)) { Blad("Nazwa typu sprzętu nie może być pusta."); return; }
			if (DajTypySprzetu().Contains(nazwa)) { Blad("Taki typ sprzętu już istnieje."); return; }

			KonfiguracjaSystemu.ZarejestrujNowyTyp(nazwa);
			Info("Pomyślnie dodano typ: " + nazwa);
			Zmieniono();
		}

		public void UsunTypSprzetu(string nazwa)
		{
			if (string.IsNullOrWhiteSpace(nazwa) || !Pytaj("Czy na pewno usunąć typ sprzętu: " + nazwa + "?")) return;

			KonfiguracjaSystemu.UsunTyp(nazwa);
			Info("Usunięto typ sprzętu: " + nazwa);
			Zmieniono();
		}

		public void DodajCzynnosc(string typ, string nazwa)
		{
			if (string.IsNullOrEmpty(typ)) { Blad("Nie wybrano typu sprzętu."); return; }
			if (string.IsNullOrWhiteSpace(nazwa)) { Blad("Nazwa czynności nie może być pusta."); return; }

			KonfiguracjaSystemu.DodajCzynnosc(typ, nazwa);
			Info("Dodano czynność do: " + typ);
			Zmieniono();
		}

		public void UsunCzynnosc(string typ, string nazwa)
		{
			if (string.IsNullOrEmpty(typ) || string.IsNullOrEmpty(nazwa) || !Pytaj("Czy usunąć czynność: " + nazwa + "?")) return;

			KonfiguracjaSystemu.UsunCzynnosc(typ, nazwa);
			Info("Usunięto czynność: " + nazwa);
			Zmieniono();
		}

		public void DodajSerwisanta(string imie, List<string> kwalifikacje)
		{
			if (string.IsNullOrWhiteSpace(imie)) { Blad("Imię i nazwisko serwisanta jest wymagane."); return; }
			if (kwalifikacje.Count == 0) { Blad("Serwisant musi posiadać przynajmniej jedną kwalifikację."); return; }
			if (!KonfiguracjaSystemu.DodajSerwisantaObiekt(new Serwisant(imie) { Kwalifikacje = kwalifikacje }))
			{
				Blad("Serwisant o takim imieniu i nazwisku już istnieje.");
				return;
			}

			Info("Zarejestrowano nowego serwisanta.");
			Zmieniono();
		}

		public void UsunSerwisanta(string imie)
		{
			var s = DajSerwisantow().FirstOrDefault(x => x.Imie == imie);
			if (s == null || !Pytaj("Czy na pewno usunąć serwisanta: " + imie + "?")) return;

			KonfiguracjaSystemu.UsunSerwisanta(s);
			Info("Usunięto serwisanta z systemu.");
			Zmieniono();
		}

		// ---------- Zlecenia ----------

		private static string TypSprzetu(Naprawa n) => n.Urzadzenie?.NazwaTypu ?? "Nieznany";

		private static bool JestAktywnaDlaSerwisanta(Naprawa n, Serwisant s) => !n.CzyZakonczona && n.Wykonawca?.Imie == s.Imie;

		public List<Naprawa> PobierzAktywne() => bazaNapraw.Where(n => !n.CzyZakonczona).ToList();

		public List<Naprawa> PobierzAktywneDlaSerwisanta(Serwisant s) => bazaNapraw.Where(n => JestAktywnaDlaSerwisanta(n, s)).ToList();

		public Naprawa? ZnajdzPoId(Guid id) => bazaNapraw.FirstOrDefault(n => n.Id == id);

		public void WyswietlSzczegolyNaprawy(Naprawa naprawa) => Info(naprawa.PobierzSzczegoly());

		public List<Naprawa> PrzeszukajHistorie(bool zakonczone, bool aktywne, string tekst)
		{
			string szukaj = tekst ?? "";
			bool Pasuje(string? pole) => (pole ?? "").Contains(szukaj, StringComparison.OrdinalIgnoreCase);

			return bazaNapraw
				.Where(n => n.CzyZakonczona ? zakonczone : aktywne)
				.Where(n => szukaj == "" || Pasuje(n.Kod) || Pasuje(n.Urzadzenie?.Model)
					|| Pasuje(n.Wlasciciel?.ImieNazwisko) || Pasuje(n.Urzadzenie?.NumerSeryjny))
				.ToList();
		}

		/// <summary>Czynności standardowe dla typu sprzętu, zaznaczone jeśli występują w opisie zlecenia.</summary>
		public Dictionary<string, bool> PrzygotujCzynnosciDoWeryfikacji(Naprawa naprawa)
		{
			string opis = naprawa.OpisUsterki ?? "";
			return DajUsterkiDlaTypu(TypSprzetu(naprawa)).ToDictionary(u => u, u => opis.Contains(u));
		}

		public void DodajZlecenie(NoweZlecenieDane dane)
		{
			if (string.IsNullOrWhiteSpace(dane.Model)) { Blad("Musisz podać model urządzenia!"); return; }
			if (string.IsNullOrWhiteSpace(dane.NumerSeryjny)) { Blad("Numer seryjny jest wymagany!"); return; }

			string nip = "";
			if (dane.CzyFirma)
			{
				if (string.IsNullOrWhiteSpace(dane.Imie)) { Blad("Dla firmy wymagana jest nazwa i NIP."); return; }
				nip = (dane.Nip ?? "").Replace("-", "").Trim();
				if (!CzyNipPoprawny(nip)) { Blad("Nieprawidłowy numer NIP."); return; }
			}
			else if (string.IsNullOrWhiteSpace(dane.Imie) || string.IsNullOrWhiteSpace(dane.Nazwisko))
			{
				Blad("Podaj imię i nazwisko klienta.");
				return;
			}

			string? telefon = ZnormalizujTelefon(dane.Telefon);
			if (telefon == null) { Blad("Nieprawidłowy numer telefonu."); return; }

			string opis = string.Join(", ", dane.Czynnosci.Where(c => !string.IsNullOrWhiteSpace(c)));
			if (!string.IsNullOrWhiteSpace(dane.Uwagi))
				opis = opis == "" ? dane.Uwagi.Trim() : opis + " | Uwagi: " + dane.Uwagi;

			if (string.IsNullOrWhiteSpace(opis) || opis.Length < 3)
			{
				Blad("Opis usterki jest wymagany - zaznacz przynajmniej jedną czynność lub wpisz opis w polu \"Uwagi / opis\".");
				return;
			}

			Sprzet? sprzet = KonfiguracjaSystemu.StworzSprzet(dane.Typ);
			if (sprzet == null) { Blad("Błąd krytyczny: Nieznany typ sprzętu."); return; }
			sprzet.Model = dane.Model;
			sprzet.NumerSeryjny = dane.NumerSeryjny;

			Serwisant? wykonawca = WybierzSerwisanta(dane.Typ);
			if (wykonawca == null) Info("Uwaga: brak dostępnych serwisantów - zlecenie przyjęto bez przypisania wykonawcy.");

			var naprawa = new Naprawa
			{
				Kod = WygenerujKodZlecenia(),
				Urzadzenie = sprzet,
				Wlasciciel = new Klient
				{
					ImieNazwisko = dane.CzyFirma ? dane.Imie : dane.Imie + " " + dane.Nazwisko,
					Telefon = telefon,
					CzyFirma = dane.CzyFirma,
					Nip = nip
				},
				Wykonawca = wykonawca,
				OpisUsterki = opis,
				Data = DateTime.Now
			};
			bazaNapraw.Add(naprawa);

			if (Zapisz())
			{
				Info("Zlecenie przyjęte. Numer: " + naprawa.Kod);
				ZlecenieDodane?.Invoke(this, naprawa);
			}
		}

		/// <summary>Kolejny numer w bieżącym roku, np. 0007/2026.</summary>
		private string WygenerujKodZlecenia()
		{
			string sufiks = "/" + DateTime.Now.Year;
			return (bazaNapraw.Count(n => n.Kod.EndsWith(sufiks, StringComparison.Ordinal)) + 1).ToString("D4") + sufiks;
		}

		/// <summary>Najmniej obciążony serwisant z kwalifikacją do typu (a gdy nikt jej nie ma, najmniej obciążony w ogóle).</summary>
		private Serwisant? WybierzSerwisanta(string typSprzetu)
		{
			var wszyscy = DajSerwisantow();
			var wykwalifikowani = wszyscy.Where(s => s.Kwalifikacje.Contains(typSprzetu)).ToList();
			var kandydaci = wykwalifikowani.Count > 0 ? wykwalifikowani : wszyscy;

			return kandydaci.OrderBy(s => bazaNapraw.Count(n => JestAktywnaDlaSerwisanta(n, s))).FirstOrDefault();
		}

		private static bool CzyNipPoprawny(string nip)
		{
			if (!Regex.IsMatch(nip, @"^\d{10}$")) return false;

			int[] wagi = { 6, 5, 7, 2, 3, 4, 5, 6, 7 };
			int kontrolna = wagi.Select((w, i) => w * (nip[i] - '0')).Sum() % 11;
			return kontrolna != 10 && kontrolna == nip[9] - '0';
		}

		/// <summary>Akceptuje 9 cyfr lub 48 + 9 cyfr (spacje, myślniki i + są pomijane). Zwraca null dla złego numeru.</summary>
		private static string? ZnormalizujTelefon(string telefon)
		{
			string oczyszczony = (telefon ?? "").Replace(" ", "").Replace("-", "").TrimStart('+');
			return Regex.IsMatch(oczyszczony, @"^(48)?\d{9}$") ? oczyszczony : null;
		}

		public void RozliczNaprawe(Naprawa naprawa, decimal robocizna, decimal czesci, string opisCzesci, string czynnosci)
		{
			if (robocizna < 0 || czesci < 0) { Blad("Koszty nie mogą być ujemne."); return; }
			if (czesci > 0 && string.IsNullOrWhiteSpace(opisCzesci)) { Blad("Podaj wykaz użytych części."); return; }
			if (robocizna == 0 && !Pytaj("Zamykasz zlecenie z kosztem robocizny 0 zł. Kontynuować?")) return;

			naprawa.OpisUsterki = czynnosci.TrimEnd(',', ' ');
			UstawKoszty(naprawa, robocizna, czesci, opisCzesci);
			naprawa.CzyZakonczona = true;
			naprawa.DataZakonczenia = DateTime.Now;

			if (Zapisz())
			{
				Info("Zlecenie zamknięte.");
				NaprawaRozliczona?.Invoke(this, naprawa);
			}
		}

		public bool EdytujZlecenie(Naprawa naprawa, string opisUsterki, decimal robocizna, decimal czesci, string opisCzesci)
		{
			if (robocizna < 0 || czesci < 0) return Blad("Koszty nie mogą być ujemne.");
			if (string.IsNullOrWhiteSpace(opisUsterki)) return Blad("Opis usterki nie może być pusty.");

			naprawa.OpisUsterki = opisUsterki.Trim();
			UstawKoszty(naprawa, robocizna, czesci, opisCzesci);

			if (!Zapisz()) return false;
			Info("Zaktualizowano zlecenie " + naprawa.Kod + ".");
			return true;
		}

		private static void UstawKoszty(Naprawa naprawa, decimal robocizna, decimal czesci, string opisCzesci)
		{
			naprawa.KosztRobocizny = robocizna;
			naprawa.KosztCzesci = czesci;
			naprawa.UzyteCzesciOpis = string.IsNullOrWhiteSpace(opisCzesci) ? "Brak" : opisCzesci;
		}

		/// <summary>Notatka dopisana z podglądu w przeglądarce (sieć LAN).</summary>
		public bool DodajNotatkeWWW(Guid id, string tresc)
		{
			var naprawa = ZnajdzPoId(id);
			if (naprawa == null || string.IsNullOrWhiteSpace(tresc)) return false;

			naprawa.OpisUsterki += $"\n[{DateTime.Now:dd.MM.yyyy HH:mm}] (dopisano przez przeglądarkę): {tresc.Trim()}";
			return Zapisz();
		}

		// ---------- Statystyki ----------

		/// <summary>
		/// Liczba zleceń w każdym miesiącu roku. Kategoria: "Nowe", nazwa typu sprzętu (wg daty przyjęcia),
		/// "Zakończone" albo "Serwisant:Imię" (wg daty zakończenia).
		/// </summary>
		public Dictionary<int, int> DajDaneWykresu(int rok, string kategoria)
		{
			var wynik = Enumerable.Range(1, 12).ToDictionary(m => m, _ => 0);
			bool wgZakonczenia = kategoria == "Zakończone" || kategoria.StartsWith(PrefiksSerwisanta);

			foreach (var n in bazaNapraw)
			{
				if (wgZakonczenia)
				{
					if (!n.CzyZakonczona || n.DataZakonczenia?.Year != rok) continue;
					if (kategoria == "Zakończone" || n.Wykonawca?.Imie == kategoria[PrefiksSerwisanta.Length..])
						wynik[n.DataZakonczenia.Value.Month]++;
				}
				else if (n.Data.Year == rok && (kategoria == "Nowe" || TypSprzetu(n) == kategoria))
				{
					wynik[n.Data.Month]++;
				}
			}
			return wynik;
		}
	}
}
