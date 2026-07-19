using SQLite;

namespace GestionEtudiants.Models
{
    public class Etudiant
    {
        [PrimaryKey, AutoIncrement]
        public int Matricule { get; set; }

        public string Nom { get; set; }
        public string Prenom { get; set; }
        public int Age { get; set; }
        public string Sexe { get; set; }
        public string PhotoPath { get; set; }
        public bool EstSelectionne { get; set; }
    }
}