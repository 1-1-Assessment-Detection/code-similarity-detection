#if FULL_CLI
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CodeSimilarity.Api.Services;

static class BenchmarkCli
{
    static readonly JsonSerializerOptions JsonRead = new() { PropertyNameCaseInsensitive = true };

    public static async Task<int> RunAsync(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            PrintUsage();
            return 0;
        }

        try
        {
            var root = FindRepoRoot();
            return args[0] switch
            {
                "branches" => ListBranches(root),
                "pair" => await RunPairAsync(root, args[1..]),
                "dataset" => await RunDatasetAsync(root, args[1..]),
                "--check" => await RunSelfCheckAsync(root),
                _ => InvalidCommand(args[0])
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    static int InvalidCommand(string cmd)
    {
        Console.Error.WriteLine($"Unknown command: {cmd}");
        PrintUsage();
        return 1;
    }

    static void PrintUsage() => Console.WriteLine("""
        Layer1Benchmark - Pure C# (.NET 10) Layer 1 Benchmark & Multi-Branch Comparator

        Commands:
          branches
              List all Git branches with Layer 1 implementation (Pipeline net10 / Core net8) + worktree.

          pair --a <fileA> --b <fileB> [--template <tpl>] [--lang cpp|python]
               [--base <rev>] [--head worktree|<rev>] [--max-lines 40]
              Compare one submission pair + optional template with full matched regions and source lines.

          dataset [--root dataset] [--base <rev>] [--head worktree|<rev>]
                  [--runs 5] [--threshold 0.5] [--level <L3|medium|all>] [--out <dir>]
              Benchmark real on-disk dataset/ across revisions: timing, level accuracy, L3 span diff.

          --check
              Run self-checks on real dataset discovery, line-range mapping, and pair execution.
        """);

    static int ListBranches(string root)
    {
        var cache = new Dictionary<string, string?>();
        var raw = Git(root, "for-each-ref", "--format=%(refname:short)|%(objectname:short)", "refs/heads", "refs/remotes/origin");
        var rows = new List<(string Branch, string Commit, string Arch)>
        {
            ("worktree", "(working)", "Pipeline (net10.0, backend)")
        };

        foreach (var line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split('|');
            if (parts.Length < 2) continue;
            var name = parts[0];
            var sha = parts[1];
            if (name is "origin" or "origin/HEAD") continue;

            if (!cache.TryGetValue(sha, out var arch)) cache[sha] = arch = DetectArchitecture(root, sha);
            if (arch is null) continue;
            var label = arch == "pipeline"
                ? "Pipeline (net10.0, backend)"
                : "Core (net8.0, srcs/backend/CodeSimilarity.Core)";
            rows.Add((name, sha, label));
        }

        BenchmarkReporter.PrintBranches(rows);
        return 0;
    }

    static async Task<int> RunPairAsync(string root, string[] args)
    {
        var opts = ParseOptions(args, "--a", "--b", "--template", "--lang", "--max-lines");
        var pathA = ResolvePath(root, Require(opts, "--a"));
        var pathB = ResolvePath(root, Require(opts, "--b"));
        var pathTpl = opts.TryGetValue("--template", out var tplArg) && !string.IsNullOrWhiteSpace(tplArg)
            ? ResolvePath(root, tplArg) : null;

        if (!File.Exists(pathA)) throw new FileNotFoundException($"File A not found: {pathA}");
        if (!File.Exists(pathB)) throw new FileNotFoundException($"File B not found: {pathB}");
        if (pathTpl is not null && !File.Exists(pathTpl)) throw new FileNotFoundException($"Template not found: {pathTpl}");

        var lang = opts.TryGetValue("--lang", out var langArg)
            ? langArg.ToLowerInvariant()
            : Path.GetExtension(pathA).Equals(".py", StringComparison.OrdinalIgnoreCase) ? "python" : "cpp";
        var baseRev = opts.GetValueOrDefault("--base");
        var headRev = opts.GetValueOrDefault("--head", "worktree");
        if (lang is not ("cpp" or "python")) throw new ArgumentException("Expected --lang cpp|python");
        var maxLines = Positive(opts, "--max-lines", 40);

        var codeA = ReadUtf8(pathA);
        var codeB = ReadUtf8(pathB);
        var codeTpl = pathTpl is null ? null : ReadUtf8(pathTpl);
        var nameA = Path.GetFileName(pathA);
        var nameB = Path.GetFileName(pathB);
        if (string.Equals(nameA, nameB, StringComparison.OrdinalIgnoreCase))
        {
            nameA = "A_" + nameA;
            nameB = "B_" + nameB;
        }

        var batch = new Batch("pair", lang, codeTpl, [new InputFile(nameA, codeA), new InputFile(nameB, codeB)]);
        TargetRun? baseRun = string.IsNullOrWhiteSpace(baseRev)
            ? null
            : await ExecuteTargetAsync(root, baseRev, [batch], measuredRuns: 1);
        var headRun = await ExecuteTargetAsync(root, headRev, [batch], measuredRuns: 1);

        BenchmarkReporter.PrintPairReport(nameA, pathA, codeA, nameB, pathB, codeB, pathTpl, lang, baseRun, headRun, maxLines);
        return 0;
    }

    static async Task<int> RunDatasetAsync(string root, string[] args)
    {
        var opts = ParseOptions(args, "--root", "--threshold", "--level", "--runs", "--out");
        var datasetRoot = ResolvePath(root, opts.GetValueOrDefault("--root", "dataset"));
        var baseRev = opts.GetValueOrDefault("--base");
        var headRev = opts.GetValueOrDefault("--head", "worktree");
        var runs = Positive(opts, "--runs", 5);
        if (!double.TryParse(opts.GetValueOrDefault("--threshold", "0.5"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var threshold) || threshold is not (>= 0 and <= 1))
            throw new ArgumentException("Expected --threshold between 0 and 1");
        var focusLevel = opts.GetValueOrDefault("--level");
        if (focusLevel is not (null or "all" or "unlabelled" or "medium" or "noCopied" or "L0" or "L1" or "L2" or "L3" or "L4"))
            throw new ArgumentException($"Invalid --level {focusLevel}");
        var outDir = opts.TryGetValue("--out", out var outArg) && !string.IsNullOrWhiteSpace(outArg)
            ? ResolvePath(root, outArg) : null;

        var loaded = LoadRealDataset(datasetRoot);
        TargetRun? baseRun = string.IsNullOrWhiteSpace(baseRev)
            ? null
            : await ExecuteTargetAsync(root, baseRev, loaded.Batches, runs);
        var headRun = await ExecuteTargetAsync(root, headRev, loaded.Batches, runs);

        BenchmarkReporter.PrintDatasetReport(loaded, baseRun, headRun, threshold, focusLevel ?? "L3", outDir);
        return 0;
    }

    static async Task<int> RunSelfCheckAsync(string root)
    {
        var datasetRoot = Path.Combine(root, "dataset");
        var loaded = LoadRealDataset(datasetRoot);

        int totalFiles = loaded.Batches.Sum(b => b.Files.Length);
        int totalPairs = loaded.Batches.Sum(b => b.Files.Length * (b.Files.Length - 1) / 2);
        int labeledCount = loaded.Labels.Count;
        int l3Count = loaded.Labels.Values.Count(l => l.Level == "L3");
        int noCopiedCount = loaded.Labels.Values.Count(l => l.Level == "noCopied");

        Assert(loaded.Batches.Length == 6, $"Expected 6 dataset groups, got {loaded.Batches.Length}");
        Assert(totalFiles == 65, $"Expected 65 files, got {totalFiles}");
        Assert(totalPairs == 724, $"Expected 724 pairs, got {totalPairs}");
        Assert(labeledCount == 33, $"Expected 33 labeled pairs, got {labeledCount}");
        Assert(l3Count == 5, $"Expected 5 L3 pairs, got {l3Count}");
        Assert(noCopiedCount == 2, $"Expected 2 noCopied pairs, got {noCopiedCount}");

        // Kiểm tra quy đổi exclusive-end khi EndColumn == 0
        var lines = BenchmarkReporter.Lines([new(10, 0, 15, 0), new(16, 2, 16, 5)]);
        Assert(lines.SequenceEqual([10, 11, 12, 13, 14, 16]), "Invalid exclusive end");

        // Kiểm tra chạy thật 1 cặp L3 + template trong worktree
        var fileA = Path.Combine(datasetRoot, "cplusplus", "problem_1", "submissions", "chatgpt_sub.cpp");
        var fileB = Path.Combine(datasetRoot, "cplusplus", "problem_1", "variants", "chatgpt_L3.cpp");
        var tpl = Path.Combine(datasetRoot, "cplusplus", "problem_1", "template.cpp");
        var codeA = ReadUtf8(fileA);
        var codeB = ReadUtf8(fileB);
        var batch = new Batch("check", "cpp", ReadUtf8(tpl), [
            new InputFile("chatgpt_sub.cpp", codeA),
            new InputFile("chatgpt_L3.cpp", codeB)
        ]);
        var run = await ExecuteTargetAsync(root, "worktree", [batch], measuredRuns: 1);
        Assert(run.Results.TryGetValue("check", out var groupOut), "Missing check group output");
        var lineCountA = codeA.Split('\n').Length;
        var lineCountB = codeB.Split('\n').Length;
        var match = groupOut!.Pairs.Single().Result;
        Assert(match.SpansA.Count > 0 && match.SpansB.Count > 0, "Missing matched spans");
        Assert(BenchmarkReporter.Lines(match.SpansA).All(n => n >= 1 && n <= lineCountA), "SpanA out of bounds");
        Assert(BenchmarkReporter.Lines(match.SpansB).All(n => n >= 1 && n <= lineCountB), "SpanB out of bounds");

        Console.WriteLine($"SELF-CHECK PASSED: {loaded.Batches.Length} groups, {totalFiles} files, {totalPairs} pairs, {labeledCount} labels (L3={l3Count}, noCopied={noCopiedCount}), L3 pair spans valid.");
        return 0;
    }

    public static LoadedDataset LoadRealDataset(string root)
    {
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Dataset directory not found: {root}");

        var rawLabels = ParseLabelsFile(Path.Combine(root, "expected_risk.json"));
        var batches = new List<Batch>();
        var labels = new Dictionary<PairKey, PairLabel>();
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = false };
        foreach (var dir in Directory.EnumerateDirectories(root, "*", options).Prepend(root).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(dir).ToLowerInvariant() is "submissions" or "variants") continue;
            var variants = Path.Combine(dir, "variants");
            var folders = new[] { dir, Path.Combine(dir, "submissions"), variants };
            var paths = folders.Where(Directory.Exists).SelectMany(ListCodeFiles).Order(StringComparer.OrdinalIgnoreCase).ToArray();
            if (paths.Length < 2) continue;
            var group = Path.GetRelativePath(root, dir).Replace('\\', '/');
            var ext = Path.GetExtension(paths[0]).ToLowerInvariant();
            if (paths.Any(p => !Path.GetExtension(p).Equals(ext, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Mixed languages in {group}");
            var files = paths.Select(p => new InputFile(Path.GetFileName(p), ReadUtf8(p))).ToArray();
            var names = files.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
            if (names.Count != files.Length) throw new InvalidDataException($"Duplicate file names in {group}");
            var template = Path.Combine(dir, "template" + ext);
            batches.Add(new(group, ext == ".py" ? "python" : "cpp", File.Exists(template) ? ReadUtf8(template) : null, files));

            foreach (var entry in rawLabels.Concat(ParseLabelsFile(Path.Combine(variants, "labels.json"))))
            {
                if (!names.Contains(entry.File) || !names.Contains(entry.CopiedFrom)) continue;
                var key = PairKey.Create(group, entry.File, entry.CopiedFrom);
                if (labels.TryGetValue(key, out var existing) && existing.Level != entry.Level)
                    throw new InvalidDataException($"Conflicting labels for ({group}, {entry.File}, {entry.CopiedFrom}): '{existing.Level}' vs '{entry.Level}'");
                labels[key] = new(entry.Level);
            }
        }
        if (batches.Count == 0) throw new InvalidDataException($"No submission pairs in {root}");
        return new LoadedDataset(root, batches.ToArray(), labels);
    }

    static List<string> ListCodeFiles(string dir) =>
        Directory.GetFiles(dir)
            .Where(p =>
            {
                var ext = Path.GetExtension(p).ToLowerInvariant();
                if (ext is not (".cpp" or ".py")) return false;
                var name = Path.GetFileName(p);
                return !name.Equals("template.cpp", StringComparison.OrdinalIgnoreCase) &&
                       !name.Equals("template.py", StringComparison.OrdinalIgnoreCase);
            })
            .ToList();

    static List<RawLabelEntry> ParseLabelsFile(string path)
    {
        if (!File.Exists(path)) return [];
        using var doc = JsonDocument.Parse(ReadUtf8(path));
        var labels = new List<RawLabelEntry>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var file = item.GetProperty("file").GetString();
            var from = item.GetProperty("copiedFrom").GetString();
            var level = item.GetProperty("level").ToString();
            if (level is "0" or "1" or "2" or "3" or "4") level = "L" + level;
            if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(from) || file == from ||
                level is not ("L0" or "L1" or "L2" or "L3" or "L4" or "medium" or "noCopied"))
                throw new InvalidDataException($"Invalid pair label in {path}");
            labels.Add(new(file, from, level));
        }
        return labels;
    }

    public static Task<TargetRun> ExecuteTargetAsync(string root, string rev, Batch[] batches, int measuredRuns)
    {
        string commitLabel, archLabel, metric, dllPath;
        if (rev.Equals("worktree", StringComparison.OrdinalIgnoreCase))
        {
            var hash = ComputeWorktreeHash(root);
            var cacheRoot = Path.Combine(Path.GetTempPath(), "Layer1BenchmarkCache", $"pipeline-worktree-{hash}");
            dllPath = EnsureWorktreeWorkerBuilt(root, cacheRoot);
            commitLabel = "worktree";
            archLabel = "Pipeline (net10.0, worktree)";
            metric = "Jaccard";
        }
        else
        {
            var sha = ResolveCommit(root, rev);
            var arch = DetectArchitecture(root, sha)
                ?? throw new InvalidOperationException($"Revision '{rev}' ({sha[..8]}) has no runnable Layer 1 implementation (Pipeline or Core WinnowingDetector).");

            var harnessHash = ComputeHarnessHash(root);
            var cacheRoot = Path.Combine(Path.GetTempPath(), "Layer1BenchmarkCache", $"{arch}-v3-{harnessHash}-{sha[..12]}");
            dllPath = arch == "pipeline"
                ? EnsurePipelineWorkerBuilt(root, sha, cacheRoot)
                : EnsureCoreWorkerBuilt(root, sha, cacheRoot);
            commitLabel = sha[..8];
            archLabel = arch == "pipeline" ? "Pipeline (net10.0)" : "Core (net8.0)";
            metric = arch == "pipeline" ? "Jaccard" : "TokenDice";
        }

        var tempWork = Directory.CreateTempSubdirectory("l1bench-");
        try
        {
            var inputPath = Path.Combine(tempWork.FullName, "input.json");
            var outputPath = Path.Combine(tempWork.FullName, "output.json");
            File.WriteAllBytes(inputPath, JsonSerializer.SerializeToUtf8Bytes(batches));
            RunProcess("dotnet", [dllPath, inputPath, outputPath, measuredRuns.ToString()], Path.GetDirectoryName(dllPath)!);
            var payload = JsonSerializer.Deserialize<WorkerPayload>(File.ReadAllBytes(outputPath), JsonRead)!;
            return Task.FromResult(new TargetRun(rev, commitLabel, archLabel, metric, payload.Runs, payload.Results));
        }
        finally
        {
            tempWork.Delete(recursive: true);
        }
    }

    static string ComputeWorktreeHash(string root)
    {
        using var sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var benchDir = Path.Combine(root, "experiments", "Layer1Benchmark");
        foreach (var file in new[] { Path.Combine(benchDir, "Layer1Benchmark.csproj"), Path.Combine(benchDir, "Program.cs") })
        {
            sha.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file).Replace('\\', '/')));
            sha.AppendData(File.ReadAllBytes(file));
        }
        var backendDir = Path.Combine(root, "backend");
        foreach (var file in EnumerateWorktreeFiles(backendDir).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            sha.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file).Replace('\\', '/')));
            sha.AppendData(File.ReadAllBytes(file));
        }
        return Convert.ToHexString(sha.GetHashAndReset())[..12].ToLowerInvariant();
    }

    static IEnumerable<string> EnumerateWorktreeFiles(string dir)
    {
        foreach (var file in Directory.EnumerateFiles(dir))
            yield return file;
        foreach (var sub in Directory.EnumerateDirectories(dir))
        {
            var name = Path.GetFileName(sub);
            if (name.Equals("bin", StringComparison.OrdinalIgnoreCase) || name.Equals("obj", StringComparison.OrdinalIgnoreCase))
                continue;
            foreach (var file in EnumerateWorktreeFiles(sub))
                yield return file;
        }
    }

    static string ComputeHarnessHash(string root)
    {
        using var sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var benchDir = Path.Combine(root, "experiments", "Layer1Benchmark");
        foreach (var file in new[] { Path.Combine(benchDir, "Layer1Benchmark.csproj"), Path.Combine(benchDir, "Program.cs") })
        {
            sha.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file).Replace('\\', '/')));
            sha.AppendData(File.ReadAllBytes(file));
        }
        return Convert.ToHexString(sha.GetHashAndReset())[..8].ToLowerInvariant();
    }

    static string EnsureWorktreeWorkerBuilt(string root, string cacheRoot)
    {
        var dll = Path.Combine(cacheRoot, "experiments", "Layer1Benchmark", "bin", "Release", "net10.0", "Layer1Benchmark.dll");
        if (File.Exists(dll)) return dll;

        Directory.CreateDirectory(cacheRoot);
        var srcBackend = Path.Combine(root, "backend");
        foreach (var file in EnumerateWorktreeFiles(srcBackend))
        {
            var rel = Path.GetRelativePath(root, file);
            var dest = Path.Combine(cacheRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
        }
        return BuildPipelineProject(root, cacheRoot, "worktree");
    }

    static string EnsurePipelineWorkerBuilt(string root, string sha, string cacheRoot)
    {
        var dll = Path.Combine(cacheRoot, "experiments", "Layer1Benchmark", "bin", "Release", "net10.0", "Layer1Benchmark.dll");
        if (File.Exists(dll)) return dll;

        Directory.CreateDirectory(cacheRoot);
        // Commit cũ để backend ở src/backend, còn csproj của bộ đo trỏ tới backend/
        var treePath = GitObjectExists(root, $"{sha}:backend") ? "backend" : "src/backend";
        ExtractGitArchive(root, sha, treePath, cacheRoot);
        if (treePath != "backend")
        {
            var dest = Path.Combine(cacheRoot, "backend");
            if (Directory.Exists(dest)) Directory.Delete(dest, recursive: true);
            Directory.Move(Path.Combine(cacheRoot, "src", "backend"), dest);
        }
        return BuildPipelineProject(root, cacheRoot, sha[..8]);
    }

    static string BuildPipelineProject(string root, string cacheRoot, string label)
    {
        var projDir = Path.Combine(cacheRoot, "experiments", "Layer1Benchmark");
        Directory.CreateDirectory(projDir);
        var benchDir = Path.Combine(root, "experiments", "Layer1Benchmark");
        // Chỉ copy .csproj và Program.cs để FULL_CLI tắt hoàn toàn trên snapshot lịch sử.
        File.Copy(Path.Combine(benchDir, "Layer1Benchmark.csproj"), Path.Combine(projDir, "Layer1Benchmark.csproj"), overwrite: true);
        File.Copy(Path.Combine(benchDir, "Program.cs"), Path.Combine(projDir, "Program.cs"), overwrite: true);

        var offline = Path.Combine(cacheRoot, "offline");
        Directory.CreateDirectory(offline);
        Console.Error.WriteLine($"[cache] Building Pipeline (Release) worker for {label}...");
        RunProcess("dotnet", ["build", "-c", "Release", "--source", offline, "-p:NuGetAudit=false", "-v:q"], projDir);
        return Path.Combine(projDir, "bin", "Release", "net10.0", "Layer1Benchmark.dll");
    }

    static string EnsureCoreWorkerBuilt(string root, string sha, string cacheRoot)
    {
        var projDir = Path.Combine(cacheRoot, "CoreWorker");
        var dll = Path.Combine(projDir, "bin", "Release", "net8.0", "CoreWorker.dll");
        if (File.Exists(dll)) return dll;

        Directory.CreateDirectory(cacheRoot);
        ExtractGitArchive(root, sha, "srcs/backend/CodeSimilarity.Core", cacheRoot);
        Directory.CreateDirectory(projDir);
        File.WriteAllText(Path.Combine(projDir, "CoreWorker.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net8.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <DefineConstants>$(DefineConstants);CORE_WORKER</DefineConstants>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj" />
              </ItemGroup>
            </Project>
            """);
        File.Copy(Path.Combine(root, "experiments", "Layer1Benchmark", "Program.cs"), Path.Combine(projDir, "Program.cs"), overwrite: true);

        var offline = Path.Combine(cacheRoot, "offline");
        Directory.CreateDirectory(offline);
        Console.Error.WriteLine($"[cache] Building Core (net8.0) worker for {sha[..8]}...");
        string[] args = ["build", "-c", "Release", "--source", offline, "-p:NuGetAudit=false", "-v:q"];
        try { RunProcess("dotnet", args, projDir); }
        catch (InvalidOperationException ex) when (ex.Message.Contains("NU1101") && ex.Message.Contains("Microsoft.NETCore.App.Ref"))
        {
            // SDK mới nhất có thể yêu cầu bản vá net8 chưa có trong cache offline.
            var sdkRoot = Path.GetFullPath("../../..", System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory());
            var packages = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ??
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
            var sdk = Directory.EnumerateDirectories(Path.Combine(sdkRoot, "sdk"), "10.*")
                .OrderDescending().FirstOrDefault(dir => HasCachedPack(dir, packages));
            if (sdk == null) throw;
            Console.Error.WriteLine($"[cache] Using offline targeting pack from SDK {Path.GetFileName(sdk)}");
            RunProcess("dotnet", args, projDir, Path.Combine(sdk, "Sdks"));
        }
        return dll;
    }

    static bool HasCachedPack(string dir, string packages)
    {
        var props = Path.Combine(dir, "Microsoft.NETCoreSdk.BundledVersions.props");
        if (!File.Exists(props)) return false;
        var version = System.Xml.Linq.XDocument.Load(props).Descendants("KnownFrameworkReference")
            .FirstOrDefault(x => (string?)x.Attribute("Include") == "Microsoft.NETCore.App" &&
                                 (string?)x.Attribute("TargetFramework") == "net8.0")?.Attribute("TargetingPackVersion")?.Value;
        return version != null && Directory.Exists(Path.Combine(packages, "microsoft.netcore.app.ref", version));
    }

    static void ExtractGitArchive(string root, string sha, string treePath, string destDir)
    {
        var zipBytes = RunProcessBytes("git", ["archive", "--format=zip", sha, treePath], root);
        using var ms = new MemoryStream(zipBytes);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        zip.ExtractToDirectory(destDir, overwriteFiles: true);
    }

    static string? DetectArchitecture(string root, string sha)
    {
        if (GitObjectExists(root, $"{sha}:backend/CodeSimilarity.Api/Services/AnalysisPipeline.cs") ||
            GitObjectExists(root, $"{sha}:src/backend/CodeSimilarity.Api/Services/AnalysisPipeline.cs"))
            return "pipeline";
        if (GitObjectExists(root, $"{sha}:srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj") &&
            GitObjectExists(root, $"{sha}:srcs/backend/CodeSimilarity.Core/Similarity/WinnowingDetector.cs"))
            return "core";
        return null;
    }

    static bool GitObjectExists(string root, string spec)
    {
        var psi = new ProcessStartInfo("git", ["cat-file", "-e", spec])
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var proc = Process.Start(psi)!;
        proc.WaitForExit();
        return proc.ExitCode == 0;
    }

    static string ResolveCommit(string root, string rev)
    {
        try
        {
            return Git(root, "rev-parse", "--verify", "--quiet", "--end-of-options", rev + "^{commit}").Trim();
        }
        catch
        {
            throw new ArgumentException($"Invalid Git revision: {rev}");
        }
    }

    static string Git(string root, params string[] args) =>
        Encoding.UTF8.GetString(RunProcessBytes("git", args, root));

    static void RunProcess(string file, string[] args, string workDir, string? sdk = null)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        if (sdk != null) psi.Environment["MSBuildSDKsPath"] = sdk;
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEndAsync();
        var stderr = proc.StandardError.ReadToEnd();
        var stdout = output.GetAwaiter().GetResult();
        proc.WaitForExit();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"{file} failed (exit {proc.ExitCode}): {stderr}\n{stdout}".Trim());
    }

    static byte[] RunProcessBytes(string file, string[] args, string workDir)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        using var ms = new MemoryStream();
        var errTask = proc.StandardError.ReadToEndAsync();
        proc.StandardOutput.BaseStream.CopyTo(ms);
        proc.WaitForExit();
        var err = errTask.GetAwaiter().GetResult();
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"{file} failed (exit {proc.ExitCode}): {err}".Trim());
        return ms.ToArray();
    }

    static Dictionary<string, string> ParseOptions(string[] args, params string[] allowed)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < args.Length; i++)
        {
            if (dict.ContainsKey(args[i]) || (args[i] is not ("--base" or "--head") && !allowed.Contains(args[i])))
                throw new ArgumentException($"Unexpected argument: {args[i]}");
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--"))
                throw new ArgumentException($"Missing value for option: {args[i]}");
            dict[args[i]] = args[++i];
        }
        return dict;
    }

    static int Positive(Dictionary<string, string> opts, string key, int fallback) =>
        !opts.TryGetValue(key, out var value) ? fallback : int.TryParse(value, out var n) && n > 0
            ? n : throw new ArgumentException($"Expected a positive integer for {key}");

    static string Require(Dictionary<string, string> opts, string key) =>
        opts.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val)
            ? val : throw new ArgumentException($"Missing required option: {key}");

    static string ResolvePath(string root, string p) =>
        Path.IsPathRooted(p) ? p : Path.GetFullPath(Path.Combine(root, p));

    static string ReadUtf8(string path) => File.ReadAllText(path, Encoding.UTF8);

    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            if (Path.Exists(Path.Combine(dir.FullName, ".git")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Cannot locate Git repository root from current directory.");
    }

    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException($"Self-check failed: {msg}");
    }
}

record RawLabelEntry(string File, string CopiedFrom, string Level);
record PairLabel(string Level);
record LoadedDataset(string Root, Batch[] Batches, Dictionary<PairKey, PairLabel> Labels);

readonly record struct PairKey(string Group, string A, string B)
{
    public static PairKey Create(string group, string a, string b) =>
        StringComparer.Ordinal.Compare(a, b) <= 0 ? new(group, a, b) : new(group, b, a);
}

record LineSpan(int From, int To);
record CandidateDto(string NameA, string NameB);
record GroupOutputDto(PairOutcome[] Pairs, SkippedFile[] Skipped, CandidateDto[] Candidates, string[] Warnings);
record RunStatDto(int Run, bool Warmup, double Ms, string Hash);
record WorkerPayload(List<RunStatDto> Runs, Dictionary<string, GroupOutputDto> Results);
record TargetRun(string Ref, string Commit, string Architecture, string MetricKind, List<RunStatDto> Runs, Dictionary<string, GroupOutputDto> Results);
#endif
