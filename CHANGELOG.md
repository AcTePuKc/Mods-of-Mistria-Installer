# Changelog

## 0.2.5 - 2026-12-18

### Fields of Mistria 1.0.9 support

- Updated archive handling for Fields of Mistria 1.0.9, whose `assets.zip` now stores game files
  at the archive root rather than below the former `assets/` wrapper.
- GML, TOML, locations, atlases, fonts, manual-load images, and other mod content now install at
  the correct 1.0.9 archive paths without recreating a second legacy `assets/` tree.
- Crash diagnostics recognise both the legacy and 1.0.9 path spellings, so older reports remain
  useful against a current game archive.

## 0.2.4 - 2026-11-07

### Security maintenance

- Updated SixLabors.ImageSharp to 4.1.3, resolving published image-processing vulnerabilities in
  a dependency AIM uses when handling mod images.
- Explicitly updated System.Security.Cryptography.Pkcs to 10.0.14, resolving its current published
  advisory in AIM's resolved dependency graph.

## 0.2.3 - 2026-11-07

### Reliable current-mod installs

- Archive install, uninstall, and recovery progress now follows AIM's selected language, including
  non-Latin languages sent from the archive worker process.
- Removed phantom keybind conflicts from settings left behind by an uninstalled mod. Thanks to
  Nexus user peachpetite for reporting this case.
- MIST cutscene files now receive their required game resource metadata and unique IDs during
  installation, so a mod-provided scene can be loaded by the game instead of failing at startup.
- The title screen records the exact AIM version that rebuilt the archive, making a support report
  or a mixed-installer setup easier to identify.

### New hooks and safer compatibility

- Added `player.jump_attack_landing`, allowing a mod to decide whether the Jump Attack perk may
  land on each valid tile while preserving the game's normal water transition.
- Added `ui.tooltip_opened`, an event after an item tooltip has been built and spawned.
- Added `instance.created` and `store.purchase` events for narrowly scoped mod integrations.
- `dialogue.conversation_finished` is now accepted as a compatibility alias of AIM's completed
  dialogue event, with the completed end actions included in its context.
- Tag-only recipe components now preserve the game's normal perk-return rules.

### Current game support

- AIM 0.2.3 has been exercised with Fields of Mistria 1.0.8, including archive rebuilding and
  current mod installation.

## 0.2.2 - 2026-09-18

### Fields of Mistria 1.0.5 support

- AIM's complete seam catalog now stages against the pristine Fields of Mistria 1.0.5 archive:
  all 154 seams, 17 engine fixes, and the localization call rewrite were checked before release.
- The game now uses renderable objects for furniture floors, held-furniture floor previews, item
  outlines, and monster status overlays. AIM preserves the relevant filter hooks on those new
  renderer fields instead of relying on the removed sprite-instance fields.
- The old custom monster `draw()` method no longer exists in 1.0.5. `monster.draw` now dispatches
  from the monster's `draw_end` event, after the normal world draw, without taking over native
  monster rendering.
- A disposable full install, mandatory GML compile check, and uninstall were run against the
  pristine 1.0.5 archive. The call-rewrite regression test now correctly permits localization
  calls injected by an AIM seam while still requiring every native game call to be rewritten.

### AIM updates are now deliberate and useful

- The application update check ignores the historical MOMI releases retained in this repository;
  a MOMI `0.15.x` tag can no longer be mistaken for a newer AIM update.
- An available-update notice opens the exact AIM GitHub release page. **Settings → Updates** also
  adds a manual check: dismissing a passive notice hides only that automatic reminder, not a
  deliberate re-check.
- Stable releases remain the default channel. Players who explicitly opt in can also be offered
  GitHub pre-releases such as `v0.3.0-rc.1`.

### Safer compatibility and game-location work

- Linux users can select a native Fields of Mistria game folder when automatic discovery cannot find one.
- Restored the legacy romance-prompt hook as a compatibility bridge; added a completed dialogue event
  and a filter for the final store basket cost.
- Recipe component definitions now reject ambiguous selectors, and tag ingredients are presented and
  charged consistently across backpack, opted-in crafting chests, bulk crafting, and filtered counts.

## 0.2.1 - 2026-09-10

### Two critical release fixes

- **Use AIM for NXM now really uses the AIM you opened.** When you explicitly confirm a
  takeover on Windows, AIM refreshes its Default Apps candidate and updates the `nxm://`
  fallback to that exact executable. An existing Windows `UserChoice` is still respected;
  AIM never writes it behind your back.
- **Release update checks are back.** AIM again checks the GitHub releases asynchronously,
  chooses the newest valid stable semantic-version tag, ignores drafts and prereleases, and
  keeps the existing dismissible update banner.

## 0.2.0 - 2026-09-10

### The whole interface now speaks the language you selected

- Every shipped language pack now contains every current AIM message, including crash diagnosis,
  conflict research, Nexus flows, watched folders, updates, and the newer settings windows. A
  player no longer drops back into English halfway through an action just because it is uncommon.
- The localization check now rejects missing or surplus keys and visible em dashes in GUI, library,
  and CLI string literals before a Windows release is built.

### The mod list gets the window space

- The large game-detection banner has gone. Search, filters, list actions, and status now share a
  responsive toolbar that wraps only on a small window, leaving substantially more vertical room
  for actual mods at ordinary high-DPI sizes.
- Long status and load-order text uses the space available on a wide window and truncates only
  where a compact layout genuinely needs it; its full wording remains available on hover.
- Every substantial prompt now uses the same bounded dialog layout, so translated paths and
  explanatory text wrap instead of making a window wider than the screen.

### Use the system colours, or make AIM feel like Mistria

- AIM follows the system theme by default and remembers an explicit Light or Dark choice when one
  is wanted.
- Four optional palettes are available from the menu: **Mistria Harvest**, **Mistria Meadow**,
  **Mistria Night**, and **Rose Garden**. They carry through the main window and AIM's secondary
  windows rather than recolouring only a checkbox or two.
- **A−** and **A+** beside Language and Theme adjust the interface text size immediately. The
  preference is remembered, applies to existing and new AIM windows, and changes text rather than
  scaling the entire layout or second-guessing the operating system's DPI setting.

### NXM ownership is reported honestly

- Registering AIM for `nxm://` no longer pretends that it can override the Windows default silently.
  When another registered program remains selected, AIM says so and offers the Windows Default Apps
  picker on Windows; other platforms keep their existing protocol behaviour.
- The Nexus menu has one stateful **Use/Stop using AIM for NXM** action instead of separate or
  empty menu slots, and disabled submenu text no longer makes the menu flicker.

### A failed update no longer takes the version you had with it

A mod installed as a `.zip` is replaced by an unpacked folder when it updates, so the old archive is
moved out of the way before extraction starts. If extraction then failed — a corrupt download, an
archive with an unsafe path in it, a full disk — the archive stayed moved. The install reported
failure, correctly, and you were left with neither the new version nor the one you had.

- The old archive is put back. Whether it went into the backup store or was parked beside the mods
  folder, a failed update returns it to its own name, and the shape is preserved: a zip goes back as
  a zip, a folder as a folder.
- The same now holds for a bundle: if the second mod in a download fails, the first one's previous
  copy is restored too.
- When the restore itself cannot be done, the error says so and names the backup that was kept, so
  there is something to recover by hand. Reporting a clean rollback that did not happen is worse
  than reporting the failure.
