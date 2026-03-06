using AspNetCoreCrudDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreCrudDemo.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
            
        }
        // Agregamos el DbSet para la entidad Pedido
        public DbSet<Pedido> Pedidos { get; set; } = null!;
    }
}
