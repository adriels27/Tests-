using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.ObtenerUsuarioPorId;
using Api.FunctionalTests.Factories;

namespace Api.FunctionalTests.Usuarios.Queries;

public class ObtenerUsuarioPorIdTests : TestBase
{
    [Test]
    public async Task ShouldGetUserByIdThroughMediator()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(registerResponse.Id);
        var response = await Testing.SendAsync(query);

        response.ShouldNotBeNull();
        response.Id.ShouldBe(registerResponse.Id);
        response.Nombre.ShouldBe(registerCommand.Nombre);
        response.Apellido.ShouldBe(registerCommand.Apellido);
        response.Email.ShouldBe(registerCommand.Email);
    }

    [Test]
    public async Task ShouldGetUserByIdThroughMvcHttp()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync($"/api/usuarios/{registerResponse.Id}");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var response = await httpResponse.Content.ReadFromJsonAsync<ObtenerUsuarioPorIdResponse>();
        response.ShouldNotBeNull();
        response.Id.ShouldBe(registerResponse.Id);
        response.Nombre.ShouldBe(registerCommand.Nombre);
        response.Apellido.ShouldBe(registerCommand.Apellido);
        response.Email.ShouldBe(registerCommand.Email);
    }

    [Test]
    public async Task ShouldReturnNullThroughMediatorWhenUserDoesNotExist()
    {
        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(Guid.NewGuid());
        var response = await Testing.SendAsync(query);

        response.ShouldBeNull();
    }

    [Test]
    public async Task ShouldReturnNotFoundThroughMvcHttpWhenUserDoesNotExist()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync($"/api/usuarios/{Guid.NewGuid()}");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldReturnBadRequestThroughMvcHttpWhenIdIsEmpty()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync($"/api/usuarios/{Guid.Empty}");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
