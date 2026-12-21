# Trophy Run Party

A pirate board game for s&box. Race around Corsair Cove, collect Kraken Cups, use items against nearby rivals, and compete in minigames. Play solo for practice or host a lobby for up to four players.

<img src="Art/TrophyRunParty.jpg" width="360" alt="The crew racing for the Kraken Cup">

## Run locally

1. Open `pummel.sbproj` in the s&box editor.
2. Open `Assets/scenes/harbor.scene` and press Play.
3. Choose **Play board game** to set up a solo or friends match, or **Minigames** for practice.

Press M for the in-game menu, Space to roll, hold H for the space guide, and use Tab to switch camera modes. Use WASD to pan in free camera mode.

## Project files

- `Code/` contains the game rules, minigames, board view, and HUD.
- `Assets/` contains the scene, models, audio, and UI assets.
- `Art/` contains Blender sources, generation scripts, and previews.
- `ProjectSettings/` contains the engine settings.

## Audio sources

The board, kart and combat effects use edited CC0 recordings. See [board and kart credits](Art/BoardAudio-Credits.txt) and [combat credits](Art/StrikeAudio-Credits.txt). Rendered audio lives in `Assets/sounds/cove/`.

## Update the existing Steam Workshop release

The project uses s&box package `ja7eras.trophy_rush_party` and [Steam Workshop item 3859261657](https://steamcommunity.com/sharedfiles/filedetails/?id=3859261657).

1. Save your changes and test the game. Stop Play mode.
2. Click **Trophy Run Party** in the editor title bar and select **Publish**.
3. Verify the organization is `ja7eras`, the identifier is `trophy_rush_party`, and the selected Workshop item is **Trophy Run Party** with ID `3859261657`. Keep **Friends Only** unless deliberately changing visibility.
4. Review the asset list. Include `models/arsenal/*.vmdl` in the release resource rules for the dynamically loaded weapons. Check that sounds, crew portraits, inventory icons, and board sprites are included.
5. Enter a change title and release notes. Upload and wait for the success page.
6. Check the existing Workshop link for the new revision. The first gallery image is the wide backdrop. Update it separately from the square cover when branding changes.

Keep the saved `WorkshopId` in `pummel.sbproj`. Selecting **New Item** creates a separate listing. Pushing to GitHub only updates the source repository.
