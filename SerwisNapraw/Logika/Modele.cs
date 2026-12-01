using System.Text.Json.Serialization;

namespace SerwisNapraw
{
	// Komputer, Monitor, Drukarka i Telefon zostają tylko po to, żeby dało się wczytać bazy ze starszych wersji.
	[JsonDerivedType(typeof(Komputer), typeDiscriminator: "komputer")]
	[JsonDerivedType(typeof(Monitor), typeDiscriminator: "monitor")]
	[JsonDerivedType(typeof(Drukarka), typeDiscriminator: "drukarka")]
	[JsonDerivedType(typeof(Telefon), typeDiscriminator: "telefon")]
	[JsonDerivedType(typeof(SprzetGeneryczny), typeDiscriminator: "generyczny")]
	public abstract class Sprzet
	{
		public string Model { get; set; } = "";
		public string NumerSeryjny { get; set; } = "";

		[JsonIgnore]
		public abstract string NazwaTypu { get; }
	}

	public class Komputer : Sprzet { public override string NazwaTypu => "Komputer"; }
	public class Monitor : Sprzet { public override string NazwaTypu => "Monitor"; }
	public class Drukarka : Sprzet { public override string NazwaTypu => "Drukarka"; }
	public class Telefon : Sprzet { public override string NazwaTypu => "Telefon"; }

	public class SprzetGeneryczny : Sprzet
	{
		public SprzetGeneryczny() { }
		public SprzetGeneryczny(string nazwa) => NazwaTypuWlasna = nazwa;

		public string NazwaTypuWlasna { get; set; } = "Nieznany";
		public override string NazwaTypu => NazwaTypuWlasna;
	}

	public class Klient
	{
		public string ImieNazwisko { get; set; } = "";
		public string Telefon { get; set; } = "";
		public string Nip { get; set; } = "";
		public bool CzyFirma { get; set; }

		public override string ToString() => CzyFirma ? $"{ImieNazwisko} (NIP: {Nip})" : ImieNazwisko;
	}

	public class Serwisant
	{
		public Serwisant() { }
		public Serwisant(string imie) => Imie = imie;

		public string Imie { get; set; } = "";
		public List<string> Kwalifikacje { get; set; } = new();

		public override string ToString() => Imie;
	}

	public class NoweZlecenieDane
	{
		public string Typ { get; set; } = "";
		public string Model { get; set; } = "";
		public string NumerSeryjny { get; set; } = "";
		public string Imie { get; set; } = "";
		public string Nazwisko { get; set; } = "";
		public string Telefon { get; set; } = "";
		public bool CzyFirma { get; set; }
		public string Nip { get; set; } = "";
		public List<string> Czynnosci { get; set; } = new();
		public string Uwagi { get; set; } = "";
	}

	public class Naprawa
	{
		private const string Kreska = "----------------------------------";

		public Guid Id { get; set; } = Guid.NewGuid();
		public string Kod { get; set; } = "";

		public Sprzet? Urzadzenie { get; set; }
		public Serwisant? Wykonawca { get; set; }
		public Klient? Wlasciciel { get; set; }

		public decimal KosztRobocizny { get; set; }
		public decimal KosztCzesci { get; set; }
		public string UzyteCzesciOpis { get; set; } = "Brak";

		public string OpisUsterki { get; set; } = "";
		public bool CzyZakonczona { get; set; }

		public DateTime Data { get; set; }
		public DateTime? DataZakonczenia { get; set; }

		public decimal DajCeneRazem() => KosztRobocizny + KosztCzesci;

		public override string ToString()
		{
			string kod = string.IsNullOrEmpty(Kod) ? "" : $"[{Kod}] ";
			string stan = CzyZakonczona ? "ZAKOŃCZONA" : "W TOKU";
			return $"{kod}{Data.ToShortDateString()} | {Urzadzenie?.Model ?? "---"} | {Wlasciciel?.ImieNazwisko ?? "---"} | {stan}";
		}

		public string PobierzSzczegoly()
		{
			var linie = new List<string>
			{
				"NR ZLECENIA: " + (string.IsNullOrEmpty(Kod) ? "---" : Kod),
				"KLIENT: " + (Wlasciciel?.ImieNazwisko ?? "Brak"),
				"TELEFON: " + (Wlasciciel?.Telefon ?? "Brak")
			};
			if (Wlasciciel is { CzyFirma: true }) linie.Add("NIP: " + Wlasciciel.Nip);

			linie.Add($"SPRZĘT: {Urzadzenie?.Model ?? "---"} (SN: {Urzadzenie?.NumerSeryjny ?? "---"})");
			linie.Add("USTERKA: " + OpisUsterki);
			linie.Add("SERWISANT: " + (Wykonawca?.Imie ?? "Brak"));
			linie.Add(Kreska);
			linie.Add("DATA PRZYJĘCIA: " + Data);
			linie.Add("DATA ZAKOŃCZENIA: " + (DataZakonczenia?.ToString() ?? "---"));

			if (CzyZakonczona)
			{
				linie.Add(Kreska);
				linie.Add("ROZLICZENIE:");
				linie.Add($"   Robocizna: {KosztRobocizny:N2} PLN");
				linie.Add($"   Części:    {KosztCzesci:N2} PLN");
				linie.Add("   UZYTE CZĘŚCI: " + UzyteCzesciOpis);
				linie.Add($"   RAZEM:     {DajCeneRazem():N2} PLN");
			}
			else
			{
				linie.Add("STATUS: W trakcie naprawy");
			}

			return string.Join("\n", linie);
		}
	}
}
