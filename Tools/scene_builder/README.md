# Scene builder

`ArtBuilder.cs` builds `Assets/Scenes/Game.unity` again from the art, the numbers and the sounds. It lies outside `Assets`, so no build contains it. Change this file, not the scene by hand: the next run would undo that.

With the project open in the Editor:

```powershell
unity command script run --file "Tools/scene_builder/ArtBuilder.cs" --entry ArtBuilder.Scene --project-path .
```

`ArtBuilder.Sounds` only writes `SoundSet.asset`.