- Kept-aside copies are numbered — `.aim-old`, `.aim-old-1` — instead of overwriting each other.
  Each one is the only copy of a version somebody once had installed.

### One mod, installed once

AIM would let the same mod be installed twice. Nexus names a download after the file — id, version,
upload stamp — so a mod re-downloaded rather than updated landed in a folder named after that
release and sat beside the copy already there. Two copies of one mod fight over every file they
share, the conflict report blames the mod for arguing with itself, and switching one off does not
obviously fix it.

- Installs are now checked against what is already there by manifest identity rather than by folder
  name, which is exactly the thing that does not match. A download of a mod you already have asks
  whether to replace the copy you have, and replacing it means replacing *that* copy rather than
  unpacking beside it.
- A hand-downloaded mod in a watched folder is left where it is when you already have it, and the
  sweep says so, naming both the download and the installed copy. It is not deleted: it is yours.
- A different mod that happens to share a folder name is still brought in under a name of its own.

### Importing from a watched folder is all-or-nothing again

Bringing a mod in from a downloads folder on another drive cannot be a move, so it is a copy — and
the copy went straight to the mod's real name in the mods folder. A list reload or a watcher sweep
landing mid-copy found a mod with most of its files missing and no error attached to it.

- The copy is assembled under a hidden staging name that the mod scan skips, and is renamed into
  place only once every file is there. There is no longer a moment where a half-written mod is
  visible under a name AIM would install from.
- A copy that fails leaves nothing behind, and the download it came from is untouched.
- Staging folders left by an interrupted run are cleared away on the next sweep; one that is still
  being written to is left alone.

### An issue you have settled stays settled after an update

Marking a conflict as fine, or patched, or genuinely incompatible, and then updating one of the mods
involved, brought the whole issue back as though nothing had been decided. On a large mod list that
is most of the report re-opening itself every time anything is updated — and a report that keeps
asking questions you have already answered is a report that stops being read.

A dismissal used to be keyed to the mods **and their versions**, on the reasoning that new code
deserves a fresh look. But every issue AIM reports is re-detected from what is on disk each time the
report runs, so the version was never what decided whether the problem was still there.

- Issue identity no longer carries versions. A judgement about a pair of mods holds until something
  about the issue itself changes.
- An update that genuinely fixes the problem removes the issue rather than silencing it: the
  conflict is no longer found, so nothing is reported and nothing is left ticked off in the dismissed
  list either.
- An update that introduces a *different* problem — another mod drawn in, another file contended,
  another warning — has a different identity and is raised as the new issue it is.
- Judgements recorded under the old version-bearing keys are carried over, so nothing you have
  already decided comes back. Where the same issue had been judged twice, once before an update and
  once after, the two are merged and the more recent judgement wins.

### A mod can be matched to its own newer file again

"That mod page has no file that is a newer version of this one" was being said about mods whose
update was sitting right there on the page. AIM matches an installed mod to its own releases by
stripping the version, id and upload stamp off the file name and comparing what is left — and it
only stripped those off the *end*.

- A version welded onto the name (`AlteredTown_AIO2.1.3`) or sitting in the middle of it
  (`ChooseGiftFromChests 1.3.3 MOMI`) survived, so the name AIM compared changed with every release
  and never matched anything. Dotted version numbers are now removed wherever they appear. Bare
  numbers are deliberately left alone: "Portal 2 Decor" is a title, and dropping loose numbers would
  start collapsing genuinely different mods on one page into each other.
- The random token Nexus appends to a file name is base62, so about one in five contains no digit —
  and recognising the token by its shape required one. A token like `NfwKtlHDd` stopped the whole
  scan on its first step, leaving the mod id, the version and the upload stamp in the name AIM
  compared. The token is now recognised by where it sits, immediately after the upload stamp, which
  also means an ordinary nine-letter word in a title cannot be mistaken for one.

### A check that could not identify a mod no longer records a guess

A mod associated by pasting its page URL has no file id, so AIM says it cannot tell whether the page
version is newer. It was then writing the page's *newest* file id into its records as though that
were the version installed. The next check compared that id against itself and reported "up to
date" — permanently, silently, on a mod that was several releases behind. Provenance is now adopted
only when the check actually concluded the installed copy is the current one.

### Questions during a download can be seen and answered

"You already have this mod — replace it?" was opening as an unowned window. A download is exactly
when AIM is not the application being looked at, so the question appeared behind everything else and
rendered as an empty transparent frame with a title bar and no buttons in it. The download then sat
at "Unpacking" for ever. These dialogs now belong to the main window, so they are drawn properly and
come to the front with it.

### Update checks: one answer per mod

A batched update check filed its results under each mod's manifest id, and an id is not unique on
disk — the same mod installed twice, a folder beside the `.zip` it came from, or two copies edited
separately all present the same one. The second answer overwrote the first, so one row lost its
update badge and another could show a status belonging to its twin. Results now come back one per
row, in order, and a row that cannot be checked — a stopped sweep, a rate limit, an error — gets a
result saying so rather than none at all.

### Badges stop flickering

Hovering a mod's warning triangle or info icon made it flash, but only once something in the window
had keyboard focus — clicking the search box was enough. A tooltip is a separate window; opening one
cost the main window its activation, which Avalonia reported to the row as the pointer leaving, so
the tooltip closed, the pointer was still on the badge, and round it went. Moving the description
behind an icon did not help because the replacement was still a popup. Badges now explain themselves
with a card drawn inside the window, so there is no second window and no loop.

### Small windows keep all their buttons

At the default launch size, and worse when resized down, toolbars ran off the right-hand edge and
took whole features with them — the crash check, the conflict report, the keybind manager. Nothing
is hidden and nothing is dropped; rows wrap onto a second line instead.

- The mod list's action row, view options and bottom toolbar all wrap.
- The keybind manager scrolls its explanatory text with the list rather than above it, which is what
  used to squeeze the list to nothing when there were no keybinds to show. Its rows wrap too.
- The conflict report's patch-link box takes the width available instead of a fixed 420, and its
  decision buttons wrap.
- The binding editor is resizable and scrolls, so Save and Cancel cannot end up below the screen.
- Source lines and repair diffs scroll sideways rather than being cut off. They are not reflowed:
  a diff that no longer lines up with what will be written to disk is not a diff worth showing.
- Minimum window sizes are lower across the board, and the main window's banner gives height back on
  a short window instead of taking a third of it.

### The issues report now covers everything a warning triangle can mean

A row could show a warning triangle while "Check issues" said nothing was outstanding. Three sources
of row warnings were never reported, so there was nothing to look at and nothing to tick off — which
is the reading that teaches you to stop looking at triangles, and the next one is the one that
mattered.

- **File overlaps that AIM merges** — mergeable metadata and shared localisation — are now reported.
  They were skipped because there is no winner to pick and therefore no advice to give, but the rows
  showed them regardless. They get their own wording (these mods are combined, and only a duplicate
  entry is decided by load order) and their own dismissal, so ticking off "I know these two both add
  shop items" does not also silence "one of these is replacing the other's sprite" for the same pair.
- **A mod's own validation warnings** are now reported per mod.
- **Two copies of the same mod installed** is now reported, listing both paths.
- All three are dismissible, and a tick reaches the row: the triangle goes out. That direction
  matters as much as the other — a report saying nothing is outstanding while the row still warns is
  the same contradiction the other way up.
- Hotkey clashes were already reported and already dismissible; nothing changed there.

### Shortcuts

