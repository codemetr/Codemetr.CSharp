namespace Codemetr.CSharp.Tool;

internal static class SolidRequestAnalysis
{
    internal static SolidMeasurement Measure(string root, CodemetrRequest request, CodemetrConfig config,
        FileSelection selection, CancellationToken token)
    {
        var dispatchOnly = request.DispatchContexts.Count > 0;
        var captures = dispatchOnly ? request.DispatchContexts : request.ProjectContexts;
        var fullScope = request.Type is null &&
            selection.Paths.Any(path => Path.GetRelativePath(root, Path.GetFullPath(path, root)) == ".");
        var result = SolidAnalysis.AnalyzeDetailed(selection.Documents, SourceCollector.CollectContext(root, config.Context),
            request.Type, config, request.Solid, new SolidContextOptions(CompilerContext.ReadInputs(root, captures, token), dispatchOnly, fullScope), token);
        if (request.Type is not null && selection.Documents.Count > 0 && result.Metrics.ParseErrors.Count == 0 &&
            result.Coverage?.Values.Any(scope => scope.CoveredTypes > 0) != true &&
            (result.Metrics.Types.Count == 0 || request.ProjectContexts.Count > 0))
            throw new InvalidDataException($"No analysed type matches '{request.Type}'");
        return result;
    }
}
