# Aide-mémoire : Planification de tâches en C# (.NET 8) avec Cronos

## 1. Installation

Pour utiliser `CronExpression.Parse`, installez le package NuGet **Cronos** :

```bash
dotnet add package Cronos
```

---

## 2. Syntaxes supportées par `CronExpression.Parse`

### Format standard (5 champs)

`Minute Heure JourDuMois Mois JourDeLaSemaine`

```csharp
// Tous les jours à 02h14
CronExpression dailyTask = CronExpression.Parse("14 2 * * *");
```

### Avec les secondes (6 champs)

Nécessite l'option `CronFormat.IncludeSeconds` :

```csharp
// Tous les jours à 02h14m30s
CronExpression exactTask = CronExpression.Parse("30 14 2 * * *", CronFormat.IncludeSeconds);
```

### Raccourcis intégrés (Macros)

Cronos supporte des mots-clés prêts à l'emploi :

- `@hourly` : Toutes les heures (équivalent à `0 * * * *`)
- `@daily` : Tous les jours à minuit (équivalent à `0 0 * * *`)
- `@weekly` : Une fois par semaine, le dimanche à minuit (équivalent à `0 0 * * 0`)
- `@monthly` : Le 1er de chaque mois à minuit (équivalent à `0 0 1 * *`)

```csharp
CronExpression daily = CronExpression.Parse("@daily");
```

### Caractères spéciaux utiles

- `*` : Toutes les valeurs possibles (chaque minute, chaque jour, etc.)
- `,` : Liste de valeurs précises (ex: `"0 8,18 * * *"` pour 8h et 18h)
- `-` : Plage de valeurs (ex: `"0 8 * * 1-5"` du lundi au vendredi à 8h)
- `/` : Intervalle (ex: `"*/15 * * * *"` toutes les 15 minutes)
- `L` : Dernier jour du mois (ex: `"0 0 L * *"` le dernier jour de chaque mois à minuit)

---

## 3. Ce que vous pouvez écrire dans votre code

### Option A : Déclarer directement une variable `CronExpression`

**Oui**, vous pouvez écrire :

```csharp
using Cronos;

CronExpression DailyTask = CronExpression.Parse("14 2 * * *");
```

_Note : `DailyTask` est ici un objet `CronExpression` (une règle de calcul), pas une fonction qui s'exécute toute seule. Pour obtenir la prochaine date d'exécution :_

```csharp
DateTime? prochaineDate = DailyTask.GetNextOccurrence(DateTime.UtcNow);
```

### Option B : Créer une méthode utilitaire `DailyTask(...)`

Pour reproduire la syntaxe avec des paramètres séparés (`minute`, `hour`, `day`, `month`) :

```csharp
using Cronos;

public static class CronHelper
{
    public static CronExpression DailyTask(int minute, int hour, string day = "*", string month = "*", string dayOfWeek = "*")
    {
        string cronString = $"{minute} {hour} {day} {month} {dayOfWeek}";
        return CronExpression.Parse(cronString);
    }
}

// Utilisation dans le code :
CronExpression maTache = CronHelper.DailyTask(14, 2, "*", "*");
DateTime? prochaine = maTache.GetNextOccurrence(DateTime.UtcNow);
```
