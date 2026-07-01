using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ObtenerUsuarios;

[ApiController]
[Route("api/usuarios")]
public class ObtenerUsuariosController : ControllerBase
{
    private readonly IMediator _mediator;

    public ObtenerUsuariosController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<ObtenerUsuariosResponse>>> ObtenerUsuarios(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new ObtenerUsuariosQuery(), cancellationToken);
        return Ok(result);
    }
}

public record ObtenerUsuariosQuery : IRequest<List<ObtenerUsuariosResponse>>;

public class ObtenerUsuariosQueryHandler : IRequestHandler<ObtenerUsuariosQuery, List<ObtenerUsuariosResponse>>
{
    private readonly IApplicationDbContext _context;

    public ObtenerUsuariosQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ObtenerUsuariosResponse>> Handle(ObtenerUsuariosQuery request, CancellationToken cancellationToken)
    {
        var users = await _context.Usuarios.ToListAsync(cancellationToken);
        
        return users.Select(u => new ObtenerUsuariosResponse(
            u.Id,
            u.Nombre,
            u.Apellido,
            u.Email.Value,
            u.CreatedAt
        )).ToList();
    }
}

public record ObtenerUsuariosResponse(Guid Id, string Nombre, string Apellido, string Email, DateTime CreatedAt);
