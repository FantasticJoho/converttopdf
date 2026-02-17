# testpdf — Génération de factures PDF depuis des templates SVG

API web .NET 8 (minimal API) qui génère des factures PDF à partir de données JSON. Les PDF sont produits à partir de templates SVG, convertis en PDF vectoriel via **Svg.Skia** + **SkiaSharp**. Le texte reste sélectionnable et le rendu ne pixellise pas au zoom.

## Structure du projet

```
testpdf/
├── testpdf.sln
├── src/testpdf/              # Projet principal (API)
│   ├── Program.cs            # Point d'entrée, endpoint POST /generatepdf
│   ├── Models/               # Modèles de données et validation
│   │   ├── Facture.cs        # Modèle domaine (Facture, Rayon, LigneFacture)
│   │   └── FactureRequest.cs # DTO d'entrée avec validation (DataAnnotations)
│   ├── Services/             # Logique métier
│   │   ├── ISvgTemplateService.cs
│   │   ├── SvgTemplateService.cs   # Chargement template SVG, remplissage, pagination
│   │   ├── IPdfGeneratorService.cs
│   │   └── PdfGeneratorService.cs  # Conversion SVG → PDF via SkiaSharp
│   └── Templates/
│       └── facture-page.svg  # Template SVG (fourni par le designer)
└── tests/testpdf.Tests/      # Tests unitaires et d'intégration
    ├── ModelsTests.cs
    ├── FactureRequestValidationTests.cs
    ├── SvgTemplateServiceTests.cs
    ├── PdfGeneratorServiceTests.cs
    └── EndpointIntegrationTests.cs
```

## Prérequis

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Aucune dépendance native (tourne tel quel dans un container `mcr.microsoft.com/dotnet/aspnet:8.0`)

## Lancer l'application

```bash
cd src/testpdf
dotnet run
```

L'API démarre sur `http://localhost:5243`. En mode Development, Swagger est disponible sur `http://localhost:5243/swagger`.

## Tester via curl

### Générer une facture simple (1 page)

```bash
curl -X POST http://localhost:5243/generatepdf \
  -H "Content-Type: application/json" \
  -o facture.pdf \
  -d '{
    "numero": "FAC-2026-001",
    "client": "Acme Corp",
    "adresse": "42 avenue des Champs, 75008 Paris",
    "date": "2026-02-17",
    "rayons": [
      {
        "nom": "Fruits & Légumes",
        "lignes": [
          { "produit": "Pommes Bio 1kg", "quantite": 3, "prixUnitaire": 4.50 },
          { "produit": "Carottes 500g", "quantite": 2, "prixUnitaire": 2.30 }
        ]
      }
    ]
  }'
```

Le fichier `facture.pdf` est créé dans le répertoire courant.

### Générer une facture volumineuse (multi-pages automatique)

```bash
curl -X POST http://localhost:5243/generatepdf \
  -H "Content-Type: application/json" \
  -o facture-multi.pdf \
  -d '{
    "numero": "FAC-2026-002",
    "client": "SuperMarché Central",
    "adresse": "1 rue du Commerce, 69001 Lyon",
    "date": "2026-02-17",
    "rayons": [
      {
        "nom": "Boulangerie",
        "lignes": [
          { "produit": "Baguette tradition", "quantite": 10, "prixUnitaire": 1.20 },
          { "produit": "Pain de campagne", "quantite": 5, "prixUnitaire": 3.50 },
          { "produit": "Croissants (lot de 6)", "quantite": 3, "prixUnitaire": 4.80 },
          { "produit": "Pain aux céréales", "quantite": 4, "prixUnitaire": 2.90 }
        ]
      },
      {
        "nom": "Crèmerie",
        "lignes": [
          { "produit": "Lait demi-écrémé 1L", "quantite": 12, "prixUnitaire": 1.10 },
          { "produit": "Beurre doux 250g", "quantite": 6, "prixUnitaire": 2.50 },
          { "produit": "Yaourts nature (x8)", "quantite": 4, "prixUnitaire": 3.20 },
          { "produit": "Fromage comté 200g", "quantite": 3, "prixUnitaire": 5.60 }
        ]
      },
      {
        "nom": "Épicerie",
        "lignes": [
          { "produit": "Riz basmati 1kg", "quantite": 10, "prixUnitaire": 2.40 },
          { "produit": "Huile d olive vierge 1L", "quantite": 4, "prixUnitaire": 8.90 },
          { "produit": "Sauce tomate 500ml", "quantite": 8, "prixUnitaire": 1.60 },
          { "produit": "Pâtes penne 500g", "quantite": 12, "prixUnitaire": 1.30 },
          { "produit": "Conserves haricots verts", "quantite": 6, "prixUnitaire": 2.10 },
          { "produit": "Café moulu 250g", "quantite": 3, "prixUnitaire": 6.50 }
        ]
      }
    ]
  }'
```

### Tester la validation (requête invalide)

```bash
curl -X POST http://localhost:5243/generatepdf \
  -H "Content-Type: application/json" \
  -d '{ "numero": "", "client": "", "rayons": [] }'
```

