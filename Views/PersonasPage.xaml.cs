using RegistroPersonasMaui.Data;
using RegistroPersonasMaui.Services;
using RegistroPersonasMaui.ViewModels;

namespace RegistroPersonasMaui.Views;

public partial class PersonasPage : ContentPage
{
    private readonly PersonaViewModel _viewModel;

    public PersonasPage() : this(ResolveViewModel())
    {
    }

    public PersonasPage(PersonaViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    private static PersonaViewModel ResolveViewModel()
    {
        IServiceProvider? services = Application.Current?.Handler?.MauiContext?.Services;
        return services?.GetService<PersonaViewModel>()
               ?? new PersonaViewModel(new PersonaDatabase(), new DeviceService());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarPersonasAsync();
    }
}