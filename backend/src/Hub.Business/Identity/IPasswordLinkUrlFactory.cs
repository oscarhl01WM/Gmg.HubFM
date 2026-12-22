namespace Hub.Business.Identity;

public interface IPasswordLinkUrlFactory
{
    // El origen debe provenir de configuración confiable, no de la solicitud entrante.
    Uri Create(Guid accountId, string token);
}
