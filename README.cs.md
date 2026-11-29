# Directory Synchronization for Samandarin

> [!CAUTION]
> **ALFA VERZE — NEBEZPEČÍ ZTRÁTY DAT. NENÍ URČENO PRO PRODUKČNÍ POUŽITÍ.**
> Použití výhradně na vlastní nebezpečí. Autoři a přispěvatelé neposkytují **ŽÁDNOU ZÁRUKU A NENESOU ODPOVĚDNOST ZA JAKOUKOLI ZTRÁTU NEBO POŠKOZENÍ DAT**. Testujte pouze na postradatelných kopiích a mějte nezávislou ověřenou zálohu. Uchování originálů nezajišťuje automatické vrácení změn ani neodstraňuje riziko ztráty dat.

**Místní HTML nápověda od 0.4.1:** [Česky](help/czech/index.htm) · [English](help/english/index.htm). Balíček obsahuje oba jazyky jako CHM i HTML; F1 otevře příslušné téma.

**0.4.1 ALFA:** podporuje všech **33 jazyků rozhraní** z jazykového katalogu Samandarinu 0.17. Angličtina a čeština zachovávají dosavadní ověřené texty; dalších 31 jazyků jsou **pracovní strojové překlady bez revize rodilým mluvčím**. Novější hostitelé načítají vložené prostředky, starší mají externí SLG. České rozhraní otevírá českou nápovědu, ostatní jazyky anglickou. [Jazyky, údržba a omezení](localization/README.md).

**[Stáhnout hotový plugin 0.4.1 ALFA pro x64](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.1/dirsync-0.4.1-x64.zip)** · [Kontrolní součty SHA-256](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.1/package-sha256.txt)

ZIP obsahuje zkompilovaný plugin, všech 33 jazykových modulů a EN/CS nápovědu. **Pro instalaci není potřeba nic kompilovat, instalovat Visual Studio ani SDK.**

[English](README.md)

**Verze 0.4.1 ALFA · místní NTFS pilot · x64.**

