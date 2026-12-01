using Xunit;

namespace SerwisNapraw.Tests
{
	public class ObslugaDanychTests : IDisposable
	{
		private readonly string katalogTymczasowy;

		public ObslugaDanychTests()
		{
			katalogTymczasowy = Path.Combine(Path.GetTempPath(), "SerwisNapraw.Tests_" + Guid.NewGuid());
			SciezkiAplikacji.KatalogDanych = katalogTymczasowy;
		}

		public void Dispose()
		{
			if (Directory.Exists(katalogTymczasowy))
			{
				Directory.Delete(katalogTymczasowy, true);
			}
		}

		[Fact]
		public void ZapiszWczytaj_ZachowujeNazweTypuSprzetuGenerycznego()
		{
			var naprawa = new Naprawa
			{
				Urzadzenie = new SprzetGeneryczny("Konsola") { Model = "PS5", NumerSeryjny = "SN1" },
				Wlasciciel = new Klient { ImieNazwisko = "Jan Kowalski", Telefon = "600100200" },
				OpisUsterki = "Test"
			};

			ObslugaDanych.Zapisz(new List<Naprawa> { naprawa });
			var wczytane = ObslugaDanych.Wczytaj();

			Assert.Single(wczytane);
			Assert.Equal("Konsola", wczytane[0].Urzadzenie?.NazwaTypu);
		}

		[Fact]
		public void Wczytaj_UszkodzonyPlik_TworzyKopieIRzucaWyjatek()
		{
			Directory.CreateDirectory(katalogTymczasowy);
			File.WriteAllText(SciezkiAplikacji.BazaNapraw, "{ to nie jest poprawny json");

			var wyjatek = Assert.Throws<BazaUszkodzonaException>(() => ObslugaDanych.Wczytaj());

			Assert.True(File.Exists(wyjatek.SciezkaKopii));
		}
	}
}
