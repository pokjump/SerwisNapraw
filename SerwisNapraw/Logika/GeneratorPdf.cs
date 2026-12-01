using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace SerwisNapraw
{
	/// <summary>Potwierdzenia PDF dla klienta, zapisywane w %AppData%\SerwisNapraw\Pdf.</summary>
	public static class GeneratorPdf
	{
		private const double Margines = 40;
		private const double WysokoscWiersza = 18;

		static GeneratorPdf() => GlobalFontSettings.FontResolver = new CzcionkiWindows();

		private static XFont? fontTytul, fontNaglowek, fontTekst, fontMaly;
		private static XFont FontTytul => fontTytul ??= new XFont("Arial", 18, XFontStyleEx.Bold);
		private static XFont FontNaglowek => fontNaglowek ??= new XFont("Arial", 13, XFontStyleEx.Bold);
		private static XFont FontTekst => fontTekst ??= new XFont("Arial", 11);
		private static XFont FontMaly => fontMaly ??= new XFont("Arial", 8);

		public static string GenerujPotwierdzeniePrzyjecia(Naprawa naprawa) =>
			Generuj(naprawa, "przyjecie", "Potwierdzenie przyjęcia zlecenia ", "Potwierdzenie przyjęcia do naprawy",
				"Zgłoszona usterka / zakres prac",
				"Dokument stanowi potwierdzenie przyjęcia sprzętu do naprawy i wygenerowany został automatycznie.",
				zakonczenie: false);

		public static string GenerujPotwierdzenieZakonczenia(Naprawa naprawa) =>
			Generuj(naprawa, "zakonczenie", "Potwierdzenie zakończenia naprawy ", "Potwierdzenie zakończenia naprawy",
				"Wykonane czynności",
				"Dokument stanowi potwierdzenie wykonania naprawy i wygenerowany został automatycznie.",
				zakonczenie: true);

		private static string Generuj(Naprawa n, string rodzaj, string tytulDokumentu, string tytul, string naglowekOpisu, string stopka, bool zakonczenie)
		{
			var document = new PdfDocument();
			document.Info.Title = tytulDokumentu + n.Kod;

			var page = document.AddPage();
			var gfx = XGraphics.FromPdfPage(page);
			double szerokoscStrony = page.Width.Point;
			double szerokosc = szerokoscStrony - 2 * Margines;
			double y = 40;

			void Wiersz(string tekst, bool pogrubiony = false)
			{
				gfx.DrawString(tekst, pogrubiony ? FontNaglowek : FontTekst, XBrushes.Black, new XRect(Margines, y, szerokosc, WysokoscWiersza), XStringFormats.TopLeft);
				y += WysokoscWiersza;
			}

			void Naglowek(string tekst)
			{
				y += 10;
				gfx.DrawString(tekst, FontNaglowek, XBrushes.Black, new XRect(Margines, y, 400, WysokoscWiersza), XStringFormats.TopLeft);
				y += WysokoscWiersza + 4;
			}

			void Wysrodkowany(string tekst, XFont font)
			{
				gfx.DrawString(tekst, font, XBrushes.Black, new XRect(0, y, szerokoscStrony, WysokoscWiersza), XStringFormats.TopCenter);
				y += WysokoscWiersza;
			}

			gfx.DrawString(tytul, FontTytul, XBrushes.Black, new XRect(0, y, szerokoscStrony, 30), XStringFormats.TopCenter);
			y += 45;

			string nazwa = KonfiguracjaSystemu.NazwaSerwisu, telefon = KonfiguracjaSystemu.TelefonSerwisu;
			if (!string.IsNullOrWhiteSpace(nazwa)) Wysrodkowany(nazwa, FontNaglowek);
			if (!string.IsNullOrWhiteSpace(telefon)) Wysrodkowany("Kontakt: " + telefon, FontTekst);
			if (!string.IsNullOrWhiteSpace(nazwa) || !string.IsNullOrWhiteSpace(telefon)) y += 10;

			Wiersz($"Numer zlecenia: {n.Kod}", pogrubiony: true);
			Wiersz($"Data przyjęcia: {n.Data:dd.MM.yyyy HH:mm}");
			if (zakonczenie) Wiersz($"Data zakończenia: {n.DataZakonczenia:dd.MM.yyyy HH:mm}");

			Naglowek("Dane klienta");
			Wiersz($"Klient: {n.Wlasciciel?.ToString() ?? "---"}");
			Wiersz($"Telefon: {n.Wlasciciel?.Telefon ?? "---"}");

			Naglowek("Dane urządzenia");
			Wiersz($"Typ sprzętu: {n.Urzadzenie?.NazwaTypu ?? "---"}");
			Wiersz($"Model: {n.Urzadzenie?.Model ?? "---"}");
			Wiersz($"Numer seryjny: {n.Urzadzenie?.NumerSeryjny ?? "---"}");

			Naglowek(naglowekOpisu);
			foreach (var linia in (n.OpisUsterki ?? "").Replace("\r\n", "\n").Split('\n'))
				foreach (var zawinieta in ZawinTekst(gfx, linia, szerokosc))
					Wiersz(zawinieta);

			if (zakonczenie)
			{
				Naglowek("Rozliczenie");
				Wiersz($"Robocizna: {n.KosztRobocizny:N2} PLN");
				Wiersz($"Części: {n.KosztCzesci:N2} PLN");
				Wiersz($"Użyte części: {n.UzyteCzesciOpis}");
				Wiersz($"Razem do zapłaty: {n.DajCeneRazem():N2} PLN", pogrubiony: true);
			}

			y += 10;
			Wiersz($"Serwisant: {n.Wykonawca?.Imie ?? "Nieprzypisany"}");

			gfx.DrawString(stopka, FontMaly, XBrushes.Gray, new XRect(Margines, page.Height.Point - 40, szerokosc, 20), XStringFormats.TopLeft);

			string sciezka = Path.Combine(SciezkiAplikacji.KatalogPdf, $"{rodzaj}_{n.Kod.Replace("/", "-")}_{DateTime.Now:yyyyMMddHHmmss}.pdf");
			document.Save(sciezka);
			return sciezka;
		}

		private static List<string> ZawinTekst(XGraphics gfx, string tekst, double maxSzerokosc)
		{
			var wynik = new List<string>();
			if (tekst.Length == 0) return new List<string> { "" };

			var biezaca = "";
			foreach (var slowo in tekst.Split(' '))
			{
				var proba = biezaca.Length == 0 ? slowo : biezaca + " " + slowo;
				if (biezaca.Length > 0 && gfx.MeasureString(proba, FontTekst).Width > maxSzerokosc)
				{
					wynik.Add(biezaca);
					biezaca = slowo;
				}
				else biezaca = proba;
			}

			if (biezaca.Length > 0) wynik.Add(biezaca);
			return wynik;
		}

		private class CzcionkiWindows : IFontResolver
		{
			private static readonly string Katalog = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

			public string DefaultFontName => "Arial";

			public byte[]? GetFont(string faceName)
			{
				string sciezka = Path.Combine(Katalog, faceName);
				return File.Exists(sciezka) ? File.ReadAllBytes(sciezka) : null;
			}

			public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
				new((isBold, isItalic) switch
				{
					(true, true) => "arialbi.ttf",
					(true, false) => "arialbd.ttf",
					(false, true) => "ariali.ttf",
					_ => "arial.ttf"
				});
		}
	}
}