**Od verze 0.2.0 plugin podporuje pojmenované profily.** Uložte dvojici adresářů, masky, volby porovnání a filtry výsledků a přepínejte úlohy tlačítkem s hvězdou vedle adresářů. Při příštím otevření se načte naposledy vybraný profil; načtení nikdy samo nespustí porovnání ani synchronizaci. Obnova a vzhled zůstávají společné pro všechny profily. [Používání profilů](docs/directory-sync-plugin.md#profily-020).

**Novinky v 0.4.1 ALFA:** 33 jazyků rozhraní, vložené překlady se zachováním kompatibility se staršími hostiteli a česká/anglická místní nápověda s kontextovou F1. Dalších 31 jazyků jsou pracovní strojové překlady čekající na revizi rodilým mluvčím. [Poznámky k vydání](docs/releases/0.4.1.md).

Samostatný nativní plugin pro Samandarin. Porovnání adresářů, úprava návrhů, kopírování, přepisy a asymetrické odstranění s volitelným uchováním originálů. 33 jazyků rozhraní, vzhled podle hostitele. SDK se nerozšiřuje.

<img width="917" height="796" alt="image" src="https://github.com/user-attachments/assets/14b296c8-2def-40cb-8b13-33a4a101a29f" />

*Náhled porovnání adresářů s návrhy synchronizačních operací.*

Samostatný vývoj a hlášení chyb probíhají v [majklvi/salamander-directory-sync](https://github.com/majklvi/salamander-directory-sync). Zdrojový archiv a původ závislostí jsou uvedeny v `EXPORT-ATTRIBUTIONS.md` a `EXPORT-SUPPORT.json`. Historické protokoly v `docs/` popisují své tehdejší etapy, nikoli dnešní omezení.

Podporované chyby nabídnou **Opakovat / Přeskočit / Přeskočit vše / Zrušit**. Zapamatovaná volba **Zastavit při první chybě** obnoví okamžité zastavení. Přeskočený originál blokuje svůj přepis či smazání, ponechaný potomek chrání rodiče; nezávislé operace mohou pokračovat. Závažná chyba a Stop ukončí zbytek dávky. Hotové změny se automaticky nevracejí. [Pravidla chyb](docs/directory-sync-plugin.md#interaktivní-chyby-operací-040).

## Sestavení ze zdrojů a testy (pro vývojáře)

Windows, Visual Studio 2026 s C++ desktop tools (v145, potřebné x86/x64/ARM64 komponenty), Windows SDK 10 a PowerShell 7.3 nebo novější. Není potřeba checkout ani knihovna Salamanderu, Python, vcpkg, certifikát nebo síťové stahování závislostí. MSBuild se vyhledává pomocí systémového vswhere.

České prostředky se generují z anglického nativního rozložení a ověřeného
archivu SLT pomocí PowerShellu/.NET. Translator je volitelný editor, pro sestavení
není potřeba. [Údržba lokalizace](localization/README.md) popisuje převod a testy
`tools/test-slt.ps1`.

```powershell
pwsh -NoProfile -File tools/build.ps1 -Configuration Release -Platform x64
pwsh -NoProfile -File tools/build.ps1 -Configuration Debug -Mode Tests
pwsh -NoProfile -File tools/test.ps1 -Configuration Debug
pwsh -NoProfile -File tools/package.ps1 -OutputDirectory out/package-01
```

`-Configuration Debug/Release`, `-Platform Win32/x64/ARM64`; standardní runtime testy jsou x64. Balíček je zatím pouze Release x64. Výstupy jsou v `out/`, samostatné mezisoubory pro každý projekt/config/platform. `-Project` umožňuje sestavit jednotlivou součást. Pro ruční práci ve Visual Studiu otevřít `build-support/dirsync.vcxproj`; obě SLG jsou jeho závislosti. Ruční historická sonda `protocol_probe` není standardní CI test a nespouští se automaticky.

## Testované verze hostitele

Úplný balíček 0.4.1 prošel čistou instalací a aktualizací z 0.4.0 na **oficiálních verzích 0.15.1 a 0.16 x64** a identifikovaném **vývojovém sestavení 0.17**, včetně EN/CS F1 a zachování nastavení i profilů. Hostitel 0.17 dosud nebyl veřejně vydán. Jde o ověření instalace a lokalizace; testy souborových operací zachovávají svůj datovaný rozsah. Historické minimum bylo 0.15.1 uživatelsky a tehdy nevydaná vlastní 0.16 při automatizovaném testování pomocí AI. [Rozsah a identita hostitelů](docs/directory-sync-plugin-distribution-multilingual-041.md).

## Instalace a použití

**Aktualizace z 0.4.0:** zálohujte konfiguraci hostitele a případně exportujte profily, zavřete všechny instance používající plugin a nahraďte celý obsah `plugins/dirsync` včetně `lang/` a `help/`. Zachovejte konfiguraci a data obnovy; registraci neodebírejte ani znovu nepřidávejte. Nastavení, profily i jejich výběr zůstanou zachované bez převodu či importu. [Ověření instalace a aktualizace](docs/directory-sync-plugin-distribution-multilingual-041.md).

Rozbalit `dirsync/` do adresáře `plugins/` hostitele a registrovat `dirsync.spl` přes Plugins Manager > Add. Zachovat celý obsah balíčku včetně `lang/` a `help/`; jazyk vybírá hostitel. Hotový [x64 ZIP 0.4.1](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.1/dirsync-0.4.1-x64.zip) nevyžaduje kompilaci. Nejprve testovat na kopii místních dat. [Aktuální návod](docs/directory-sync-plugin.md), [pilotní pokyny](docs/directory-sync-plugin-pilot-guide.md) a [ruční obnova](docs/directory-sync-plugin-recovery.md) popisují postup, známá omezení a hlášení chyb. SMB nebylo ověřeno; neslibuje se crash replay ani automatický rollback. Hotové operace po Stop zůstávají provedené.

## CI

Workflow `ci.yml` sestavuje Debug Win32/x64/ARM64 a Release x64, obě x64 konfigurace všech pěti testovacích sad a ověřený ZIP. `codeql.yml` obsahuje skutečný ruční build C/C++, bez podmínky omezující analýzu na jádro hostitele. Akce jsou připnuté na konkrétní SHA; runner je výslovně `windows-2025-vs2026`. Aktuální výsledky jsou v [GitHub Actions](https://github.com/majklvi/salamander-directory-sync/actions). Balíček x64 je artefaktem úspěšného workflow; instalační ZIP se nepodepisuje. Lokálně lze spustit stejné build/test/package příkazy.

## Původ historie

Projekt byl oddělen od původního forku se zachováním celé vlastní historie a dokumentace. [Mapa commitů](docs/migration/commit-map.tsv) spojuje původní a exportované SHA; [migrační záznam](docs/migration/repository-migration.md) vymezuje změny sestavení a archiv původního vývoje. Starší datované protokoly popisují tehdejší stav, včetně přípravných místních klonů.

## Čím plugin vyniká

- Volitelné relativní velikosti a časy souborů.
- Vlastní barvy podle světlého či tmavého schématu hostitele.
- Symetrické sloupce, skupiny adresářů, řazení a kombinovatelné filtry.
- Upravitelné návrhy operací a porovnání bez zápisů.
- Volitelné, zapamatované uchování originálů před přepisy a mazáním.
- Nativní rozhraní, Unicode a dlouhé cesty, zobrazení podle hostitele.

## Relativní porovnávání

V **Nastavení → Sloupce** lze nezávisle zapnout relativní velikosti a časy; obě volby jsou výchozím stavem vypnuté. Například soubory o 8 KiB a 4 KiB ukážou „o 4 096 B větší/menší“, čas může uvádět „o 2 d 3 h novější/starší“.

Rozdíl velikosti je přesný počet bajtů s oddělováním číslic podle hostitele. Čas je uplynulá doba z UTC údajů, den má 24 hodin; rozdíl pod sekundou má vlastní popisek. Shodné hodnoty, jednostranné položky a adresáře ponechávají absolutní zobrazení. Volby nemění toleranci času, návrhy ani řazení podle skutečných hodnot. Plugin při každém porovnání přebírá časovou toleranci hostitele; pokud není dostupná, použije náhradní toleranci 3 sekundy. Relativní zobrazení se použije bez nového skenu a pamatuje se přes restart.

## Nastavení vzhledu

Otevřete **Settings… / Nastavení…** v náhledu nebo **Plugins Manager → Configure…**. Barevné tlačítko u každé položky otevře nativní výběr barvy. **Restore default colors** obnoví pouze barvy aktuálního světlého/tmavého režimu. OK změny uloží, Cancel je zahodí; výsledky a ruční návrhy zůstanou zachované.

<img width="461" height="498" alt="image" src="https://github.com/user-attachments/assets/f3c9586c-fbc3-4c6a-9ff2-c04b76f4bdb8" />

*Nastavení barev, sloupců, relativních údajů a uchování originálů.*

## Stažení a instalace alfa verze

Stáhněte [hotový x64 ZIP z release 0.4.1](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.1/dirsync-0.4.1-x64.zip). Obsahuje zkompilovaný `dirsync.spl` i český a anglický jazykový modul; žádná kompilace není potřeba. Balíček je nepodepsaný. Celý adresář `dirsync` rozbalte do `plugins` vedle `salamand.exe`, zachovejte podadresář `lang` a přes Správce pluginů přidejte `dirsync.spl`, pokud již není registrovaný. Podrobnosti uvádí úplný návod.

## Běžný postup a rozsah operací

1. Zkontrolujte levý a pravý adresář, masku a volby skenu. **Compare / Porovnat** pouze čte a připraví náhled.
2. Prohlédněte výsledky a kombinujte filtry. Pravé tlačítko nebo Shift+F10 mění návrhy zvýrazněných řádků; označení ke kopírování ještě nic nekopíruje. **Skip / Přeskočit** položku vynechá.
3. Hlavní tlačítko **Synchronizovat…** otevře kompaktní souhrnné potvrzení. Jeho šipka zachovává samostatně potvrzované nové kopie, přepisy a mazání. **Provádějí se viditelné způsobilé návrhy, nikoli pouze zvýrazněné řádky.** Zkontrolujte směry, přepisy, asymetrické mazání a obnovu; **Podrobnosti…** zobrazí úplné vysvětlení.
4. Po dávce přečtěte souhrn a znovu porovnejte. Nové porovnání se před zahozením ručních návrhů zeptá. Změna checkboxů se použije při příštím Porovnat; změna cesty nebo masky zneplatní plán.
5. Malý křížek vedle Porovnat či Synchronizovat zastaví příslušnou práci. Zavření počká na worker; již dokončené změny se automaticky nevracejí.

V asymetrii je levý adresář zdroj. Položky pouze vpravo jsou kandidáty k odstranění. Pro adresářové řádky zapněte Prázdné adresáře; adresář se odstraní jen skutečně prázdný po zařazených potomcích. Vynechaný či skrytý potomek chrání rodiče.

Samostatné **Remove selected… / Odstranit vybrané…** v kontextovém menu pracuje naopak se zvýrazněnými položkami na zvolené straně. Bez Shiftu jde do Koše Windows, se Shiftem při aktivaci konkrétního příkazu strany maže trvale. **Nepoužívá uchování originálů ani protokol synchronizace.** Adresáře musejí být prázdné; výběr rodiče nezařadí potomky. Obnovu z Koše provádějte v Koši Windows.

## Obnova, omezení a hlášení chyb

Uchovat originály je v nové konfiguraci vypnuté, dokud si uživatel nezvolí cestu obnovy a volbu nezapne. Zapnutou volbu nelze potvrdit v Nastavení bez platné absolutní cesty; uložené nastavení se pamatuje. Zvolte adresář obnovy mimo oba stromy, který není ani jejich předkem; počítejte s místem pro zálohy a staging. Při ON se před přepisem či mazáním originály uloží a ověří. Při OFF nevzniká nová záloha ani trvalý protokol a synchronizační příkazy nepoužívají Koš. Staré zálohy se automaticky neuklízejí.

Ruční obnova: podle souhrnu najděte relaci a manifest.jsonl, u úspěšně uložené položky spárujte original a saved. Kopii nejprve přeneste do odděleného kontrolního adresáře; až po kontrole ji vraťte na původní místo. Strukturu vytvořte podle adresářových záznamů, nekopírujte celý pomocný strom relace. Původní ACL ani všechny NTFS vlastnosti se automaticky neobnovují.

Ověřený pilot je místní NTFS a x64; SMB zůstává neotestované. Skryté a systémové položky zahrnuje maska a rozsah i při jejich skrytí v panelech; atributy ukazuje tooltip. Porovnání obsahu nezahrnuje ADS. Historie synchronizace, automatická obnova a úklid záloh nejsou implementované. Samostatně se kopírují pouze fyzicky prázdné adresáře; nové soubory vytvářejí potřebné rodiče. Reparse body, EFS a nepodporované cloud/offline položky se blokují; read-only cíle se násilně nepřepisují ani nemažou. Podporované chyby se ve výchozím stavu řeší dotazem; závažná chyba, Stop nebo zapnuté zastavení při první chybě ukončí zbytek práce. Hotové změny se automaticky nevracejí. Plugin má vlastní nemodální okno, průběh, pozastavení a rychlostní limit; zatím nepoužívá společnou frontu ani přenosové okno hostitele. Přechod mezi monitory s různým DPI zůstává neověřený.

Chyby hlaste přes [Issues](https://github.com/majklvi/salamander-directory-sync/issues): verze a hash balíčku, prostředí/jazyk/schéma/DPI, masky/volby/filtry, obnova ON/OFF, přesný postup a očekávaný/skutečný výsledek. Souhrn lze kopírovat Ctrl+Shift+C, relativní cesty vybraných řádků Ctrl+C. Z přiložených kopií protokolů odstraňte soukromé údaje; ideální je malá syntetická reprodukce. Při neočekávané změně dat zastavte další zápisy a ponechte souhrn i relaci obnovy.

[Historie změn (anglicky)](CHANGELOG.md) · [Plán vývoje (anglicky)](ROADMAP.md) · [English README](README.md) · [Licence GPL-2.0-or-later](LICENSE) · [Atribuce závislostí](docs/third_party.md)