- **Ctrl+F** puts the cursor in the mod search box and selects what is there, so a second search is
  type-over rather than select-and-delete.
- **Ctrl+A** ticks or unticks the mods currently on screen — the rows your search and filters are
  showing, and nothing hidden behind them. That scoping is the point: "all the Crys mods" or
  "everything with an update" is usually the set you mean, and a select-all that quietly swept in
  two hundred off-screen mods is one nobody can risk pressing. With no filter on it is a plain
  select-all. Also in the cog menu, so it is findable. Neither shortcut fires while you are typing
  in a text box, where Ctrl+A still means select-all-text.

### Keybinds

- A binding that is still the mod's compiled-in default now says so even when it also clashes with
  another mod. The clash note used to replace that line, which is the worst case to lose it in: two
  mods visibly fighting over T, a greyed button, and no word of why it cannot be changed here. The
  answer is that the mod has not written its settings file yet — run the game once, or set the key
  in the mod's own settings, and AIM can edit it.

### "Edit config" now finds the settings mods actually keep

- The menu item looked for a config file inside the mod's folder. An MMAPI mod that uses
  `mmapi_config_write` — which is how a mod with in-game settings is written now — has none there:
  MMAPI keeps it under the game's own config directory in `mod_data/<mod id>/`, precisely so an
  update replacing the mod folder cannot destroy your settings. So the item was greyed out for
  exactly the mods most likely to have settings worth editing. AIM now looks in both, preferring the
  mod's own shipped file when it has one.
- Still greyed out in two cases, both real: a mod that has never been run since installing has not
  written its config yet (MMAPI creates it on first load — start the game once), and a mod with no
  settings API at all has nothing to edit, which is the author's design and not something AIM can
  work around.

### Crash check: finding the mod is now one search, not a series of coin tosses

- A disable-and-check run now says what it proved. The crash coming back without the suspect is not
  a failed check — it proves that mod is innocent, which is the more common outcome and just as
  useful as proving one guilty. AIM records that verdict, switches the mod back on, strikes it from
  the shortlist, and offers "Test next: <mod>" as one click. Previously every run threw its answer
  away, so the user did the work of elimination and started over each time the window opened.
- Verdicts are kept in `aim_crash_trials.json` beside the profiles, keyed to the crash and to the
  mod's version, so they survive closing the window and are correctly discarded when either half
  changes. The suspect list shows RULED OUT / LIKELY CAUSE on the cards, and the panel says how far
  through the shortlist you are. "Start over" throws the lot away, for after you add or reorder mods.
- A cleared mod is switched back on. Working through seven suspects used to leave seven mods off.
- The check now shows every step as it happens — switched off, rebuilding, rebuilt, starting,
  watching, and the result — instead of one status line overwritten four times in ninety seconds.
  Each step also goes to the log, so "it disabled the mod and then nothing happened" comes with a
  log that says which step was the last one reached.
- "Set up below - press the button to switch it off, rebuild and run" told you to press a button AIM
  was already pressing for you. It now says what is happening and that the game starts on its own.
- A crash after the check that is a *different* crash no longer discards the hunt. The suspect is
  cleared for the original question, the new crash is loaded, and the verdicts already collected are
  kept.
- Fixed: the crash check read the page's shared error banner as the verdict on its own rebuild, so
  anything else that set that banner mid-install — the mods-folder watcher, a finishing Nexus check —
  would make it report "the game could not be rebuilt" and stop before launching.
- Fixed: switching a mod off from the crash window did not refresh the archive status, so the check
  could decide no rebuild was needed and test a game that still contained the mod it had just
  switched off.
- Fixed: a cleared mod was switched back on in the window but not in the profile on disk. The
  rebuild half of the check *did* save the profile — with the mod switched off — so the next time
  the list reloaded, the tick went away again and the user had to find the mod and re-enable it by
  hand before installing. Switching a mod on or off by id now writes the profile immediately.
- **Fixed: the check reported the verdict backwards.** A run that proved a mod guilty — the game
  started and did not crash with it switched off — was recorded as "ruled out". AIM decided whether
  a run had crashed by comparing crash reports, and the check's own capture was what it compared
  against: capturing stamps the crash file with the load order being tested, that load order is
  different from the one in every earlier capture, so the file did not look like a duplicate and
  was filed as a fresh crash of the same shape. A successful run therefore ended by manufacturing
  the evidence that condemned it. Whether a run crashed is now decided by whether the game wrote
  its crash file after AIM started the process, which is the only thing that actually distinguishes
  this run's crash from last week's identical one, and a capture is refused outright for a crash
  file older than the run.
- Fixed, same cause: a captured crash was dated by when AIM copied it aside rather than by when the
  game crashed, so an old crash re-captured today sorted above crashes that were genuinely newer.
  `crashedAt` was being written and never read back.
- A run that ends without answering the question — the process killed from outside, a crash log AIM
  cannot parse — is now recorded as "tested, no answer" and offered again, instead of counting as a
  clearance. Ruling a mod out because a graphics driver fell over is worse than not testing it.
- A mod a run catches is left switched off and marked **Crashes the game** on its row in the mod
  list, with the version and date in the tooltip. The verdict used to exist only inside the crash
  window, so a user who closed it was looking at two hundred checkboxes with one unticked for a
  reason nothing on screen recorded — and the obvious thing to do with that is tick it back on. The
  mark is tied to the version tested, so an author's update clears it.
- "Check selected mods for updates" now includes mods that are switched off because they were
  caught crashing. It skipped them as not part of the current game — but that mod's next release is
  the thing most likely to fix it, and it is the one mod the user is actually waiting on. Marking a
  crasher never freezes it, so the automatic checks always covered it; this was the manual sweep.
- Catching a mod now goes straight on to what to do about it: the card explains the verdict, AIM's
  own applicable fixes are listed, and the mod's Nexus pages are read for this crash even if AIM had
  ranked it fourth and skipped it at load time.
- Ruled-out suspects move into their own folded "Ruled out and switched back on — N of M" section,
  and a caught one is pinned to the top of the live list. A shortlist that mixes the settled in with
  the live ones reads as eight accusations however greyed the settled ones are, and "what is left to
  try" has to be counted off the screen.
- Every suspect card now carries **Not a culprit** and **Mark as crash causer**, for what you know
  and AIM cannot test — you have seen this crash on a machine without the mod, or the author has
  said in the bug thread that it is theirs. The marks do everything the equivalent run-proved
  verdict does: taken out of the queue and the picker, switched off and badged in the mod list for a
  culprit, switched back on for a mod you vouch for, and the culprit's fixes and Nexus pages fetched.
  They are labelled as yours throughout — MARKED NOT A CULPRIT / MARKED AS CRASH CAUSER on the card,
  "Marked as crashing" rather than "Crashes the game" on the row — because AIM should never present
  something you asserted as something it established. **Undo my mark** takes any of them back.
- A ruled-out mod that is somehow still switched off — its row gone at the time, the list refusing
  it — now carries a "Switch back on" button, rather than leaving the user to remember which of
  eight mods AIM exonerated.

### Crash check: fixes AIM can work out for itself

- New "Fixes AIM can apply itself" section on a suspect. Where AIM can prove a mod's data file says
  something false, it now shows the line, the change, and why it is justified, and applies it on one
  click. Two rules qualify today: a path naming a file that is not in the mod — the same test AIM's
  own validator applies — and the same key declared twice in one table, where a TOML reader silently
  discards one half.
