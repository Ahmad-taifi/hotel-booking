# Atlas Hotel - Application de réservation d'hôtel

Mini-projet .NET : gestion des réservations d'un hôtel.

## Les deux applications

- **Hotel.Desktop** : back-office WPF pour les administrateurs (Windows uniquement)
- **Hotel.Web** : site ASP.NET Core MVC pour les clients

Les deux utilisent **Hotel.Core** (entités, PDF, QR Code, email) et **Hotel.Data** (Entity Framework Core + SQLite).

## Architecture

La solution est découpée en 4 projets. Les deux applications partagent la même logique métier et la même base de données.

```
HotelBooking.sln
├── Hotel.Core      Entités (Client, Room, Reservation...) + services PDF, QR Code, Email
├── Hotel.Data      DbContext (EF Core, SQLite), données initiales, ReservationService
├── Hotel.Desktop   Back-office WPF (administrateurs)
└── Hotel.Web       Front-office ASP.NET Core MVC (clients)
```

```
 Hotel.Desktop (WPF)      Hotel.Web (MVC)
          |                      |
          +----------+-----------+
                     |
                Hotel.Data  (EF Core + SQLite)
                     |
                Hotel.Core  (entités + services)
```

Dépendances : `Hotel.Data` utilise `Hotel.Core`. `Hotel.Desktop` et `Hotel.Web` utilisent `Hotel.Core` et `Hotel.Data`.

**Entités** : User, Client, RoomType, Room, Reservation, Payment.
Un type de chambre a plusieurs chambres, un client a plusieurs réservations, une réservation a plusieurs paiements.

**Technologies** : .NET 8, Entity Framework Core, SQLite, WPF, ASP.NET Core MVC, MailKit (email), QuestPDF (PDF), QRCoder (QR Code), CsvHelper (CSV), BCrypt (mots de passe), Serilog (logs).

## Fonctionnalités

**Back-office** : connexion, tableau de bord, gestion des clients, chambres, types de chambres, utilisateurs, réservations (recherche, filtre, tri, pagination), paiements, export CSV, bon de réservation PDF avec QR Code, envoi par email.

**Site web** : création de compte, connexion, recherche des chambres disponibles, réservation avec email de confirmation, mes réservations, téléchargement du PDF, annulation.

## Lancer le projet

Prérequis : [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

Site web :

    dotnet run --project Hotel.Web

Back-office (Windows) :

    dotnet run --project Hotel.Desktop

La base de données SQLite se crée toute seule au premier lancement.

Compte administrateur : `admin` / `admin123`

## Vérifier le partage des réservations

Sous Windows, lancez les deux applications sur le même ordinateur avec le même compte Windows. Elles utilisent alors le même fichier SQLite, `%LOCALAPPDATA%\HotelBooking\hotel.db`.

1. Sur le site web, créez un compte client et réservez une chambre pour deux nuits. Notez le numéro de la chambre et les dates.
2. Dans le back-office, ouvrez l’onglet **Reservations** et retrouvez la réservation au nom du client.
3. Sur le site, relancez la recherche pour les mêmes dates. La chambre réservée ne doit plus apparaître parmi les chambres disponibles.

Le jour du départ peut servir de date d’arrivée au client suivant. Par exemple, une réservation du 10 au 12 occupe les nuits du 10 et du 11. La chambre peut donc être réservée dès le 12 si elle est active et qu’aucune autre réservation confirmée ne couvre le nouveau séjour.

## Équipe

- Ahmad Yassine Taifi
- Hanaa Ait Ouanmid
- Mohamed Reda Meskine
