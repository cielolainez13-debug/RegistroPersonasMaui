using RegistroPersonasMaui.Models;
using SQLite;

namespace RegistroPersonasMaui.Data;

public class PersonaDatabase
{
    private SQLiteAsyncConnection? _database;

    private async Task InitAsync()
    {
        if (_database is not null)
            return;

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "personas_integrador.db3");
        _database = new SQLiteAsyncConnection(dbPath);
        await _database.CreateTableAsync<Persona>();
    }

    public async Task<List<Persona>> GetPersonasAsync()
    {
        await InitAsync();
        return await _database!.Table<Persona>()
            .OrderByDescending(p => p.Id)
            .ToListAsync();
    }

    public async Task<int> SavePersonaAsync(Persona persona)
    {
        await InitAsync();
        if (persona.Id != 0)
            return await _database!.UpdateAsync(persona);

        return await _database!.InsertAsync(persona);
    }

    public async Task<int> DeletePersonaAsync(Persona persona)
    {
        await InitAsync();
        return await _database!.DeleteAsync(persona);
    }
}