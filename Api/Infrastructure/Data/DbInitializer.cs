using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Bogus;
using Microsoft.EntityFrameworkCore;

namespace Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        // Asegurar que la base de datos esté creada y tenga las últimas migraciones
        await context.Database.MigrateAsync();

        // Si ya hay datos en la tabla, no hacer nada
        if (await context.Usuarios.AnyAsync())
        {
            return;
        }

        // Configurar Bogus en español para generar semillas de Usuario
        var userFaker = new Faker<Usuario>("es")
            .CustomInstantiator(f =>
            {
                var nombre = f.Name.FirstName();
                var apellido = f.Name.LastName();
                var emailVal = f.Internet.Email(nombre, apellido);
                
                Email email;
                try
                {
                    email = Email.From(emailVal);
                }
                catch
                {
                    // Fallback en caso de que Bogus genere un email que no pase la validación interna
                    email = Email.From($"{nombre.ToLower()}.{apellido.ToLower()}@example.com");
                }

                return new Usuario(nombre, apellido, email);
            });

        // Generar 15 usuarios ficticios
        var seededUsers = userFaker.Generate(15);

        await context.Usuarios.AddRangeAsync(seededUsers);
        await context.SaveChangesAsync();
    }
}
