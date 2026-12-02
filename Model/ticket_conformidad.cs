namespace Model
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    /// <summary>Conformidad de servicio firmada por quien recibió la tarea (un registro por ticket).</summary>
    [Table("ticket_conformidad")]
    public partial class ticket_conformidad
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int id_ticket { get; set; }

        /// <summary>Nombre y apellido de quien firma.</summary>
        [Required]
        [StringLength(150)]
        public string firmante { get; set; }

        /// <summary>Imagen PNG de la firma.</summary>
        [Required]
        public byte[] firma { get; set; }

        public DateTime fecha { get; set; }

        /// <summary>Técnico que tomó la firma (AspNetUsers.Id).</summary>
        [Required]
        [StringLength(128)]
        public string tecnico_id { get; set; }

        public virtual ticket ticket { get; set; }
    }
}
