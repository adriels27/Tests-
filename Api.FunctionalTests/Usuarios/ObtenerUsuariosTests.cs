using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.ObtenerUsuarios;
using Api.Application.Usuarios.RegistrarUsuarios;

namespace Api.FunctionalTests.Usuarios;

public class ObtenerUsuariosTests : TestBase
{
    [Test]
    public async Task ShouldGetPaginatedUsersThroughMediator()
    {
        await Testing.SendAsync(new RegistrarUsuariosCommand("Juan", "Perez", "juan@example.com"));
        await Testing.SendAsync(new RegistrarUsuariosCommand("Maria", "Gomez", "maria@example.com"));

        var query = new ObtenerUsuariosQuery(PageNumber: 1, PageSize: 1);
        var response = await Testing.SendAsync(query);

        Assert.Multiple(() =>
        {
            Assert.That(response.Items, Has.Count.EqualTo(1));
            Assert.That(response.PageNumber, Is.EqualTo(1));
            Assert.That(response.PageSize, Is.EqualTo(1));
            Assert.That(response.TotalCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task ShouldGetPaginatedUsersThroughMvcHttp()
    {
        await Testing.SendAsync(new RegistrarUsuariosCommand("Juan", "Perez", "juan@example.com"));
        await Testing.SendAsync(new RegistrarUsuariosCommand("Maria", "Gomez", "maria@example.com"));

        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=1&PageSize=2");

        Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var response = await httpResponse.Content.ReadFromJsonAsync<ObtenerUsuariosResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(response, Is.Not.Null);
            Assert.That(response!.Items, Has.Count.EqualTo(2));
            Assert.That(response.PageNumber, Is.EqualTo(1));
            Assert.That(response.PageSize, Is.EqualTo(2));
            Assert.That(response.TotalCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task ShouldFailValidationWhenPageParametersAreInvalid()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=0&PageSize=0");

        Assert.That(httpResponse.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
