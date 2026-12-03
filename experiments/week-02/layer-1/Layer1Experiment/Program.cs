using CodeSimilarity.Core.Similarity;
using Layer1Experiment;

var detector = new WinnowingDetector();
switch (args)
{
    case ["--check"]:
        Checks.Run(detector);
        return 0;
    case ["--run", var datasetDirectory, var outputDirectory]:
        Experiment.Run(detector, datasetDirectory, outputDirectory);
        return 0;
    default:
        Console.Error.WriteLine("Usage: --check | --run <datasets directory> <output directory>");
        return 2;
}
