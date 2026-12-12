# The Walking Dead: The Telltale Definitive Series — Ukrainian localization pipeline

## Goal

Build a repeatable workflow in TTG Tools for maintaining and packaging the Ukrainian localization of **The Walking Dead: The Telltale Definitive Series**.

The game will continue to use its existing **Russian language slot**. This project does not attempt to register a separate Ukrainian language in the game. Files keep the names, resource identifiers, archive layouts, and loading conventions expected by that slot; Ukrainian replaces the Russian text content.

## Source sets

The workflow uses three parallel source sets:

1. **English** — original English game resources from the user's Steam installation; read-only reference text.
2. **Russian** — official Russian game resources from Steam; read-only reference text and the binary base for the Russian slot.
3. **Ukrainian** — the existing Ukrainian localization mod, supplied as TTARCH2 archives with resource-descriptor Lua files; editable target text and a reference for existing translations.

The source sets must be inventoried independently. Never infer that two files correspond only because their displayed text looks similar.

## Existing TTG Tools capabilities confirmed in the current branch

- Archive Unpacker can open multiple TTARCH, TTARCH2, and OBB files in one window. The Open dialog allows multi-selection; Unpack extracts all currently visible rows.
- Extracted files are grouped beneath a folder named with the pattern _from_<archive-name>_<path-hash> so the originating archive is retained.
- ForThreads.DoExportEncoding searches supported resource files recursively and mirrors their relative directory structure in the export folder.
- ForThreads.DoImportEncoding also searches recursively, but expects the translated TXT or TSV file beside the corresponding binary source file. It writes rebuilt binaries to a mirrored output directory.
- LANDb export can produce TSV. ReadText accepts TSV rows with either three fields (id, actor, source text) or four fields (id, actor, source text, translation).
- LANDb records have both a sequential stringNumber and an anmID. The current exporter normally uses stringNumber; it switches to anmID when exportRealID or newTxtFormat is enabled. The project pipeline must set and record this choice explicitly rather than relying on arbitrary user settings.
- The Definitive Series PC Mod Creator profile already defines the WDC_pc_ prefix, _resdesc_50_ descriptor prefix, encrypted PC archive/descriptor settings, and layouts including Boot, Menu, Project, MenuSeason1–MenuSeason4, MenuSeasonM, ProjectSeason1–ProjectSeason4, ProjectSeasonM, UISeason3, UISeason4, UISeasonM, and episode layouts.
- The current Mod Creator archive builder collects files recursively but stores each entry by its file name, not its relative directory. Therefore each layout must be packed separately, and duplicate file names within one layout must be detected before building.

## Canonical project structure

The project should keep three source sets separate and preserve both archive and resource identity:

    TWDUA-Project/
      project.json
      sources/
        en/
          <layout>/<resource files and exported text>
        ru/
          <layout>/<resource files and exported text>
        uk/
          <layout>/<resource files and exported text>
      translations/
        uk/
          <layout>/<resource>.tsv
      staging/
        <layout>/<Russian-slot binary files + four-column TSV files>
      build/
        Archives/
          WDC_pc_...
          _resdesc_50_...

The exact folder names may be adjusted to match the real archive inventory. A manifest must retain the original archive filename, the descriptor filename, the detected layout, the source language/slot, the resource-relative path, the export format, and the string-ID mode.

## Archive and descriptor naming to verify

The existing WDC PC profile currently builds names in this form:

- Archive: WDC_pc_<layout>_<modName>.ttarch2
- Descriptor: _resdesc_50_<layout>_<modName>.lua

The supplied Ukrainian mod uses the opposite order in its filenames:

- Archive: WDC_pc_TWDUA_<layout>.ttarch2
- Descriptor: _resdesc_50_TWDUA_<layout>.lua

Do not assume the names are interchangeable merely because both begin with the expected prefixes. Before the automated build is finalized, inspect one original descriptor and confirm how the game discovers it and which archive filename it references. Then either add a TWDUA-specific naming profile or retain the current Mod Creator convention only after a real in-game test proves it works.

## Matching English, Russian, and Ukrainian text

The first version should use conservative, verifiable matching:

- Match files by detected layout plus normalized resource-relative path.
- Normalize only known language suffixes when they are actually present (for example _english and _russian). Do not rename the source files used for final packaging.
- Match LANDb rows by the chosen ID mode within the matched resource file. Record actorName, row count, and available metadata as validation fields.
- Do not silently pair rows by text similarity or by row position when IDs disagree.
- Mark missing files, duplicate IDs, differing row counts, and ambiguous matches for review.
- Keep English and Russian reference text read-only in the web editor. Only Ukrainian text is editable.

For the initial LANDb pilot, use the sequential stringNumber mode with newTxtFormat=false, exportRealID=false, and TSV export enabled. Verify that the English, Russian, and existing Ukrainian versions of the same resource have compatible IDs before expanding to all layouts. If that check fails, stop and investigate the file rather than silently aligning incorrect dialogue.

PROP, DLOG, textures, and fonts require their own validation rules; they must not be treated as LANDb rows. The initial text pilot should prioritize LANDb, then add other resource types deliberately.

## Web editor

The translation workspace should display three columns:

| English source | Official Russian reference | Ukrainian translation |
| --- | --- | --- |
| Read-only | Read-only | Editable |

Each row must have a stable key derived from project, layout, resource path, and string ID. The editor should support search, filters for untranslated/changed/unmatched rows, autosaved drafts, and validation before committing.

The site may be static GitHub Pages, but creating a branch and pull request requires an authenticated GitHub write operation. A token must never be embedded in the repository or stored in browser local storage. Decide the authentication/PR mechanism separately from the text-data format.

## Build and installation

The intended build is:

1. Read the approved Ukrainian translations from the project data.
2. Generate four-column TSV files: id, actor, source text, Ukrainian translation.
3. Prepare a staging tree containing each official Russian binary resource beside its corresponding TSV. This satisfies the current Auto(De)Packer import behavior.
4. Run Auto(De)Packer import to rebuild LANDb (and later other supported text resources) into a clean output tree.
5. Group rebuilt files by their original Definitive Series layout.
6. Run Mod Creator once per layout and generate the matching TTARCH2 plus resource-descriptor Lua file.
7. Validate archive/descriptor names, layout, encryption, and duplicate entry names before installation.
8. Install to a separate mod output folder; never overwrite Steam's original archives.

The final mod continues to replace text in the Russian slot. Do not rename resources to an assumed Ukrainian slot.

## First implementation milestone: one-resource pilot

Do not build the full automation or web editor before validating the data contract. Start with one resource that exists in all three source sets, preferably a small LANDb from a single layout (for example a menu resource).

The pilot must prove all of the following:

1. Extract the corresponding English, Russian, and Ukrainian resources.
2. Export them to TSV using the same ID mode.
3. Confirm that file identity, record IDs, and row counts align.
4. Display the three text values side by side.
5. Change one Ukrainian test string and generate a four-column import TSV.
6. Import it against a copy of the Russian binary resource.
7. Re-open/export the rebuilt binary and confirm the test Ukrainian string survived.
8. Package the rebuilt resource into a test mod archive and verify that the generated descriptor references the archive and the intended layout.

Only after this round-trip succeeds should the same workflow be expanded to all archives and connected to the website and one-click build command.
