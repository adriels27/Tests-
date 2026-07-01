using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ObtenerUsuarios;

[ApiController]
[Route("api/usuarios")]
public class ObtenerUsuariosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ObtenerUsuariosQuery> _validator;

    public ObtenerUsuariosController(
        IMediator mediator,
        IValidator<ObtenerUsuariosQuery> _validator
    )
    {
        _mediator = mediator;
        this._validator = _validator;
    }

    [HttpGet]
    public async Task<ActionResult<ObtenerUsuariosResponse>> ObtenerUsuarios(
        [FromQuery] ObtenerUsuariosQuery query,
        CancellationToken cancellationToken
    )
    {
        var queryToValidate = query ?? new ObtenerUsuariosQuery();

        var validationResult = await _validator.ValidateAsync(queryToValidate, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(queryToValidate, cancellationToken);
        return Ok(result);
    }
}

public record ObtenerUsuariosQuery(int PageNumber = 1, int PageSize = 10)
    : IRequest<ObtenerUsuariosResponse>;

public class ObtenerUsuariosQueryHandler
    : IRequestHandler<ObtenerUsuariosQuery, ObtenerUsuariosResponse>
{
    private readonly AppDbContext _context;

    public ObtenerUsuariosQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ObtenerUsuariosResponse> Handle(
        ObtenerUsuariosQuery request,
        CancellationToken cancellationToken
    )
    {
        var totalCount = await _context.Usuarios.CountAsync(cancellationToken);

        var items = await _context
            .Usuarios.OrderByDescending(u => u.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UsuarioDto(u.Id, u.Nombre, u.Apellido, u.Email.Value, u.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ObtenerUsuariosResponse(items, request.PageNumber, request.PageSize, totalCount);
    }
}

public record ObtenerUsuariosResponse(
    List<UsuarioDto> Items,
    int PageNumber,
    int PageSize,
    int TotalCount
);

public record UsuarioDto(Guid Id, string Nombre, string Apellido, string Email, DateTime CreatedAt);

public class ObtenerUsuariosValidator : AbstractValidator<ObtenerUsuariosQuery>
{
    public ObtenerUsuariosValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("El número de página debe ser mayor o igual a 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1)
            .WithMessage("El tamaño de página debe ser mayor o igual a 1.")
            .LessThanOrEqualTo(100)
            .WithMessage("El tamaño de página no puede exceder 100 registros.");
    }
}
