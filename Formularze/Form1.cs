using System;
using System.Threading;
using System.Windows.Forms;

namespace SerwisNapraw
{
	public partial class Form1 : Form
	{
		private ZarzadzanieSerwisem serwis = new ZarzadzanieSerwisem();
		private KontrolerGlownegoOkna kontroler;
		private SerwerWww? serwerWww;

		public Form1()
		{
			InitializeComponent();
			kontroler = new KontrolerGlownegoOkna(serwis);

			serwis.ZglosKomunikat += PokazKomunikat;
			serwis.ZglosBlad += PokazBlad;
			serwis.ZadajPytanie += ZadajPytanie;
			serwis.ZmianaDanych += ObslugaZmianyDanych;

			lstNaprawy.DoubleClick += KlikniecieNaListe;

			OdswiezListe();
			UruchomSerwerWww();

			if (serwis.BladWczytywania)
			{
				MessageBox.Show(
					serwis.KomunikatBleduWczytywania ?? "Nie udało się wczytać bazy danych.",
					"Uszkodzona baza danych", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
		}

		private void UruchomSerwerWww()
		{
			if (!Ustawienia.SerwerWwwWlaczony)
			{
				lblSerwerWww.Text = "Serwer WWW: wyłączony w ustawieniach.";
				return;
			}

			var kontekstUi = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
			serwerWww = new SerwerWww(serwis, kontekstUi);
			serwerWww.Uruchom();

			if (serwerWww.Uruchomiony && serwerWww.AdresyIp.Count > 0)
			{
				lblSerwerWww.Text = "Podgląd w sieci LAN: " + string.Join("  |  ", serwerWww.AdresyIp.ConvertAll(ip => $"http://{ip}:{serwerWww.Port}/"));
			}
			else if (serwerWww.Uruchomiony)
			{
				lblSerwerWww.Text = $"Podgląd w sieci LAN: http://localhost:{serwerWww.Port}/ (brak wykrytego adresu LAN)";
			}
			else
			{
				lblSerwerWww.Text = "Serwer WWW: niedostępny (port zajęty lub brak uprawnień - szczegóły w dzienniku zdarzeń).";
			}
		}

		private void ObslugaZmianyDanych(object? sender, EventArgs e)
		{
			OdswiezListe();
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

		private void PokazKomunikat(object? sender, KomunikatEventArgs e)
		{
			MessageBox.Show(e.Tresc, "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		private void PokazBlad(object? sender, KomunikatEventArgs e)
		{
			MessageBox.Show(e.Tresc, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}

		private void ZadajPytanie(object? sender, PytanieEventArgs e)
		{
			DialogResult dr = MessageBox.Show(e.Pytanie, "Pytanie", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
			if (dr == DialogResult.Yes)
			{
				e.Odpowiedz = true;
			}
			else
			{
				e.Odpowiedz = false;
			}
		}

		private void OdswiezListe()
		{
			lstNaprawy.Items.Clear();
			foreach (var n in kontroler.PobierzAktywne())
			{
				lstNaprawy.Items.Add(n);
			}
		}

		private void btnNoweZlecenie_Click(object? sender, EventArgs e)
		{
			FormDodaj okno = new FormDodaj(serwis);
			if (okno.ShowDialog() == DialogResult.OK)
			{
				OdswiezListe();
			}
		}

		private void btnZakonczZlecenie_Click(object? sender, EventArgs e)
		{
			if (kontroler.CzySaAktywneNaprawy(lstNaprawy.Items.Count))
			{
				FormZakoncz okno = new FormZakoncz(serwis);
				okno.ShowDialog();
				OdswiezListe();
			}
		}

		private void btnSerwisanci_Click(object? sender, EventArgs e)
		{
			FormSerwisanci okno = new FormSerwisanci(serwis);
			okno.ShowDialog();
		}

		private void btnWykresy_Click(object? sender, EventArgs e)
		{
			FormWykresy okno = new FormWykresy(serwis);
			okno.ShowDialog();
		}

		private void btnHistoria_Click(object? sender, EventArgs e)
		{
			FormHistoria okno = new FormHistoria(serwis);
			okno.ShowDialog();
		}

		private void btnKonfiguracja_Click(object? sender, EventArgs e)
		{
			FormKonfiguracja okno = new FormKonfiguracja(serwis);
			okno.ShowDialog();
		}

		private void KlikniecieNaListe(object? sender, EventArgs e)
		{
			if (lstNaprawy.SelectedItem is Naprawa n)
			{
				kontroler.PokazSzczegoly(n);
			}
		}
	}
}