- Every rule is removal-shaped. AIM comments the broken line out and signs it; it never invents a
  value, guesses a path, or completes something the author left half-written. A plausible-looking
  wrong value is far harder for an author to spot in a bug report than a line with AIM's name on it.
- The fix goes through the same path as one typed in from a bug thread: the whole mod is copied into
  the version history first, the row is tagged as edited, and the copy from before is in the Restore
  list.
- A mod AIM has fixed is held back from updates, so a routine update run cannot silently replace the
  folder and take the fix with it.

### Load order

- "Suggest Load Order" now thinks about more than declared requirements. Requirements are still the
  hard rule and still win any argument, but the list is first sorted into layers by what each mod
  actually installs: mods other mods depend on, then mods that ship code, then mods that add new
  content, then mods that change values in existing data tables, then mods that replace files
  outright.
- Those layers are read off AIM's own installers rather than borrowed from another game's
  conventions. Two code mods that export the same name are resolved in favour of whichever loads
  first — and the loser is dropped from the install entirely, sprites and all — so code goes early.
  A merged data table settles a repeated key last-wins, and a sprite under `images/replace/` is an
  outright overwrite that strips the previous one from the atlas, so overrides and replacements go
  late. New content is merged or appended, so it sits in the neutral middle.
- Each mod is classified from its own folders — `gml/`, `images/replace/`, `momi/`, `tiled/`,
  `fiddle/` — never from its name or category. A mod AIM cannot classify goes in the middle layer,
  where a wrong guess overrules nobody.
- The order inside each layer is left exactly as you had it. Which of two recolours should win is a
  preference and not a fact, and those still come back as a note with a button to promote the winner.
- Every mod the layering moves is explained by name in the result window, so the suggestion can be
  argued with rather than only accepted.

### Mod list

- "Only enabled mods" filter, beside the existing view options. The load order that matters is the
  order of the mods actually going into the game, and on a long list that is hard to read past the
  ones that are not.
- "Move to top of load order" and "Move to bottom of load order" on a mod's right-click menu. The
  two ends are where the useful answers live — a framework at the top, the recolour that must beat
  every other recolour at the bottom — and reaching them by dragging meant holding the mouse against
  the edge of a scrolling list. Both act on the real order, not on whatever the current filter is
  showing, so they work while a filter is on and dragging is paused.

### Updates that may supersede a fix

- A mod frozen because AIM fixed it is still checked for updates — unlike one you froze yourself,
  which stays left alone. A new version is reported as "an update may fix what you patched", with
  what you patched and the fact that updating drops the fix, rather than being swept into "update
  everything".

### "Find a fix" checks what you already have

- AIM now looks through your own mod list before offering to download anything. It used to research
  a conflict as though the list contained only the two mods in it, so it would find the
  compatibility patch on Nexus, present it as the fix, and offer to install it — to someone who had
  installed it months earlier and whose setup was working because of it.
- Four things count as already having the fix, and each says which it is: the exact Nexus file the
  research was about to offer; a mod whose name matches the patch, for one installed by hand; a mod
  that requires or is named after every mod in the conflict, which is what a compatibility patch is;
  and a third mod that ships its own copy of the files being argued over. Only the first three can
  close the issue — a mod that writes the same files has promised nothing.
- A patch that is installed but switched off, or that loads before the mods it patches, is reported
  as what it is: present and doing nothing. One button switches it on and moves it below both mods.
- A patch you already have is no longer listed under "patches that already exist", where it read as
  a contradiction of the section above it saying you have it.

### "Find a fix" per-mod actions

- Each mod in the conflict now has its page and a Remove button beside its name. Deciding you did
  not want one of them after all is a legitimate answer to a conflict, and it used to mean closing
  the window and finding the row again.

### Long lists

- Jump-to-top and jump-to-bottom buttons on the issue report, the research window, and the file list
  inside an expanded conflict. Seventy-four shared files between two cosmetics mods left the buttons
  that act on the issue somewhere below a scrollbar thumb a few pixels tall.

### "Find a fix" relevance

- Stopped reporting sentences that do not bear on the pairing being examined. Half the vocabulary
  the researcher matches on — "replaces", "load after", "a patch", "compatible" — is written by mod
  authors every day about their own files, so those sentences are now kept only when the sentence
  also names one of the other mods in the conflict. A stated incompatibility, an all-clear, or a
  named compatibility patch still stands on its own.
- Fixed "works with" matching "you must reinstall them to play with them", which put a note about
  Steam updates at the top of "evidence this is not a problem". A mod does not "play with" another
  mod, and "works with them" identifies nothing, so a pronoun after the preposition no longer counts.
- Fixed false claims that one mod's description names another. A title's trailing words are its
  subject matter, and two conflicting mods share that by definition — "Patchless Haunted Attic Set
  (Replacer)" was reported as named by a sentence about the haunted attic. A mention now has to
  include the head of the title: the author's name, or its first distinctive word.
- Dropped findings that name another mod but state nothing about it. A mention is not a verdict.
- Stopped counting a leading possessive as part of a title, so "Witchy Decor" still identifies
  "Effe's Witchy Decor - Water Features Compatible".

### "Find a fix" presentation

- Rebuilt the evidence list: a coloured badge per finding, quotes capped at a quote's length rather
  than a paragraph's, and the source line doubling as the link instead of a full-width button under
  every entry.
- Split "works, but only if you do something" into its own amber section, and collapsed everything
  that merely mentions the subject into a shut expander. Every heading carries its own count.

### Nexus reading

- Comment searches now page through their matches. The thread search answers twenty at a time, so a
  mod name with more matches than that was silently truncated at the first page.
- Corrected the window's own text, which still claimed AIM reads only the first page of each tab.

## 0.1.9 — 2026-09-02

### Nexus integration

- Replaced the application-side personal Nexus API-key path with OAuth 2.0 Authorization Code +
  PKCE. AIM uses Nexus's registered public client `alternative_installer_for_mistria`; no personal
  Nexus API key or OAuth client secret is included in the application.
- Added account connect, disconnect, token refresh, loopback callback validation, and OAuth state
  validation.
- Kept `nxm://` handler takeover opt-in and separate from account sign-in. AIM can ask before
  taking links from Vortex or another mod manager and forwards links to an already-running AIM
  instance.
- Fixed Nexus update badges so they start AIM's update flow instead of opening a file page and
  requiring a second manual click on the Vortex button.
- Added localized guidance for free Nexus accounts when Nexus refuses a direct API download:
  those accounts must use the website's **Mod Manager Download** / **Vortex** button, which supplies
  the short-lived download token.

### Installation safety and compatibility

- Added recoverable `assets.zip` state publication. If the archive is replaced but state publication
  fails, AIM retains a pending-state journal and completes recovery on the next AIM operation.
- Hardened downloaded Nexus archive extraction with entry and size limits, active cancellation, and
  all-or-nothing rollback for multi-mod bundles. If rollback cannot fully restore a mod, AIM reports
  the retained backup path for manual recovery.
- Fixed nested TOML tables and inline-array merging used by current content mods, including the
  previously failing `common.small_roll` shape.
- Added safer null handling for image metadata and generated asset information without weakening
  invalid-mod diagnostics.
- Updated support for the current MOMI manifest compatibility version 0.15.10; older compatible
  mods remain supported.

### Fields of Mistria 1.0.x and MMAPI

