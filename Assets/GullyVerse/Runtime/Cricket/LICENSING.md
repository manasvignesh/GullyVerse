# GullyVerse cricket asset provenance

| Asset | Origin and reuse |
| --- | --- |
| Gameplay bat, tennis ball, seam, ground shadow and bowling marker | Original procedural geometry and materials authored for GullyVerse in `CricketArt.cs`. |
| Impact, bounce and wicket sounds | Original synthesized PCM cues in `CricketArt.cs`. No recorded or downloaded sounds were used. |
| Brick wickets, chalk creases, benches, school wall and pitch markings | Original GullyVerse assets from the [Phase 1B manifest](../../Environment/Phase1B/LICENSING.md). |
| Aarav and rival roster | The existing Phase 1A.3 Humanoid model and skeleton, with original shirt texture variants for the rival and fielders. See the [Phase 1A character provenance](../../../../GullyVerse-Phase-1A.md). `Tools/Phase1C/author_team_textures.ps1` generates the variants from the Phase 1A.3 atlas. |
| Cricket stances, swing, bowling release and fielding reach | Original procedural Humanoid IK in `CricketAthlete.cs`, layered onto the existing licensed Phase 1A idle and locomotion controller. Actor mesh, bind pose, skin and skeleton are reused. |

Phase 1C adds no third-party art, animation or audio downloads. The project retains the existing character and animation notices.

## Phase 1D additions

- The designated Terrace house reuses original Gully House 1 geometry and shared materials from Neem Gali. Its placement, scale and placard are authored for this game mode.
- The blocking, drive and loft poses, bowling run-up coordination, fielding reaches and reactions extend the original procedural Humanoid IK and inherited movement. The existing Aarav asset notices apply to the underlying skeleton, mesh and locomotion.
- Wall, footstep and clap cues are synthesized in `CricketArt.cs`. Android haptics use system view feedback. No downloaded sounds, models or animation clips were added.