Retourne un `400 Bad Request` avec le détail des erreurs de validation.

## Tester via testpdf.http (VS Code)

Le fichier `src/testpdf/testpdf.http` contient des requêtes prêtes à l'emploi. Pour les utiliser :

1. Installer l'extension [REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client) dans VS Code
2. Lancer l'application (`dotnet run` dans `src/testpdf`)
3. Ouvrir `src/testpdf/testpdf.http`
4. Cliquer sur **Send Request** au-dessus de chaque requête

Le fichier contient 3 requêtes : une facture simple, une facture volumineuse multi-pages, et une requête invalide pour vérifier la validation.

## Lancer les tests

```bash
# Depuis la racine du projet
dotnet test

# Ou avec plus de détails
dotnet test --verbosity normal
```

Les tests couvrent :

| Fichier | Type | Contenu |
|---------|------|---------|
| `ModelsTests.cs` | Unitaire | Calculs de totaux (LigneFacture, Rayon, Facture) |
| `FactureRequestValidationTests.cs` | Unitaire | Règles de validation du DTO d'entrée |
| `SvgTemplateServiceTests.cs` | Unitaire | Échappement XML, formatage monétaire, génération SVG, pagination |
| `PdfGeneratorServiceTests.cs` | Unitaire | Conversion SVG → PDF, gestion des erreurs |
| `EndpointIntegrationTests.cs` | Intégration | Appels HTTP complets via `WebApplicationFactory` |

## Comment ça fonctionne

### Flux de traitement

```
Requête JSON ──► Validation ──► Construction SVG ──► Conversion PDF ──► Réponse HTTP
                (DataAnnotations)  (SvgTemplateService) (PdfGeneratorService)
```

1. **Réception** : L'endpoint `POST /generatepdf` reçoit un JSON décrivant la facture (numéro, client, rayons avec lignes de produits)

2. **Validation** : Le `FactureRequest` est validé via `DataAnnotations` et `IValidatableObject` (champs requis, longueurs, quantités > 0, prix ≥ 0). En cas d'erreur → `400` avec le détail

3. **Construction SVG** : Le `SvgTemplateService` charge le template `facture-page.svg` et le remplit avec les données :
   - Les caractères spéciaux (`&`, `<`, `>`, `"`, `'`) sont échappés pour produire du XML valide
   - Le contenu est paginé automatiquement : si les lignes débordent d'une page, elles continuent sur la suivante avec la mention "(suite)"
   - Chaque page est un SVG complet avec en-tête, numérotation et contenu

4. **Conversion PDF** : Le `PdfGeneratorService` convertit chaque SVG en page PDF vectorielle via `Svg.Skia` + `SkiaSharp` (`SKDocument.CreatePdf()`). Le résultat est un PDF natif (pas une image), le texte est sélectionnable

5. **Réponse** : Le PDF est renvoyé avec `Content-Type: application/pdf`

### Pagination automatique

L'API produit automatiquement le bon nombre de pages :
- Peu de lignes → 1 page
- Beaucoup de lignes → N pages avec numérotation (Page 1/3, 2/3, etc.)
- Si un rayon est coupé entre deux pages, il reprend avec le titre "NomDuRayon (suite)"

### Contrainte Docker

L'application utilise uniquement des bibliothèques .NET managed (Svg.Skia, SkiaSharp). Aucune dépendance native à installer. Elle tourne directement sur l'image `mcr.microsoft.com/dotnet/aspnet:8.0` sans modification.

## Format du body JSON

```json
{
  "numero": "FAC-2026-001",         // Requis, max 50 caractères
  "client": "Nom du client",        // Requis, max 200 caractères
  "adresse": "Adresse du client",   // Optionnel, max 500 caractères
  "date": "2026-02-17",             // Optionnel (défaut : date du jour)
  "rayons": [                       // Requis, 1 à 100 rayons
    {
      "nom": "Nom du rayon",        // Requis, max 100 caractères
      "lignes": [                   // Requis, 1 à 500 lignes par rayon
        {
          "produit": "Nom produit", // Requis, max 200 caractères
          "quantite": 3,            // Requis, entre 1 et 99999
          "prixUnitaire": 4.50      // Requis, entre 0 et 999999.99
        }
      ]
    }
  ]
}
```

## Guide du template SVG pour les designers

### Polices embarquées (base64)

Le moteur de rendu (Svg.Skia / SkiaSharp) n'a pas accès aux polices système dans un container Docker. Pour garantir un rendu fidèle, **les polices doivent être embarquées directement dans le SVG** au format base64 via `@font-face` dans un bloc `<defs><style>`.

Exemple avec une police `.woff2` encodée en base64 :

```xml
<svg xmlns="http://www.w3.org/2000/svg" width="595" height="842" viewBox="0 0 595 842">
  <defs>
    <style>
      @font-face {
        font-family: 'MaPolice';
        src: url('data:font/woff2;base64,d09GMgABAAAAA...') format('woff2');
        font-weight: 400;
        font-style: normal;
      }
      @font-face {
        font-family: 'MaPolice';
        src: url('data:font/woff2;base64,a1bCdEfGhIjK...') format('woff2');
        font-weight: 700;
        font-style: normal;
      }

      .title { font-family: 'MaPolice', sans-serif; font-size: 28px; font-weight: bold; }
      .value { font-family: 'MaPolice', sans-serif; font-size: 12px; }
    </style>
  </defs>
  <!-- contenu du template -->
</svg>
```