- Reconciled the MMAPI catalog with the stable upstream catalog for the current 1.0.4 assets:
  129 hooks, 141 seams, 3 engine fixes, and 1 call rewrite.
- Added stable animal production, breeding, adoption-variant, date cooldown/cutscene, preset-layout,
  crafting-refresh, and backplate-sprite compatibility points.
- Added fully wired `npc.created`, `pet.created`, and `animal.created` entity-creation events.
- Added current cosmetic compatibility for `legs_top`, corrected `back_gear` mappings, and
  refreshed cosmetic frame-count handling.
- Preserved MMAPI attribution and license notices in the release artifacts. Wheedle's bundled
  vanilla files remain outside AIM's supported compatibility scope.

### Testing

- Verified old-GML, MMAPI/GML, content-mod, and NXM workflows against the current 1.0.4 assets.
- Full release checks pass: 492 library tests, 7 GUI tests, seam/catalog validation, and Windows
  self-contained publish.

## 0.1.8

- **"Find a fix" now answers the question itself instead of only pointing at pages.** Before reading
  anybody's mod page it opens the files the two mods actually share and works out what AIM's own
  installer will do with them: files with identical bytes cannot disagree about anything; TOML and
  JSON that set different keys are merged, so both mods survive intact; keys both mods set are named
  individually, and the one that wins is the mod that loads last; anything under `images/replace/`
  is a straight replacement where load order decides. Most reported conflicts turn out to be the
  first two cases, so the answer is now "these do not actually conflict, and here is why" rather
  than a list of tabs to go and read. A file it cannot parse makes the whole verdict uncertain and
  it says so — it will not guess.
- **Fixed "find a fix" missing the most common way authors write the answer.** The keyword list
  looked for "compatible", "compatibility" and "incompatible". Authors overwhelmingly write the
  plural — *"No known compatibilities / incompatibilities at this time. It is a standalone mod"* —
  and none of the three words is a substring of either plural, so on pages that answered the
  question outright AIM reported that it had found nothing. Matching is now on the stem, which
  catches every inflection.
- Findings are now sorted by **which way they point**. A sentence clearing a pairing and one
  condemning it are opposite answers and no longer sit in the same undifferentiated list: evidence
  against the conflict, evidence for it, and everything else are separate sections, and quotes that
  name the other mod come first within each.
- Research reads **more of each mod's Nexus presence**: the release notes (where "fixed a conflict
  with X" is written far more often than in a description) and the file list, on top of the
  description, comments and bug tracker it already read. Everything stays best-effort: a failure
  means fewer quotes, never an error.
  - The **Docs tab** is now read as well. Nexus publishes a mod's readme as a plain text file, so
    unlike everything else read off the site there is no markup to get wrong — and a careful author
    documents installation order and what the mod takes over there rather than in the description.
  - **Comment threads are now searched rather than sampled.** Comments are not paginated by URL —
    the pager's links are literally `href="javascript:;"` — so reading them at all meant calling the
    same `CommentContainer` widget the site's own pager does. That widget takes a **search term**,
    which changes the problem completely: instead of reading the newest twenty comments and hoping,
    AIM searches each mod's entire thread for the *other mod's name* and gets back the handful of
    comments actually about that pairing, in one request. On a mod with 529 comments across 24
    pages, the one answering "does this work with X?" is typically months old and twelve pages back.
    It needs no account — the site hides the search box behind a login prompt, but the endpoint
    answers a signed-out request identically.
  - **Bug reports are read properly, with the author's ruling on each.** The tracker used to be a
    flat list of complaints, so *"crashes with X"* and *"crashes with X — closed, not a bug"* counted
    the same. They are opposite answers, and the second is the more useful: somebody already
    investigated that exact pairing and found nothing wrong. AIM now reads each report's status and
    weighs it — *not a bug* argues against the conflict, *known issue* and *won't fix* argue for it,
    *fixed* and *duplicate* argue neither way — and the status outranks the words in the report. It
    also opens the **reply threads**, which are not on the tab at all and are where an
    incompatibility usually gets pinned down. Only reports whose title or ruling looks relevant are
    opened, so a mod with fifty bugs does not cost fifty requests.
  - The signed-in reader is plumbed through but **not connected to anything yet**: there is nowhere
    to put a session cookie, so every read is still anonymous.
- Mentions of a mod are matched on its **distinctive words** rather than its exact Nexus title, so
  "does this work with Witchy Weapons?" and a folder called `suushiico_witchy_weapons_tools` both
  find *Sushi's Witchy Weapons and Tools*, while a stray "tools" no longer matches anything.
- **Compatibility patches are found rather than searched for.** A patch declares both mods as
  requirements, so Nexus lists it on both their pages — a mod linked from every page in a conflict
  is, in practice, the patch. Optional files on the mods' own pages are checked too.
- The report can now **act**: close the issue with AIM's own reasoning attached, install a patch it
  found, reorder the mods so the right one wins, or set aside one mod's copy of the contested files.
  Each is spelled out in terms of what changes and applied only when chosen.
- A found patch is **downloaded and installed outright on a Premium account** — through the ordinary
  download path, so it appears in the downloads strip with progress and is registered for update
  checks like any other mod. Only when Nexus actually refuses to issue the link does AIM open the
  patch's files, where one click on "Mod Manager Download" hands it back. The fallback is chosen on
  Nexus's refusal rather than on AIM checking the account tier, so a Premium user with a revoked key
  is told about the key rather than told to buy what they already have.
- **Approve and apply now finishes the job.** Reordering, installing a patch or setting a file aside
  closes the window and records the issue as resolved with what AIM did attached, so it moves into
  the report's resolved list instead of leaving the user to close the dialog and answer "what did
  you find?" about a fix they had just watched happen. Only a fix that did not complete keeps the
  window open, with the reason on screen — including a free Nexus account being sent to the download
  button, where the work genuinely is not finished yet.
- **Fixed dialogs opening with their top edge off the screen.** A window with a fixed height and
  `CenterOwner` placement assumes it fits; centring a 700-tall dialog on a display whose working
  area is 693 device-independent pixels — 1080p at 150% scaling, which is a very ordinary setup —
  puts the title bar and the first controls above the top of the screen, reachable only by
  maximising. "Find a fix", the issues report, the changelog and the keybind manager now shrink to
  the working area and nudge themselves back inside it as they open.
- **AIM never edits a mod without a way back.** Setting a file aside copies the whole mod into the
  same backup store an update uses, so it appears in the row's existing **Versions** dropdown
  labelled *"2.1.0 before AIM's fix"* and is undone with the same click as any rollback. Files are
  renamed, never deleted. The mod's row carries an **Edited by AIM** badge listing what changed —
  the risk was never the edit itself but nobody remembering it was made — and the badge is dropped
  when an update or a rollback replaces the folder.

- Added **Remove mod** to the mod row's right-click menu. It asks for confirmation, names the exact
  folder, and sends the mod to the Recycle Bin rather than erasing it, so a mis-click on the wrong
  row is recoverable. The mod's Nexus provenance record is dropped at the same time, so a later mod
  that happens to reuse the folder name is not mistaken for it.
- Added **Edit the mod's manifest** and **Edit the mod's config** to the same menu. Both open the
  file in whatever editor the user has associated with it, falling back to Notepad on Windows where
  `.json` and `.toml` often have no association at all. Both are greyed out when there is nothing to
  open — including for mods that are still `.zip` or `.rar`, where an edit would be discarded by the
  next install.
