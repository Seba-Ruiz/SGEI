using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Negocio.DTO
{
    public class DTO_Telefono
    {
        public int mmarca { get; set; }
        public int ubicacion { get; set; }
        public int interno { get; set; }
        /// <summary>IP (solo teléfonos digitales).</summary>
        public string nro_ip { get; set; }
        /// <summary>Gateway al que está conectado (solo teléfonos analógicos).</summary>
        public int? gateway_id { get; set; }
        public string descripcion { get; set; }
        public int tipo_tel { get; set; }

    }
}
