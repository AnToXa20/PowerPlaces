namespace PowerPlaces
{
    public partial class MainPage : ContentPage
    {
        int count = 0;

        public MainPage()
        {
            InitializeComponent();
        }

        private void OnCounterClicked(object? sender, EventArgs e)
        {
            count++;

            if (count == 1)
                CounterBtn.Text = $"В тюрьму на {count} год";
            else if (count > 10 && count < 20)
                CounterBtn.Text = $"В тюрьму на {count} лет";
            else if (count % 10 == 2 || count % 10 == 3 || count % 10 == 4)
                CounterBtn.Text = $"В тюрьму на {count} года";
            else CounterBtn.Text = $"В тюрьму на {count} лет";

            SemanticScreenReader.Announce(CounterBtn.Text);
        }

        private void OnNoPleaseCklicked(object? sender, EventArgs e)
        {
            count = 0;
            CounterBtn.Text = "Нажми меня";
        }
    }
}
