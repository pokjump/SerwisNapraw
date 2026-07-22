using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace SerwisNapraw
{
	public partial class FormZakoncz : Form
	{
		private ZarzadzanieSerwisem serwis;
		private KontrolerZakonczeniaZlecenia kontroler;

		public FormZakoncz(ZarzadzanieSerwisem z)
		{
			InitializeComponent();
			serwis = z;
			kontroler = new KontrolerZakonczeniaZlecenia(serwis);

			serwis.NaprawaRozliczona += ObslugaNaprawaRozliczona;

			foreach (var n in kontroler.DajAktywne())
			{
				cmbNaprawy.Items.Add(n);
			}

			if (cmbNaprawy.Items.Count > 0)
			{
				cmbNaprawy.SelectedIndex = 0;
			}

			cmbNaprawy.SelectedIndexChanged += WyborNaprawy;
			btnZatwierdz.Click += Zatwierdz;
			btnDodajReczne.Click += DodajReczne;
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwis.NaprawaRozliczona -= ObslugaNaprawaRozliczona;
			base.OnFormClosed(e);
		}

		private void ObslugaNaprawaRozliczona(object? sender, Naprawa naprawa)
		{
			var wynik = MessageBox.Show(
				$"Naprawa {naprawa.Kod} została rozliczona.\n\nCzy wygenerować i otworzyć potwierdzenie PDF dla klienta?",
				"Potwierdzenie zakończenia", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

			if (wynik == DialogResult.Yes)
			{
				OtworzPdf(() => GeneratorPdf.GenerujPotwierdzenieZakonczenia(naprawa));
			}

			Close();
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

		private void WyborNaprawy(object? sender, EventArgs e)
		{
			if (cmbNaprawy.SelectedItem != null)
			{
				Naprawa n = (Naprawa)cmbNaprawy.SelectedItem;
				lblSzczegoly.Text = n.PobierzSzczegoly();

				clbDodatkowe.Items.Clear();
				foreach (var item in kontroler.PrzygotujWeryfikacje(n))
				{
					clbDodatkowe.Items.Add(item.Key, item.Value);
				}
			}
		}

		private void DodajReczne(object? sender, EventArgs e)
		{
			if (kontroler.CzyMoznaDodacCzynnosc(txtDodatkoweReczne.Text))
			{
				clbDodatkowe.Items.Add(txtDodatkoweReczne.Text, true);
			}
		}

		private void Zatwierdz(object? sender, EventArgs e)
		{
			if (cmbNaprawy.SelectedItem == null)
			{
				MessageBox.Show("Wybierz zlecenie do rozliczenia.", "Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			Naprawa n = (Naprawa)cmbNaprawy.SelectedItem;
			kontroler.Rozlicz(n, numRobocizna.Value, numCzesci.Value, txtUzyteCzesci.Text, clbDodatkowe.CheckedItems);
		}
	}
}
