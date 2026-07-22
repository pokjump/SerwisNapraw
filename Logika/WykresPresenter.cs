namespace SerwisNapraw
{
	public class WykresPresenter
	{
		private ZarzadzanieSerwisem serwis;
		private List<Color> kolory = new List<Color>
		{
			Color.Blue, Color.Green, Color.Orange, Color.Red, Color.Purple, Color.Brown,
			Color.Teal, Color.Magenta, Color.Olive, Color.Navy, Color.Maroon, Color.DarkCyan
		};

		public List<SeriaDanych> Serie { get; private set; }

		public WykresPresenter(ZarzadzanieSerwisem z)
		{
			serwis = z;
			Serie = new List<SeriaDanych>();
			Inicjalizuj();
		}

		private void Inicjalizuj()
		{
			Dodaj("Nowe zlecenia", kolory[0], "Nowe", true);
			Dodaj("Zakończone (ogółem)", kolory[1], "Zakończone", false);

			int idx = 2;
			foreach (var typ in serwis.DajTypySprzetu())
			{
				Dodaj(typ, kolory[idx % kolory.Count], typ, false);
				idx++;
			}

			foreach (var s in serwis.DajSerwisantow())
			{
				Dodaj("Zakończone: " + s.Imie, kolory[idx % kolory.Count], "Serwisant:" + s.Imie, false);
				idx++;
			}
		}

		private void Dodaj(string nazwa, Color k, string klucz, bool aktywne)
		{
			Serie.Add(new SeriaDanych
			{
				Nazwa = nazwa,
				Kolor = k,
				KluczKategorii = klucz,
				CzyAktywna = aktywne
			});
		}

		public Dictionary<SeriaDanych, Dictionary<int, int>> PobierzDane(int rok)
		{
			var wynik = new Dictionary<SeriaDanych, Dictionary<int, int>>();
			foreach (var s in Serie)
			{
				if (s.CzyAktywna)
				{
					var dane = serwis.DajDaneWykresu(rok, s.KluczKategorii);
					wynik.Add(s, dane);
				}
			}
			return wynik;
		}
	}
}