# Installer options for a list

The option screens (graphics, options, visual preset) ask nymphnerds.com which options a list has
(`getvariantoptions`, `getoptionchoices`). Each option has a `Name`, a `DefaultValue` and, for
drop-downs, `Choices`. Set them in **Admin > Installer** on the site.

A mod in `InstallPackage.xml` is tied to an option with an install condition:

```xml
<InstallConditionType>0</InstallConditionType>   <!-- 0 = all must match, 1 = any -->
<InstallConditions>
  <Condition>
    <Type>EnvironmentCondition</Type>
    <Operator>0</Operator>                        <!-- 0 = equals, 1 = not equals -->
    <DataToCompare>UI</DataToCompare>             <!-- option Name -->
    <ValueToCompare>Soulsy HUD</ValueToCompare>   <!-- choice Value -->
  </Condition>
</InstallConditions>
```

The List Builder writes these from an options map:

```
python build_nymph_package.py --instance <MO2 folder> --profile <profile> --output <folder> \
    --version <list version> --options options/<list>.json
```

Mods named in the map are packed **even when they are disabled in MO2** (the Optionals), and get
the condition. Map format: `{"Mod name": {"option": "UI", "value": "Soulsy HUD"}}`; add
`"not": true` for "install unless", or use `{"match": "any", "conditions": [...]}` for several.

Rules that matter:

- **Define the option on the site before uploading a package that uses it.** If the list has no
  option with that name, the installer skips the condition and installs the mod anyway.
- The value in the map must equal the choice `Value` on the site exactly. Drop-downs show and save
  the `Value`, so use readable values ("Soulsy HUD", not codes).
- Toggle options (Controller, Gore, ...) use `TRUE` / `FALSE`.

Option names the screens read: `Ratio`, `AntiAliasing`, `NR`, `FrameGeneration`, `LODs`,
`DownScaling`, `SREX`, `UI`, `Controller`, `Nudity`, `AlternateLeveling`, `Gore`, `CombatAnimation`,
`WeaponTrail`, `CombatScaling`, `NerfPA`, `Boss`, `Exhaustion`, `ZoneLevelIndicator`, and `Effects`
(visual preset screen, choices can carry `Name`, `Description` and an `Image` URL).
