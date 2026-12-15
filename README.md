# API C# depuis zéro — apprentissage .NET

Petit projet d’API web en **ASP.NET Core** (.NET 10), pensé pour apprendre les bases du stack Microsoft côté serveur : hébergement HTTP, modèle de domaine, accès aux données avec Entity Framework Core, et exécution en conteneur.

Le fil conducteur est un **planning d’équipage** (membres d’équipage et leurs **duties** : vols, standby, formation, etc.) — un domaine simple à visualiser, avec des relations et des contraintes réalistes (dates, clés étrangères, index).

---

## Principe de l’API

L’application expose des **endpoints HTTP** (API « minimal » : routes déclarées directement dans `Program.cs`). Le client envoie des requêtes JSON, le serveur répond après éventuelle lecture ou écriture en base PostgreSQL.

```text
Client (react / curl)
        │  HTTP
        ▼
┌───────────────────┐
│  ASP.NET Core     │  ← Program.cs, pipeline (HTTPS, OpenAPI en dev)
│  (src/Api)        │
└─────────┬─────────┘
          │  EF Core
          ▼
┌───────────────────┐
│  PostgreSQL       │  ← tables CrewMembers, Duties
└───────────────────┘
```

### Modèle métier (`src/Api/Domain`)

| Entité       | Rôle                                                                                                                  |
| ------------ | --------------------------------------------------------------------------------------------------------------------- |
| `CrewMember` | Personne de l’équipage : prénom, nom, rôle (pilote, PNC, etc.).                                                       |
| `Duty`       | Créneau planifié pour un membre : type (Flight, Standby, Training…), référence (ex. numéro de vol), début/fin en UTC. |

Un membre a **plusieurs** duties ; la suppression d’un membre peut supprimer ses duties (cascade configurée dans le contexte EF).

### Couche données (`src/Api/Data`)

`AppDbContext` mappe les entités vers PostgreSQL : longueurs max des champs, relation one-to-many, index `(CrewMemberId, StartUtc)` pour les requêtes de planning, contrainte SQL `EndUtc > StartUtc`.

### État actuel du code

- **En place** : projet Web, OpenAPI en développement, modèle + `DbContext`, Docker Compose (API + Postgres), `dotnet watch` pour le rechargement à chaud.
- **Point d’entrée de test** : `GET /sayHello/{name}` — vérifie que l’hôte répond.
- **À brancher ensuite** (objectifs d’apprentissage typiques) : enregistrer `AppDbContext` dans l’injection de dépendances, chaîne de connexion, migrations EF, puis CRUD ou endpoints de planning (lister les duties d’un membre sur une période, etc.).

---

## Apprentissage (.NET)

Ce dépôt sert de terrain de jeu pour comprendre, pas à pas :

1. **ASP.NET Core** — `WebApplication`, middleware, variables d’environnement, profils de lancement.
2. **Minimal APIs** — routes et handlers légers, nommage d’endpoints, évolution vers une vraie surface REST.
3. **OpenAPI** — documentation générée en dev (`MapOpenApi`).
4. **Entity Framework Core** — `DbContext`, configuration fluent, relations, contraintes et index ; outil `dotnet-ef` (installé dans l’image Docker dev).
5. **PostgreSQL avec Npgsql** — provider EF, chaîne `ConnectionStrings__Default` via Compose.
6. **Docker** — image multi-étapes (`dev` / `build` / `prod`), volumes pour ne pas polluer `bin/`/`obj/` sur la machine hôte, healthcheck de la base.
7. **Bonnes pratiques C# modernes** — nullable, `required`, collections primaires (`[]`), primary constructors sur le `DbContext`.

L’idée n’est pas de livrer un produit fini, mais de **relier chaque fichier à un concept .NET** en l’étendant progressivement.

---

## Prérequis

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (pour lancer hors Docker).
- [Docker](https://www.docker.com/) et Docker Compose (recommandé pour l’environnement complet avec Postgres).

---

### Choix techniques et orientation

- L'utilisation de Docker permet d'éviter un SDK sur mac et permet de placer le code dans un environnement reproductible facilement
- Le port 5080, permet d'éviter le port 5000 utilisé sur MacOS par AirPlay, le port reste 8080 en interne et de rentre pas en conflit avec d'éventuels applications locales.
- Build automatisés via `dotnet watch` : proche de ce que l'on connait dans les environnements Node.js, le watcher permet de rebuild et restart l'api et évite des décalages entre compilations à des modications de code. Le polling du watcher force la détection des changements.
- Des volumes nommés pour /bin & /obj : les artefacts sont générés sous Linux, donc isolés des fichiers du Mac, et on évite de ralentir le bind mount avec des milliers de petits fichiers à chaque build.
- Github action permet de build et de déclencher la CI à chaque push
- A volume de cache pour nuget (à l'image de npm) pour éviter de retélécharger les paquets à chaque rebuild de l'image

---

## Démarrage rapide

### Avec Docker Compose (recommandé)

Depuis la racine du dépôt :

```bash
git clone https://github.com/gdias/crew-planning-api-dotnet.git .
docker compose up --build
```

- API : [http://127.0.0.1:5080](http://127.0.0.1:5080)
- Exemple : `curl http://127.0.0.1:5080/sayHello/Guillaume`
- Les modifications du code sous `src/Api` sont prises en compte via `dotnet watch`.

La base écoute sur le réseau interne Compose (`Host=db`). Identifiants de développement : base `app`, utilisateur/mot de passe `postgres`.

### Migrations EF (une fois le `DbContext` enregistré dans `Program.cs`)

Dans le conteneur dev ou avec le SDK local :

```bash
dotnet ef migrations add InitialCreate --project src/Api
dotnet ef database update --project src/Api
```

---

## Structure du dépôt

```text
csharp-api-from-scratch/
├── compose.yaml          # API (watch) + PostgreSQL
├── Dockerfile            # cibles dev, build, prod
├── README.md
└── src/Api/
    ├── Program.cs        # point d’entrée et routes
    ├── Domain/           # entités métier
    ├── Data/             # AppDbContext
    ├── Api.http          # requêtes HTTP d’exemple (à aligner sur vos URLs)
    └── appsettings*.json
```

---

## Prochaines étapes suggérées

- Enregistrer `AddDbContext<AppDbContext>` et appliquer les migrations.
- Remplacer ou compléter `/sayHello` par des endpoints métier (membres, duties, filtres par dates).
- Valider les entrées (durée positive, chevauchements éventuels) et renvoyer des codes HTTP appropriés.
- Tester avec `Api.http` ou la UI OpenAPI en développement.
