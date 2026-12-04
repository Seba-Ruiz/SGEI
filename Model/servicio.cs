namespace Model
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    /// <summary>Servicio del hospital que pide una tarea (tickets). Script: BaseDeDatos/2026-12-03_tickets_servicio_conformidad.sql.</summary>
    [Table("servicio")]
    public partial class servicio
    {
        [Key]
        public int id_servicio { get; set; }

        [Required]
        [StringLength(100)]
        public string nombre { get; set; }

        [Column(TypeName = "date")]
        public DateTime? fecha_baja { get; set; }
    }
}
