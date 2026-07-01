using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.EliminarUsuario;

[ApiController]
[Route("api/usuarios")]
public class EliminarUsuarioController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<EliminarUsuarioCommand> _validator;

    public EliminarUsuarioController(
        IMediator mediator,
        IValidator<EliminarUsuarioCommand> validator
    )
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> EliminarUsuario(
        [FromRoute] Guid id,
        CancellationToken cancellationToken
    )
    {
        var command = new EliminarUsuarioCommand(id);
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(command, cancellationToken);
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}

public record EliminarUsuarioCommand(Guid Id) : IRequest<bool>;

public class EliminarUsuarioCommandHandler : IRequestHandler<EliminarUsuarioCommand, bool>
{
    private readonly AppDbContext _context;

    public EliminarUsuarioCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(
        EliminarUsuarioCommand request,
        CancellationToken cancellationToken
    )
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(
            u => u.Id == request.Id,
            cancellationToken
        );

        if (usuario == null)
        {
            return false;
        }

        usuario.Delete();

        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public class EliminarUsuarioValidator : AbstractValidator<EliminarUsuarioCommand>
{
    public EliminarUsuarioValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El identificador de usuario es requerido.");
    }
}