- Added per-issue dismissal to the **Check issues** report. Each finding gets a checkbox that marks
  it as one the user has looked at and accepted; dismissed findings move to a dimmed, struck-through
  section behind a *Show issues I have marked as fine* toggle, so they can always be found and
  reversed. A dismissal is keyed to the mods **and their versions**, so updating either mod brings
  the issue back for a fresh judgement. Judgements are stored in `aim_dismissed_issues.json` beside
  the profiles in the mods folder, and dismissals for issues that no longer exist are pruned when the
  report is opened.
- Fixed mods being marked "requires a newer version of the installer" and then refused. AIM's own
  release line is 0.1.x, but mod authors write `minInstallerVersion` against upstream MOMI, which is
  past 0.15 — and 1 sorts below 15. The comparison already used a separate compatibility constant;
  it was simply behind, at 0.15.7, so anything targeting 0.15.10 was blocked. The constant is now
  0.15.10, **and the mismatch is a warning rather than an error**: an error forces the mod off so it
  cannot even be ticked, on the strength of a guess that it might not work. The message now names
  both versions instead of leaving the user to work out which two disagree.
- Fixed permanent false "update available" badges. The comparison used the mod's **manifest**
  version against the Nexus page's, and authors number those separately — one mod here calls itself
  `1.0.2` in its manifest and `3` on its page, so no amount of updating could satisfy it. AIM now
  compares the version it **recorded from Nexus** when it took the file, which is the same numbering
  the page uses, and treats these as *not* updates: the same file id, a re-upload at an unchanged
  version, and a page whose files no longer include the one installed (authors routinely delete old
  files — assuming that meant "update" listed a dozen mods whose versions had not moved). It also
  compares a file against others in **its own category**, so a folder installed from an optional or
  miscellaneous file is no longer measured against the main file.

  A mod associated by pasting a page URL has no file id, so the only version AIM holds for it comes
  from the mod's manifest — a different numbering scheme from the page's. Those are now reported as
  **could not be checked**, with instructions, rather than as a permanent update. Downloading the
  mod once through AIM, or associating it with a specific file, moves it onto the reliable path.

  The deliberate trade-off: an author who ships a new file without changing the version on the Nexus
  file itself will not be reported. Silence is the better failure here — a false alarm that no
  action can clear teaches people to ignore the badge entirely.
- Split the version out of each mod row. The name and the manifest version are now separate, with
  space between them and the version dimmed, and the version is re-read whenever the mod is updated,
  rolled back, or has its manifest edited from the row's own menu.
- Added **Remove selected…** to the gear menu, beside Enable/Disable all, removing every ticked mod
  in one pass after showing the full list for confirmation.
- Taught **Find a fix** to read Nexus bug reports and comments. There is no API for either, so this
  reads the public pages directly — best-effort by design: a layout change yields no posts rather
  than wrong ones, and the links to the real pages are always shown regardless. Only posts naming
  one of the other mods, or using explicit compatibility wording, are kept; a comment thread is
  mostly not about compatibility.
- Added release notes to each mod row. A small document icon sits after the version for any mod AIM
  knows the Nexus page for: hovering it shows what changed in the newest version, and clicking it
  opens the full history — every version the author wrote notes for, newest first, each under its
  own heading. Notes are fetched from Nexus the first time you look rather than for all 150 mods on
  every launch, and cached in `aim_changelogs.json` keyed to the installed version, so an update
  fetches the new release's notes and everything else is free.
- Fixed the selection summary not updating after an install. "147 already in the game, 1 will be
  added" stayed put until AIM was restarted, because the count was read from *this session's install
  outcomes* rather than from the game archive — and a mod installed a moment ago is not "already
  installed" by that measure. Those are two different questions and are now tracked separately, so
  the summary corrects itself the moment an install or uninstall finishes.
- Added **shift-click range selection**. Clicking one mod's checkbox and shift-clicking another sets
  every row between them to whatever the clicked one just became, as in a file manager. Ranges
  follow the visible list, so a search or filter is respected rather than silently sweeping up rows
  hidden between the two ends, and mods AIM cannot install are skipped rather than force-ticked.
- Added **Sort by recently updated**, newest first by when each mod's folder last changed on disk,
  so anything just installed or updated comes to the top. It and **Sort A–Z** are alternatives —
  turning one on turns the other off, since a list cannot be in two orders at once.
- Added view-only list controls above the mod list: **Sort A–Z** and **Only mods needing attention**
  (a pending update, or one the last check could not reach), plus buttons to jump to the top and
  bottom of the list. None of these touches the load order — they change which rows are shown and in
  what order, and each row keeps its real load-order number so the true order stays readable.
  Drag-and-drop is paused while any of them is on, for the same reason it already was during a
  search: reordering a filtered or re-sorted view has no clear meaning for the order underneath.
- Fixed the update badge opening a browser instead of installing the update. The green badge on a
  mod row was wired to "open the download page", so the one obvious button in the row was the only
  path that could not install anything — the automatic download lived in the right-click menu, where
  nobody looked. The badge now runs the update when AIM knows which Nexus file it is, and falls back
  to opening the page only for a mod it has just a URL for, such as a GitHub release. Its tooltip
  says which of the two it will do.
- Stopped blaming the user's Nexus account tier for every failed download. Any failure — a dead CDN
  mirror, a corrupt archive, an unwritable folder — was answered with "open the mod's page and use
  Mod Manager Download", sending people off to install by hand for problems a retry would have
  fixed. Only an actual refusal to issue a download link now offers that, and it asks Nexus what
  tier the account really is before suggesting Premium is the problem: a Premium user hitting this
  usually has a revoked API key, not a missing subscription.
- Added a **Versions** dropdown to any mod with archived copies, so a rollback can pick the version
  from *before* the one that broke rather than only the newest backup.
- Added a **Keybinds** button beside the mod list: every key and controller button your mods have
  bound, in one list, editable in place, with clashes in red and a hover naming the other mods on
  that input. Mod settings live in the game's own config folder rather than in the mods folder, so
  answering "what is F1 doing?" previously meant opening a dozen JSON files by hand.
- Added persistence for the keybinds you choose. Mod settings are not touched by a mod update — they
  live outside the mods folder — but a mod that bumps its config version and migrates to defaults
  resets them silently. AIM now remembers what you chose and offers to put it back, listing exactly
  what changed. A setting the update **removed** is forgotten rather than restored: the feature it
  belonged to is gone, so re-applying the key would bind it to nothing.
- Pointed the shortcut-clash check at what mods are actually bound to instead of the defaults
  compiled into their source. It was reporting clashes between two mods' defaults — including pairs
  the user had separated in the game's own settings — and missing every clash between two keys the
  user had chosen. It now also covers controller buttons, letters and digits, and chords like
  `SHIFT+F5`, none of which the old F-key scan could see. The inline warning on a mod row uses the
  same scan, so a clash resolved in the report or the keybind manager stops nagging from the list.
- Added **Check updates** beside the mod list, with a dropdown for selected mods, all mods, or
  installing everything that has a pending update. Finding updates now offers to install them
  instead of only reporting the count; each mod's current version is still kept as a restorable
  backup. Update checking was previously reachable only from the gear menu.
- Split keyboard-shortcut clashes into one report entry per shortcut. They were previously lumped
  into a single note, which could only have been dismissed all or nothing.
