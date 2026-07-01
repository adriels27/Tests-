using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Infrastructure.Configuration;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Apellido)
            .IsRequired()
            .HasMaxLength(100);

        // Convertidor para mapear el Value Object Email (struct Vogen)
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.From(value)
            )
            .IsRequired()
            .HasMaxLength(255);

        // Índice único en la base de datos para el correo electrónico
        builder.HasIndex(u => u.Email)
            .IsUnique();
    }
}
