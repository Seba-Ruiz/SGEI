using System.Collections.Generic;

namespace Negocio.DTO
{
    /// <summary>Un gateway o una central telefónica en su grilla.</summary>
    public class DTO_EquipoTelefonia
    {
        public int Id { get; set; }
        public string Marca { get; set; }
        public string Modelo { get; set; }
        public string Ip { get; set; }
        public string Descripcion { get; set; }
        /// <summary>Teléfonos activos conectados (solo gateways).</summary>
        public int Telefonos { get; set; }
    }

    /// <summary>Marcas y modelos ya cargados, para sugerir en el formulario.</summary>
    public class DTO_SugerenciasTelefonia
    {
        public List<string> Marcas { get; set; }
        public List<string> Modelos { get; set; }
    }

    /// <summary>Cantidades de la tarjeta Teléfonos del Dashboard (solo equipos activos).</summary>
    public class DTO_ResumenTelefonia
    {
        public int Telefonos { get; set; }
        public int Analogicos { get; set; }
        public int Digitales { get; set; }
        /// <summary>Teléfonos sin tipo o de un tipo que no es analógico ni digital.</summary>
        public int OtrosTipos { get { return Telefonos - Analogicos - Digitales; } }
        public int Gateways { get; set; }
        public int Centrales { get; set; }
    }
}
