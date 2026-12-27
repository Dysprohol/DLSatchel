<h1 align="center">DL Satchel</h1>

<p align="center">
<b>A simple save editor for DDV.</b><br>
Add items, clothes, furniture, companions and coins to your save on PC.
</p>

<p align="center">
<a href="https://github.com/Dysprohol/DLSatchel/releases/latest"><img alt="release" src="https://img.shields.io/github/v/release/Dysprohol/DLSatchel?label=release&cacheSeconds=300"></a>
<a href="https://github.com/Dysprohol/DLSatchel/releases"><img alt="downloads" src="https://img.shields.io/github/downloads/Dysprohol/DLSatchel/total?label=downloads&cacheSeconds=300"></a>
<a href="LICENSE"><img alt="license" src="https://img.shields.io/github/license/Dysprohol/DLSatchel?label=license"></a>
<a href="https://ko-fi.com/Dysprohol"><img alt="Ko-fi" src="https://img.shields.io/badge/Ko--fi-support-FF5E5B?logo=ko-fi&logoColor=white"></a>
</p>

![The editor with a save open](docs/img/screen-overview.png?v=1.6.7)

Your whole game is kept in one file on your PC. DL Satchel opens that file and shows it as simple
lists. You pick what you want, click **Save Changes**, start the game - and it is there.

You don't need to know anything about files. The save is encrypted by the game; the editor
handles that by itself. Before every save it makes a backup, so you can always go back.

> Fan-made and unofficial. Not made by or affiliated with the game's developer or publisher. PC version only. Changing a save is at your own risk.

## What you need

