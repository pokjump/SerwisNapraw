using System.Diagnostics;

namespace SerwisNapraw
{
	/// <summary>Okno główne: lista aktywnych zleceń, przyciski do pozostałych okien i komunikaty z logiki.</summary>
	public partial class Form1 : Form
	{
		private readonly ZarzadzanieSerwisem serwis = new();
		private SerwerWww? serwerWww;

		public Form1()
		{
			InitializeComponent();

			serwis.ZglosKomunikat += PokazKomunikat;
			serwis.ZglosBlad += PokazBlad;
			serwis.ZadajPytanie += ZadajPytanie;
			serwis.ZmianaDanych += ObslugaZmianyDanych;
			lstNaprawy.DoubleClick += (s, e) => { if (lstNaprawy.SelectedItem is Naprawa n) serwis.WyswietlSzczegolyNaprawy(n); };

			OdswiezListe();
			UruchomSerwerWww();

			if (serwis.BladWczytywania)
				MessageBox.Show(serwis.KomunikatBleduWczytywania, "Uszkodzona baza danych", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}

		/// <summary>Pyta o wygenerowanie potwierdzenia PDF i otwiera je w domyślnej przeglądarce PDF.</summary>
		public static void ZaproponujPdf(string pytanie, string tytul, Func<string> generuj)
		{
			if (MessageBox.Show(pytanie, tytul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

			try
			{
				Process.Start(new ProcessStartInfo(generuj()) { UseShellExecute = true });
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się wygenerować lub otworzyć pliku PDF.", wyjatek);
				MessageBox.Show("Nie udało się wygenerować pliku PDF. Szczegóły zapisano w dzienniku zdarzeń.",
					"Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}

		private void UruchomSerwerWww()
		{
			if (!Ustawienia.SerwerWwwWlaczony)
			{
				lblSerwerWww.Text = "Serwer WWW: wyłączony w ustawieniach.";
				return;
			}

			serwerWww = new SerwerWww(serwis, SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext());
			serwerWww.Uruchom();

			lblSerwerWww.Text = !serwerWww.Uruchomiony
				? "Serwer WWW: niedostępny (port zajęty lub brak uprawnień - szczegóły w dzienniku zdarzeń)."
				: serwerWww.AdresyIp.Count == 0
					? $"Podgląd w sieci LAN: http://localhost:{serwerWww.Port}/ (brak wykrytego adresu LAN)"
					: "Podgląd w sieci LAN: " + string.Join("  |  ", serwerWww.AdresyIp.Select(ip => $"http://{ip}:{serwerWww.Port}/"));
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwerWww?.Zatrzymaj();
			serwis.ZglosKomunikat -= PokazKomunikat;
			serwis.ZglosBlad -= PokazBlad;
			serwis.ZadajPytanie -= ZadajPytanie;
			serwis.ZmianaDanych -= ObslugaZmianyDanych;
			base.OnFormClosed(e);
		}

		private void ObslugaZmianyDanych(object? sender, EventArgs e) => OdswiezListe();

		private void PokazKomunikat(object? sender, KomunikatEventArgs e) =>
			MessageBox.Show(e.Tresc, "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);

		private void PokazBlad(object? sender, KomunikatEventArgs e) =>
			MessageBox.Show(e.Tresc, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);

		private void ZadajPytanie(object? sender, PytanieEventArgs e) =>
			e.Odpowiedz = MessageBox.Show(e.Pytanie, "Pytanie", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

		private void OdswiezListe()
		{
			lstNaprawy.Items.Clear();
			lstNaprawy.Items.AddRange(serwis.PobierzAktywne().ToArray<object>());
		}

		private void btnNoweZlecenie_Click(object? sender, EventArgs e)
		{
			if (new FormDodaj(serwis).ShowDialog() == DialogResult.OK) OdswiezListe();
		}

		private void btnZakonczZlecenie_Click(object? sender, EventArgs e)
		{
			if (lstNaprawy.Items.Count == 0) return;
			new FormZakoncz(serwis).ShowDialog();
			OdswiezListe();
		}

		private void btnSerwisanci_Click(object? sender, EventArgs e) => new FormSerwisanci(serwis).ShowDialog();
		private void btnWykresy_Click(object? sender, EventArgs e) => new FormWykresy(serwis).ShowDialog();
		private void btnHistoria_Click(object? sender, EventArgs e) => new FormHistoria(serwis).ShowDialog();
		private void btnKonfiguracja_Click(object? sender, EventArgs e) => new FormKonfiguracja(serwis).ShowDialog();
	}
}
