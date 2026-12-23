namespace Hub.Business.Authorization;

public sealed record BusinessBatchAuthorizationResult(Guid? BusinessId, AuthorizationDecision Decision);

public sealed class BusinessBatchAuthorizationService(BusinessAuthorizationService authorization)
{
    public async Task<IReadOnlyList<BusinessBatchAuthorizationResult>> AuthorizeAsync(
        IEnumerable<BusinessAuthorizationContext> contexts,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexts);
        var results = new List<BusinessBatchAuthorizationResult>();
        foreach (var context in contexts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var decision = await authorization.AuthorizeAsync(context, cancellationToken);
            results.Add(new BusinessBatchAuthorizationResult(context.BusinessId, decision));
        }
        return results;
    }
}
