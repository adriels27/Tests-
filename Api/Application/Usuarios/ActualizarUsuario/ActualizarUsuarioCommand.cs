using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ActualizarUsuario;

[ApiController]
[Route("api/usuarios")]
public class ActualizarUsuarioController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ActualizarUsuarioCommand> _validator;

    public ActualizarUsuarioController(
        IMediator mediator,
        IValidator<ActualizarUsuarioCommand> validator
    )
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> ActualizarUsuario(
        [FromRoute] Guid id,
        [FromBody] ActualizarUsuarioCommand command,
        CancellationToken cancellationToken
    )
    {
        if (id != command.Id)
        {
            return BadRequest(
                new { Error = "El identificador del cuerpo no coincide con el de la ruta." }
            );
        }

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

public record ActualizarUsuarioCommand(Guid Id, string Nombre, string Apellido, string Email)
    : IRequest<bool>;

public class ActualizarUsuarioCommandHandler : IRequestHandler<ActualizarUsuarioCommand, bool>
{
    private readonly AppDbContext _context;

    public ActualizarUsuarioCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(
        ActualizarUsuarioCommand request,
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

        var email = Email.From(request.Email);
        usuario.UpdateProfile(request.Nombre, request.Apellido, email);

        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public class ActualizarUsuarioValidator : AbstractValidator<ActualizarUsuarioCommand>
{
    public ActualizarUsuarioValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El identificador de usuario es requerido.");

        RuleFor(x => x.Nombre)
            .NotEmpty()
            .WithMessage("El nombre es requerido.")
            .MaximumLength(100)
            .WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(x => x.Apellido)
            .NotEmpty()
            .WithMessage("El apellido es requerido.")
            .MaximumLength(100)
            .WithMessage("El apellido no puede superar los 100 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El email es requerido.")
            .Must(email => email.Contains("@"))
            .WithMessage("El email no tiene un formato válido.");
    }
}
