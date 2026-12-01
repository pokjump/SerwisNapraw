using Xunit;

namespace SerwisNapraw.Tests
{
	public class UstawieniaTests : IDisposable
	{
		private readonly string sciezkaPliku;

		public UstawieniaTests()
		{
			sciezkaPliku = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ustawienia.ini");
			Ustawienia.ResetujDlaTestow();
		}

		public void Dispose()
		{
			if (File.Exists(sciezkaPliku))
			{
				File.Delete(sciezkaPliku);
			}
		}

		[Fact]
		public void Wczytaj_ParsujeSciezkeDanychIWylaczonySerwer()
		{
			File.WriteAllLines(sciezkaPliku, new[]
			{
				"# komentarz",
				"SciezkaDanych=D:\\DaneSerwisu",
				"SerwerWww=false"
			});

			Ustawienia.Wczytaj();

			Assert.Equal("D:\\DaneSerwisu", Ustawienia.SciezkaDanychNadpisana);
			Assert.False(Ustawienia.SerwerWwwWlaczony);
		}

		[Fact]
		public void Wczytaj_BrakPliku_UzywaWartosciDomyslnych()
		{
			Ustawienia.Wczytaj();

			Assert.True(Ustawienia.SerwerWwwWlaczony);
		}
	}
}
