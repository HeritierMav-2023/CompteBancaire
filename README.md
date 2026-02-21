# CompteBancaire
Explication

Lecture du fichier : Les trois premières lignes contiennent les métadonnées (solde de référence et taux de change). Les lignes suivantes sont les transactions.

Parsing : Utilisation de CultureInfo.InvariantCulture pour interpréter les nombres avec le point décimal.

Calcul du solde : Pour une date D, on somme toutes les transactions postérieures à D (strictement) après conversion en euros, puis on soustrait cette somme du solde de référence (28/02/2023). Cela fonctionne car :

Une transaction positive (revenu) augmente le solde ; pour remonter dans le temps, on doit la retirer.

Une transaction négative (dépense) diminue le solde ; pour remonter, on doit l'ajouter (soustraire un montant négatif).

Évolutivité : Le code est structuré en classes (Transaction, Compte) et utilise des méthodes bien séparées. Il serait facile d’ajouter d’autres fonctionnalités (ex : solde par catégorie, graphiques, etc.) sans tout réécrire.

Utilisation
Placez le fichier account.csv dans le même dossier que l’exécutable.

Lancez le programme, entrez une date au format JJ/MM/AAAA (par exemple 15/01/2022).

Le programme affiche le solde à cette date en euros.

Remarques
Les dates sont interprétées avec le format français (jour/mois/année).

Les montants sont en decimal pour éviter les erreurs d’arrondi.

La validation est basique mais couvre les cas courants.

<img width="1481" height="252" alt="image" src="https://github.com/user-attachments/assets/ee181b4b-97cc-478e-b2fa-74794ecda615" />
