---
paths:
  - "Assets/RollerDerby/Scripts/League/Core/**"
  - "Assets/RollerDerby/Tests/**"
---
# Núcleo de la liga

- El assembly tiene `noEngineReferences: true`: nada de `UnityEngine` en `League/Core`. Lo que necesite Unity, el catálogo o el perfil va en `LeagueService`.
- Azar solo con `LeagueRandom` y la semilla de la temporada. Nunca `System.Random` ni `UnityEngine.Random`: los resultados deben poder repetirse.
- Valores ajustables en `LeagueRules`, sin números sueltos en la lógica.
- Los modelos se guardan con `JsonUtility`: campos públicos, `[Serializable]`, sin diccionarios. No puede guardar objetos null, por eso existe `hasSeason`.
- Quien llama a `LeagueSeasonEngine` otorga el premio y guarda. El motor no toca ruedas ni disco.
- Todo cambio de regla lleva un test en `LeagueTests.cs`, con nombres `Tema_ComportamientoEsperado` en inglés.
