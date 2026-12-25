Sprache: [English](README.md) | **Deutsch**

<p align="center">
  <img src="media/banner.jpg" alt="Procedural Tiled Heatshield" width="100%" />
</p>

# Procedural Tiled Heatshield

**Procedural Tiled Heatshield** (`AblatorDecals`) ist ein Mod für **Kerbal Space Program 1.12.x**. Er fügt ein einzelnes, per Surface-Attach anbringbares Part (**Ablative Hitzekacheln**, intern `ablativeDecal`) hinzu, das dünne 3D-Hitzeschutzkacheln prozedural direkt auf den Rumpf legt — im Starship- (Sechsecke) oder Space-Shuttle-Stil (Quadrate).

Thermisch funktioniert das Decal wie ein echtes Ablator-Hitzeschild: Es fängt Konvektionshitze auf der angeströmten Seite ab, verbraucht Ablator passend zu Fläche und Dicke, glüht beim Wiedereintritt und entwickelt danach nahtlose, windgerichtete Verwitterungsstreifen — und bleibt dabei ein einziges Part.

> **Kurzer Hinweis:** Das ist mein allererster KSP-Mod ohne vorherige Modding-Erfahrung. Ich habe ihn ursprünglich nur privat für mich selbst (mit KI-Unterstützung) begonnen, inspiriert durch Matt Lownes Video über selbstgebaute Hitzeschilde aus Decals, und mich dann entschieden, ihn mit der Community zu teilen. Der Mod ist noch **stark in Arbeit (Work in Progress)** — Bugs können durchaus auftreten, also melde sie bitte einfach über [GitHub Issues](https://github.com/timduebi/Procedural-Tiled-Heatshields/issues)! Er wurde vor allem für **Spaceplane-Parts** (Mk1/Mk2/Mk3, Flügel, Klappen, Frachträume, Lufteinlässe, Fahrwerk) entwickelt und funktioniert dort sehr gut. Er geht auch auf anderen Parts (Tanks, Adapter, Kapseln usw.), dort kann es aber durchaus zu Artefakten oder unerwünschten Effekten kommen.

---

## In-Game Screenshots

<p align="center">
  <img src="media/shot_01_reentry_dusk.jpg" alt="Wiedereintritts-Glühen über Kerbin" width="100%" />
</p>

| | |
|---|---|
| ![Autokacheln: vorher](media/shot_02_autotile_before.jpg)<br>*Autokacheln: vorher* | ![Autokacheln: nach einem Klick](media/shot_03_autotile_after.jpg)<br>*Autokacheln: nach einem Klick (Kachelfenster & Rechtsklick-Menü)* |
| ![Carbon-Kanten (RCC)](media/shot_04_rcc_edges.jpg)<br>*Carbon-Kanten (RCC) und Quadrat-Kacheln* | ![RCC-Ecke am Flügel](media/shot_04b_rcc_corner.jpg)<br>*RCC läuft sauber um die Flügelecke bis auf die Oberseite* |
| ![Vor dem ersten Wiedereintritt](media/shot_09_fresh.jpg)<br>*Vor dem ersten Wiedereintritt* | ![Dasselbe Schiff nach dem Wiedereintritt](media/shot_10_weathered.jpg)<br>*Dasselbe Schiff nach dem Wiedereintritt (Verwitterungsstreifen)* |
| ![Mk3-Cockpit-Abdeckung mit freien Fenstern](media/shot_05_cockpit_windows.jpg)<br>*Mk3-Cockpit-Abdeckung mit freien Fenstern* | ![Wiedereintritt eines grösseren Schiffs](media/shot_08_reentry_complex.jpg)<br>*Wiedereintritt eines grösseren Schiffs* |

---

## Features & Vorschau

### 6 PBR-Kachelvarianten & prozeduraler Umgriff
Wähle zwischen **Sechsecken** (Starship) und **Quadraten** (Shuttle) in **Schwarz**, **Schlichter Keramik** und **gebürstetem Edelstahl** — mit vollständigen PBR-Metallic-, Roughness- und Normal-Maps (`TU/Metallic`, `Resurfaced/Standard` oder Stock). Umgriffwinkel, bedeckte Höhe, Kachelgrösse und Dicke lassen sich live einstellen; Teilnähte, Luken und Fenster werden sauber ausgespart.

| Alle 6 Kachelvarianten | Prozeduraler Umgriff & Höhe |
|---|---|
| ![Alle 6 Hitzeschild-Varianten](media/02_tile_variants.png) | ![Prozeduraler Umgriff Animation](media/gif_04_procedural_wrap.gif) |

### Bewegliche Teile, Frachträume, Lufteinlässe & Fahrwerk
Auf beweglichen Bauteilen fahren die Kacheln sauber mit — bei **Cargo- & Service-Bay-Türen**, **Elevons & Winglets**, **einfahrbarem Fahrwerk** sowie **geschützten Docking-Ports**. **Lufteinlässe** werden aussen umhüllt, während die Ansaugöffnungen komplett frei bleiben. Lampen, Akkus, RCS-Blöcke, Leitern und ähnliche Teile werden sauber ausgespart, feste Solarpanels werden mitgekachelt und liefern weiter Strom.

| Cargo- & Service-Bays | Steuerflächen |
|---|---|
| ![Animierte Cargo- und Service-Bays](media/gif_01_bays_opening.gif) | ![Animierte Klappen und Winglets](media/gif_02_flaps_and_winglet.gif) |

| Fahrwerk & Docking-Ports | Lufteinlässe an Flügel & Mk2 |
|---|---|
| ![Fahrwerk und Docking-Port](media/gif_03_gear_and_docking.gif) | ![Lufteinlässe](media/09_wing_and_mk2_intakes.png) |

### Wiedereintritts-Glühen & Verwitterung
Beim Wiedereintritt glüht die ganze Unterseite gleichmässig über Teilgrenzen hinweg, von dunklem bis zu hellem Orange, und läuft über die Flanken aus, mit einem sanften Schein um die heissen Kacheln. Sobald sie abkühlen, erscheinen schiffsweite, nahtlose Russ- und Aschestreifen — gerade von Nase zu Heck über flache Deltaflügel und im Starship-Stil um gewölbte Tank- und Rumpfflanken herum gefächert (auch direkt im VAB per **Verwitterung**-Regler sichtbar), plus optionales Kachel-Abplatzen mit EVA-Reparatur durch Ingenieure.

| Thermisches Glühen | Verwitterung & Windstreifen (0% → 100%) |
|---|---|
| ![Nahaufnahme des Glühens](media/shot_07_glow_closeup.jpg) | ![Kachel-Verwitterung 0% bis 100%](media/gif_05_weathering.gif) |

### Cockpits, Kapseln, Rümpfe & Tanks
Vorgefertigte Hüllen halten Fenster (und Mk2-RCS-Düsen) frei: an Mk1-, Mk2- und Mk3-Cockpit, an den Kapseln Mk1, Mk2 und Mk1-3 und an der Mk1-Landekapsel (Stock- und ReStock-Modelle). Überall sonst vermisst der Mod den Rumpf: Runde Tanks von `0,625 m` bis `5,0 m` bekommen einen glatten Zylinder, Mk2-/Mk3-Rümpfe und andere Formen das exakte Modell.

![Abdeckungen für Cockpits und Kapseln](media/cockpits_capsules.jpg)

<details>
<summary><strong>Weitere Part-Übersichten (Mk3-Rumpf, Mk2-Rumpf & Tankgrössen)</strong></summary>

![Mk3 Spaceplane-Teile](media/03_mk3_fuselage.png)
![Mk2 Spaceplane-Teile](media/04_mk2_fuselage.png)
![Zylindrische Tankgrössen](media/05_tank_sizes.png)

</details>

---

## Installation

1. Aktuelles Release-ZIP über [SpaceDock](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield) oder [GitHub Releases](https://github.com/timduebi/Procedural-Tiled-Heatshields/releases) herunterladen.
2. Den Ordner `GameData/AblatorDecals` in dein KSP-`GameData`-Verzeichnis kopieren.
3. **Keine Pflicht-Abhängigkeiten** (läuft direkt auf KSP 1.12.x).

> **Rein optische Version (automatisch für RSS / RO / RP-1, optional für alle anderen):** Wenn **Realism Overhaul (RO), RP-1 oder Real Solar System (RSS)** installiert ist (auch über CKAN), schaltet ModuleManager die Schilde automatisch in den rein optischen Modus (kein Ablator, keine Kosten, kein Hitzeschutz — aber volle 3D-Kacheln, Glühen und Verwitterung). In einem normalen KSP-Spielstand ist das **nicht standardmässig aktiv**, lässt sich aber von jedem optional nutzen, indem `optional/AblatorDecals_VisualOnly` aus der ZIP neben `AblatorDecals` nach `GameData` kopiert wird (braucht ModuleManager). Lösche den Ordner, um wieder schützende Schilde zu haben; Schiffe funktionieren mit beiden Versionen.

> **Optionale Patches inklusive:** [B9PartSwitch](https://github.com/blowfishpro/B9PartSwitch), **Community Tech Tree** (`heatManagementSystems`), **Deadly Reentry**, **FAR**, **VAB Organizer** sowie **TexturesUnlimited / Resurfaced** (PBR). Getestet mit Stock, Making History, ReStock/ReStockPlus, SSPX und Near Future.

---

## Kurzbedienung

- **Im Editor:** Kategorie **Thermal** (**Ablative Hitzekacheln**, in Wissenschaft/Karriere mit `supersonicFlight` freigeschaltet).
- **Autokacheln (schnellster Weg):** Klicke im VAB/SPH auf den Sechseck-Knopf in der Leiste und öffne **Autokacheln**. Die Liste zeigt die freien Teile an der Unterseite von Rumpf und Flügeln. Wähle ab, was frei bleiben soll, und klicke auf **Kacheln anbringen**. **Automatisch**, **Hallenboden** und **Umkehren** bestimmen die Schutzseite. Strg+Z entfernt alle neuen Schilde auf einmal.
- **Von Hand anbringen:** Per Surface-Attach an Rumpf, Flügel, Cockpit, Frachtraum oder Tank kleben. Ein Decal deckt sein Teil samt angebauten Steuerflächen, Lufteinlässen, festen Solarpanels und eingefahrenem Fahrwerk ab.
- **Rechtsklick-Menü:** die häufigsten Einstellungen in zwei Gruppen, Bereiche und Standardwerte stehen in der [Referenz (EN)](docs/REFERENCE.md#right-click-menu).
  - *Kacheln*: **Muster**, **Kachelart**, **Kachelgrösse**, **Dicke (Ablator)** und **Carbon-Rand (RCC)**.
  - *Fläche*: **Max. Umgriff** und **Bedeckte Höhe**.
  - **Hitzekachel-Fenster öffnen** führt zu allem anderen.
- **Kachelfenster, Bearbeiten:** Änderungen gelten für ein Schild, seine **Symmetrie**-Gruppe, **Gleicher Typ**, **Alle Schilde** oder eine beliebige Auswahl per Häkchen. Die Fusszeile zeigt Fläche, Kosten und die Masse der Auswahl und aller Schilde.
  - *Kacheln*: Muster, Kachelart und Kachelgrösse, **Fugenbreite**, **Musterwinkel**, **Verwitterung**, **Fehlende Kacheln** und **Kacheln neu mischen**.
  - *Abdeckung*: **Cockpit-Form** (nur bei Cockpits und Kapseln mit eigener Hülle), **Rumpfform**, Umgriff, bedeckte Höhe, **Luken frei lassen**, **Fenster frei lassen** und **Starre Solarzellen**.
  - *Kanten*: **Carbon-Rand (RCC)**, bei Cockpits und Kapseln mit vorgefertigter Hülle stattdessen **Kantenstil** (**Shuttle-RCC** / **Klassisch**).
  - *Schutz*: Dicke, **Ablator-Kapazität** und **Kachelverlust** (standardmässig aus).
  - An Mk1-, Mk2- und Mk3-Cockpit sind Kachelgrösse, Winkel, Fuge, Dicke und bedeckte Höhe fest. Mit **Fehlende Kacheln** über 0 oder **Cockpit-Form** auf **Ganzes Teil** wirken sie auch dort. Kapseln behalten diese Einstellungen.
- **Vorlagen:** Nutze die mitgelieferten oder speichere eigene, teile sie über die Zwischenablage und lege eine als Standard für neue Schilde fest.
- **Automatik:** **Rumpfform** und **Carbon-Rand (RCC)** stehen zu Beginn auf **Auto**. Der Mod vermisst das Teil, nimmt den glatten Zylinder oder das exakte Modell und setzt RCC an starren Flügeln und Flossen. Beides lässt sich von Hand ändern.
- **Ablator-Kapazität** regelt den Vorrat zwischen 5 und 100 % bei gleicher Kacheldicke. Weniger Ablator spart Masse und verkürzt den Hitzeschutz. Bei 25 mm Dicke und 10 m² wiegt ein volles Schild mit Stock-Ablator 53,5 kg bei 100 % und rund 25 kg bei 25 %.
- **Auftrieb und Ruder protokollieren** im Flugmenü eines Schilds (Gruppe **Wärmedaten**) schreibt eine Momentaufnahme aller Stock-Tragflächen und Ruder in KSP.log. Suche nach `[AblatorDecals] aero`. Vergleiche bei gleichem Staudruck und Anstellwinkel auch die Masse und den Schwerpunkt.
- **Carbon-Rand (RCC)** läuft bei einer vollständigen Flügelabdeckung ab 90° Umgriff über die freie Kante bis auf die Gegenseite. An bündig anschliessenden Flügeln und versenkten Wurzeln bleibt die Naht frei. Bei 100° bleibt die Mitte der Oberseite in der ursprünglichen Lackierung. Für beide Seiten wähle 180°.
- Bei intakter Vollabdeckung liegt dunkles Fugenmaterial unter den Kacheln. Für eine geschlossene Fläche stelle **Fehlende Kacheln** auf 0. Fenster, Einlassöffnungen und der Frachtraum bleiben frei.
- **Teile auf Kacheln setzen:** Teile, die du später anbringst (Decoupler, Fahrwerk, RCS, Lampen), kleben am Rumpf darunter und werden um die Kacheldicke nach aussen geschoben, sitzen also auf den Kacheln. Um den Fuss von Teilen, die direkt am Rumpf sitzen, werden die Kacheln ausgespart.
- **Bekannte Grenzen:** Ein Schild direkt auf einem Triebwerk, Fahrwerk oder Radiator sieht nicht gut aus. **Carbon-Kanten (RCC)** funktionieren an Flügeln und Flossen gut, können an geraden oder anderen Teilen aber vereinzelt noch Grafikfehler zeigen — dort lässt sich **Carbon-Rand (RCC)** einfach auf **Aus** stellen. Ausklappbare Solarpanels, Rover-Räder, festes Fahrwerk und Landebeine bleiben frei, und Autokacheln lässt Verkleidungen und runde Radialtanks aus. An einzelnen Teilen bleiben kleine blanke Stellen, siehe [Changelog](CHANGELOG.de.md).
- **Geplant für kommende Updates:** eigenes Thermal-Balancing für RO / RP-1 / RSS (läuft bis dahin automatisch im rein optischen Modus), dreieckige Kachelvarianten sowie getrennte Abdeckhöhe vorne und hinten für schräge Rümpfe.

---

## Dokumentation, Quelltext & Lizenz

- **[SpaceDock-Seite](https://spacedock.info/mod/4884/Procedural%20Tiled%20Heatshield)** — Downloads & CKAN.
- **[KSP-Forum-Thread](https://forum.kerbalspaceprogram.com/topic/232194-112x-procedural-tiled-heatshield-v10-procedural-3d-thermal-protection-tiles-for-spaceplanes-more/)** — Diskussion, Feedback & Screenshots.
- **[Technische Referenz & Config-Übersicht (EN)](docs/REFERENCE.md)** — eigene Texturen, Config-Felder, Thermikmodell und Build-Anleitung.
- **[Changelog](CHANGELOG.de.md)** ([English](CHANGELOG.md)) — vollständige Versionshistorie.
- **[Architektur & Design](docs/ARCHITECTURE.md)** — technische Entwickler-Doku.
- **Lizenz:** [MIT-Lizenz](LICENSE). Eigenständige Umsetzung ohne Code oder Shader aus Conformal Decals.
