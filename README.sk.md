# zhasni

**Časovač, ktorý uspí, hibernuje alebo vypne počítač s Windowsom.**

[English version](README.md) · [Stiahnuť](https://github.com/biscuit-pixel/zhasni/releases/latest)

![zhasni: nastavenie časovača a odpočet](https://raw.githubusercontent.com/biscuit-pixel/zhasni/main/docs/sk.png)

*Obrázky sú z režimu nasucho.*

## Inštalácia

1. Stiahni zip z [najnovšieho vydania](https://github.com/biscuit-pixel/zhasni/releases/latest) a rozbaľ ho.
2. Spusti `zhasni.exe`. Nič sa neinštaluje a netreba práva správcu.

Potrebuješ 64-bitový Windows 10 alebo 11 s .NET Framework 4.8. V aktuálnych verziách Windowsu už je.

Appka nie je digitálne podpísaná, takže pri prvom spustení ťa môže Windows SmartScreen varovať. Ak nechceš spúšťať stiahnutý súbor, [zostav si ju](#zostavenie). Stačí jeden príkaz.

## Ako na to

1. **Vyber, čo sa má stať:** uspať, hibernovať alebo vypnúť. Čo tvoj počítač nepodporuje, je sivé.
2. **Vyber kedy:**
   - **o chvíľu:** ťahaj po dráhe od 1 minúty do 10 hodín, kolieskom dolaď po minúte alebo klikni na predvoľbu.
   - **presne o:** napíš čas, napríklad `23:30`, `2330` alebo `7`. Ak už dnes bol, platí zajtrajší.
3. **Spusti Enterom.** Počas odpočtu môžeš pridať 10 minút alebo ho zrušiť cez Esc.

Keď počas odpočtu zavrieš okno, appka sa skryje k hodinám a odpočet beží ďalej. Ak ju ukončíš z ponuky pri hodinách, odpočet sa zruší.

Medzi slovenčinou a angličtinou prepneš v hornej lište. Na začiatku je appka po slovensky, ak máš Windows v slovenčine alebo češtine, inak po anglicky. Potom si pamätá tvoju voľbu.

## Dobré vedieť

- **Minútu vopred sa ozve.** Okno vyskočí dopredu so zvukom, ale písať môžeš ďalej tam, kde si.
- **Po zobudení žiadne prekvapenie.** Ak počítač spal, keď čas uplynul, ostane zapnutý. Ak ho zobudíš v poslednej minúte, máš na zrušenie celú minútu.
- **Do konca odpočtu drží počítač hore.** Windows nezaspí z nečinnosti, ale monitor sa vypnúť môže. Appka nesleduje, či dobehol render alebo sťahovanie.
- **Neuložená práca môže zastaviť vypnutie.** Voľba „Zavrieť aj neuložené“ zavrie appky nasilu a **o všetko neuložené prídeš**. Appka si ju nikdy nepamätá.
- **Nepripája sa na internet.** Ukladá len súbor `%LOCALAPPDATA%\zhasni\nastavenia.txt` s poslednou akciou, dĺžkou a jazykom.

## Parametre

| Parameter | Čo robí |
| --- | --- |
| `--dry-run` | Nasucho: všetko beží ako zvyčajne, ale na konci odpočtu sa počítač neuspí, nehibernuje ani nevypne. Nastavenia sa neukladajú. |
| `--lang sk` alebo `--lang en` | Nastaví jazyk pri spustení namiesto uloženého. |

## Zostavenie

Používa kompilátor C#, ktorý je súčasťou Windowsu. Netreba SDK ani balíčky:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Príkaz zostaví `zhasni.exe` a spustí testy. Tie počítač nikdy neuspia, nehibernujú ani nevypnú. S `-Package` vytvorí aj zip na vydanie v priečinku `dist`. Predtým zhasni ukonči, lebo Windows nevie prepísať spustenú appku.

| Súbor | Čo v ňom je |
| --- | --- |
| `src/Engine.cs` | odpočet, čítanie času a stupnica, bez okna |
| `src/Power.cs` | funkcie Windowsu na spánok, hibernáciu a vypnutie |
| `src/Controls.cs` | ovládače v štýle møušn |
| `src/App.cs` | okno, ikona pri hodinách a nastavenia |
| `src/Lang.cs` | výber jazyka |

## Licencia

Kód je pod [licenciou MIT](LICENSE). **Na názov a logo møušn vrátane súborov v `assets` sa nevzťahuje, všetky práva k nim sú vyhradené.** Ak vydáš vlastnú verziu, nahraď ich.

Appka obsahuje fonty Bitcount Prop Single, Bricolage Grotesque a Martian Mono pod licenciou SIL Open Font License 1.1. Jej texty sú v priečinku `fonts` v tomto repozitári a v priečinku `licenses` v zipe.
