namespace Raphael.Driver.Views
{
    /// <summary>Settings › Work › MY VEHICLE (RE-115); also opened from the Dashboard's maintenance warning.</summary>
    public partial class MyVehiclePage : ContentPage
    {
        public MyVehiclePage(ViewModels.MyVehicleViewModel viewModel)
        {
            InitializeComponent();
            Controls.Menu.NavMenuView.Attach(this, "settings");
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ViewModels.MyVehicleViewModel vm) await vm.LoadIfNeededAsync();
        }
    }
}
