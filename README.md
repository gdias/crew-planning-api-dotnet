# Crew planning API — learn .NET

[![CI](https://github.com/gdias/crew-planning-api-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/gdias/crew-planning-api-dotnet/actions/workflows/ci.yml)

Petite API web en **ASP.NET Core** (.NET 10), écrite pour apprendre les bases de .NET côté serveur : création d’endpoints HTTP, modèle de domaine, accès aux données avec Entity Framework Core, tests et exécution en conteneur.

Le fil conducteur est un **planning d’équipage** : des membres d’équipage et leurs **duties** (vols, standby, formation, etc.). Le domaine est simple à visualiser, avec des contraintes réalistes sur les dates.

L’idée n’est pas de livrer un produit fini, mais d'explorer les principes de fonctionnement à l'aide d'une API que l'on pourrait utiliser à l'aide d'un front.

## Démarrage rapide

Seul [Docker](https://www.docker.com/) avec Docker Compose est nécessaire.

```bash
git clone https://github.com/gdias/crew-planning-api-dotnet.git
cd crew-planning-api-dotnet
docker compose up -d --build
```

Au premier lancement, créer les tables :

```bash
docker compose exec api dotnet ef database update --project src/Api
```

L’API écoute sur [http://127.0.0.1:5080](http://127.0.0.1:5080). Créer un membre, puis lui affecter un service :

```bash
curl -i -X POST http://127.0.0.1:5080/crew-members \
  -H "Content-Type: application/json" \
  -d '{"firstName":"Anna","lastName":"Martin","role":"Pilot"}'

# crewMemberId : l'id renvoyé par la requête précédente (ex:1)
curl -i -X POST http://127.0.0.1:5080/duties \
  -H "Content-Type: application/json" \
  -d '{"crewMemberId":1,"type":"Flight","reference":"AF1234","startUtc":"2026-12-16T08:00:00Z","endUtc":"2026-12-16T12:00:00Z"}'
```

### Tests

```bash
docker compose exec api dotnet test tests/Api.Tests
```

### Nouvelle migration

Après une modification du modèle de données :

```bash
docker compose exec api dotnet ef migrations add [NomDeLaMigration] --project src/Api
docker compose exec api dotnet ef database update --project src/Api
```

## Endpoints

| Méthode | Route                                 | Rôle                                                         | Réponses                   |
| ------- | ------------------------------------- | ------------------------------------------------------------ | -------------------------- |
| `GET`   | `/crew-members`                       | Lister les membres                                           | `200`                      |
| `GET`   | `/crew-members/{id}`                  | Lire un membre                                               | `200`, `404`               |
| `POST`  | `/crew-members`                       | Créer un membre                                              | `201`                      |
| `GET`   | `/crew-members/{crewMemberId}/duties` | Planning d’un membre, filtrable par période (`from` et `to`) | `200`                      |
| `POST`  | `/duties`                             | Planifier un service                                         | `201`, `400`, `404`, `409` |

En développement, la description OpenAPI est disponible sur `/openapi/v1.json`.

## Règles métier

À la création d’un service (/duties) :

- la fin doit être postérieure au début (`400`) ;
- deux services d’un même membre ne peuvent pas se chevaucher (`409`) ;
- un membre doit avoir **au moins 12 h de repos** avec le service précédent et avec le suivant (`409`).

> La règle de repos est volontairement simplifiée

Les dates sont acceptées avec n’importe quel fuseau, puis converties et stockées en UTC.

## Architecture

```text
Interface Client (Next.js / React / curl)
        │  HTTP + JSON
        ▼
┌───────────────────┐
│  ASP.NET Core     │  ← Program.cs : services et démarrage
│  (src/Api)        │  ← Endpoints/ : routes et handlers
└─────────┬─────────┘
          │  EF Core
          ▼
┌───────────────────┐
│  PostgreSQL       │  ← tables CrewMembers, Duties
└───────────────────┘
```

### Modèle métier

| Entité       | Rôle                                                                                                                  |
| ------------ | --------------------------------------------------------------------------------------------------------------------- |
| `CrewMember` | Personne de l’équipage : prénom, nom, rôle (pilote, PNC, etc.).                                                       |
| `Duty`       | Créneau planifié pour un membre : type (Flight, Standby, Training…), référence (ex. numéro de vol), début/fin en UTC. |

Un membre a **plusieurs** duties. Supprimer un membre en base supprime aussi ses duties (cascade).

## Choix techniques

- **Docker** : pas de SDK à installer sur le Mac, et un environnement facile à reproduire.
- **Port 5080** : évite le port 5000, utilisé par AirPlay sur macOS. Le port reste 8080 à l’intérieur du conteneur, sans conflit avec d’éventuelles applications locales.
- **`dotnet watch`** : proche de ce que l’on connaît avec Node.js, il recompile et relance l’API à chaque modification. Le polling force la détection des changements depuis le conteneur, et l’API redémarre seule quand le rechargement à chaud est impossible.
- **Volumes nommés pour `bin/` et `obj/` de l’API** : les artefacts générés sous Linux restent isolés des fichiers du Mac, et le bind mount n’est pas ralenti par de nombreux petits fichiers.
- **Volume de cache NuGet** : comme le cache npm, il évite de retélécharger les paquets quand le conteneur est recréé.
- **GitHub Actions** : compile l’API et lance les tests à chaque push sur `main` et à chaque pull request.

La base n’est accessible que depuis le réseau interne de Compose (`Host=db`). Les identifiants `postgres` / `postgres` ne servent qu’au développement.

## Notions .NET abordées

1. **ASP.NET Core** : `WebApplication`, injection de dépendances, variables d’environnement.
2. **Minimal APIs** : groupes de routes, handlers, réponses typées avec `TypedResults`.
3. **OpenAPI** : description générée en développement (`MapOpenApi`).
4. **Entity Framework Core** : `DbContext`, configuration fluent, relations, index, migrations, exécution différée des requêtes.
5. **PostgreSQL avec Npgsql** : `timestamptz` et dates en UTC.
6. **xUnit** : tests paramétrés avec `[Theory]` et `[InlineData]`.
7. **C# moderne** : types nullables, `required`, records, expressions de collection (`[]`), constructeurs primaires.

## Prochaines étapes

- Compléter le CRUD : `PUT`, `DELETE` et `GET /duties/{id}`.
- Valider les champs en entrée (présence, longueur) pour renvoyer un `400` clair.
- Gérer les accès concurrents : deux requêtes simultanées peuvent aujourd’hui créer des services qui se chevauchent.
- Ajouter des tests d’intégration sur les endpoints.
