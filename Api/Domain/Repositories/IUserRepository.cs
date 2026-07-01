using Api.Domain.Entities;

namespace Api.Domain.Repositories;

public interface IUserRepository
{
    Task<Usuario?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Usuario>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Usuario usuario, CancellationToken cancellationToken = default);
}
