using Xunit;

namespace SerwisNapraw.Tests
{
	public class GeneratorPdfTests : IDisposable
	{
		private readonly string katalogTymczasowy;

		public GeneratorPdfTests()
		{
			katalogTymczasowy = Path.Combine(Path.GetTempPath(), "SerwisNapraw.Tests_" + Guid.NewGuid());
			SciezkiAplikacji.KatalogDanych = katalogTymczasowy;
			KonfiguracjaSystemu.ResetujDlaTestow();
		}

		public void Dispose()
		{
			KonfiguracjaSystemu.ResetujDlaTestow();
			if (Directory.Exists(katalogTymczasowy))
			{
				Directory.Delete(katalogTymczasowy, true);
			}
		}

		private static Naprawa PrzykladowaNaprawa() => new Naprawa
		{
			Kod = "0001/" + DateTime.Now.Year,
			Urzadzenie = new SprzetGeneryczny("Konsola") { Model = "PS5", NumerSeryjny = "SN-123" },
			Wlasciciel = new Klient { ImieNazwisko = "Jan Kowalski", Telefon = "600100200" },
			Wykonawca = new Serwisant("Adam Testowy"),
			OpisUsterki = "Nie włącza się, dioda miga na czerwono. Bardzo długi opis który powinien zostać zawinięty w kilku liniach dokumentu PDF, żeby sprawdzić czy zawijanie tekstu działa poprawnie."
		};

		[Fact]
		public void GenerujPotwierdzeniePrzyjecia_TworzyNiepustyPlikPdf()
		{
			string sciezka = GeneratorPdf.GenerujPotwierdzeniePrzyjecia(PrzykladowaNaprawa());

			Assert.True(File.Exists(sciezka));
			Assert.True(new FileInfo(sciezka).Length > 0);
		}

		[Fact]
		public void GenerujPotwierdzenieZakonczenia_TworzyNiepustyPlikPdf()
		{
			var naprawa = PrzykladowaNaprawa();
			naprawa.CzyZakonczona = true;
			naprawa.DataZakonczenia = DateTime.Now;
			naprawa.KosztRobocizny = 150m;
			naprawa.KosztCzesci = 50m;
			naprawa.UzyteCzesciOpis = "Zasilacz";

			string sciezka = GeneratorPdf.GenerujPotwierdzenieZakonczenia(naprawa);

			Assert.True(File.Exists(sciezka));
			Assert.True(new FileInfo(sciezka).Length > 0);
		}

		[Fact]
		public void GenerujPotwierdzeniePrzyjecia_UwzgledniaOpcjonalneDaneSerwisu()
		{
			KonfiguracjaSystemu.UstawDaneSerwisu("Serwis Testowy Sp. z o.o.", "600 100 200");

			string sciezka = GeneratorPdf.GenerujPotwierdzeniePrzyjecia(PrzykladowaNaprawa());

			Assert.True(File.Exists(sciezka));
			Assert.True(new FileInfo(sciezka).Length > 0);
		}
	}
}