**Comment encoder une police en base64 :**

```bash
# Linux / macOS
base64 -w 0 MaPolice-Regular.woff2 > MaPolice-Regular.b64

# PowerShell (Windows)
[Convert]::ToBase64String([IO.File]::ReadAllBytes("MaPolice-Regular.woff2")) | Set-Content MaPolice-Regular.b64
```

Puis copier le contenu du fichier `.b64` dans le `src: url('data:font/woff2;base64,ICI')`.

**Formats supportés :** `woff2` (recommandé, le plus léger), `woff`, `ttf`. Éviter `eot` et `svg` (anciens formats).

**Variantes de poids :** Déclarer un `@font-face` par combinaison `font-weight` / `font-style`. Ne pas mettre toutes les variantes dans un seul bloc.

### Contraintes du SVG

Le SVG est du XML. Le moteur de rendu (`Svg.Skia`) parse le fichier comme du XML strict. Toute erreur de syntaxe provoque un crash. Voici les règles à respecter :

#### Caractères interdits dans le texte et les attributs

| Caractère | Interdit | Remplacer par | Exemple |
|-----------|----------|---------------|---------|
| `&` | Oui | `&amp;` | `Fruits &amp; Légumes` |
| `<` | Oui | `&lt;` | `prix &lt; 10` |
| `>` | Oui | `&gt;` | `10 &gt; 5` |
| `"` | Dans les attributs entre `"` | `&quot;` | `fill="&quot;red&quot;"` |
| `'` | Dans les attributs entre `'` | `&apos;` | `font-family='l&apos;arial'` |

> **Note :** Les données dynamiques (nom client, produits, etc.) sont échappées automatiquement par le code C# via `SecurityElement.Escape()`. Le designer n'a pas besoin de s'en soucier pour les placeholders `{{...}}`. Par contre, tout texte statique écrit directement dans le SVG **doit** respecter ces règles.

#### Fonctions CSS interdites dans les attributs XML

Les valeurs CSS contenant des virgules ou des parenthèses **ne doivent pas être utilisées dans les attributs SVG directs**. Elles doivent être placées dans un bloc `<style>` à l'intérieur de `<defs>`.

```xml
<!-- ❌ INTERDIT : rgba() dans un attribut -->
<text fill="rgba(255,255,255,0.8)">Mon texte</text>

<!-- ✅ CORRECT : utiliser une classe CSS -->
<defs>
  <style>
    .texte-clair { fill: white; opacity: 0.8; }
  </style>
</defs>
<text class="texte-clair">Mon texte</text>

<!-- ✅ CORRECT : couleur hex dans l'attribut (pas de virgules) -->
<text fill="#CCCCCC">Mon texte</text>
```

#### Symbole Euro (€)

Le caractère `€` doit être écrit en entité XML `&#x20AC;` dans le SVG :

```xml
<!-- ❌ Peut poser problème selon l'encodage -->
<text>12.50 €</text>

<!-- ✅ CORRECT -->
<text>12.50 &#x20AC;</text>
```

> **Note :** Le code C# utilise déjà `&#x20AC;` pour injecter les montants. Seuls les textes statiques du template sont concernés.

#### Placeholders disponibles

Le template doit contenir ces placeholders qui seront remplacés par le moteur :

| Placeholder | Remplacé par |
|-------------|-------------|
| `{{NUMERO}}` | Numéro de facture |
| `{{DATE}}` | Date au format `dd/MM/yyyy` |
| `{{ENTREPRISE}}` | Nom de l'entreprise |
| `{{CONTENT}}` | Contenu dynamique (infos client + lignes de produits) |
| `{{CONTENT_Y_OFFSET}}` | Décalage vertical du contenu (géré automatiquement) |
| `{{PAGE}}` | Numéro de page courant |
| `{{TOTAL_PAGES}}` | Nombre total de pages |

#### Dimensions recommandées

```xml
<svg xmlns="http://www.w3.org/2000/svg" width="595" height="842" viewBox="0 0 595 842">
```

Les dimensions `595 × 842` correspondent à une page A4 en points (72 dpi). Ne pas les changer sauf besoin spécifique.

#### Checklist pour le designer

- [ ] SVG valide en tant que XML (pas d'`&` nu, pas de balises non fermées)
- [ ] Polices embarquées en base64 via `@font-face` (pas de référence à des polices système)
- [ ] Pas de `rgba()`, `hsl()`, ou `calc()` dans les attributs SVG directs (les mettre dans `<style>`)
- [ ] Euro écrit `&#x20AC;` dans le texte statique
- [ ] Tous les placeholders `{{...}}` présents
- [ ] Dimensions du SVG : `595 × 842` (A4)
- [ ] Tester le SVG en l'ouvrant dans un navigateur avant de le livrer
