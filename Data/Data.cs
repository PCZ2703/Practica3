using ClaseEF.Models;
using Microsoft.AspNetCore.Identity;

namespace ClaseEF.Data;

// Se ejecuta una sola vez al arrancar la app (ver Program.cs).
// Crea los roles Administrador/Cliente si no existen, y siembra
// una cuenta de Administrador fija para poder entrar la primera vez.
public static class SeedData
{
    public const string RolAdministrador = "Administrador";
    public const string RolCliente = "Cliente";

    // Pablo: cambia esta clave por la que quieras antes de correr la app.
    private const string AdminEmail = "admin@clinica.com";
    private const string AdminPassword = "Admin123!";

    public static async Task InicializarAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var rol in new[] { RolAdministrador, RolCliente })
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                NombreCompleto = "Administrador del sistema",
                EmailConfirmed = true
            };

            var resultado = await userManager.CreateAsync(admin, AdminPassword);
            if (resultado.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, RolAdministrador);
            }
        }
        else if (!await userManager.IsInRoleAsync(admin, RolAdministrador))
        {
            await userManager.AddToRoleAsync(admin, RolAdministrador);
        }
    }
}