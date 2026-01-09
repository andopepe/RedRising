# CardDefinition
A Unity ScriptableObject for Red Rising card data.

CardDefinition defines the complete data model for a single Red Rising card. It includes identity fields, color, artwork, synergies, abilities, end-game effects, and internal metadata. The inspector layout uses Alchemy Inspector to show only relevant fields and keep the workflow clean.

## Features
- Full card identity (name, color, artwork, role)
- Core point value for end-game scoring
- Synergy system for color-based or card-specific bonuses/penalties
- Ability system (regular ability, end-game bonus, end-of-game ability)
- Unique internal ID generation
- Automatic version tracking using OnValidate
- Inspector-friendly layout with conditional fields

## CardColor Enum
Available castes/colors:

Blue, Brown, Copper, Gold, Gray, Green, Obsidian, Orange, Pink, Red, Silver, Violet, White, Yellow

## Card Data Structure

### Identity
- cardName — Display name
- color — CardColor enum
- artwork — Sprite used for the card
- role — Flavor or lore text

### Core Value
- coreValue — Base end-game point value

### Synergies
Each synergy entry may include:
- useTargetColor — Enables color target
- targetColor — CardColor being targeted
- useSpecificCard — Enables specific card target
- specificCard — Reference to another CardDefinition
- description — Inspector-only text summary
- points — Bonus or penalty value
- showAsStripe — Visually shows synergy as a stripe
- isDislike — Marks it as a dislike with a red X
- useStripeColorOverride — Optional override toggle
- stripeColorOverride — Replacement color

### Abilities
- hasAbility
- abilityType — Simple category label
- abilityDescription — Rule text

### End-Game Text
- hasEndGameBonus / endGameText
- hasEndOfGameAbility / endOfGameText

### Metadata
- internalId — Persistent GUID
- GenerateInternalId() — Creates an ID if empty
- editorVersion (editor only) — Auto-incremented on Validate

## Editor Notes
- Uses Alchemy Inspector to hide/show fields based on toggles
- Internal IDs should be generated once per card
- Version tracking helps detect data changes in editor workflows
- Attributes have no effect in runtime builds
