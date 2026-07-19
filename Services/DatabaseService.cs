using SQLite;
using GestionEtudiants.Models;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GestionEtudiants.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _connection;

        private async Task Init()
        {
            if (_connection != null) return;

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "etudiants.db3");
            _connection = new SQLiteAsyncConnection(dbPath);
            await _connection.CreateTableAsync<Etudiant>();
        }

        public async Task<List<Etudiant>> GetEtudiantsAsync()
        {
            await Init();
            return await _connection.Table<Etudiant>().ToListAsync();
        }

        public async Task<int> SaveEtudiantAsync(Etudiant etudiant)
        {
            await Init();
            if (etudiant.Matricule != 0)
                return await _connection.UpdateAsync(etudiant);
            else
                return await _connection.InsertAsync(etudiant);
        }

        public async Task<int> DeleteEtudiantAsync(Etudiant etudiant)
        {
            await Init();
            return await _connection.DeleteAsync(etudiant);
        }
    }
}