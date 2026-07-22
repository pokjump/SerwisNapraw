namespace SerwisNapraw
{
	public class SprzetGeneryczny : Sprzet
	{
		public string NazwaTypuWlasna { get; set; } = "Nieznany";

		public SprzetGeneryczny()
		{
		}

		public SprzetGeneryczny(string nazwa)
		{
			NazwaTypuWlasna = nazwa;
		}

		public override string NazwaTypu => NazwaTypuWlasna;
	}
}
