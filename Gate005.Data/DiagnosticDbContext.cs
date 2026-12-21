using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Gate005.Data;

public sealed class DiagnosticDbContext(DbContextOptions<DiagnosticDbContext> options)
    : IdentityDbContext(options);
