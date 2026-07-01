using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.ActualizarUsuario;
using Api.FunctionalTests.Factories;

namespace Api.FunctionalTests.Usuarios.Commands;

public class ActualizarUsuarioTests : TestBase
{
    [Test]
    public async Task ShouldUpdateUserThroughMediator()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommand(
            registerResponse.Id,
            "Carlos",
            "Silva"
        );
        var result = await Testing.SendAsync(updateCommand);

        result.ShouldBeTrue();

        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(registerResponse.Id);
        var updatedUser = await Testing.SendAsync(query);
        updatedUser.ShouldNotBeNull();
        updatedUser.Nombre.ShouldBe("Carlos");
        updatedUser.Apellido.ShouldBe("Silva");
    }

    [Test]
    public async Task ShouldUpdateUserThroughMvcHttp()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var client = Testing.CreateHttpClient();
        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommand(
            registerResponse.Id,
            "Carlos",
            "Silva"
        );

        var httpResponse = await client.PutAsJsonAsync(
            $"/api/usuarios/{registerResponse.Id}",
            updateCommand
        );

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(registerResponse.Id);
        var updatedUser = await Testing.SendAsync(query);
        updatedUser.ShouldNotBeNull();
        updatedUser.Nombre.ShouldBe("Carlos");
        updatedUser.Apellido.ShouldBe("Silva");
    }

    [Test]
    public async Task ShouldReturnFalseThroughMediatorWhenUserDoesNotExist()
    {
        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommand(Guid.NewGuid());
        var result = await Testing.SendAsync(updateCommand);

        result.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldReturnNotFoundThroughMvcHttpWhenUserDoesNotExist()
    {
        var client = Testing.CreateHttpClient();
        var id = Guid.NewGuid();
        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommand(id);

        var httpResponse = await client.PutAsJsonAsync($"/api/usuarios/{id}", updateCommand);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldReturnBadRequestWhenIdInUrlDoesNotMatchBody()
    {
        var client = Testing.CreateHttpClient();
        var urlId = Guid.NewGuid();
        var bodyId = Guid.NewGuid();
        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommand(bodyId);

        var httpResponse = await client.PutAsJsonAsync($"/api/usuarios/{urlId}", updateCommand);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenEmailIsInvalid()
    {
        var client = Testing.CreateHttpClient();
        var id = Guid.NewGuid();
        var updateCommand = UsuarioTestDataFactory.CreateActualizarCommandWithInvalidEmail(id);

        var httpResponse = await client.PutAsJsonAsync($"/api/usuarios/{id}", updateCommand);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
