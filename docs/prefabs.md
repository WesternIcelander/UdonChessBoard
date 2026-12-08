# Prefabs

World creators add the chess objects by dragging prefabs from `Packages/io.siggi.chessboard/Prefabs/` into their scene (step 14). **Chess Arbiter**, **Chess Language** and **Chess Table** are at the top of that folder; the rest are in `Chess Pieces/`, `Game History/`, `UI/`, `2D View/` and `Internals/`. Each prefab is self-contained: its meshes, materials and Udon programs are saved as assets, so it works in a fresh scene, and it holds nothing for tests or debugging. Placed instances get their network IDs from the VRChat SDK as other scene objects do.

A prefab can't reference objects in the scene, so the links between the chess objects (a board to its arbiter and archive, a view to its board, …) are set after placing them. Most of them fill themselves in: the [wiring script](#wiring) (step 14.11) links each empty one to the one object of its kind in the scene when the scene is saved, when Play Mode starts and before every build, and numbers the boards. Each section below says what it sets and what is left to you.

**The prefabs are the source.** Until step 14.12 the **Tools > Chess Board** builders made each prefab when it was missing and otherwise updated it in place, keeping its objects ([compatibility](compatibility.md), rule 1); 14.12 deleted them. From then on the prefabs are changed in place in Unity, and their meshes, materials and sprites (`Models/`, `Sprites2D/`) are saved assets, edited in place too (rule 3). A builder can be brought back from Git history if ever needed.

**The package** is the contents of `Packages/io.siggi.chessboard/`: `Scripts/` (the behaviours and their Udon program assets, with the rules in `Scripts/Rules/`), `Prefabs/`, `Models/`, `Sprites2D/`, `Sounds/`, `Languages/`, and in `Scripts/Editor/` the three editor scripts it needs: the build check (`ChessArbiterBuildCheck.cs`), the 2D view's sync check (`ChessBoard2DViewSyncCheck.cs`, 12.16) and the [wiring script](#wiring) (`ChessSceneWiring.cs`). Scripts in a package need assembly definitions, so `Scripts/` has `SiggiChessBoard.asmdef` with its UdonSharp assembly definition (`SiggiChessBoard.asset`) and `Scripts/Editor/` has `SiggiChessBoard.Editor.asmdef`; both are auto-referenced, so a world's scripts and the tests see the classes without doing anything. A class has to be `public` to be used from outside its assembly. It depends on `io.siggi.ustools` (`SimpleAuth` and its built-ins, and SimpleI18n), from the VPM listing `https://vpm.siggi.io/index.json`, named in `vpmDependencies` in its `package.json`; the version for the first release is set in step 17.1. Nothing under `Assets/Tests/` is part of it, and **Test Prefabs** checks that no prefab uses anything under `Assets/` except TextMesh Pro's resources and UdonSharp's generated programs.

