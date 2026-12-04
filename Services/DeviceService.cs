using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Media;

namespace RegistroPersonasMaui.Services;

public class DeviceService
{
    public async Task<bool> EnsurePermissionAsync<TPermission>(string nombrePermiso, string motivo)
        where TPermission : Permissions.BasePermission, new()
    {
        PermissionStatus status = await Permissions.CheckStatusAsync<TPermission>();

        if (status == PermissionStatus.Granted)
            return true;

        if (status == PermissionStatus.Denied || Permissions.ShouldShowRationale<TPermission>())
        {
            await MostrarAlertaAsync(
                $"Permiso de {nombrePermiso}",
                $"{motivo} Si lo deniegas, esta función no estará disponible."
            );
        }

        status = await Permissions.RequestAsync<TPermission>();

        if (status != PermissionStatus.Granted)
        {
            await MostrarAlertaAsync(
                $"{nombrePermiso} denegado",
                $"El permiso de {nombrePermiso} fue denegado. Puedes habilitarlo manualmente en Ajustes > Aplicaciones."
            );
            return false;
        }

        return true;
    }

    public async Task<(string Base64, ImageSource? Preview)?> TomarFotoAsync()
    {
        bool permitido = await EnsurePermissionAsync<Permissions.Camera>(
            "Cámara",
            "Se necesita acceso a la cámara para tomar la fotografía de la persona."
        );
        if (!permitido)
            return null;

        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await MostrarAlertaAsync("No soportado", "La captura de fotos no está soportada en este dispositivo.");
            return null;
        }

        FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
        return await ConvertirFileResultABase64Async(photo);
    }

    public async Task<(string Base64, ImageSource? Preview)?> ElegirFotoGaleriaAsync()
    {
        FileResult? photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
        {
            Title = "Selecciona una fotografía"
        });
        return await ConvertirFileResultABase64Async(photo);
    }

    private static async Task<(string Base64, ImageSource? Preview)?> ConvertirFileResultABase64Async(FileResult? photo)
    {
        if (photo is null)
            return null;

        await using Stream stream = await photo.OpenReadAsync();
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);
        byte[] bytes = memoryStream.ToArray();

        string base64 = Convert.ToBase64String(bytes);
        ImageSource preview = ImageSource.FromStream(() => new MemoryStream(bytes));

        return (base64, preview);
    }

    public async Task<Location?> ObtenerUbicacionActualAsync()
    {
        bool permitido = await EnsurePermissionAsync<Permissions.LocationWhenInUse>(
            "Ubicación",
            "Se necesita acceso a la ubicación para registrar dónde se guardó la persona."
        );
        if (!permitido)
            return null;

        try
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            Location? location = await Geolocation.Default.GetLocationAsync(request);

            location ??= await Geolocation.Default.GetLastKnownLocationAsync();

            if (location is null)
            {
                await MostrarAlertaAsync(
                    "Ubicación no disponible",
                    "No se pudo obtener la ubicación actual. Verifica que el GPS esté encendido."
                );
            }

            return location;
        }
        catch (FeatureNotEnabledException)
        {
            await MostrarAlertaAsync("GPS desactivado", "Activa la ubicación/GPS en el dispositivo para obtener coordenadas.");
            return null;
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync("Error de ubicación", $"No fue posible obtener la ubicación: {ex.Message}");
            return null;
        }
    }

    public async Task AbrirEnMapaAsync(double latitud, double longitud, string etiqueta)
    {
        try
        {
            var location = new Location(latitud, longitud);
            var options = new MapLaunchOptions
            {
                Name = string.IsNullOrWhiteSpace(etiqueta) ? "Ubicación de registro" : etiqueta,
                NavigationMode = NavigationMode.None
            };

            await Map.Default.OpenAsync(location, options);
        }
        catch (Exception ex)
        {
            await MostrarAlertaAsync("Error al abrir mapa", $"No se pudo abrir la aplicación de mapas: {ex.Message}");
        }
    }

    private static Task MostrarAlertaAsync(string titulo, string mensaje)
    {
        Page? mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
        return mainPage is not null
            ? mainPage.DisplayAlertAsync(titulo, mensaje, "Aceptar")
            : Task.CompletedTask;
    }
}