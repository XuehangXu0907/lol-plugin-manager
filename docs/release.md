# Releasing

Nothing here is run as part of the build plan; it is the checklist for a real release.

1. Bump the version in **both** places, to the same value:
   - `AppInfo.Version` in `src/PluginManager/AppInfo.cs` (also keep `AppInfo.UserAgent`, `leagueforge/<version>`, in step)
   - `<Version>` in `src/PluginManager/PluginManager.csproj`
2. Update `catalog.json` if a plugin, its data files or the Pengu Loader version changed (the app reads it from the `main` branch).
3. Commit, then tag and push the tag:

   ```
   git tag vX.Y.Z
   git push origin main vX.Y.Z
   ```

4. GitHub Actions (`.github/workflows/build.yml`) runs the tests, builds `Leagueforge.exe` and attaches it to the GitHub release for the tag, together with a copy named `PluginManager.exe`: installs of 1.0.0 update themselves from an asset of that name. Keep attaching the copy as long as 1.0.0 installs may still be around.
5. Check the release page: `https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest/download/Leagueforge.exe` serves the new exe.
