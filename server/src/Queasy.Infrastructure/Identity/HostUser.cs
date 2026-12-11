using Microsoft.AspNetCore.Identity;

namespace Queasy.Infrastructure.Identity;

/// <summary>An account that owns quizzes and hosts games. Players never have accounts.</summary>
public sealed class HostUser : IdentityUser<Guid>;