- Rewrote how the **Check issues** report names the mods in a finding. It showed each mod's full
  install path inline, which turned a three-way shortcut clash into six wrapped lines of directory
  names and buried the one thing the reader needed. Findings now list mod names, with the path on
  hover.
- Added **Make this one win** to shared-file conflicts. Each mod in the conflict gets a button that
  moves it below the others in the load order, so its copies of the shared files are the ones
  installed. The list behind updates immediately and the finding rewrites itself to confirm.
  Shared-file conflicts are now ranked by the load order you actually have rather than the one
  **Suggest order** would produce, so the mod labelled as winning is the one that really does.
- Added **Find a fix** to conflicts involving two or more mods. AIM reads what each mod's Nexus page
  says — the public API exposes descriptions and summaries — and quotes any sentence naming one of
  the other mods, or mentioning patches, compatibility or load order. Bug reports and comments are
  not available through the API, so those are one-click links to the exact tab, alongside a web
  search naming both mods. Whatever you conclude is recorded against the issue: not a real conflict,
  a patch exists (with its link), or genuinely incompatible.
- Added **Rebind** to keyboard-shortcut clashes. AIM moves one mod onto a key nothing else uses by
  editing its own `#macro` binding, backing the mod up first, and the clash disappears once nothing
  shares the key. Only declared bindings are rewritten — raw `vk_f1` constants are left alone,
  because the same token can appear in a comparison or a lookup and a mod that stops compiling is
  worse than a shortcut clash. Archive-backed mods and dynamically built bindings show a greyed
  button explaining why. The change reaches the game on the next install.
- Added immediate local mod-list search by localized or original name, author, description, and
  version. Filtering never rescans archives or contacts Nexus; it preserves the selected mods and
  their saved order. Drag-and-drop is temporarily paused while a filter is active so hidden rows
  cannot be reordered accidentally.
- Split load-order tools into **Suggest order** and **Check issues**. Suggest order now performs
  only safe dependency ordering; Check issues opens an on-demand, copyable report with exact shared
  paths, hook and keyboard-shortcut clashes, missing requirements, and compatibility warnings.
- Kept the normal mod list compact: warnings and successful-install status are shown as icons with
  hover details, while failed installs still show their full error inline.
- Removed redundant "Warning" prefixes from legacy compatibility details; the warning icon already
  provides that status.
- Fixed Select all / Deselect all for large mod lists. AIM now batches the selection change and
  performs the archive-state and conflict refresh once, instead of once per row.
- Added read-only validation for legacy `momi/outfit` cosmetics using AIM's generator contract.
  The installer reports missing or malformed generated cosmetic assets without modifying the mod.
- Stopped reporting the shared legacy cosmetic category icon as a file conflict. AIM registers the
  individual cosmetic assets and store entries independently, so that icon does not decide which
  cosmetic mod works.

## 0.1.7

- Fixed automatic `nxm://` re-registration when a portable AIM build is moved or replaced. Windows
  now compares the normalized full executable path instead of treating every `AIM.exe` as the
  same installation.
- Changed hard asset replacements from a blocking error to a warning. The selected load order now
  determines which cosmetic, house or farm replacement is written last.
- Added defensive null handling for several generated models, SDK metadata tables and TOML merge
  paths without changing the handling of invalid mod data.
- Cleared the remaining nullable/compiler warnings in the installer, archive parsers, TOML/atlas
  handling, JavaScript compiler/decompiler and test helpers. Removed two framework-provided package
  references that were no longer needed. Release build and runtime smoke-tested locally.
- Added drag-and-drop auto-scroll near the top and bottom edges of the mod list, so long load orders
  can be rearranged without repeatedly releasing and restarting the drag operation.

## 0.1.6 — 2026-08-24

- Updated all supported interface languages with the current Nexus, update, conflict and UI/UX
  messages.
- Removed leftover Nexus test controls, simulated update badges and other test-only UI experiments
  from the normal application build.
- Added manual Nexus association for locally installed mods, including exact file identification,
  same-version detection without a duplicate download, and confirmation before replacing another
  version.
- Fixed `nxm://` handler state, migration between AIM builds, and disabling Nexus/context actions
  while installation or uninstallation is running.
- Improved duplicate-source handling and load-order suggestions when a mod exists both as a folder
  and as an archive.
- Added atlas-less PNG replacement support with focused regression coverage and documentation.
- Documented the known limitation for older local installations that have no recorded Nexus file
  identity. Users can associate those mods manually before using update checks.
- When a manually associated mod is already on the current Nexus version, AIM now records the exact
  Nexus file identity without downloading the archive. Declining a replacement for a different
  version leaves the existing association unchanged.

## 0.1.5 — 2026-08-24

- Added support for the Nexus Mods **Mod Manager Download** button. AIM can register itself as the
  `nxm://` protocol handler on Windows and Linux, and a clicked link is handed to the window that is
  already open instead of starting a second one.
- Added Nexus download and update management: downloads show progress, can be cancelled, and are
  unpacked relative to the mod's own manifest, including archives with wrapper folders or several mods.
- Added per-user Nexus API-key storage and validation, plus an option to install a copied `nxm://` link
  for browsers that cannot launch an external handler.
- Added update checks for one mod, selected mods, or every mod, with update badges, freezing, rollback,
  previous-version backups, Nexus-page links, and mod-folder links.
- Added automatic watching of the selected mods folder so newly copied mods appear without restarting AIM.
- Added a select-all summary and a **Suggest order** tool that respects declared requirements and reports
  shared files, missing requirements, and dependency loops.
- Added the initial disabled Nexus OAuth/API distribution boundary for testing. Nexus update checks use
  the Nexus integration path rather than GitHub release checks until the application registration and
  authentication flow are approved.
- Updated `Tmds.DBus.Protocol` from the vulnerable `0.20.0` release to patched `0.21.3` to address
  CVE-2026-39959 / GHSA-xrw6-gwf8-vvr9 involving D-Bus signal spoofing, file-descriptor exhaustion,
  and malformed-message crashes.
- Updated Six Labors ImageSharp from `3.1.5` to `4.0.0`; the older release was reported with
  `GHSA-rxmq-m78w-7wmc`. ImageSharp 4.x requires the documented open-source license handling for
  local and CI builds.
- Updated the dungeon floor compatibility seam for Fields of Mistria 1.0.4.
- Kept the 0.1.3 compatibility, warning, archive-worker, hotkey, conflict-detection, and localized
  metadata changes unchanged.
- Fixed manual Nexus association: AIM can resolve the exact Nexus file ID and filename through the
  API, record an already installed matching version without downloading it again, and ask before
  replacing a different version.

## 0.1.4 — 2026-08-20

- Updated the dungeon floor compatibility seam for Fields of Mistria 1.0.4.

## 0.1.3 — 2026-08-17

- Added duplicate-source detection for the same logical mod when it exists as
  an extracted folder and as a ZIP/RAR archive; installation is blocked until
  only one copy is selected.
- Profiles now remember the physical source selected for duplicate mods, so
  AIM does not select both the folder and archive copy after restarting.
- Added an installed-state indicator that survives restart and follows the
  actual installed source; removing that source no longer causes AIM to mark a
  different copy as installed.
- Reduced post-install archive work by reusing the recorded installation state
  instead of performing an unnecessary full archive rescan.
- Added a self-hosted archive worker fallback. Single-file builds can perform
  archive operations without shipping a second executable, while portable
  packages may still use the separate worker.
- Improved worker discovery from the actual application directory and stopped
  the worker when AIM closes.
