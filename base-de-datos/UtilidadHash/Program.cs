using Hub.Models.Enums;
using System.Text;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Repositories.Identity;
using Microsoft.AspNetCore.Identity;

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Ejecute la utilidad en una consola interactiva, sin redirigir la entrada ni la salida.");
    return 1;
}

Console.Error.WriteLine("El hash resultante es sensible. No capture ni comparta la consola, y no lo guarde en el repositorio.");
Console.Error.Write("Contraseña temporal: ");
var input = new StringBuilder();
while (true)
{
    var key = Console.ReadKey(intercept: true);
    if (key.Key == ConsoleKey.Enter) break;
    if (key.Key == ConsoleKey.Escape) return 1;
    if (key.Key == ConsoleKey.Backspace) { if (input.Length > 0) input.Length--; continue; }
    if (!char.IsControl(key.KeyChar)) input.Append(key.KeyChar);
}
Console.Error.WriteLine();
var password = input.ToString();
input.Clear();
if (PasswordPolicy.Validate(password).Count != 0)
{
    Console.Error.WriteLine("Contraseña inválida: requiere 15 a 128 caracteres, mayúscula, minúscula y número.");
    return 1;
}
var account = new UserAccount { Id = Guid.NewGuid(), Email = "bootstrap@example.test", Role = UserRole.SuperAdmin, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow };
var service = new PasswordCredentialService(new PasswordHasher<UserAccount>());
Console.WriteLine(service.Hash(account, password));
return 0;
