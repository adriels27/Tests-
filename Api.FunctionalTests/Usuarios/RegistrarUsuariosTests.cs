using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.RegistrarUsuarios;

namespace Api.FunctionalTests.Usuarios;

public class RegistrarUsuariosTests : TestBase
{
    [Test]
    public async Task ShouldRegisterUserThroughMediator()
    {
        var command = new RegistrarUsuariosCommand("Juan", "Perez", "juan.perez@example.com");

        var response = await Testing.SendAsync(command);

        Assert.Multiple(() =>
        {
            Assert.That(response.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(response.Nombre, Is.EqualTo("Juan"));
            Assert.That(response.Apellido, Is.EqualTo("Perez"));
            Assert.That(response.Email, Is.EqualTo("juan.perez@example.com"));
        });
    }

    [Test]
    public async Task ShouldRegisterUserThroughMvcHttp()
    {
        var client = Testing.CreateHttpClient();
        var command = new RegistrarUsuariosCommand("Maria", "Gomez", "maria.gomez@example.com");

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var response = await httpResponse.Content.ReadFromJsonAsync<RegistrarUsuariosResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(response.Nombre, Is.EqualTo("Maria"));
            Assert.That(response.Apellido, Is.EqualTo("Gomez"));
            Assert.That(response.Email, Is.EqualTo("maria.gomez@example.com"));
        });
    }

    [Test]
    public async Task ShouldFailValidationWhenEmailIsInvalid()
    {
        var client = Testing.CreateHttpClient();
        var command = new RegistrarUsuariosCommand("Maria", "Gomez", "correo-invalido");

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
