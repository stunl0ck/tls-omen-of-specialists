<img src="docs/icon.png" alt="Mod Configuration Manager (MCM)" width="96" align="left" />

### Omen of Specialists
The Last Spell Mod

[![Version](https://img.shields.io/badge/version-1.0.0-blue)](https://www.nexusmods.com/thelastspell/mods/32)
[![Requires BepInEx 5 (x64)](https://img.shields.io/badge/requires-BepInEx%205.4.23%20(x64)-blue)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3)

**Download:** [Nexus](https://www.nexusmods.com/thelastspell/mods/32) · **BepInEx 5 (x64):** [Release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3)

---

![MCM screenshot](docs/oos.png)

## Summary

Adds a new **Omen - Omen of Specialists** that grants **every hero the _Specialist_ perk**.

Configurable **Omen Slots** dropdown (0–3) to set how many slots it costs (MCM).

See the [Nexus page](https://www.nexusmods.com/thelastspell/mods/32) for full installation steps.

> Built with **[MCM](https://github.com/stunl0ck/tls-mcm)** + [**TLS.ModKit**](https://github.com/stunl0ck/tls-modkit)  
> UI text is localized via a lightweight `MCM/languages.csv`.

![MCM screenshot](docs/mcm-popup.png)

## Plugin Context

At the beginning of the start game sequence, the Omens you have selected are applied to your run. Due to the nature of the _Specialist_ perk calling **equipment-slot removals** on your heros, this produced an issue as the HUD Views (which are tied to this function) are not rendered yet; crashing the game. BepInEx Harmony patches are used to delay the equipment-slot removal *after* the views have been rendered; avoiding the issue and allowing the mod to be safe and compatible. See [Plugin.cs](Plugin.cs) for implementation details.

> This highlights the fact that TLS.ModKit and its XML patching alone may sometimes not be enough to support the full extent of your mod ideas, and a custom BepInEx plugin may be required to deliver it in full.
