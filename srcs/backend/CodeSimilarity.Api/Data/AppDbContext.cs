using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