1. **DL Satchel** - download `DLSatchel.exe` from
   [Releases](https://github.com/Dysprohol/DLSatchel/releases). It is one file, nothing to install.
2. **Two item lists** - the editor does **not** work without them. Players on the FearLess
   Revolution forum keep them up to date, and the editor downloads them for you:
   - [KOSDDV item dump](https://docs.google.com/spreadsheets/d/1uxiBlhMhTtuo7xMd5gGsj7H7GyowfOlJqfA-R_i5jjM/edit) -
     read from the game files: every item, including unfinished and developer ones nobody has checked.
   - [Rubyelf's ID list](https://docs.google.com/spreadsheets/d/1bBrfqq6m9qqZDXFVtqf646xD5LvLM2W1q1YTH0YVoZo/edit) -
     checked and described by players. Items only in the dump are shown as "not checked by the community".

   New items and questions: [the forum thread](https://fearlessrevolution.com/viewtopic.php?f=2&t=21330),
   where the people who make the lists post.

## How to use it

1. **Close the game.**
2. Start `DLSatchel.exe`. If Windows warns you, click **More info > Run anyway**.
3. The first time, the editor asks to download the item lists - click **Yes**. That's all; it
   remembers them. (Already have the Excel files? Click **+ Add List** and pick them instead.)
4. Click **Find Game Save** and choose your save.
5. Type a name in **Item name**, click the item in the list, set **Amount** and click **Add item**
   (or just double click the item). The editor puts it in the right place by itself.
   To add several at once, select them with **Ctrl** or **Shift** and click **Add item**.
   Companions are added the same way and show up in the game's Companions menu. Wild critters (the
   animals walking around your valley) are not companions: the editor won't add them, and **Check Save**
   finds any added before - tested in the game: even one empties the Companions list.

   ![Finding and adding an item](docs/img/screen-add-item.png?v=1.6.7)

6. To remove something, click a collection in the middle (for example **Furniture**) - it opens on the
   right - select the item there and click **Remove selected**. Looking for one item? Type its ID or part of
   its name in **Find** above the list. Coins and level are at the top left.

   ![Your furniture](docs/img/screen-collection.png?v=1.6.7)

7. Click **Save Changes**. The editor shows what will change (for example "Backpack") and asks you
   to confirm. Then start the game.

## Umbrellas and parasols

Things your character holds - umbrellas, parasols and the like - are **not clothes**. The game keeps
them together with your tools. Click **Tools & Accessories**, find the item and click
**Add item**. It is added unequipped, so you pick it in the game.

![Tools and accessories](docs/img/screen-tools.png?v=1.6.7)

## Decoration presets

Ready-made decoration sets (for example a castle or a haunted house) are under **Presets**. Pick one and click **Add item** - after saving, it shows up in
the game's preset menu.

A preset can only be placed if you own its furniture. When you add one, the editor shows which
pieces you are missing and can add them to your furniture storage in one go.

To take a preset out of the game's menu, select it and click **Remove selected**. Furniture you got
with it stays. Tested in the game: the preset was gone from the menu and did not come back after the
game saved.

Most presets come from the shop. The ones the lists call "unreleased" are hidden at first: untick
**Hide risky or unfinished items** to see them.

![Decoration presets](docs/img/screen-presets-furniture.png?v=1.6.7)

## Adding everything you're missing

Click a collection in the middle (for example **Wardrobe**) and click **Add all missing…** above its list. The editor
finds every item of that collection you don't have yet and lets you choose which kinds to add.

Only ordinary items and event items are ticked at first. Everything else stays unticked until you
tick it: quest rewards, shop items, expansion or DLC items, styles for houses and characters, and
items the community list hasn't checked yet (new, unfinished or developer items from the game
files). Things already placed in your valley count as yours, so you don't get them twice. Items
marked unsafe, unreleased or test, and technical game objects, are never added.

If your save doesn't list an expansion as bought, its items get a warning and go into their own
group here, unticked. A player lost that expansion's area after adding such items.

Nothing here is guaranteed. The lists are made by players and can be wrong, especially right after
a game update. **Back up your save, add a little, check in the game, then add more.**

![Adding everything you're missing](docs/img/screen-add-missing.png?v=1.5.2)

## Mermaid parts and ships

A game update added mermaid tails, fins and ears, and ship skins. They go to your wardrobe and
skins like any other item, but you can wear and use them only after the game unlocks the mermaid
form and the ship in its story. They are marked **CAUTION**, and until your save has the mermaid form
or the ship, the editor warns you when you add them.

## Mounts

Click **Mounts**, pick a mount and click **Add item**. If your save already has mounts, the
game sets up the new one's bond and favourite treats by itself (tested in the game). If it has none
yet, the editor warns you: the game hasn't unlocked mounts, and a player got a white screen after
adding a horse that early. The editor can't remove mounts.

## Plaza, castle and shop skins

Skins for the plaza, the castle, shops, stalls, wells and houses are kept by the game together with
the villagers' styles: click **Styles & Skins**, search for the name (for example "Cherry Blossom")
and click **Add item**. Most of them are premium items; the lists say to add only one of each.

To use one in the game, open furniture mode, click the plaza or the building itself and choose **Replace**:
the new look is offered there (tested in the game with the plaza, version 1.26.2).

One skin is different: **Jack's Santa Suit** is the reward of his quest "Dreamlight Day". From the game's
code: a quest can't finish while one of its rewards can't be added, and a skin you already own can't be
added. A player's save got stuck at the end of that quest this way. The editor warns you when you add the
suit before the quest is done, and **Check Save** tells you when your save is in that state. Not tested in
the game by us.

## Flounder and Sebastian

These two are characters, and the editor adds them in a different way: as a **letter in your mailbox**.
Search for the name in **Item name** and click it in the list, or type **Flounder** or **Sebastian** (IDs
10000049 and 10000050) in **Item ID**. Click **Add item** and **Save Changes**. In the game, open your mailbox
and claim the letter "From your save editor" - the game then adds the character itself (tested in the
game, version 1.26.2).

Ariel's quest "Undersea Reunion" starts only when the story quest "The Four Guardians" is finished and
both of them are in your valley. The editor tells you which of the two applies to your save. No other
quest in the game's data uses these two.

Other characters can't be added. The game only hands a character out when the save has no record of it,
and every story character has one from the start (from the game's code).

## Items in the wrong list

The game keeps furniture, clothes, skins and so on in separate lists, and each list only takes its own
kind of item. Older tools sometimes put items into the wrong list - a building among furniture, a photo
frame among Touch of Magic motifs. The game never does that itself, and it doesn't clean it up either.
Tested in the game: it keeps such entries when it saves; a building put among furniture showed up as
furniture, and with it there **Replace** no longer opened for a path. From the game's code, the same goes
for doors and fences.

**Check Save** finds these entries with the game's own rule (from the game's code, version 1.26.2) and
offers to put them right in one go: an item the right list doesn't have yet is moved there, the others
are taken out. A copy that is already in the right list always stays. Nothing is written until you click
**Save Changes**.

## Moonstones

Moonstones are kept online with your account, not in the save. Tested in the game: when it starts, it
replaces the amount in the save with your account's balance, so the editor can't change them.

## Blue chests

The game puts blue chests out in your valley every day. Opening one needs the game's server. To get rid
of them, tick **Blue chests: Stop them** (under your coins) and click **Save Changes**: the editor takes
the chests out of your valley and stops the game from putting new ones out. Untick it and save to get
them back.

Tested in the game (PC, online): with only the chests removed, the game put a new one out as soon as the
save loaded; with the box ticked, none came back and the game kept the setting when it saved. Not
tested: several days in a row and copies of the game that run without the server. If you play online,
you lose the daily reward from these chests.

## Backpack size

**Backpack slots** shows the backpack you bought: the game has 21, 28, 35 and 42 slots. Pets you assign
to villagers add slots on top. The save keeps those apart and the game counts them again each time it
loads, so the editor leaves them alone. Tested in the game: a save set to 42 slots, 14 of them from pets
but with no pet assigned, opened with 28 slots and the Expand button. Set to 42 in the editor, it opened
with 42.

Any of the four sizes works on any save, even a new one (tested). A size in between is rounded down
to one of them when the game loads the save (from the game's code, not tested). The editor lets you
set more than 42 after a warning, but the game sets it back to 42 the next time it saves: items in the
extra slots move to free slots if there is room, otherwise they are deleted. **Check Save** warns you
about both.

## When the game updates

New items show up in the editor once the people who make the lists add them. When your lists are
more than a week old, a gold line at the bottom says so - click **Update now**. **Check Save** offers
the same when your save has items the lists don't know yet. When the game itself was updated after
your lists, the gold line says so too: new items are not checked by anyone yet, so wait a few days
or add carefully.

After every update the gold line says how many items are new. Want to know without clicking? Tick
**New items at start** (top right): once a day the editor gets the newest lists and tells you.

![The game was updated after your item lists. Update now](docs/img/screen-lists-notice.png?v=1.5.6)

A list is only replaced if the new copy reads correctly, so a broken or emptied sheet can't spoil
anything. Fresh copies are kept in the editor's own folder; your own Excel files are never changed.

If a list stops working (the sheet was moved, deleted or made private), the editor says so in plain
words and keeps using the list you have. You can paste the list's new address, choose an Excel file
you downloaded yourself, or open the forum thread where the list makers post news.

![A list that stopped working](docs/img/screen-list-problem.png?v=1.4.1)

Everything about the lists is also in **Sources…**, including where they come from: if a list moves
to a new address, paste the new link in the **Link** column; **Clean up…** takes switched-off lists
off the list and moves old copies the editor kept to the Recycle Bin.

## What the labels mean

Every item in the list has a label in the **Safety** column. The labels only repeat what the lists
say - they are not a guarantee:

| Label | What it means |
|---|---|
| **TESTED** | Someone tried it in the game and it worked (only with a tested list, see below). A big game update can change that. |
| **NO WARNINGS** | The lists have no warnings about it. Still back up first. |
| **CAUTION** (brown row) | A quest, event or shop item. Added too early, it can get a quest stuck. |
| **UNSAFE** | Broken or a test item that can damage a save. Hidden unless you turn it on. |
| **UNKNOWN** | The lists say too little about it. |

Every warning says where it comes from - a test in the game, the game's own code, reports from players,
or the item lists - and says so when nobody has tested it. A plain **CAUTION** item only gets a note in the
status line; a window opens only when there is a real reason: quest items, **UNSAFE**, items the
community hasn't checked, or a missing expansion. Tired of the questions? Tick **Don't ask again** in
the window; the warnings then only show in the status line. **Ask before adding items with warnings**
under the search brings the questions back.

### A list of items tested in the game

Players who test items can keep their own list: a sheet with the columns **Item ID**, **Item**,
**Tested** (Works, Broken or Careful), **Tested on** and **Tester notes** - see
[the template](docs/tested-list-template.csv). Add it in **Sources…** like any other list. "Works"
shows as **TESTED** and is ticked in **Add all missing**, "Broken" counts as **UNSAFE**, and the
tester's notes show up as a warning when you add the item.

No list is a guarantee - not the community lists, not a tested one. A game update can break what
worked before.

## Updates

Top right in the editor, click **Check for updates**. If there is a newer version, click
**Update now** - the editor downloads it, checks it and restarts. Tick **Check at start** to check
every time. The editor only goes online when you click something (updates or item lists).

## Going back

Every time you click **Save Changes**, the editor first copies your save. To go back:

1. Close the game.
2. Open your save in the editor and click **Restore Backup…**. You see how many copies there are and
   when each was made. "Before your first edit" is your save as it was before the editor changed
   anything.
3. Pick a copy and click **Restore**. Your current save is copied first, so you can undo this the
   same way.

**Check Save** also lists items with warnings that were added since your first copy and can take
just those out again.

The copies sit next to your save (`profile.json.bak` and `profile.json.backup-<date>`); **Open
folder** in the same window shows them. When the editor opens your save it also writes a readable copy
there, `profile_decoded.json`. That copy is only for reading: the game reads `profile.json`, so make
changes in the editor.

## Found a problem?

Tell us - that is how the editor gets better. Post in
[the forum thread](https://fearlessrevolution.com/viewtopic.php?f=23&t=29455) or, if you know how,
open an [issue on GitHub](https://github.com/Dysprohol/DLSatchel/issues).

Click **Copy Report** in the editor and paste it into your post: it lists the versions and your item
lists (nothing personal). Then add what you did, what you expected and what happened instead. A
screenshot helps too.

## Support

Did it save you some grinding?

<a href="https://ko-fi.com/Dysprohol"><img alt="Support me on Ko-fi" src="https://ko-fi.com/img/githubbutton_sm.svg"></a>

## License

This project is licensed under the [MIT License](LICENSE).

<details>
<summary>For developers</summary>

.NET 10 WPF. `src/DLSatchel` is the app, `tests/DLSatchel.Tests` the tests.

```bash
dotnet build DLSatchel.sln
dotnet test tests/DLSatchel.Tests
