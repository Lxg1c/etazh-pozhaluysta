# Unity desktop build and release checks

## Build from one source revision

Use the pinned Unity editor version from `ProjectSettings/ProjectVersion.txt`. If the live workspace is open in Unity, build from a separate snapshot of the intended Git commit. Select the same game scene and version for both platforms. For Etazh the entry scene is `Assets/_Project/Prototype/Scenes/ElevatorGame.unity`.

On Windows, add `Mac Build Support (Mono)` for that exact editor version. Use the Mono backend for the macOS cross-build. A Universal macOS build includes x86_64 and arm64. Consult the [Unity macOS guide](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/apple-mac/macos-delivery/macos-building) for requirements that vary by editor version.

## Package and check the player

- Windows ZIP contains the executable, its complete data folder, and the Unity/Mono runtime files. Launch the built player and take a route that demonstrates the start menu, input, a delivery, and a score change.
- macOS ZIP has the `.app` at its root. For a cross-build prepared on Windows, write Unix file metadata in the ZIP and retain execute permissions on `Contents/MacOS/<CFBundleExecutable>`. Read the executable name from `Info.plist`. For a Universal package, inspect the Mach-O header for both x86_64 and arm64, then read the execute bits back from the ZIP. Record runtime launch on a Mac separately from these archive checks.
- Keep build logs, local provenance, debug-only output, and Unity Pipeline editor-bridge assemblies outside the distribution archive. Compare the version and target with the build report before upload.

## Publish the verified archives

Use a GitHub release draft to upload both ZIPs before publishing. Match the tag to the built revision, check asset state, size, and SHA-256 against local files, then verify both download links as an unauthenticated viewer for a public release. Describe the tested platforms and macOS signing or runtime status in the release notes.

## WebGL and GitHub Pages

- Build WebGL from the release revision. On Pages, use Unity's Gzip compression with decompression fallback and relative asset URLs. Include `.nojekyll` at the site root. Publish the generated files to `gh-pages` and keep the source on `main`.
- Use a revision-based name for each generated loader, framework, data and WebAssembly file. Update the references in `index.html` and verify that the public page and its assets correspond to the same revision.
- Retain the previous revision's exact files on Pages through the cache lifetime of `index.html`. A cached page can still request its previous loader and data URLs. A missing data asset may appear as `Unknown data format` when Pages returns an HTML error page. Check that old asset URLs still respond and start a shift from a versioned play link such as `?v=0.1.3` to verify the new files.
- Check Cyrillic labels and arrows in the published build. Assign a bundled font with these glyphs to the HUD root and keep the pixel display font on the headings. Include the bundled font's license in the distribution.
- Exercise a real route in the browser. Confirm a pop-up or label via the rendered canvas, including the right floor panel when several people are waiting.
