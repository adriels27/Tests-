using System.Net;
using Api.FunctionalTests.Factories;

namespace Api.FunctionalTests.Usuarios.Commands;

public class EliminarUsuarioTests : TestBase
{
    [Test]
    public async Task ShouldSoftDeleteUserThroughMediator()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var deleteCommand = UsuarioTestDataFactory.CreateEliminarCommand(registerResponse.Id);
        var result = await Testing.SendAsync(deleteCommand);

        result.ShouldBeTrue();

        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(registerResponse.Id);
        var deletedUser = await Testing.SendAsync(query);
        deletedUser.ShouldBeNull();
    }

    [Test]
    public async Task ShouldSoftDeleteUserThroughMvcHttp()
    {
        var registerCommand = UsuarioTestDataFactory.CreateRegistrarCommand();
        var registerResponse = await Testing.SendAsync(registerCommand);

        var client = Testing.CreateHttpClient();
        var httpResponse = await client.DeleteAsync($"/api/usuarios/{registerResponse.Id}");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var query = UsuarioTestDataFactory.CreateObtenerPorIdQuery(registerResponse.Id);
        var deletedUser = await Testing.SendAsync(query);
        deletedUser.ShouldBeNull();
    }

    [Test]
    public async Task ShouldReturnFalseThroughMediatorWhenUserDoesNotExist()
    {
        var deleteCommand = UsuarioTestDataFactory.CreateEliminarCommand(Guid.NewGuid());
        var result = await Testing.SendAsync(deleteCommand);

        result.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldReturnNotFoundThroughMvcHttpWhenUserDoesNotExist()
    {
        var client = Testing.CreateHttpClient();
        var httpResponse = await client.DeleteAsync($"/api/usuarios/{Guid.NewGuid()}");

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ShouldExcludeDeletedUsersFromListQuery()
    {
        var user1 = UsuarioTestDataFactory.CreateRegistrarCommand();
        var user2 = UsuarioTestDataFactory.CreateRegistrarCommand();

        var reg1 = await Testing.SendAsync(user1);
        var reg2 = await Testing.SendAsync(user2);

        var deleteCommand = UsuarioTestDataFactory.CreateEliminarCommand(reg1.Id);
        await Testing.SendAsync(deleteCommand);

        var listQuery = UsuarioTestDataFactory.CreateObtenerQuery(pageNumber: 1, pageSize: 10);
        var listResponse = await Testing.SendAsync(listQuery);

        listResponse.Items.Count.ShouldBe(1);
        listResponse.Items[0].Id.ShouldBe(reg2.Id);
        listResponse.TotalCount.ShouldBe(1);
    }
}
