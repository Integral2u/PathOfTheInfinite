using System.Text.Json;
using PathOfTheInfiniteSimulator;

SimulationOptions options;
try
{
    options = SimulationOptions.Parse(args);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine();
    Console.Error.WriteLine(SimulationOptions.Usage);
    return 2;
}

if (options.ShowHelp)
{
    Console.WriteLine(SimulationOptions.Usage);
    return 0;
}

if (!string.IsNullOrWhiteSpace(options.DumpPromptsPath))
    return PromptDumper.Run(options);

var report = await SimulationRunner.RunAsync(options);
SimulationRunner.PrintSummary(report);

if (!string.IsNullOrWhiteSpace(options.OutputPath))
{
    var path = Path.GetFullPath(options.OutputPath);
    var directory = Path.GetDirectoryName(path);
    if (!string.IsNullOrWhiteSpace(directory))
        Directory.CreateDirectory(directory);
    File.WriteAllText(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Report: {path}");
}

return report.Completed ? 0 : 1;
