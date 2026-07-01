using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Application.Usuarios.RegistrarUsuarios;

[ApiController]
[Route("api/usuarios")]
public class RegistrarUsuariosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<RegistrarUsuariosCommand> _validator;

    public RegistrarUsuariosController(
        IMediator mediator,
        IValidator<RegistrarUsuariosCommand> validator
    )
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpPost]
    public async Task<ActionResult<RegistrarUsuariosResponse>> RegistrarUsuario(
        [FromBody] RegistrarUsuariosCommand command,
        CancellationToken cancellationToken
    )
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var response = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(RegistrarUsuario), new { id = response.Id }, response);
    }
}

public record RegistrarUsuariosCommand(string Nombre, string Apellido, string Email)
    : IRequest<RegistrarUsuariosResponse>;

public class RegistrarUsuariosCommandHandler
    : IRequestHandler<RegistrarUsuariosCommand, RegistrarUsuariosResponse>
{
    private readonly AppDbContext _context;

    public RegistrarUsuariosCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<RegistrarUsuariosResponse> Handle(
        RegistrarUsuariosCommand request,
        CancellationToken cancellationToken
    )
    {
        var email = Email.From(request.Email);
        var usuario = new Usuario(request.Nombre, request.Apellido, email);

        await _context.Usuarios.AddAsync(usuario, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RegistrarUsuariosResponse(
            usuario.Id,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Email.Value
        );
    }
}

public record RegistrarUsuariosResponse(Guid Id, string Nombre, string Apellido, string Email);

public class RegistrarUsuariosValidator : AbstractValidator<RegistrarUsuariosCommand>
{
    public RegistrarUsuariosValidator()
    {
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
