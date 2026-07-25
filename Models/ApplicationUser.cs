using Microsoft.AspNetCore.Identity;

namespace ClaseEF.Models;

// Extiende el usuario base de Identity para agregarle el nombre completo.
// Todo lo demas (email, password hash, etc.) ya lo trae IdentityUser.
public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
}