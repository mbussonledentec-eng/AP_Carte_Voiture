using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace APCommun.VueModels
{
    public partial class CarteVueModeles : ObservableObject
    {
        #region Instances
        private readonly ITransactionService transactionService;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public CarteVueModeles(ITransactionService transactionService)
        {
            this.transactionService = transactionService;
        }

        [ObservableProperty]
        private ObservableCollection<CartePossedee> cartesPossedees
            = new ObservableCollection<CartePossedee>();

        [ObservableProperty]
        private CartePossedee? carteSelectionnee;

        [ObservableProperty]
        private string message = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(EstDisponible))]
        private bool estOccupe;
        [ObservableProperty]
        private string recherche;

        #endregion

        #region Proprietes

        public bool EstDisponible => !EstOccupe;

        #endregion
        [RelayCommand]
        private async Task ChargerCartesAsync()
        {
            if (EstOccupe)
                return;

            EstOccupe = true;
            Message = "";
            try
            {
                CarteSelectionnee = null;
                CartesPossedees =
                    await transactionService.RecupererCartesPossedeesAsync();
                if (CartesPossedees.Count == 0)
                    Message = "Votre compte ne possède aucune carte.";
            }
            catch (Exception erreur)
            {
                Message = erreur.Message;
            }
            finally
            {
                EstOccupe = false;
            }
        }
    }
}
