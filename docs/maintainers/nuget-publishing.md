# GitHub Packages releases

Consumers reference only `Klaviyo.Maui` in a .NET MAUI 10 app. The facade has both mobile targets; each selects `Klaviyo.Maui.Core` and only its own `Klaviyo.Maui.Binding.iOS` or `Klaviyo.Maui.Binding.Android`, locked to the same exact version. The fifth package, `Klaviyo.Maui.NotificationService.iOS`, is released at that same version but is referenced only by the opt-in [C# notification service extension](../../samples/Klaviyo.Maui.Sample.NotificationService/README.md). Keep NuGet.org for MAUI and other third-party dependencies.

```shell
dotnet nuget add source https://nuget.pkg.github.com/bnotech/index.json --name klaviyo
```

For private packages, use a GitHub personal access token (classic) with `read:packages` and access to the package (including SSO authorization if required). Keep it out of source control; in CI, for example, set the secret environment variable `NuGetPackageSourceCredentials_klaviyo` to `Username=YOUR_LOGIN;Password=YOUR_TOKEN;ValidAuthenticationTypes=Basic`. A consuming GitHub Actions repository can use its own `GITHUB_TOKEN` with `packages: read` if granted package access. Once a preview is published, select it explicitly, for example `<PackageReference Include="Klaviyo.Maui" Version="[0.2.0-pre001]" />`.

The separate publish workflow runs only on tag pushes. Use canonical `vMAJOR.MINOR.PATCH-preNNN` for a preview (exactly three preview digits) or `vMAJOR.MINOR.PATCH` for a stable release. Do not zero-pad the major/minor/patch components. The workflow strips `v`, validates coverage, runs the test suites, then builds once on a macOS runner with both workloads. It checks all five `.nupkg` files and builds the default iOS, opt-in iOS, and Android Release consumers from the same staged SDK packages. Stable tags additionally require every row in the native API inventory to be verified; the current inventory does not pass that gate.

The publish job downloads the exact artifact produced by its staging job by ID. It sets `merge-multiple: true` so the `.nupkg` files land directly in `feed/`, not in an artifact-named subdirectory. It uses its own `packages: write` permission and `GITHUB_TOKEN` to push Core, both platform bindings and the optional extension package before the facade. Ensure package access permits writes from this repository.

If publishing partially succeeds, rerun **failed jobs** in the original run while its artifact is available. If a push fails, the job continues only if the existing registry archive can be downloaded and matches the staged bytes exactly. A rerun still uses the original tagged commit's workflow; it cannot pick up a workflow fix from `main`. Do not move a tag or reuse a version for different bits. If a workflow fix is required, the original artifact is gone, or any registry package differs, use a new version/tag rather than mixing artifacts.

To reproduce the preview locally without creating a tag or uploading anything, use macOS with the pinned SDK/workloads, matching Xcode, JDK 21, and Android SDK platform 36/build-tools 36:

```shell
dotnet workload install maui-ios maui-android
dotnet test tests/Klaviyo.Maui.Core.Tests -c Release
python3 -m unittest discover -s eng/tests
python3 eng/verify-coverage.py
bash eng/test-swift-payload.sh
feed="$(mktemp -d)/feed"
bash eng/pack-release.sh v0.2.0-pre001 "$feed"
bash eng/verify-package.sh ios "$feed" v0.2.0-pre001
KLAVIYO_IOS_RID=ios-arm64 bash eng/verify-package.sh ios-extension "$feed" v0.2.0-pre001
bash eng/verify-package.sh android "$feed" v0.2.0-pre001
```

For stable release readiness, run `python3 eng/verify-coverage.py --require-verified`. Compile and artifact checks are not device, queue, or delivery verification.
