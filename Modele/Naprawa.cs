using System;
using System.Text;

namespace SerwisNapraw
{
	public class Naprawa
	{
		public Guid Id { get; set; } = Guid.NewGuid();
		public string Kod { get; set; } = "";

		public Sprzet? Urzadzenie { get; set; }
		public Serwisant? Wykonawca { get; set; }
		public Klient? Wlasciciel { get; set; }

		public decimal KosztRobocizny { get; set; }
		public decimal KosztCzesci { get; set; }
		public string UzyteCzesciOpis { get; set; } = "Brak";

		public string OpisUsterki { get; set; } = "";
		public bool CzyZakonczona { get; set; } = false;

		public DateTime Data { get; set; }
		public DateTime? DataZakonczenia { get; set; } = null;

		public decimal DajCeneRazem()
		{
			return KosztRobocizny + KosztCzesci;
		}

		public override string ToString()
		{
			string stan = CzyZakonczona ? "ZAKOŃCZONA" : "W TOKU";
			string klient = Wlasciciel?.ImieNazwisko ?? "---";
			string model = Urzadzenie?.Model ?? "---";
			string kod = string.IsNullOrEmpty(Kod) ? "" : $"[{Kod}] ";

			return $"{kod}{Data.ToShortDateString()} | {model} | {klient} | {stan}";
		}

		public string PobierzSzczegoly()
		{
			string dataZakonczeniaTekst = DataZakonczenia.HasValue ? DataZakonczenia.Value.ToString() : "---";

			var sb = new StringBuilder();
			sb.Append("NR ZLECENIA: ").Append(string.IsNullOrEmpty(Kod) ? "---" : Kod).Append('\n');
			sb.Append("KLIENT: ").Append(Wlasciciel?.ImieNazwisko ?? "Brak").Append('\n');
			sb.Append("TELEFON: ").Append(Wlasciciel?.Telefon ?? "Brak").Append('\n');

			if (Wlasciciel != null && Wlasciciel.CzyFirma)
			{
				sb.Append("NIP: ").Append(Wlasciciel.Nip).Append('\n');
			}

			sb.Append("SPRZĘT: ").Append(Urzadzenie?.Model ?? "---").Append(" (SN: ").Append(Urzadzenie?.NumerSeryjny ?? "---").Append(")\n");
			sb.Append("USTERKA: ").Append(OpisUsterki).Append('\n');
			sb.Append("SERWISANT: ").Append(Wykonawca?.Imie ?? "Brak").Append('\n');
			sb.Append("----------------------------------\n");
			sb.Append("DATA PRZYJĘCIA: ").Append(Data).Append('\n');
			sb.Append("DATA ZAKOŃCZENIA: ").Append(dataZakonczeniaTekst).Append('\n');

			if (CzyZakonczona)
			{
				sb.Append("----------------------------------\n");
				sb.Append("ROZLICZENIE:\n");
				sb.Append("   Robocizna: ").Append(KosztRobocizny.ToString("N2")).Append(" PLN\n");
				sb.Append("   Części:    ").Append(KosztCzesci.ToString("N2")).Append(" PLN\n");
				sb.Append("   UZYTE CZĘŚCI: ").Append(UzyteCzesciOpis).Append('\n');
				sb.Append("   RAZEM:     ").Append(DajCeneRazem().ToString("N2")).Append(" PLN");
			}
			else
			{
				sb.Append("STATUS: W trakcie naprawy");
			}

			return sb.ToString();
		}
	}
}
