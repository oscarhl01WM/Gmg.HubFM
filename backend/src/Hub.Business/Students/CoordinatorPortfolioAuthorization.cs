namespace Hub.Business.Students;

/// <summary>Evalúa solo la concesión por cartera propia, no otros permisos.</summary>
public static class CoordinatorPortfolioAuthorization
{
    public static bool CanEdit(string? hubUsername, string? coordinatorEmail,
        bool? coordinatorActive, int matchingHubAccounts)
    {
        return coordinatorActive == true && matchingHubAccounts == 1 &&
            !string.IsNullOrWhiteSpace(hubUsername) && !string.IsNullOrWhiteSpace(coordinatorEmail) &&
            string.Equals(hubUsername, coordinatorEmail, StringComparison.OrdinalIgnoreCase);
    }
}
