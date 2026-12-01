using Xunit;

namespace SerwisNapraw.Tests
{
	public class WykresTests : IDisposable
	{
		private readonly string katalogTymczasowy;

		public WykresTests()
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

		[Fact]
		public void Inicjalizuj_TworzySerieDlaWlasnychTypowSprzetu()
		{
			KonfiguracjaSystemu.ZarejestrujNowyTyp("Konsola");
			KonfiguracjaSystemu.ZarejestrujNowyTyp("Tablet");
			var serwis = new ZarzadzanieSerwisem();

			var wykres = new Wykres(serwis);

			Assert.Contains(wykres.Serie, s => s.KluczKategorii == "Konsola");
			Assert.Contains(wykres.Serie, s => s.KluczKategorii == "Tablet");
		}
	}
}
