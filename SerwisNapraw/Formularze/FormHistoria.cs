namespace SerwisNapraw
{
	public partial class FormHistoria : Form
	{
		private readonly ZarzadzanieSerwisem serwis;

		public FormHistoria(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();
			this.serwis = serwis;

			chkPokazAktywne.CheckedChanged += (s, e) => Odswiez();
			chkPokazZakonczone.CheckedChanged += (s, e) => Odswiez();
			txtSzukaj.TextChanged += (s, e) => Odswiez();
			lstHistoria.SelectedIndexChanged += WyborElementu;
			btnEdytuj.Click += Edytuj;

			Odswiez();
		}

		private void Odswiez()
		{
			lstHistoria.Items.Clear();
			lstHistoria.Items.AddRange(serwis.PrzeszukajHistorie(chkPokazZakonczone.Checked, chkPokazAktywne.Checked, txtSzukaj.Text).ToArray<object>());
		}

		private void WyborElementu(object? sender, EventArgs e)
		{
			if (lstHistoria.SelectedItem is Naprawa n) lblSzczegolyHistorii.Text = n.PobierzSzczegoly();
			btnEdytuj.Enabled = lstHistoria.SelectedItem is Naprawa { CzyZakonczona: true };
		}

		private void Edytuj(object? sender, EventArgs e)
		{
			if (lstHistoria.SelectedItem is not Naprawa { CzyZakonczona: true } n) return;

			using var okno = new FormEdytujZlecenie(serwis, n);
			if (okno.ShowDialog() != DialogResult.OK) return;

			Odswiez();
			lblSzczegolyHistorii.Text = n.PobierzSzczegoly();
		}
	}
}
