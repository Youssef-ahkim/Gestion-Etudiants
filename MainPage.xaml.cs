using GestionEtudiants.Models;
using GestionEtudiants.Services;
using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel.Communication;
using Plugin.LocalNotification;

namespace GestionEtudiants;

public partial class MainPage : ContentPage
{
    private readonly DatabaseService _dbService;
    private ObservableCollection<Etudiant> _etudiants;
    private Etudiant _etudiantSelectionne;
    private string _photoPathTemp;

    public MainPage(DatabaseService dbService)
    {
        InitializeComponent();
		    System.Diagnostics.Debug.WriteLine("DB PATH: " + FileSystem.AppDataDirectory);

        _dbService = dbService;
        _etudiants = new ObservableCollection<Etudiant>();
        CollectionEtudiants.ItemsSource = _etudiants;

        // Remplir le Picker Âge (18 à 30)
        for (int i = 18; i <= 30; i++)
            PickerAge.Items.Add(i.ToString());
    }

  protected override async void OnAppearing()
{
    base.OnAppearing();
    await ChargerEtudiants();
    await PlanifierNotificationHebdomadaire();
}

    private async Task ChargerEtudiants()
    {
        var liste = await _dbService.GetEtudiantsAsync();
        _etudiants.Clear();
        foreach (var e in liste)
            _etudiants.Add(e);
    }

    // Sélection d'une ligne dans la CollectionView
    private void OnEtudiantSelectionne(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.Count == 0) return;

        _etudiantSelectionne = e.CurrentSelection[0] as Etudiant;
        if (_etudiantSelectionne == null) return;

        EntryNom.Text = _etudiantSelectionne.Nom;
        EntryPrenom.Text = _etudiantSelectionne.Prenom;
        PickerAge.SelectedItem = _etudiantSelectionne.Age.ToString();

        if (_etudiantSelectionne.Sexe == "Homme")
            RadioHomme.IsChecked = true;
        else if (_etudiantSelectionne.Sexe == "Femme")
            RadioFemme.IsChecked = true;

        if (!string.IsNullOrEmpty(_etudiantSelectionne.PhotoPath))
            ImagePhoto.Source = _etudiantSelectionne.PhotoPath;

