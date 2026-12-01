namespace SerwisNapraw
{
	public partial class FormEdytujZlecenie : Form
	{
		public FormEdytujZlecenie(ZarzadzanieSerwisem serwis, Naprawa naprawa)
		{
			InitializeComponent();

			lblKod.Text = "Edycja zlecenia " + naprawa.Kod;
			txtOpis.Text = naprawa.OpisUsterki;
			numRobocizna.Value = naprawa.KosztRobocizny;
			numCzesci.Value = naprawa.KosztCzesci;
			txtUzyteCzesci.Text = naprawa.UzyteCzesciOpis;

			btnZapisz.Click += (s, e) =>
			{
				if (!serwis.EdytujZlecenie(naprawa, txtOpis.Text, numRobocizna.Value, numCzesci.Value, txtUzyteCzesci.Text)) return;
				DialogResult = DialogResult.OK;
				Close();
			};
			btnAnuluj.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
		}
	}
}
