using Xunit;

namespace SerwisNapraw.Tests
{
	public class WalidacjaZleceniaTests : IDisposable
	{
		private readonly string katalogTymczasowy;
		private readonly ZarzadzanieSerwisem serwis;

		public WalidacjaZleceniaTests()
		{
			katalogTymczasowy = Path.Combine(Path.GetTempPath(), "SerwisNapraw.Tests_" + Guid.NewGuid());
			SciezkiAplikacji.KatalogDanych = katalogTymczasowy;

			KonfiguracjaSystemu.ResetujDlaTestow();
			KonfiguracjaSystemu.ZarejestrujNowyTyp("Komputer");
			KonfiguracjaSystemu.DodajSerwisantaObiekt(new Serwisant("Jan Testowy") { Kwalifikacje = new List<string> { "Komputer" } });

			serwis = new ZarzadzanieSerwisem();
		}

		public void Dispose()
		{
			if (Directory.Exists(katalogTymczasowy))
			{
				Directory.Delete(katalogTymczasowy, true);
			}
		}

		private static NoweZlecenieDane PodstawoweDane() => new NoweZlecenieDane
		{
			Typ = "Komputer",
			Model = "Testowy",
			NumerSeryjny = "SN123",
			Telefon = "600100200",
			Czynnosci = new List<string> { "Diagnostyka" }
		};

		[Theory]
		[InlineData("5260001246", true)]  // poprawna suma kontrolna
		[InlineData("1234567890", false)] // zła suma kontrolna
		[InlineData("123456789", false)]  // tylko 9 cyfr
		public void DodajZlecenie_WalidujeNipDlaFirmy(string nip, bool oczekiwanySukces)
		{
			bool sukces = false;
			serwis.ZlecenieDodane += (s, e) => sukces = true;

			var dane = PodstawoweDane();
			dane.CzyFirma = true;
			dane.Imie = "Firma Testowa";
			dane.Nip = nip;

			serwis.DodajZlecenie(dane);

			Assert.Equal(oczekiwanySukces, sukces);
		}

		[Theory]
		[InlineData("600100200", true)]
		[InlineData("48600100200", true)]
		[InlineData("+48 600-100-200", true)]
		[InlineData("6001002000", false)]
		[InlineData("123", false)]
		public void DodajZlecenie_WalidujeTelefon(string telefon, bool oczekiwanySukces)
		{
			bool sukces = false;
			serwis.ZlecenieDodane += (s, e) => sukces = true;

			var dane = PodstawoweDane();
			dane.Imie = "Jan";
			dane.Nazwisko = "Kowalski";
			dane.Telefon = telefon;

			serwis.DodajZlecenie(dane);

			Assert.Equal(oczekiwanySukces, sukces);
		}

		[Fact]
		public void DodajZlecenie_AkceptujeOpisWpisanyTylkoWPoluUwagi()
		{
			bool sukces = false;
			serwis.ZlecenieDodane += (s, e) => sukces = true;

			var dane = PodstawoweDane();
			dane.Imie = "Jan";
			dane.Nazwisko = "Kowalski";
			dane.Czynnosci = new List<string>();
			dane.Uwagi = "Nie włącza się po podłączeniu zasilania.";

			serwis.DodajZlecenie(dane);

			Assert.True(sukces);
		}

		[Fact]
		public void DodajZlecenie_OdrzucaGdyBrakCzynnosciIUwag()
		{
			bool blad = false;
			serwis.ZglosBlad += (s, e) => blad = true;

			var dane = PodstawoweDane();
			dane.Imie = "Jan";
			dane.Nazwisko = "Kowalski";
			dane.Czynnosci = new List<string>();
			dane.Uwagi = "";

			serwis.DodajZlecenie(dane);

			Assert.True(blad);
		}

		[Fact]
		public void DajDaneWykresu_NieLiczyAktywnychNaprawJakoZakonczonych()
		{
			var dane = PodstawoweDane();
			dane.Imie = "Jan";
			dane.Nazwisko = "Kowalski";

			serwis.DodajZlecenie(dane);

			int rok = DateTime.Now.Year;
			int miesiac = DateTime.Now.Month;

			var zakonczone = serwis.DajDaneWykresu(rok, "Zakończone");
			var nowe = serwis.DajDaneWykresu(rok, "Nowe");

			Assert.Equal(0, zakonczone[miesiac]);
			Assert.Equal(1, nowe[miesiac]);
		}
	}
}
