using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace SerwisNapraw
{
	public partial class FormDodaj : Form
	{
		private ZarzadzanieSerwisem serwis;
		private KontrolerDodawaniaZlecenia kontroler;

		public FormDodaj(ZarzadzanieSerwisem z)
		{
			InitializeComponent();
			serwis = z;
			kontroler = new KontrolerDodawaniaZlecenia(serwis);

			serwis.ZlecenieDodane += ObslugaZlecenieDodane;

			string[] typy = kontroler.DajTypy();
			cmbTyp.Items.AddRange(typy);

			if (cmbTyp.Items.Count > 0)
			{
				cmbTyp.SelectedIndex = 0;
			}
			else
			{
				btnZapisz.Enabled = false;
				MessageBox.Show("Brak zdefiniowanych typów sprzętu. Dodaj typ w konfiguracji przed przyjęciem zlecenia.",
					"Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
			}

			cmbTyp.SelectedIndexChanged += WyborTypu;
			btnDodajCzynnosc.Click += DodajRecznaczynnosc;
			rbFirma.CheckedChanged += ZmianaKlienta;
			rbOsoba.CheckedChanged += ZmianaKlienta;
			btnZapisz.Click += Zapisz;

			OdswiezUsterki();
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwis.ZlecenieDodane -= ObslugaZlecenieDodane;
			base.OnFormClosed(e);
		}

		private void ObslugaZlecenieDodane(object? sender, Naprawa naprawa)
		{
			this.DialogResult = DialogResult.OK;

			var wynik = MessageBox.Show(
				$"Zlecenie {naprawa.Kod} zostało przyjęte.\n\nCzy wygenerować i otworzyć potwierdzenie PDF dla klienta?",
				"Potwierdzenie przyjęcia", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

			if (wynik == DialogResult.Yes)
			{
				OtworzPdf(() => GeneratorPdf.GenerujPotwierdzeniePrzyjecia(naprawa));
			}
		}

		private static void OtworzPdf(Func<string> generuj)
		{
			try
			{
				string sciezka = generuj();
				Process.Start(new ProcessStartInfo(sciezka) { UseShellExecute = true });
			}
			catch (Exception wyjatek)
			{
				Logger.Blad("Nie udało się wygenerować lub otworzyć pliku PDF.", wyjatek);
				MessageBox.Show("Nie udało się wygenerować pliku PDF. Szczegóły zapisano w dzienniku zdarzeń.",
					"Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}

		private void WyborTypu(object? sender, EventArgs e)
		{
			OdswiezUsterki();
		}

		private void DodajRecznaczynnosc(object? sender, EventArgs e)
		{
			if (kontroler.CzyMoznaDodacCzynnosc(txtRecznaCzynnosc.Text))
			{
				clbCzynnosci.Items.Add(txtRecznaCzynnosc.Text, true);
			}
		}

		private void ZmianaKlienta(object? sender, EventArgs e)
		{
			var etykiety = kontroler.PobierzEtykietyKlienta(rbFirma.Checked);
			label4.Text = etykiety.LabelImie;
			label5.Text = etykiety.LabelNazwisko;
		}

		private void OdswiezUsterki()
		{
			clbCzynnosci.Items.Clear();
			foreach (var usterka in kontroler.DajUsterki(cmbTyp.Text))
			{
				clbCzynnosci.Items.Add(usterka);
			}
		}

		private void Zapisz(object? sender, EventArgs e)
		{
			kontroler.Zapisz(
				cmbTyp.Text,
				txtModel.Text,
				txtSN.Text,
				txtKlientImie.Text,
				txtKlientNazwisko.Text,
				txtKlientTel.Text,
				rbFirma.Checked,
				clbCzynnosci.CheckedItems,
				txtOpis.Text
			);
		}
	}
}
