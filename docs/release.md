# Releasing

Nothing here is run as part of the build plan; it is the checklist for a real release.

1. Bump the version in **both** places, to the same value:
   - `AppInfo.Version` in `src/PluginManager/AppInfo.cs` (also keep `AppInfo.UserAgent` in step)
   - `<Version>` in `src/PluginManager/PluginManager.csproj`
2. Update `catalog.json` if a plugin or the Pengu Loader version changed (the app reads it from the `main` branch).
3. Commit, then tag and push the tag:

   ```
   git tag vX.Y.Z
   git push origin main vX.Y.Z
   ```

4. GitHub Actions (`.github/workflows/build.yml`) runs the tests, builds `PluginManager.exe` and attaches it to the GitHub release for the tag.
5. Check the release page: `https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest` serves the new exe.
