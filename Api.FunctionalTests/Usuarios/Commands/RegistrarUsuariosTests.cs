using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.RegistrarUsuarios;
using Api.FunctionalTests.Factories;
using Microsoft.EntityFrameworkCore;

namespace Api.FunctionalTests.Usuarios.Commands;

public class RegistrarUsuariosTests : TestBase
{
    [Test]
    public async Task ShouldRegisterUserThroughMediator()
    {
        var command = UsuarioTestDataFactory.CreateRegistrarCommand();

        var response = await Testing.SendAsync(command);

        response.Id.ShouldNotBe(Guid.Empty);
        response.Nombre.ShouldBe(command.Nombre);
        response.Apellido.ShouldBe(command.Apellido);
        response.Email.ShouldBe(command.Email);
    }

    [Test]
    public async Task ShouldRegisterUserThroughMvcHttp()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand();

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await httpResponse.Content.ReadFromJsonAsync<RegistrarUsuariosResponse>();
        response.ShouldNotBeNull();
        response.Id.ShouldNotBe(Guid.Empty);
        response.Nombre.ShouldBe(command.Nombre);
        response.Apellido.ShouldBe(command.Apellido);
        response.Email.ShouldBe(command.Email);
    }

    [Test]
    public async Task ShouldFailValidationWhenEmailIsInvalid()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommandWithInvalidEmail();

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenNombreIsEmpty()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand(nombre: "");

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenApellidoIsEmpty()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand(apellido: "");

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenNombreExceedsMaxLength()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand(nombre: new string('a', 101));

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenApellidoExceedsMaxLength()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand(apellido: new string('a', 101));

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldThrowDbUpdateExceptionWhenEmailIsDuplicateInMediator()
    {
        var command1 = UsuarioTestDataFactory.CreateRegistrarCommand(
            email: "duplicate@example.com"
        );
        var command2 = UsuarioTestDataFactory.CreateRegistrarCommand(
            email: "duplicate@example.com"
        );

        await Testing.SendAsync(command1);

        await Should.ThrowAsync<DbUpdateException>(async () =>
        {
            await Testing.SendAsync(command2);
        });
    }

    [Test]
    public async Task ShouldReturnInternalServerErrorWhenEmailIsDuplicateInHttp()
    {
        var client = Testing.CreateHttpClient();
        var command1 = UsuarioTestDataFactory.CreateRegistrarCommand(
            email: "duplicate@example.com"
        );
        var command2 = UsuarioTestDataFactory.CreateRegistrarCommand(
            email: "duplicate@example.com"
        );

        await client.PostAsJsonAsync("/api/usuarios", command1);

        var httpResponse2 = await client.PostAsJsonAsync("/api/usuarios", command2);

        httpResponse2.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }
}
