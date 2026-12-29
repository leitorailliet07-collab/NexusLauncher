# NexusLauncher

Lanceur Windows de jeux développé en WPF. Il regroupe une bibliothèque filtrable avec favoris et paramètres d'apparence, ainsi qu'un onglet Vodka Continued.

## Lancer l'application

Télécharge `NexusLauncher-Windows-x64.zip` depuis les releases, extrais le dossier complet puis exécute `NexusLauncher.exe`. Le dossier `Vodka` doit rester à côté de l'exécutable Nexus : il contient le lanceur Vodka et ses composants. Nexus démarre `Vodka/vodka-continued-launcher.exe` avec `Vodka` comme dossier de travail. Vodka vérifie et installe ses mises à jour depuis son propre écran de mise à jour.

La bibliothèque et les préférences Nexus sont conservées dans `%LOCALAPPDATA%/NexusLauncher`.

## Compiler

.NET SDK 11 avec WPF sous Windows est nécessaire.

```powershell
dotnet build work/NexusLauncher/NexusLauncher.csproj -c Release
```

Les fichiers du bundle Vodka proviennent du dossier Windows fourni avec l'application et sont distribués avec leur `LICENSE` GPL-3.0. Ils sont inclus dans l'archive de release, pas dans l'historique Git.