        _photoPathTemp = _etudiantSelectionne.PhotoPath;
    }

    // Choisir une photo
    private async void OnChoisirPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Choisir une photo",
                FileTypes = FilePickerFileType.Images
            });

            if (result != null)
            {
                _photoPathTemp = result.FullPath;
                ImagePhoto.Source = result.FullPath;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erreur", ex.Message, "OK");
        }
    }

    // Ajouter un étudiant
    private async void OnAjouterClicked(object sender, EventArgs e)
    {
        if (!ValiderChamps()) return;

        var etudiant = new Etudiant
        {
            Nom = EntryNom.Text,
            Prenom = EntryPrenom.Text,
            Age = int.Parse(PickerAge.SelectedItem.ToString()),
            Sexe = RadioHomme.IsChecked ? "Homme" : "Femme",
            PhotoPath = _photoPathTemp
        };

        await _dbService.SaveEtudiantAsync(etudiant);
        await ChargerEtudiants();
        ViderChamps();
    }

    // Modifier un étudiant
    private async void OnModifierClicked(object sender, EventArgs e)
    {
        if (_etudiantSelectionne == null)
        {
            await DisplayAlert("Erreur", "Sélectionnez un étudiant à modifier", "OK");
            return;
        }

        if (!ValiderChamps()) return;

        _etudiantSelectionne.Nom = EntryNom.Text;
        _etudiantSelectionne.Prenom = EntryPrenom.Text;
        _etudiantSelectionne.Age = int.Parse(PickerAge.SelectedItem.ToString());
        _etudiantSelectionne.Sexe = RadioHomme.IsChecked ? "Homme" : "Femme";
        _etudiantSelectionne.PhotoPath = _photoPathTemp;

        await _dbService.SaveEtudiantAsync(_etudiantSelectionne);
        await ChargerEtudiants();
        ViderChamps();
    }

    // Supprimer un étudiant
    private async void OnSupprimerClicked(object sender, EventArgs e)
    {
        if (_etudiantSelectionne == null)
        {
            await DisplayAlert("Erreur", "Sélectionnez un étudiant à supprimer", "OK");
            return;
        }

        bool confirme = await DisplayAlert("Confirmation", "Supprimer cet étudiant ?", "Oui", "Non");
        if (!confirme) return;

        await _dbService.DeleteEtudiantAsync(_etudiantSelectionne);
        await ChargerEtudiants();
        ViderChamps();
    }

    // Convoquer par email
   private async void OnConvoquerClicked(object sender, EventArgs e)
{
    var selectionnes = _etudiants.ToList();


        if (selectionnes.Count == 0)
        {
            await DisplayAlert("Erreur", "Sélectionnez au moins un étudiant", "OK");
            return;
        }

        DateTime dateConvocation = DatePickerConvocation.Date;

        // Vérifier que ce n'est ni samedi ni dimanche
        if (dateConvocation.DayOfWeek == DayOfWeek.Saturday || dateConvocation.DayOfWeek == DayOfWeek.Sunday)
        {
            await DisplayAlert("Erreur", "La date choisie ne peut pas être un samedi ou un dimanche", "OK");
            return;
        }

        string dateFormatee = dateConvocation.ToString("dd/MM/yyyy");

        try
        {
            foreach (var etudiant in selectionnes)
            {
              var message = new EmailMessage
{
    Subject = "Convocation - Administration",
    Body = $"Cher(e) étudiant(e),\n\n" +
           $"Vous êtes invité(e) à vous présenter à l'administration le {dateFormatee} à 9h00.\n\n" +
           $"Bien à vous.",
    BodyFormat = EmailBodyFormat.PlainText
};

                await Email.ComposeAsync(message);
            }
        }
        catch (FeatureNotSupportedException)
        {
            await DisplayAlert("Erreur", "Aucune application email n'est configurée sur cet appareil", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erreur", ex.Message, "OK");
        }
    }

    // Planifier la notification hebdomadaire (lundi 10h)
    private async Task PlanifierNotificationHebdomadaire()
    {
        DateTime maintenant = DateTime.Now;
        int joursJusquaLundi = ((int)DayOfWeek.Monday - (int)maintenant.DayOfWeek + 7) % 7;
        if (joursJusquaLundi == 0 && maintenant.Hour >= 10)
            joursJusquaLundi = 7;

        DateTime prochainLundi = maintenant.Date.AddDays(joursJusquaLundi).AddHours(10);

        var liste = await _dbService.GetEtudiantsAsync();
        int nombreEtudiants = liste.Count;
        double moyenneAge = liste.Count > 0 ? liste.Average(et => et.Age) : 0;

        var notification = new NotificationRequest
        {
            NotificationId = 1000,
            Title = "Rapport hebdomadaire",
            Description = $"Nombre d'étudiants : {nombreEtudiants} | Moyenne d'âge : {moyenneAge:F1} ans",
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = prochainLundi,
                RepeatType = NotificationRepeat.Weekly
            }
        };

        await LocalNotificationCenter.Current.Show(notification);
    }

    // Validation des champs
    private bool ValiderChamps()
    {
        if (string.IsNullOrWhiteSpace(EntryNom.Text) || !EntryNom.Text.All(char.IsLetter))
        {
            DisplayAlert("Erreur", "Nom invalide (lettres uniquement)", "OK");
            return false;
        }
        if (string.IsNullOrWhiteSpace(EntryPrenom.Text) || !EntryPrenom.Text.All(char.IsLetter))
        {
            DisplayAlert("Erreur", "Prénom invalide (lettres uniquement)", "OK");
            return false;
        }
        if (PickerAge.SelectedItem == null)
        {
            DisplayAlert("Erreur", "Sélectionnez un âge", "OK");
            return false;
        }
        if (!RadioHomme.IsChecked && !RadioFemme.IsChecked)
        {
            DisplayAlert("Erreur", "Sélectionnez le sexe", "OK");
            return false;
        }
        return true;
    }

    private void ViderChamps()
    {
        EntryNom.Text = string.Empty;
        EntryPrenom.Text = string.Empty;
        PickerAge.SelectedItem = null;
        RadioHomme.IsChecked = false;
        RadioFemme.IsChecked = false;
        ImagePhoto.Source = null;
        _photoPathTemp = null;
        _etudiantSelectionne = null;
    }
}