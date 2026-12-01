namespace SerwisNapraw
{
	public partial class FormZakoncz : Form
	{
		private readonly ZarzadzanieSerwisem serwis;

		public FormZakoncz(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();
			this.serwis = serwis;
			serwis.NaprawaRozliczona += ObslugaNaprawaRozliczona;

			cmbNaprawy.Items.AddRange(serwis.PobierzAktywne().ToArray<object>());
			if (cmbNaprawy.Items.Count > 0) cmbNaprawy.SelectedIndex = 0;

			cmbNaprawy.SelectedIndexChanged += WyborNaprawy;
			btnZatwierdz.Click += Zatwierdz;
			btnDodajReczne.Click += (s, e) =>
			{
				if (!string.IsNullOrWhiteSpace(txtDodatkoweReczne.Text)) clbDodatkowe.Items.Add(txtDodatkoweReczne.Text, true);
			};
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwis.NaprawaRozliczona -= ObslugaNaprawaRozliczona;
			base.OnFormClosed(e);
		}

		private void ObslugaNaprawaRozliczona(object? sender, Naprawa naprawa)
		{
			Form1.ZaproponujPdf($"Naprawa {naprawa.Kod} została rozliczona.\n\nCzy wygenerować i otworzyć potwierdzenie PDF dla klienta?",
				"Potwierdzenie zakończenia", () => GeneratorPdf.GenerujPotwierdzenieZakonczenia(naprawa));
			Close();
		}

		private void WyborNaprawy(object? sender, EventArgs e)
		{
			if (cmbNaprawy.SelectedItem is not Naprawa n) return;

			lblSzczegoly.Text = n.PobierzSzczegoly();
			clbDodatkowe.Items.Clear();
			foreach (var (czynnosc, zaznaczona) in serwis.PrzygotujCzynnosciDoWeryfikacji(n))
				clbDodatkowe.Items.Add(czynnosc, zaznaczona);
		}

		private void Zatwierdz(object? sender, EventArgs e)
		{
			if (cmbNaprawy.SelectedItem is not Naprawa n)
			{
				MessageBox.Show("Wybierz zlecenie do rozliczenia.", "Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			string czynnosci = string.Concat(clbDodatkowe.CheckedItems.Cast<object>().Select(o => (o?.ToString() ?? "") + ", "));
			serwis.RozliczNaprawe(n, numRobocizna.Value, numCzesci.Value, txtUzyteCzesci.Text, czynnosci);
		}
	}
}
