using System.Linq;
using Model;

namespace Negocio.Servicio
{
    /// <summary>
    /// IP de los teléfonos: solo se guarda en los de tipo DIGITAL (tipo_tel.nombre_tipo). Columna detalle_tel.nro_ip,
    /// script BaseDeDatos/2026-11-27_telefonos_ip.sql.
    /// </summary>
    public static class TelefonosDigitales
    {
        public const string NombreTipo = "DIGITAL";
        public const int LargoIp = 50;

        /// <summary>Ids de los tipos de teléfono digitales (para mostrar el campo IP en los formularios).</summary>
        public static int[] TiposDigitales()
        {
            using (var ctx = new SGEIContext())
            {
                return ctx.tipo_tel.Where(t => t.nombre_tipo != null && t.nombre_tipo.Trim().ToUpper() == NombreTipo)
                    .Select(t => t.id_tipo).ToArray();
            }
        }

        /// <summary>La IP a guardar: sin espacios, o null si el teléfono no es digital o la IP vino vacía.</summary>
        public static string IpParaGuardar(int? tipoTelefono, string ip)
        {
            ip = (ip ?? "").Trim();
            if (ip.Length == 0 || tipoTelefono == null || !TiposDigitales().Contains(tipoTelefono.Value)) { return null; }
            return ip.Length > LargoIp ? ip.Substring(0, LargoIp) : ip;
        }
    }
}
