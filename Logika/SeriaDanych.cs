using System.Drawing;

namespace SerwisNapraw
{
	public class SeriaDanych
	{
		public string Nazwa { get; set; } = "";
		public bool CzyAktywna { get; set; }
		public Color Kolor { get; set; }
		public string KluczKategorii { get; set; } = "";
	}
}