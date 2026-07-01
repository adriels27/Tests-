using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ObtenerUsuarioPorId;

[ApiController]
[Route("api/usuarios")]
public class ObtenerUsuarioPorIdController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ObtenerUsuarioPorIdQuery> _validator;

    public ObtenerUsuarioPorIdController(
        IMediator mediator,
        IValidator<ObtenerUsuarioPorIdQuery> validator
    )
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ObtenerUsuarioPorIdResponse>> ObtenerUsuarioPorId(
        [FromRoute] Guid id,
        CancellationToken cancellationToken
    )
    {
        var query = new ObtenerUsuarioPorIdQuery(id);
        var validationResult = await _validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(query, cancellationToken);
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}

public record ObtenerUsuarioPorIdQuery(Guid Id) : IRequest<ObtenerUsuarioPorIdResponse?>;

public class ObtenerUsuarioPorIdQueryHandler
    : IRequestHandler<ObtenerUsuarioPorIdQuery, ObtenerUsuarioPorIdResponse?>
{
    private readonly AppDbContext _context;

    public ObtenerUsuarioPorIdQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ObtenerUsuarioPorIdResponse?> Handle(
        ObtenerUsuarioPorIdQuery request,
        CancellationToken cancellationToken
    )
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(
            u => u.Id == request.Id,
            cancellationToken
        );

        if (usuario == null)
        {
            return null;
        }

        return new ObtenerUsuarioPorIdResponse(
            usuario.Id,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Email.Value,
            usuario.CreatedAt
        );
    }
}

public record ObtenerUsuarioPorIdResponse(
    Guid Id,
    string Nombre,
    string Apellido,
    string Email,
    DateTime CreatedAt
);

public class ObtenerUsuarioPorIdValidator : AbstractValidator<ObtenerUsuarioPorIdQuery>
{
    public ObtenerUsuarioPorIdValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El identificador de usuario es requerido.");
    }
}
