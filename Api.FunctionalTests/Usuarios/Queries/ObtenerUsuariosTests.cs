using System.Net;
using System.Net.Http.Json;
using Api.Application.Usuarios.ObtenerUsuarios;
using Api.FunctionalTests.Factories;

namespace Api.FunctionalTests.Usuarios.Queries;

public class ObtenerUsuariosTests : TestBase
{
    [Test]
    public async Task ShouldGetPaginatedUsersThroughMediator()
    {
        var user1 = UsuarioTestDataFactory.CreateRegistrarCommand();
        var user2 = UsuarioTestDataFactory.CreateRegistrarCommand();

        await Testing.SendAsync(user1);
        await Testing.SendAsync(user2);

        var query = UsuarioTestDataFactory.CreateObtenerQuery(pageNumber: 1, pageSize: 1);
        var response = await Testing.SendAsync(query);

        response.Items.Count.ShouldBe(1);
        response.PageNumber.ShouldBe(1);
        response.PageSize.ShouldBe(1);
        response.TotalCount.ShouldBe(2);
    }

    [Test]
    public async Task ShouldGetPaginatedUsersThroughMvcHttp()
    {
        var user1 = UsuarioTestDataFactory.CreateRegistrarCommand();
        var user2 = UsuarioTestDataFactory.CreateRegistrarCommand();

        await Testing.SendAsync(user1);
        await Testing.SendAsync(user2);

        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=1&PageSize=2");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var response = await httpResponse.Content.ReadFromJsonAsync<ObtenerUsuariosResponse>();
        response.ShouldNotBeNull();
        response.Items.Count.ShouldBe(2);
        response.PageNumber.ShouldBe(1);
        response.PageSize.ShouldBe(2);
        response.TotalCount.ShouldBe(2);
    }

    [Test]
    public async Task ShouldReturnEmptyListWhenDatabaseIsEmpty()
    {
        var query = UsuarioTestDataFactory.CreateObtenerQuery(pageNumber: 1, pageSize: 10);
        var response = await Testing.SendAsync(query);

        response.Items.ShouldBeEmpty();
        response.PageNumber.ShouldBe(1);
        response.PageSize.ShouldBe(10);
        response.TotalCount.ShouldBe(0);
    }

    [Test]
    public async Task ShouldReturnEmptyListWhenPageIsOutOfRange()
    {
        var user1 = UsuarioTestDataFactory.CreateRegistrarCommand();
        await Testing.SendAsync(user1);

        var query = UsuarioTestDataFactory.CreateObtenerQuery(pageNumber: 5, pageSize: 10);
        var response = await Testing.SendAsync(query);

        response.Items.ShouldBeEmpty();
        response.PageNumber.ShouldBe(5);
        response.PageSize.ShouldBe(10);
        response.TotalCount.ShouldBe(1);
    }

    [Test]
    public async Task ShouldFailValidationWhenPageNumberIsLessThanOne()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=0&PageSize=10");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenPageSizeIsLessThanOne()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=1&PageSize=0");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldFailValidationWhenPageSizeExceedsLimit()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.GetAsync("/api/usuarios?PageNumber=1&PageSize=101");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
