using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Bogus;
using Microsoft.EntityFrameworkCore;

namespace Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        var retries = 30;
        while (retries > 0)
        {
            try
            {
                await context.Database.MigrateAsync();
                break;
            }
            catch (Exception) when (retries > 1)
            {
                retries--;
                await Task.Delay(2000);
            }
        }

        if (await context.Usuarios.AnyAsync())
        {
            return;
        }

        var userFaker = new Faker<Usuario>("es").CustomInstantiator(f =>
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
                email = Email.From($"{nombre.ToLower()}.{apellido.ToLower()}@example.com");
            }

            return new Usuario(nombre, apellido, email);
        });

        var seededUsers = userFaker.Generate(15);

        await context.Usuarios.AddRangeAsync(seededUsers);
        await context.SaveChangesAsync();
    }
}
