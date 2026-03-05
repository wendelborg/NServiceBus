var target        = Argument("target", "Default");
var configuration = Argument("configuration", "Release");
var artifactoryUrl    = Argument("artifactoryUrl", "");
var artifactoryApiKey = Argument("artifactoryApiKey", "");

var solution     = "./src/NServiceBus.slnx";
var artifactsDir = Directory("./artifacts");

// ─── Tasks ────────────────────────────────────────────────────────────────────

Task("Clean")
    .Does(() =>
    {
        CleanDirectory(artifactsDir);
        DotNetClean(solution, new DotNetCleanSettings
        {
            Configuration = configuration
        });
    });

Task("Restore")
    .IsDependentOn("Clean")
    .Does(() =>
    {
        DotNetRestore(solution);
    });

Task("Build")
    .IsDependentOn("Restore")
    .Does(() =>
    {
        DotNetBuild(solution, new DotNetBuildSettings
        {
            Configuration = configuration,
            NoRestore     = true
        });
    });

Task("Test")
    .IsDependentOn("Build")
    .Does(() =>
    {
        DotNetTest(solution, new DotNetTestSettings
        {
            Configuration    = configuration,
            NoRestore        = true,
            NoBuild          = true,
            ResultsDirectory = artifactsDir + Directory("test-results"),
            Loggers          = new[] { "trx" }
        });
    });

Task("Pack")
    .IsDependentOn("Build")
    .Does(() =>
    {
        DotNetPack(solution, new DotNetPackSettings
        {
            Configuration   = configuration,
            NoRestore       = true,
            NoBuild         = true,
            OutputDirectory = artifactsDir
        });
    });

Task("Publish")
    .IsDependentOn("Pack")
    .Does(() =>
    {
        // TODO: Replace ARTIFACTORY_NUGET_FEED_URL with your actual Artifactory NuGet feed URL.
        //       Pass --artifactoryUrl and --artifactoryApiKey when invoking this task, or
        //       set the ARTIFACTORY_URL / ARTIFACTORY_API_KEY environment variables via the
        //       GitLab CI variables UI.

        if (string.IsNullOrWhiteSpace(artifactoryUrl))
        {
            throw new CakeException("artifactoryUrl argument is required for the Publish task.");
        }

        var packages = GetFiles(artifactsDir + File("**/*.nupkg"));

        if (!packages.Any())
        {
            Warning("No .nupkg files found in artifacts directory – skipping publish.");
            return;
        }

        foreach (var package in packages)
        {
            Information($"Pushing {package.GetFilename()} to Artifactory...");
            DotNetNuGetPush(package, new DotNetNuGetPushSettings
            {
                Source = artifactoryUrl,
                ApiKey = artifactoryApiKey,
                SkipDuplicate = true
            });
        }
    });

// ─── Default ──────────────────────────────────────────────────────────────────

Task("Default")
    .IsDependentOn("Test");

RunTarget(target);
