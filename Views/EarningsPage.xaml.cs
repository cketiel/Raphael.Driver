namespace Raphael.Driver.Views
{
    /// <summary>Settings › My pay (RE-115).</summary>
    public partial class EarningsPage : ContentPage
    {
        public EarningsPage(ViewModels.EarningsViewModel viewModel)
        {
            InitializeComponent();
            Controls.Menu.NavMenuView.Attach(this, "settings"); // reached from Settings
            BindingContext = viewModel;
        }

        // Asked once when opened; then only when the driver picks a period or pulls to refresh.
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ViewModels.EarningsViewModel vm) await vm.LoadIfNeededAsync();
        }
    }
}
