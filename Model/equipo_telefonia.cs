namespace Model
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    /// <summary>
    /// Gateway o central telefónica, según <see cref="tipo"/> (Negocio/Servicio/EquiposTelefonia.cs).
    /// Script: BaseDeDatos/2026-12-23_gateways_centrales.sql.
    /// </summary>
    [Table("equipo_telefonia")]
    public partial class equipo_telefonia
    {
        [Key]
        public int id_equipo_telefonia { get; set; }

        /// <summary>1 = gateway, 2 = central telefónica.</summary>
        public byte tipo { get; set; }

        [StringLength(50)]
        public string marca { get; set; }

        [StringLength(50)]
        public string modelo { get; set; }

        [StringLength(50)]
        [Column(TypeName = "varchar")]
        public string ip { get; set; }

        [StringLength(100)]
        public string descripcion { get; set; }

        [Column(TypeName = "date")]
        public DateTime? fecha_baja { get; set; }
    }
}
