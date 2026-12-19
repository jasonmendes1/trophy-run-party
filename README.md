# Trophy Rush

A pirate board game for s&box. Race around Corsair Cove, collect Stars, use items against nearby rivals, and compete in minigames. Play solo for practice or host a lobby for up to eight players.

## Run locally

1. Open `pummel.sbproj` in the s&box editor.
2. Open `Assets/scenes/minimal.scene` and press Play.
3. Choose Solo practice or Host friends lobby.

Press Space to roll, hold H for the space guide, and use Tab to switch camera modes. Use WASD to pan in free camera mode.

## Project files

- `Code/` contains the game rules, minigames, board view, and HUD.
- `Assets/` contains the scene, models, audio, and UI assets.
- `Art/` contains Blender sources, generation scripts, and previews.
- `ProjectSettings/` contains the engine settings.

## Update the existing Steam Workshop release

The project uses s&box package `ja7eras.trophy_rush` and [Steam Workshop item 3859261657](https://steamcommunity.com/sharedfiles/filedetails/?id=3859261657).

1. Save your changes and test the game. Stop Play mode.
2. Click **Trophy Rush** in the editor title bar and select **Publish**.
3. Verify the organization is `ja7eras`, the identifier is `trophy_rush`, and the selected Workshop item is **Trophy Rush** with ID `3859261657`. Keep **Unlisted** unless deliberately changing visibility.
4. Review the asset list. Check that sounds, crew portraits, inventory icons, and board sprites are included.
5. Enter a change title and release notes. Upload and wait for the success page.
6. Check the existing Workshop link for the new revision.

Keep the saved `WorkshopId` in `pummel.sbproj`. Selecting **New Item** creates a separate listing. Pushing to GitHub only updates the source repository.
