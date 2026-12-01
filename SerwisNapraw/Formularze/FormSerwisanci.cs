namespace SerwisNapraw
{
	public partial class FormSerwisanci : Form
	{
		public FormSerwisanci(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();

			lstSerwisanci.Items.AddRange(serwis.DajSerwisantow().ToArray<object>());

			lstSerwisanci.SelectedIndexChanged += (s, e) =>
			{
				lstZadania.Items.Clear();
				if (lstSerwisanci.SelectedItem is Serwisant serwisant)
					lstZadania.Items.AddRange(serwis.PobierzAktywneDlaSerwisanta(serwisant).ToArray<object>());
			};
			lstZadania.DoubleClick += (s, e) =>
			{
				if (lstZadania.SelectedItem is Naprawa n) serwis.WyswietlSzczegolyNaprawy(n);
			};
		}
	}
}