- Added translated duplicate-copy, already-installed, conflict, hotkey and
  legacy-GML messages for all supported interface languages.
- Clarified that legacy GML is only a compatibility warning: it may prevent the
  game from starting or cause a crash, but AIM does not block it automatically.
- Added an experimental, non-blocking compatibility scan at mod-list startup
  for GML, hook and loading-screen signatures associated with older game
  versions. It is advisory only and may need updates after future game patches.
- Compatibility warnings are calculated off the UI thread and are visible
  before installation; hovering the warning icon shows the full reason.
- The startup compatibility scan covers every discovered mod, not only the
  currently selected mods. It reports known legacy signatures as advisory
  warnings and does not treat a warning as a validation error.
- Legacy GML warnings are shown for all discovered mods without disabling
  selection or installation; selected-mod conflicts remain a separate check.
- Fixed warning and error rows so compatibility messages display their icons
  and details instead of remaining hidden in the plain mod row.
- Compatibility-signature checks are now independent of the slower shared-file
  and hotkey scans, so their warning can appear immediately after selection.
- Added selection-time asset conflict detection for folders, ZIPs and RARs;
  mods that replace the same destination files now show a warning before
  installation.
- Added non-blocking warnings for detectable keyboard-shortcut conflicts across
  selected GML mods, including F1-F12 bindings and the Auxiliary Bag default
  F1-F7 bindings. F6 and F8 are examples, not special-case-only checks.
- Documentation files such as README, text and license files are ignored when
  checking shared destinations.
- Clarified that shared localization metadata does not automatically mean that
  only one language mod can be installed; duplicate entries may still follow
  load order.
- Added optional language-specific manifest fields for all AIM interface
  languages (`en`, `bg`, `pl`, `de`, `fr`, `nl`, `pt-br`, `ru`, `id`,
  `zh-hans`, `zh-hant`, `ko`, `ja`, `es`, and `uk`), with the standard fields
  retained as a fallback.
- Recomputed conflict warnings after startup, installation and uninstallation
  on a background task instead of persisting potentially stale warnings.

Compatibility note: `enabledSources` is an AIM profile extension. AIM can read
older MOMI profiles, but an older MOMI version may ignore or remove this field
when it rewrites the profile. In that case AIM falls back to selecting one
physical copy deterministically.

## 0.1.2 — AIM

- Updated the application and CLI projects to .NET 10 with a shared version source.
- Updated core dependencies, including SharpCompress, Newtonsoft.Json, and ImageSharp; removed the unused Magick.NET dependency.
- Added the required ImageSharp license handling for local and CI builds.
- Added portable Windows, Linux, and macOS package workflows while keeping single-file builds available.
- Added Nexus version-check and upload workflow support, pending a public Nexus application API key.
- Hardened archive processing and added a maximum archive-entry limit to prevent pathological archives from locking up or exhausting resources.
- Improved archive recovery and validation diagnostics, including safer handling of malformed or modified game archives.
- Fixed UI status-row outlines appearing during installation and uninstallation.
- Replaced the inherited GUI and CLI icons with consistent AIM artwork and regenerated valid multi-resolution ICO files.
- Merged human-reviewed Russian and Ukrainian translations into the current resource sets while preserving newer AIM keys.
- Completed Ukrainian translations for all interface-language names instead of falling back to other languages.
- Verified GUI one-file, GUI portable, and CLI one-file Windows builds with the new icons embedded.
- Updated MMAPI compatibility for Fields of Mistria 1.0.3: adapted the dungeon runner seam and removed the statue engine fix that is now included in the game itself.
- Verified all 115 seams and the remaining 3 engine fixes against the installed 1.0.3 `assets.zip`.

## 0.1.1 — AIM

- Added Polish as a selectable AIM interface language.
- Added a complete Polish resource set for the GUI, CLI, archive recovery,
  validation diagnostics, profiles, mod dependencies, and cosmetic-mod errors.
- Added the Polish language name to every existing interface-language menu.
- Replaced repetitive load-order arrows with drag-and-drop reordering, including
  an insertion line and a short confirmation flash on the moved mod.
- Prevented mod selection and load-order changes while installation or
  uninstallation is in progress.
- Consolidated Settings, language selection, status, and actions into one compact
  toolbar to show more mods at once.
- Made the update notice dismissible per version; a later update appears again.

## 0.1.0 — AIM

- Renamed the user-facing application to **AIM — Alternative Installer for Mistria**.
- Reset the new AIM release line to version `0.1.0`; the published `0.15.7` history remains unchanged.
- Added Ukrainian as a selectable interface language.
- Added the first Ukrainian translations for the main window, profiles, installation flow, archive state, phases, and location detection.
- Documented direct ZIP/RAR mod reading; archives no longer need to be extracted before installation.
- Documented the gear-menu **Launch game directly** toggle, which starts the detected game executable and falls back to Steam when needed.
- Documented the current duplicate-version limitation: remove the older copy before adding a newer version of the same mod.
- Documented that AIM should be closed before moving or replacing mod archives, which may otherwise remain locked while the application is open.
- Kept technical MOMI namespaces, state paths, manifest keys, and migration compatibility unchanged.
- Clarified that AIM is an independently maintained fork of MOMI and retains MMAPI compatibility and upstream attribution.

## 0.15.7 AI

- Added runtime UI language switching without restarting MOMI.
- Persisted the selected UI language between launches.
- Added GUI resources for Bulgarian, German, French, Dutch, Brazilian Portuguese, Russian, Indonesian, Simplified Chinese, Traditional Chinese, Korean, Japanese, and Spanish.
- Added localized language names in their respective languages.
- Localized setup diagnostics, profile dialogs, missing-dependency dialogs, external-link prompts, file-picker titles, error details, update labels, and installation progress phases.
- Corrected archive-status wording so it reports detected installed mods instead of implying that a MOMI installation is being created.
- Kept archive status and installed-mod counts synchronized with the selected profile.
- Reduced language-switch refresh work by consolidating UI notifications and avoiding unnecessary `assets.zip` rescans.
- Added resource validation coverage for duplicate keys and malformed `.resx` files.
- Added a language-menu checkmark showing the currently selected UI language.
- Updated the application and CLI version metadata to 0.15.7.
- Known limitation: legacy cosmetic mods that use the old 49-frame `back_gear`
  format are not automatically converted to the current 59-frame animation
  layout. Such mods need an updated release from their author; changing only
  the TOML validation or offset is not sufficient to make them compatible.

## 0.15.6

- Fixed the Install button state after creating, switching, or deleting profiles.
- Install is now disabled when no mods are selected, including after all mods are deselected.
- Install state now refreshes immediately when profile selection changes.

## 0.15.5

- Added direct support for ZIP and RAR mods without requiring them to be extracted first.
- Added support for archive-backed mods containing either `manifest.toml` or `manifest.json` at the mod root.
- Added duplicate-mod guidance so the same mod is not kept both as a folder and as an archive in the active mods folder.
- Updated the per-mod installation status panel with theme-aware colours, including a readable dark-theme status and error state.
- Install is now disabled when the selected profile exactly matches the installed mod IDs and versions, and is re-enabled when the set changes or a rebuild is required.
- Play remains available for a valid clean game installation even when no MOMI mods are installed.
- Reduced the default GUI size and header image height for better use on high-DPI displays.
- Updated the release metadata and documentation for MOMI 0.15.5 AI.

This release does not include game archives or copyrighted localization data.
