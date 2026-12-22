namespace Hub.Api.Development;

public static class LocalPreviewEndpoint
{
    public static async Task<IResult> HandleAsync(LocalPreviewRunner runner, HttpContext context)
    {
        try
        {
            var result = await runner.TryRunAsync(context.RequestAborted);
            return result is null
                ? Results.Problem(statusCode: 409, title: "Ya hay una lectura en curso.")
                : Results.Ok(result);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception) { return Results.Problem(statusCode: 503, title: "La lectura local no está disponible."); }
    }
}
