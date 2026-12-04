using Microsoft.Extensions.Logging;
using RegistroPersonasMaui.Data;
using RegistroPersonasMaui.Services;
using RegistroPersonasMaui.ViewModels;
using RegistroPersonasMaui.Views;

namespace RegistroPersonasMaui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<PersonaDatabase>();
        builder.Services.AddSingleton<DeviceService>();
        builder.Services.AddTransient<PersonaViewModel>();
        builder.Services.AddTransient<PersonasPage>();

        return builder.Build();
    }
}