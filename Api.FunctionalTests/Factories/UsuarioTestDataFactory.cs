using Api.Application.Usuarios.ActualizarUsuario;
using Api.Application.Usuarios.EliminarUsuario;
using Api.Application.Usuarios.ObtenerUsuarioPorId;
using Api.Application.Usuarios.ObtenerUsuarios;
using Api.Application.Usuarios.RegistrarUsuarios;
using Bogus;

namespace Api.FunctionalTests.Factories;

public static class UsuarioTestDataFactory
{
    public static RegistrarUsuariosCommand CreateRegistrarCommand(
        string? nombre = null,
        string? apellido = null,
        string? email = null
    )
    {
        var faker = new Faker("es");
        return new RegistrarUsuariosCommand(
            nombre ?? faker.Name.FirstName(),
            apellido ?? faker.Name.LastName(),
            email ?? faker.Internet.Email()
        );
    }

    public static RegistrarUsuariosCommand CreateRegistrarCommandWithInvalidEmail()
    {
        var faker = new Faker("es");
        return new RegistrarUsuariosCommand(
            faker.Name.FirstName(),
            faker.Name.LastName(),
            "email-invalido"
        );
    }

    public static ObtenerUsuariosQuery CreateObtenerQuery(int pageNumber = 1, int pageSize = 10)
    {
        return new ObtenerUsuariosQuery(pageNumber, pageSize);
    }

    public static ObtenerUsuarioPorIdQuery CreateObtenerPorIdQuery(Guid id)
    {
        return new ObtenerUsuarioPorIdQuery(id);
    }

    public static ActualizarUsuarioCommand CreateActualizarCommand(
        Guid id,
        string? nombre = null,
        string? apellido = null,
        string? email = null
    )
    {
        var faker = new Faker("es");
        return new ActualizarUsuarioCommand(
            id,
            nombre ?? faker.Name.FirstName(),
            apellido ?? faker.Name.LastName(),
            email ?? faker.Internet.Email()
        );
    }

    public static ActualizarUsuarioCommand CreateActualizarCommandWithInvalidEmail(Guid id)
    {
        var faker = new Faker("es");
        return new ActualizarUsuarioCommand(
            id,
            faker.Name.FirstName(),
            faker.Name.LastName(),
            "email-invalido"
        );
    }

    public static EliminarUsuarioCommand CreateEliminarCommand(Guid id)
    {
        return new EliminarUsuarioCommand(id);
    }
}
