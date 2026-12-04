using SQLite;

namespace RegistroPersonasMaui.Models;

[Table("Personas")]
public class Persona
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string NombreCompleto { get; set; } = string.Empty;

    public string Correo { get; set; } = string.Empty;

    public string FotoBase64 { get; set; } = string.Empty;

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    [Ignore]
    public bool TieneFoto => !string.IsNullOrWhiteSpace(FotoBase64);

    [Ignore]
    public ImageSource? FotoImageSource
    {
        get
        {
            if (string.IsNullOrWhiteSpace(FotoBase64))
                return null;

            try
            {
                byte[] bytes = Convert.FromBase64String(FotoBase64);
                return ImageSource.FromStream(() => new MemoryStream(bytes));
            }
            catch
            {
                return null;
            }
        }
    }

    [Ignore]
    public bool TieneUbicacion => Latitud.HasValue && Longitud.HasValue;

    [Ignore]
    public string UbicacionTexto => TieneUbicacion
        ? $"Lat: {Latitud:F5}, Lon: {Longitud:F5}"
        : "Sin ubicación";
}