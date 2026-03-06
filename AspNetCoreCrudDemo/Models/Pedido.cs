using System.ComponentModel.DataAnnotations;

namespace AspNetCoreCrudDemo.Models
{
    public class Pedido
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Pedido No.")]
        public string? PedidoNo { get; set; }

        public string? Dia { get; set; }
        public string? Hora { get; set; }
        public string? Turno { get; set; } // AM/PM

        // Para guardar múltiples opciones (ej. "Bouquet, Caja") usaremos strings
        [Display(Name = "Tipo de Arreglo")]
        public string? TipoArreglo { get; set; }

        public string? Envoltura { get; set; } // papel, malla, etc.
        public string? ColorArreglo { get; set; }

        // Flores y Cantidades (Guardaremos un resumen o texto simple para este ejemplo)
        public string? ResumenFlores { get; set; }
        public string? ColorFlor { get; set; }

        [Display(Name = "Especificación / Mensaje")]
        public string? Especificacion { get; set; }

        public string? TipoEntrega { get; set; }
        public string? Direccion { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        public string? Nombre { get; set; }

        public string? Telefono { get; set; }

        // Totales
        public decimal CostoEnvio { get; set; }
        public decimal Total { get; set; }
        public decimal Abono { get; set; }
        public decimal Restan { get; set; }
    }
}