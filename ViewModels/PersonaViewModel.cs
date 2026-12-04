using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Input;
using RegistroPersonasMaui.Data;
using RegistroPersonasMaui.Models;
using RegistroPersonasMaui.Services;

namespace RegistroPersonasMaui.ViewModels;

public class PersonaViewModel : BaseViewModel
{
    private readonly PersonaDatabase _database;
    private readonly DeviceService _deviceService;

    private string _nombreCompleto = string.Empty;
    private string _correo = string.Empty;
    private string _fotoBase64 = string.Empty;
    private ImageSource? _fotoPreview;
    private double? _latitud;
    private double? _longitud;
    private string _estadoUbicacion = "Ubicación no obtenida";
    private string _mensajeValidacion = string.Empty;
    private bool _isBusy;

    public PersonaViewModel(PersonaDatabase database, DeviceService deviceService)
    {
        _database = database;
        _deviceService = deviceService;

        Personas = new ObservableCollection<Persona>();

        TomarFotoCommand = new Command(async () => await TomarFotoAsync(), () => !IsBusy);
        ElegirFotoCommand = new Command(async () => await ElegirFotoAsync(), () => !IsBusy);
        ObtenerUbicacionCommand = new Command(async () => await ObtenerUbicacionAsync(), () => !IsBusy);
        GuardarPersonaCommand = new Command(async () => await GuardarPersonaAsync(), () => !IsBusy);
        AbrirMapaPersonaCommand = new Command<Persona>(async p => await AbrirMapaPersonaAsync(p));
        EliminarPersonaCommand = new Command<Persona>(async p => await EliminarPersonaAsync(p));
    }

    public ObservableCollection<Persona> Personas { get; }

    public string NombreCompleto
    {
        get => _nombreCompleto;
        set
        {
            if (SetProperty(ref _nombreCompleto, value) && TieneErrorValidacion)
                MensajeValidacion = string.Empty;
        }
    }

    public string Correo
    {
        get => _correo;
        set
        {
            if (SetProperty(ref _correo, value) && TieneErrorValidacion)
                MensajeValidacion = string.Empty;
        }
    }

    public ImageSource? FotoPreview
    {
        get => _fotoPreview;
        set
        {
            if (SetProperty(ref _fotoPreview, value))
                OnPropertyChanged(nameof(TieneFotoPreview));
        }
    }

    public bool TieneFotoPreview => FotoPreview is not null;

    public string EstadoUbicacion
    {
        get => _estadoUbicacion;
        set => SetProperty(ref _estadoUbicacion, value);
    }

    public string MensajeValidacion
    {
        get => _mensajeValidacion;
        set
        {
            if (SetProperty(ref _mensajeValidacion, value))
                OnPropertyChanged(nameof(TieneErrorValidacion));
        }
    }

    public bool TieneErrorValidacion => !string.IsNullOrWhiteSpace(MensajeValidacion);

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                ((Command)TomarFotoCommand).ChangeCanExecute();
                ((Command)ElegirFotoCommand).ChangeCanExecute();
                ((Command)ObtenerUbicacionCommand).ChangeCanExecute();
                ((Command)GuardarPersonaCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand TomarFotoCommand { get; }
    public ICommand ElegirFotoCommand { get; }
    public ICommand ObtenerUbicacionCommand { get; }
    public ICommand GuardarPersonaCommand { get; }
    public ICommand AbrirMapaPersonaCommand { get; }
    public ICommand EliminarPersonaCommand { get; }

    public async Task CargarPersonasAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            List<Persona> lista = await _database.GetPersonasAsync();
            Personas.Clear();
            foreach (Persona persona in lista)
            {
                Personas.Add(persona);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task TomarFotoAsync()
    {
        IsBusy = true;
        try
        {
            var resultado = await _deviceService.TomarFotoAsync();
            if (resultado is not null)
            {
                _fotoBase64 = resultado.Value.Base64;
                FotoPreview = resultado.Value.Preview;
                MensajeValidacion = string.Empty;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ElegirFotoAsync()
    {
        IsBusy = true;
        try
        {
            var resultado = await _deviceService.ElegirFotoGaleriaAsync();
            if (resultado is not null)
            {
                _fotoBase64 = resultado.Value.Base64;
                FotoPreview = resultado.Value.Preview;
                MensajeValidacion = string.Empty;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ObtenerUbicacionAsync()
    {
        IsBusy = true;
        try
        {
            Location? loc = await _deviceService.ObtenerUbicacionActualAsync();
            if (loc is not null)
            {
                _latitud = loc.Latitude;
                _longitud = loc.Longitude;
                EstadoUbicacion = $"Lat: {_latitud:F5}, Lon: {_longitud:F5}";
                MensajeValidacion = string.Empty;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool ValidarFormulario()
    {
        if (string.IsNullOrWhiteSpace(NombreCompleto) || NombreCompleto.Trim().Length < 3)
        {
            MensajeValidacion = "Ingresa un nombre completo válido (mínimo 3 caracteres).";
            return false;
        }

        string correoLimpio = Correo.Trim();
        if (!string.IsNullOrEmpty(correoLimpio))
        {
            bool formatoValido = Regex.IsMatch(
                correoLimpio,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"
            );

            if (!formatoValido)
            {
                MensajeValidacion = "Si ingresas correo, usa un formato válido (ej. nombre@correo.com) o déjalo vacío.";
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(_fotoBase64))
        {
            MensajeValidacion = "Debes tomar o seleccionar una fotografía antes de guardar.";
            return false;
        }

        if (!_latitud.HasValue || !_longitud.HasValue)
        {
            MensajeValidacion = "Debes obtener la ubicación del registro antes de guardar.";
            return false;
        }

        MensajeValidacion = string.Empty;
        return true;
    }

    private async Task GuardarPersonaAsync()
    {
        if (!ValidarFormulario())
            return;

        IsBusy = true;
        try
        {
            var nuevaPersona = new Persona
            {
                NombreCompleto = NombreCompleto.Trim(),
                Correo = Correo.Trim(),
                FotoBase64 = _fotoBase64,
                Latitud = _latitud,
                Longitud = _longitud,
                FechaRegistro = DateTime.Now
            };

            await _database.SavePersonaAsync(nuevaPersona);
            Personas.Insert(0, nuevaPersona);

            LimpiarFormulario();
            Page? mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (mainPage is not null)
                await mainPage.DisplayAlertAsync("Guardado", "La persona se guardó correctamente en SQLite.", "Aceptar");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task AbrirMapaPersonaAsync(Persona? persona)
    {
        if (persona is null || !persona.Latitud.HasValue || !persona.Longitud.HasValue)
            return;

        await _deviceService.AbrirEnMapaAsync(
            persona.Latitud.Value,
            persona.Longitud.Value,
            persona.NombreCompleto
        );
    }

    private async Task EliminarPersonaAsync(Persona? persona)
    {
        if (persona is null)
            return;

        await _database.DeletePersonaAsync(persona);
        Personas.Remove(persona);
    }

    private void LimpiarFormulario()
    {
        NombreCompleto = string.Empty;
        Correo = string.Empty;
        _fotoBase64 = string.Empty;
        FotoPreview = null;
        _latitud = null;
        _longitud = null;
        EstadoUbicacion = "Ubicación no obtenida";
        MensajeValidacion = string.Empty;
    }
}