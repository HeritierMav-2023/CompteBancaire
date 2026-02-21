using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CompteBancaire
{
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                // Chemin du fichier CSV (à adapter si nécessaire)
                string cheminFichier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "account.csv");

                if (!File.Exists(cheminFichier))
                {
                    Console.WriteLine($"Fichier introuvable : {cheminFichier}");
                    return;
                }
                // Lecture du fichier
                var lignes = File.ReadAllLines(cheminFichier);

                // Parser les métadonnées : solde de référence et taux
                var (dateReference, soldeReference) = ParserLigneReference(lignes[0]);
                var taux = ParserTaux(lignes[1], lignes[2]);

                // Les transactions commencent après l'en-tête (ligne 3)
                var transactions = new List<Transaction>();
                for (int i = 4; i < lignes.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lignes[i])) continue;
                    transactions.Add(ParserTransaction(lignes[i]));
                }

                // Création du compte
                var compte = new Compte(dateReference, soldeReference, taux, transactions);

                // Demande de la date à l'utilisateur
                Console.WriteLine("Entrez une date (format JJ/MM/AAAA) entre le 01/01/2022 et le 28/02/2023 :");
                string input = Console.ReadLine();

                if (!DateTime.TryParseExact(input, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateDemandee))
                {
                    Console.WriteLine("Format de date invalide. Utilisez JJ/MM/AAAA.");
                    return;
                }

                // Calcul du solde
                decimal solde = compte.GetSolde(dateDemandee);
                Console.WriteLine($"Solde au {dateDemandee:dd/MM/yyyy} : {solde:F2} EUR");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur : {ex.Message}");
            }
        }

        // Extrait la date de référence et le solde de la première ligne
        private static (DateTime, decimal) ParserLigneReference(string ligne)
        {
            // Exemple : "Compte au 28/02/2023 : 8300.00 EUR"
            var parties = ligne.Split(':');
            if (parties.Length != 2)
                throw new FormatException("Format de ligne de référence invalide.");

            // Partie date : "Compte au 28/02/2023 "
            var datePart = parties[0].Replace("Compte au", "").Trim();
            if (!DateTime.TryParseExact(datePart, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                throw new FormatException($"Date invalide : {datePart}");

            // Partie solde : " 8300.00 EUR"
            var soldePart = parties[1].Trim();
            var mots = soldePart.Split(' ');
            if (mots.Length != 2 || !decimal.TryParse(mots[0], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal solde))
                throw new FormatException($"Solde invalide : {soldePart}");

            return (date, solde);
        }

        // Extrait les taux de change des deux lignes suivantes
        private static Dictionary<string, decimal> ParserTaux(string ligneJpy, string ligneUsd)
        {
            var taux = new Dictionary<string, decimal>();

            // EUR/JPY : 0.482
            var partiesJpy = ligneJpy.Split(':');
            if (partiesJpy.Length == 2 && decimal.TryParse(partiesJpy[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tauxJpy))
                taux.Add("JPY", tauxJpy);
            else
                throw new FormatException("Taux JPY invalide.");

            // EUR/USD : 1.445
            var partiesUsd = ligneUsd.Split(':');
            if (partiesUsd.Length == 2 && decimal.TryParse(partiesUsd[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tauxUsd))
                taux.Add("USD", tauxUsd);
            else
                throw new FormatException("Taux USD invalide.");

            return taux;
        }


        // Parse une ligne de transaction
        private static Transaction ParserTransaction(string ligne)
        {
            var champs = ligne.Split(';');
            if (champs.Length < 4)
                throw new FormatException($"Ligne de transaction invalide : {ligne}");

            // Date;Montant;Devise;Catégorie
            if (!DateTime.TryParseExact(champs[0].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                throw new FormatException($"Date invalide : {champs[0]}");

            if (!decimal.TryParse(champs[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal montant))
                throw new FormatException($"Montant invalide : {champs[1]}");

            string devise = champs[2].Trim();
            string categorie = champs[3].Trim();

            return new Transaction
            {
                Date = date,
                Montant = montant,
                Devise = devise,
                Categorie = categorie
            };
        }

    }

    // Représente une transaction
    public class Transaction
    {
        public DateTime Date { get; set; }
        public decimal Montant { get; set; }      // Montant dans sa devise d'origine
        public string Devise { get; set; }        // "EUR", "USD", "JPY"
        public string Categorie { get; set; }

        public override string ToString()
        {
            return $"{Date:dd/MM/yyyy} {Montant} {Devise} {Categorie}";
        }
    }

    // Gère le compte et les conversions
    public class Compte
    {
        private readonly Dictionary<string, decimal> _tauxChange;
        private readonly DateTime _dateReference;
        private readonly decimal _soldeReference;
        private readonly List<Transaction> _transactions;

        public Compte(DateTime dateReference, decimal soldeReference, Dictionary<string, decimal> taux, List<Transaction> transactions)
        {
            _dateReference = dateReference;
            _soldeReference = soldeReference;
            _tauxChange = taux;
            _transactions = transactions;
        }

        /// <summary>
        /// Calcule le solde en euros à une date donnée.
        /// Le solde à la date D = solde de référence - somme des transactions postérieures à D.
        /// </summary>
        public decimal GetSolde(DateTime date)
        {
            if (date > _dateReference)
                throw new ArgumentException($"La date demandée ({date:dd/MM/yyyy}) est postérieure à la date de référence ({_dateReference:dd/MM/yyyy}).");

            // Filtrer les transactions dont la date est strictement après la date demandée
            var transactionsApres = _transactions.Where(t => t.Date > date).ToList();

            // Somme des montants convertis en euros
            decimal somme = 0;
            foreach (var t in transactionsApres)
            {
                somme += ConvertirEnEuros(t.Montant, t.Devise);
            }

            return _soldeReference - somme;
        }

        private decimal ConvertirEnEuros(decimal montant, string devise)
        {
            if (devise == "EUR")
                return montant;

            if (_tauxChange.TryGetValue(devise, out var taux))
                return montant * taux;

            throw new InvalidOperationException($"Taux de change inconnu pour la devise {devise}");
        }
    }
}
