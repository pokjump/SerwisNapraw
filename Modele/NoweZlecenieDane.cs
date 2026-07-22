using System.Collections.Generic;

namespace SerwisNapraw
{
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
		public List<string> Czynnosci { get; set; } = new List<string>();
		public string Uwagi { get; set; } = "";
	}
}