Every chess prefab shares one `I18n`, the [Chess Language](#chess-language) prefab (step 14.10), placed once per scene beside the chess objects (or beside one of their parents), so the `I18n` sanity check links them to it ([architecture](architecture.md#player-text-step-135)).

**The minimum a world needs:** one **Chess Arbiter**, one **Chess Language** (without it every text shows its key), and per board a **Chess Table** wired to it (or, placed one by one, a **Chess Board** with a **Chess Board View** and a **Chess Board UI** on it; the UI holds the buttons: without it, nobody can join or start a game). The arbiter holds the **Game Archive**, which keeps finished games (for the history wall and **Load it here**), and the **Personal Game Archive**, which keeps each player's own games across visits (step 16.17). A **Game History Wall** lists the first's games for players to pick, export and load, and a **Personal History Wall** the second's. A **Chess Settings Menu** on the arbiter lets organizers change the settings in-world. A **2D Chess Board View** (or the **Movable 2D Chess Board View**) on the boards lets spectators watch them from afar. Puzzle mode comes with the arbiter too, which holds a **Chess Puzzles** (step 16.4a). So the whole chess system is under the arbiter, and everything else a world places is boards, UI and the Chess Language.

## Low Poly Chess Pieces

`Prefabs/Chess Pieces/Low Poly Chess Pieces.prefab`: the default chess piece set, laid out as [Claude Chess Pieces](#claude-chess-pieces) below (a slot per template, each with a **Guide** and a **Model**), from `Models/Piece Sets/Low Poly/Low Poly Pieces.fbx` (CC0, source in the text file beside it) with that file's own `WhitePiece` and `BlackPieces` materials, and the see-through Promotion Ghost for the promotion pieces. Each **Model** is turned −90° about x (the file is z-up) and scaled so the file's squares, 6 units wide, are the view's 0.05; the pawn and knight stand a little higher, as their origins are above their bases. Black's **Model**s hold only the `BlackPieces` material, so Black wears White's models turned to face White. It's nested in the Chess Arbiter prefab, listed first.

## Claude Chess Pieces

`Prefabs/Chess Pieces/Claude Chess Pieces.prefab` (step 14.1): the second chess piece set, index 1 on the Chess Arbiter prefab (the default until Low Poly Chess Pieces), a `ChessPieceSet` with a slot per piece type for each colour ([customizing](customizing.md#chess-piece-sets-steps-123-1210-and-136)). The White row holds the meshes from `Models/Piece Sets/ClaudePieceSet/` with the White Pieces material; behind it are White's promotion pieces, with the see-through Promotion Ghost material; behind those is the Black row, whose **Model**s are renderers with the Black Pieces material and no mesh, so Black wears White's models turned to face White. Each slot holds a **Guide** and a **Model**, and the set's fields point at its own **Model**s.

It's nested in the Chess Arbiter prefab, so a world doesn't need to place it to use it. It's also where a world's own set starts:

1. Drag **Claude Chess Pieces** into the scene.
2. Right-click it and choose **Prefab > Unpack Completely**. Don't make a prefab variant instead: whatever a variant doesn't override follows the package's set, so a package update could change your pieces (a Black slot you left to the fallback would take a mesh the package later gives its own default).
3. Rename it, change its templates as the [piece set guide](api/piece-sets.md) says, and add it to the arbiter's **Piece Sets**.

A world's set never changes when the package updates. The full guide is [Piece sets](api/piece-sets.md).

## Chess Arbiter

`Prefabs/Chess Arbiter.prefab` (`ChessArbiter.prefab` beside the scripts before step 14.1, moved with its GUID kept): the instance's `ChessArbiter` ([settings](settings.md)) with:

- a `FirstJoinerAuth` on the same object, which its **Simple Auth** field points to: the first player in the instance is the organizer ([organizers](organizers.md));
- nested instances of **Low Poly Chess Pieces** and **Claude Chess Pieces** as its children, listed in that order in **Piece Sets**, so Low Poly Chess Pieces is the default set;
- a nested instance of **Chess Puzzles** as its child (step 16.4a), its **Puzzle Source**, so every world has puzzle mode, an existing one too once it imports the update;
- nested instances of **Game Archive** and **Personal Game Archive** as its children (step 16.17), listed in that order in its **Archives**, so every world keeps its games, an existing one too once it imports the update;
- **Board Count** (4), first in its Inspector, the **PGN** tags **PGN Event** and **PGN Site** (empty and `VRChat`, step 13.11: the Event and Site tags of every board's games, `?` when empty) and the instance defaults (rules, inactivity, forced lobby settings) at their defaults.

Place one per world. Its **Archives** (step 13.10) are where every board's logged games go: its own **Game Archive** and **Personal Game Archive** in the prefab (step 16.17). A world without one of them deletes or disables it (the boards skip an archive that's missing or whose object is inactive, so a disabled one's history wall shows nothing: disable or delete the wall too); with neither, games are only logged. A world that emptied the list has the wiring fill it with the archives under this arbiter and any outside every arbiter, and the wiring warns about an archive in the scene (not another arbiter's) that a list already set leaves out. Its **Board Count** is set by the wiring to the highest board number on it plus one. Change **PGN Event** and **PGN Site** to name your world's event and site in its games' PGN, if you like. The boards and the settings menu point at it (steps 14.2 and 14.7).

**Choosing the organizers:** to use another rule, add `InstanceMasterAuth` (whoever is instance master), `NoOneAuth` (nobody; the editor defaults apply unchanged) or your own `SimpleAuth` subclass to the arbiter's object, drag it into **Simple Auth**, and remove the `FirstJoinerAuth` if you like. Simple Auth must not be left empty: a build is cancelled while it is.

**Piece sets:** add your own sets after the two it comes with (**Low Poly Chess Pieces** stays the default at index 0), or put yours first to make it the default. The list must not be empty or have an empty entry: a build is cancelled while it does.

## Chess Board

`Prefabs/Internals/Chess Board.prefab` (step 14.2): the logical board, a `ChessBoard` ([architecture](architecture.md#logical-board-and-physical-board), [board lifecycle](board-lifecycle.md)) holding the game, its rules and its synced state, with a `ChessPgnImporter` of its own as its child **ChessPgnImporter**, already its **Importer** (PGN imports, [PGN](pgn.md#import-local-rare)). It has nothing to see: its view and UI (steps 14.3 and 14.4) show it.

Place one per board. After placing it, set:

- **Arbiter**: the scene's **Chess Arbiter**. Left empty, the board logs an error on start and plays with every setting off.
- **Board Number**: 0 for the first board, 1 for the next, and so on, each board its own. It picks the board's per-board setting overrides on the arbiter ([settings](settings.md#per-board-overrides)), so two boards with the same number share them; numbers from the arbiter's **Board Count** (4) up have none and always use the instance defaults. The wiring keeps **Board Count** at the highest board number plus one, inactive boards included, so every board has overrides of its own.
- **Listeners**: nothing for the package's own views. The view, the UI and the 2D view add themselves when they start (`AddListener`); list here only a behaviour of your own that doesn't.

The PGN Event and Site tags of its games are the arbiter's (the board's own fields went in step 13.11). Its games go to the arbiter's **Archives** (the board's own **Archive** field went in step 13.10). The wiring fills in **Arbiter** and gives a board without a number of its own the lowest free one, so a placed board needs nothing set.

## Chess Board View

`Prefabs/Internals/Chess Board View.prefab` (step 14.3): the physical board, a `ChessBoardView` ([physical pieces](physical-pieces.md), [player input](player-input.md)) with everything it places: the placeholder **Board** and **Squares**, the 32 **Pieces** (each a `VRCPickup` with a `ChessPiece`), the 64 **Square Targets** for desktop clicks, the **Highlights** (last move, check lines, legal targets), the **Promotion Ghosts**, the **Captured Places** and its **Sounds**. Its board's meshes and materials are the generated ones in `Models/Boards/SimpleBoard/`. Its pieces are saved dressed in the default set, **Low Poly Chess Pieces**, so that's what shows in the editor; they wear the arbiter's piece sets once the game starts ([customizing](customizing.md#chess-piece-sets-steps-123-1210-and-136)), so a world listing another set first still sees that one in play. It has no buttons or status display: those are the board's UI (step 14.4).

Its origin is the board's centre on the playing surface, with files along +x and White's end at −z. The placeholder board is 2 cm thick, so a view placed 2 cm above a table top has its board resting on it (the [Chess Table](#chess-table) does that for you). It has no table: the world's own furniture stands under it (since the change to 14.3; it had a placeholder **Table** before, 0.8 m tall). It's made for a table about 0.70 m across (along the files) and 0.99 m deep, 0.78 m tall: the UI's panels stand at its ends, the captured pieces' places beside the board. Its **Blocker** field is empty: nothing stops players walking through a view placed on its own, unless a collider of the world's is assigned there ([physical pieces](physical-pieces.md#walking-through-the-board-step-95a2)). The [Chess Table](#chess-table) brings a **Player Blocker** filling that space under the board. The test scene has a placeholder cube of that size under each of its tables (**Table Placeholder (Chess Table 1)**, …), the scene's own objects beside them.

Place one per board. After placing it, set:

- **Board**: the board it shows, a placed **Chess Board**. The view adds itself to the board's listeners when it starts; left empty, it shows nothing.
- **I18n**: nothing. The `I18n` sanity check fills it from the Chess Language on build and before Play Mode.

What a world may change on it (its model, its size, the captured places) is in [customizing](customizing.md#the-board-model-and-scale-step-122). Change it on the placed instance (an override) or unpack it; the package's later updates reach whatever the instance leaves as it is.

## Chess Board UI

`Prefabs/UI/Chess Board UI.prefab` (step 14.4): the board's UI, a `ChessBoardUI` ([player input](player-input.md#the-boards-ui-step-121)) with its button panels ([which shows when](player-input.md#board-buttons)): nested instances of **Pre Game UI**, **In Game UI** and **Replay Controls** (`Prefabs/UI/PreGameUI.prefab`, `InGameUI.prefab`, `ReplayControls.prefab`), one of each at each end of the table, and **ModeSetup** and **Reset Button UI** beside the board; the **Reset Warning** over the board ([inactivity](inactivity.md#reset-warning)); the **Status** panel beside the board ([physical pieces](physical-pieces.md)); the hidden **PGN Box** with its copy and paste parts ([PGN](pgn.md#input--output)); and its **Sounds** (every sound but the move sounds). Each button calls the UI's `_Press…` event for its action (the nested panels' calls are overrides here, since the one panel prefab serves both colours). Each panel is a world-space canvas with `VRCUiShape` and a trigger `BoxCollider` of its size, so players walk through it (`VRCUiShape` adds a solid one to a canvas without). The texts in the prefab are for editing it: the UI writes them all from the language pack and the board.

Its origin is the board's centre on the playing surface with the view's axes, as the view's is: its panels stand at the ends of the table under the view (one of the size the view is made for, above) and the PGN box over the board's far edge. Put it where the board's **Chess Board View** stands, with the same rotation and scale (beside the view, not inside it), so the panels sit on the table.

Place one per board. After placing it, set:

- **Board**: the board it shows and acts on, the same **Chess Board** as the view's. The UI adds itself to the board's listeners when it starts; left empty, it logs an error and shows nothing.
- **I18n**: nothing. The `I18n` sanity check fills it from the Chess Language on build and before Play Mode.

**Puzzle mode's parts** (steps 16.11 to 16.13, [puzzles](puzzles.md)), all in the prefab and already in its fields, so a world sets nothing for them:

- **The mode popup:** **ModeOptions** beside **ModeSetup** (the UI's **Mode Options Panels**), the list of modes (Standard, Chess960, Puzzle) that the Mode button opens and closes; a choice closes it, and Puzzle is greyed out where the board can't take it ([The mode](puzzles.md#the-mode)). It's local to the player who opened it.
- **Puzzle Controls** and **No Controls Status Bar**, one of each at each end of the table (**Puzzle Controls White** / **Black**, **No Controls Status Bar White** / **Black**: nested instances of `Prefabs/UI/Puzzle Controls.prefab` and `StatusBarNoControls.prefab`), in the UI's **White Puzzle Panels**, **Black Puzzle Panels**, **White Puzzle Status Panels** and **Black Puzzle Status Panels**. The Puzzle Controls hold the title, the player's puzzle rating with its −100 −10 +10 +100 and Reset buttons, the Mode (Rated / Daily), Calendar, Hint, Show Next Move and Next buttons, and the Lichess credit; their buttons are among the UI's **Buttons** and their texts in its `puzzle…Labels` fields. The status bar is a status line without buttons (`puzzleStatusLabels`). Both show at the puzzle player's end only, the buttons only on the player's client ([Who sees what](puzzles.md#who-sees-what)).
- **Puzzle Calendar**: the daily puzzles' calendar (`ChessPuzzleCalendar`, the UI's **Puzzle Calendar**, its child), standing over the board's centre, shown only to the puzzle player in daily mode while they have it open, turned to face their end ([Daily puzzles and the calendar](puzzles.md#daily-puzzles-and-the-calendar)). Its **DaysOfWeek** row's seven labels (Sunday first) are its **Weekday Labels**.

The puzzles come from the arbiter's [Chess Puzzles](#chess-puzzles); with no **Puzzle Source** on the arbiter, Puzzle stays greyed out in the popup.

**Clock Base Steps** and **Clock Increment Steps** are what the clock's `+` `-` and `++` `--` buttons step through. **Reset Warning Auto Seconds** and **Reset Warning Others Seconds** say how soon the reset warning shows. A world that wants its own UI can leave this prefab out and write a `ChessBoardListener` of its own; the view works without it.

## Chess Table

`Prefabs/Chess Table.prefab` (step 14.9): a playable board in one drag. Its root, **Chess Table**, holds nothing itself; its children are nested instances of the three prefabs above, already wired to each other, and the player blocker:

- **Chess Board** at the root's origin;
- **Chess Board View** and **Chess Board UI** 2 cm above it, their origin on the playing surface (so the board rests on a table top where the root is), both with **Board** set to the table's own Chess Board.
- **Player Blocker** at the root's origin, the solid box around the table top keeping players without a seat out, under the table and from walking on it (0.704 × 1.56 × 0.6 m, reaching 0.78 m down from the root and as far up, on the `MirrorReflection` layer, which collides with players but lets the interaction pointer through; resize its `BoxCollider` to fit another table, [customizing](customizing.md#the-board-model-and-scale-step-122)), assigned to the view's **Blocker** field as an override on the table.

Since they're nested instances, a later change to the board, view or UI prefab reaches every table. Despite its name it has no table of its own (the [Chess Board View](#chess-board-view) says what size it's made for): drop it onto a table in your world, as many as you need (one per board). (Before the change to 14.3 and 14.9 the view had a placeholder table and the root stood on the floor, the view and UI 0.8 m up.) After placing it, set on its **Chess Board** child:

- **Arbiter**: the scene's **Chess Arbiter**.
- **Board Number**: 0 for the first table, 1 for the next, and so on (as for [Chess Board](#chess-board)).

Nothing else: the view and UI add themselves to the board's listeners, the archives are on the arbiter, "Load it here" uses the arbiter's pick, and the `I18n` fields are the sanity check's. Customize the view on the table as on a placed view ([customizing](customizing.md#the-board-model-and-scale-step-122)): the changes are overrides on the table instance. The wiring fills in **Arbiter** and gives a board without a number of its own the lowest free one, so a placed board needs nothing set.

The table is a plain object holding the three, not a variant of the Chess Board prefab, so the board, view and UI stay siblings, as they are when placed one by one, and each is reached the same way whichever was used.

## Game Archive

`Prefabs/Game History/Game Archive.prefab` (step 14.5): the instance's archive of finished games, an `InstanceGameArchive` ([archive](archive.md); the script was `GameArchive` before step 13.10, renamed with its GUID kept, so the prefab didn't change) with its 10 synced `GameArchiveHolder`s (**Holder 0** to **Holder 9**, 5 games each, so the last 50 games) and the local-only **Recent (local only)** holder as its children, already in its **Holders** and **Recent** fields, each holder's **Archive** pointing back. Its holders and the archive itself are synced objects ([networking](networking.md)): only the archive's owner writes to them.

It comes nested in the **Chess Arbiter** (step 16.17), listed in the arbiter's **Archives**, so a world places nothing for it, and the history wall reads it (step 14.6). A world with an archive of its own elsewhere (placed from this prefab before 16.17, say) deletes or disables one of the two and lists the other in the arbiter's **Archives**. Don't change its holders: the archive logs an error on start when one is missing or the recent holder isn't local only, and reverting the fields and objects to the prefab's mends it.

## Personal Game Archive

`Prefabs/Game History/Personal Game Archive.prefab` (step 14.6): the local player's own games, a `PersonalGameArchive` ([archive](archive.md#personal-archive-step-1310)) on its own, kept in their VRChat PlayerData across visits and instances; nothing synced. **Capacity** (20 games) and **Key Prefix** (`siggi.chess.personal.`) are at their defaults.

It comes nested in the **Chess Arbiter** beside the Game Archive (step 16.17), listed second in its **Archives**, so every board's games reach it with nothing to place; a world without personal archives deletes or disables it (and its Personal History Wall). Change **Key Prefix** only when the world's own PlayerData keys could clash with it: games saved under the old prefix are no longer read.

## Game History Wall

`Prefabs/Game History/Game History Wall.prefab` (step 14.6): a portrait world-space canvas (1.2 m by 1.6 m) with a `GameHistoryWall` ([archive](archive.md#history-wall-step-102a)): the **Title**, the hidden **Export PGN** button at its right end, the **Games** scroll view with 50 entries (one per game the Game Archive holds, each with its `GameHistoryRow`, which picks the entry's game), and the hidden **PGN Box** that Export PGN opens over the list's lower half. Its labels are written from the language pack at run time. It takes the pointer through a trigger collider and `VRCUiShape`, so players walk through it.

Place one per world, where players can read it; it faces +z, and its origin is its centre. After placing it, set:

- **Archive**: the scene's **Game Archive**. Left empty, the wall logs an error on start and shows nothing. The wiring fills it in.
- **I18n**: nothing. The `I18n` sanity check fills it from the Chess Language on build and before Play Mode.

A game picked on it is offered by every board's **Load it here** (the pick is on the arbiter), so it needs no board.

## Personal History Wall

`Prefabs/Game History/Personal History Wall.prefab` (step 14.6): the same wall for the **Personal Game Archive**, with 20 entries (its default capacity), each with a **Delete** button at its right end (pressed twice within 3 s), and its title from `wall_title_personal` (`My games`). The wall makes more entries at run time when its archive's **Capacity** is raised, so it needs no change for that. The wiring sets its **Archive** to the scene's **Personal Game Archive** (a wall with delete buttons gets the personal archive, one without the Game Archive).

It's a prefab of its own, not a variant of the Game History Wall: every entry differs (the delete button, a narrower label) and so does their number, so a variant would override nearly all of it, and a change to the instance wall's entries could leave the delete buttons out of place.

## Chess Settings Menu

`Prefabs/UI/Chess Settings Menu.prefab` (step 14.7): the organizers' settings menu, a landscape world-space canvas (1.5 m by 1.42 m) with a `ChessSettingsMenu` ([settings](settings.md#settings-menu-step-111a), [organizers](organizers.md)): the **Title**, the **Notice** everyone but organizers sees, and the **Controls** only organizers see: the scope row (All boards or one board, and All default), a row per setting with its label, its value and its three buttons, and **Apply now** with its outcome below it, then (step 14.13) the **PGN Event** and **PGN Site** rows (**PGN Rows**, shown for All boards only), each a label and a single-line text field whose `onSelect`, `onValueChanged` and `onEndEdit` call the menu. They fit in the canvas the menu always had: step 14.13 moved the 16 setting rows 52 px apart (60 before) to make room, since a placed menu keeps its canvas size (below, and [compatibility](compatibility.md)). Each button has a `ChessSettingsButton` of its own, which passes its row and action to the menu. Its labels are written from the language pack at run time. It takes the pointer through a trigger collider and `VRCUiShape`, so players walk through it.

Place at most one per world, where organizers can reach it; it stands at its centre, unrotated, read from its −z side. After placing it, set:

- **Arbiter**: the scene's **Chess Arbiter**. Left empty, the controls stay hidden from everyone and the menu shows only its notice.
- **Boards**: every **Chess Board** on that arbiter, in board-number order, for **Apply now** (re-snapshots). A board left out isn't re-snapshotted from the menu; its settings still change for its next game.
- **I18n**: nothing. The `I18n` sanity check fills it from the Chess Language on build and before Play Mode.

Without it, nobody can change the settings in-world: the arbiter's Inspector values hold for the whole instance. The wiring fills in **Arbiter** and an empty **Boards** (every board on the arbiter, by number), and warns about a board a list already set leaves out.

## 2D Chess Board View

`Prefabs/2D View/2D Chess Board View.prefab` (step 14.8): a flat view of one board at a time for watching, a landscape world-space canvas (1.36 m by 1.41 m) with a `ChessBoard2DView` ([2D board view](board-2d.md)): the selector (`<`, **Board N**, `>`), the 8×8 board with a piece image on each square (the sprites in `Sprites2D/`), the players and status texts, the step buttons (`<<` `<` `>` `>>`) of its own replay, and the move list on the right, each cell with its `ChessMoveListCell`. It takes the pointer through a trigger collider and `VRCUiShape`, so players walk through it. It has no pickup: it stays where it's placed.

Place as many as you like; it faces +z (read looking along +z), and its origin is its centre. After placing it, set:

- **Boards**: the **Chess Board**s it steps through, in the order Left and Right go (by board number, as the settings menu numbers them). Left empty, the view logs an error on start and shows nothing. The wiring fills an empty list (without a **Locked Board**) with every board in the scene, by number; a list already set is yours, so add a board placed later to it, or empty it to have it filled again.
- or **Locked Board**: one board, for a view beside its table; the selector is then hidden and **Boards** isn't read.
- **Synced**: your choice, off in the prefab. On, everyone sees the board and position last chosen by anyone, late joiners included; off, each player chooses for themselves.
- **I18n**: nothing. The `I18n` sanity check fills it from the Chess Language on build and before Play Mode.

## Movable 2D Chess Board View

`Prefabs/2D View/Movable 2D Chess Board View.prefab` (step 14.8): the same view that players can move and resize ([Moving and resizing](board-2d.md#moving-and-resizing-step-1216)): a `ChessBoard2DViewHolder` at its root with a nested instance of the **2D Chess Board View** prefab as its child (so a change to that prefab reaches both), the **Grip** (a bar under the view, a `VRCPickup`) and the **Corner** (a cube at its bottom right, a second pickup, for resizing). Its origin is the view's centre, as the fixed one's is.

After placing it, set the nested view's **Boards** (or **Locked Board**) and **Synced** as for the fixed view; the holder needs nothing. **Movable** on the holder (on by default) turns moving off (the bar and corner hidden). **Min Size** and **Max Size** (0.25 and 3) are the sizes the corner allows; the bar is fitted to the smallest, so after lowering it check that the bar stays clear of the corner.

**Synced and `VRCObjectSync`:** with **Synced** on, the grip needs a `VRCObjectSync` (so everyone sees the view move), and with it off it must have none. The prefab's grip has none, as its view isn't synced; before every VRChat build, `ChessBoard2DViewSyncCheck` adds one to an instance's grip whose view is synced (an added component, an override on the instance) and removes it when Synced is turned off again, so ticking **Synced** is all a world does. Decided in 14.8: that is enough for instances, so there's no prefab variant per case. In Play Mode (ClientSim, one player) the missing component changes nothing.

**Which to pick:** the fixed view for a view that stays put (one locked beside each table, a wall of games); the movable one for a view players carry around or resize.

## Chess Language

`Prefabs/Chess Language.prefab` (step 14.10): the chess objects' shared `I18n` ([architecture](architecture.md#player-text-step-135)), on an object of its own with no children, holding the package's language packs (`Languages/en.json` first, the fallback, then any other pack in `Languages/` by file name). It isn't **Main I18n**, so it doesn't clash with a world's own main `I18n`, which switches it with `SetLanguageGlobally`.

Place one per scene. Every behaviour of ours with an **I18n** field (the board's view and UI, the history walls, the settings menu, the 2D views and the movable view's holder) leaves it empty in its prefab: the `I18n` sanity check of `io.siggi.ustools` fills it on build and before Play Mode, after asking in a dialog (answer **Yes**), with the `I18n` closest to the behaviour: one beside it (a sibling), else one beside its parent, and so on up to the scene's root objects. So put Chess Language:

- **beside the chess objects**, e.g. all at the scene's root; or
- **beside one of their parents:** at the root with the chess objects inside objects of your own (a **Chess Table**'s view and UI find it this way: nothing is beside them inside the table, so the table's own level counts).

**A world `I18n` of its own at the same level is ambiguous:** two `I18n`s beside each other are equally close, so the sanity check can't pick one for the objects there and cancels the build (and Play Mode), naming that level. Group the chess objects under an empty parent of their own (e.g. **Chess**) with Chess Language beside them inside it; the world's `I18n` stays elsewhere for the world's objects, which then get theirs. Or add an `I18nLock` to an object to keep its fields as you set them by hand.

**Adding or changing a language:** add a pack to the placed Chess Language's **Language Packs** (an override on the instance, after the package's), as [customizing](customizing.md#languages-step-135) says. Every board, wall, menu and 2D view uses that one Chess Language, so the pack reaches them all. A package update's new keys and texts in the packs still reach the instance, but **not a pack the update adds**: an instance with a pack of its own overrides the whole list's size and that index, so it keeps its own list (and a pack the package adds at that index is replaced by the world's). After such an update, add the package's new packs to the list by hand, as the changelog says. Don't put your pack first: the first pack is the fallback for keys a pack leaves out.

## Chess Puzzles

`Prefabs/Chess Puzzles.prefab` (step 16.4): where puzzle mode's puzzles come from ([puzzles](puzzles.md)), a `ChessPuzzleSource` on an object of its own with no children, syncing nothing (each player's client downloads its own puzzles; the board syncs the puzzle). It holds the `VRCUrl`s of the `ChessPuzzles` site, built by an editor script from its **Base URL** (`https://westernicelander.github.io/ChessPuzzles/`): the manifest's, one per data slot (40,000) and one per daily year (2020 to 2099). The Inspector hides them (40,000 rows would make it crawl) and shows how many there are and the first slot's, with a **Fill URLs** button. The prefab file is about 10 MB, as the URLs are saved twice (the behaviour's fields and its Udon data); a world's build grows by under 3 MB (16.1).

It comes nested in the **Chess Arbiter** (step 16.4a), as the arbiter's **Puzzle Source**, so a world places nothing for it, and an existing world gets it by importing the update. Its URLs cost every world's build under 3 MB whether its boards use puzzles or not. A world without puzzle mode removes the arbiter's child (or deactivates it and empties **Puzzle Source**); a world wanting its Chess Puzzles elsewhere removes the child and places one from `Prefabs/Chess Puzzles.prefab` there, and the wiring links the arbiter's empty **Puzzle Source** to it. **Another host:** a world hosting its own copy of the data (the same files at the same paths) changes only **Base URL**; it's trimmed and given its final `/`, and every URL is rebuilt from it when the field is left. That takes the editor several seconds (each of the 40,000 URLs becomes an override on the instance) and adds about 10 MB to the scene file. The build check (`ChessPuzzleSourceBuildCheck`, before every world build) rebuilds the URLs of any Chess Puzzles whose URLs don't match its base (a base changed by a script, an override or a package update), logging that it did; it cancels the build, with a dialog, for a base that isn't an `https://` or `http://` URL, and warns when the base's host isn't on VRChat's list of trusted string-loading hosts (`*.github.io`, `gist.githubusercontent.com`, `pastebin.com`, `*.disbridge.com`, `*.vrcdn.cloud`), as players would then need **Allow Untrusted URLs**. The URLs are fixed once the world is built: changing the host needs a new upload.

## Wiring

`ChessSceneWiring` (`Scripts/Editor/ChessSceneWiring.cs`, step 14.11) links the placed prefabs to each other, so a world drops them in and sets nothing. It runs on each loaded scene when the scene is saved (`EditorSceneManager.sceneSaving`), when Play Mode is entered (`playModeStateChanged`, on `ExitingEditMode`, so the first test already has everything) and before every VRChat build (`IVRCSDKBuildRequestedCallback`, before the build check), and on demand from **Tools > Chess Board > Wire Chess Objects**. Each empty reference takes the one object of its kind in the same scene (inactive ones included):

| Field | Filled with |
|---|---|
| a board's **Arbiter**, the settings menu's **Arbiter** | the scene's **Chess Arbiter** |
| the arbiter's **Archives** (when empty: the prefab lists its own two, 16.17) | the archives under that arbiter and any outside every arbiter, in hierarchy order |
| the arbiter's **Puzzle Source** (step 16.4; when empty: the prefab sets it to its own child, 16.4a) | the scene's **Chess Puzzles**; with none it stays empty (no puzzle mode), with no error |
| a history wall's **Archive** | the **Personal Game Archive** for a wall with delete buttons (the Personal History Wall), the **Game Archive** for one without |
| the settings menu's **Boards** (when empty) | every board on its arbiter, by board number |
| a 2D view's **Boards** (when empty and without a **Locked Board**) | every board in the scene, by board number |

It also gives each board without a number of its own (one another board on the same arbiter has, or a negative one) the lowest free number: of boards sharing a number, one whose number was set (an override, not the prefab's untouched 0) keeps it, then one wired before (its **Arbiter** already set), so a table dropped in beside wired ones takes the next number and theirs stay, wherever it lands in the hierarchy; otherwise the first in the hierarchy keeps it. And it sets each arbiter's **Board Count** to its highest board number plus one, inactive boards counted too, raising or lowering it (logged), so every board has per-board overrides of its own.

A list that's already set (the arbiter's **Archives**, the menu's **Boards**, a 2D view's **Boards**) is the world's choice and stays as it is; for the arbiter's and the menu's, the wiring warns about an archive (other than another arbiter's own) or an active board in the scene the list leaves out. Empty a list to have it filled again. The view's and UI's **Board** come set in the Chess Table, and the `I18n` fields are the `I18n` sanity check's ([Chess Language](#chess-language)).

Every change is logged (`[ChessSceneWiring] <object>: <field> set to …`), undoable, recorded as an override on the prefab instance and copied to its Udon data, and it marks the scene dirty, so it's saved with the scene. A reference it can't fill, because the scene has no object of that kind or several (two arbiters, say), is logged as an error naming the candidates; before a build it also cancels the build, selects the object and explains in a dialog. Saving and Play Mode go ahead, with the error logged. Drag the right object into the field by hand to choose among several: a reference that's set is never changed.

## Sync methods

Each prefab saves every `UdonBehaviour` with the sync method its script asks for (`UdonBehaviourSyncMode`: Manual for the board, arbiter, archive, 2D view and holder, None for the views, Continuous for the pieces' and squares' `NoVariableSync`), as UdonSharp sets it on scene objects. UdonSharp doesn't set it on an object saved straight to a prefab, so before step 14.5 the built prefabs held Continuous everywhere; the builders set it whenever they saved a prefab from then on, the saved prefabs keep it, and **Test Prefabs** checks it. The Chess Puzzles (16.4) was saved with Unknown and set to None by hand in its file.
