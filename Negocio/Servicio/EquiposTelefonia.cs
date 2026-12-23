using System;
using System.Collections.Generic;
using System.Linq;
using Model;
using Negocio.DTO;

namespace Negocio.Servicio
{
    /// <summary>
    /// Gateways y centrales telefónicas (tabla equipo_telefonia), y la conexión de los teléfonos analógicos con su
    /// gateway (detalle_tel.gateway_id). Script: BaseDeDatos/2026-12-23_gateways_centrales.sql.
    /// </summary>
    public class EquiposTelefonia
    {
        public const byte Gateway = 1;
        public const byte Central = 2;
        public const string TipoAnalogico = "ANALOGICO";
        /// <summary>IPv4. Se usa en el navegador (atributo pattern) y al guardar.</summary>
        public const string PatronIp = @"((25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])\.){3}(25[0-5]|2[0-4][0-9]|1[0-9][0-9]|[1-9]?[0-9])";

        /// <summary>Equipos activos de un tipo, con la cantidad de teléfonos conectados.</summary>
        public List<DTO_EquipoTelefonia> Listar(byte tipo)
        {
            using (var ctx = new SGEIContext())
            {
                return ctx.equipo_telefonia.Where(e => e.tipo == tipo && e.fecha_baja == null)
                    .OrderBy(e => e.descripcion)
                    .Select(e => new DTO_EquipoTelefonia
                    {
                        Id = e.id_equipo_telefonia,
                        Marca = e.marca,
                        Modelo = e.modelo,
                        Ip = e.ip,
                        Descripcion = e.descripcion,
                        Telefonos = ctx.detalle_tel.Count(d => d.gateway_id == e.id_equipo_telefonia && d.telefono.fecha_baja == null)
                    }).ToList();
            }
        }

        /// <summary>El equipo activo de ese tipo, o null si no existe o está dado de baja.</summary>
        public equipo_telefonia Obtener(byte tipo, int id)
        {
            using (var ctx = new SGEIContext())
            {
                return Activo(ctx, tipo, id);
            }
        }

        /// <summary>Alta (id 0) o edición. Devuelve el id, o null si el equipo a editar ya no existe.</summary>
        public int? Guardar(byte tipo, equipo_telefonia datos)
        {
            using (var ctx = new SGEIContext())
            {
                var equipo = datos.id_equipo_telefonia > 0
                    ? Activo(ctx, tipo, datos.id_equipo_telefonia)
                    : ctx.equipo_telefonia.Add(new equipo_telefonia { tipo = tipo });
                if (equipo == null) { return null; }
                equipo.marca = datos.marca;
                equipo.modelo = datos.modelo;
                equipo.ip = datos.ip;
                equipo.descripcion = datos.descripcion;
                ctx.SaveChanges();
                return equipo.id_equipo_telefonia;
            }
        }

        /// <summary>
        /// Da de baja el equipo. Un gateway con teléfonos conectados no se puede dar de baja: devuelve cuántos tiene
        /// (0 si se dio de baja).
        /// </summary>
        public int DarDeBaja(byte tipo, int id)
        {
            using (var ctx = new SGEIContext())
            {
                var conectados = ctx.detalle_tel.Count(d => d.gateway_id == id && d.telefono.fecha_baja == null);
                if (conectados > 0) { return conectados; }
                var equipo = Activo(ctx, tipo, id);
                if (equipo != null)
                {
                    equipo.fecha_baja = DateTime.Today;
                    ctx.SaveChanges();
                }
                return 0;
            }
        }

        /// <summary>Marcas de todos los equipos y modelos de los de ese tipo, sin repetir.</summary>
        public DTO_SugerenciasTelefonia Sugerencias(byte tipo)
        {
            using (var ctx = new SGEIContext())
            {
                return new DTO_SugerenciasTelefonia
                {
                    Marcas = ctx.equipo_telefonia.Select(e => e.marca).Distinct().OrderBy(x => x).ToList(),
                    Modelos = ctx.equipo_telefonia.Where(e => e.tipo == tipo).Select(e => e.modelo).Distinct().OrderBy(x => x).ToList()
                };
            }
        }

        /// <summary>Gateways activos para el combo de un teléfono: id y "Piso 1 - GRANDSTREAM HT818 (192.168.60.9)".</summary>
        public Dictionary<int, string> GatewaysParaElegir()
        {
            return Listar(Gateway).ToDictionary(g => g.Id, g => g.Descripcion + " - " + g.Marca + " " + g.Modelo + " (" + g.Ip + ")");
        }

        /// <summary>Ids de los tipos de teléfono analógicos ("ANALOGICO" o "Analógico").</summary>
        public static int[] TiposAnalogicos()
        {
            using (var ctx = new SGEIContext())
            {
                return ctx.tipo_tel.Select(t => new { t.id_tipo, t.nombre_tipo }).ToList()
                    .Where(t => NombresUnicos.Normalizar(t.nombre_tipo) == TipoAnalogico)
                    .Select(t => t.id_tipo).ToArray();
            }
        }

        /// <summary>El gateway a guardar en un teléfono: null si no es analógico o si el gateway no existe.</summary>
        public int? GatewayParaGuardar(int? tipoTelefono, int? gatewayId)
        {
            if (gatewayId == null || tipoTelefono == null || !TiposAnalogicos().Contains(tipoTelefono.Value)) { return null; }
            return Obtener(Gateway, gatewayId.Value) == null ? null : gatewayId;
        }

        /// <summary>Cantidades para la tarjeta Teléfonos del Dashboard.</summary>
        public DTO_ResumenTelefonia Resumen()
        {
            var analogicos = TiposAnalogicos();
            var digitales = TelefonosDigitales.TiposDigitales();
            using (var ctx = new SGEIContext())
            {
                // El tipo de cada teléfono es el de su último detalle.
                var tipos = ctx.telefono.Where(t => t.fecha_baja == null)
                    .Select(t => t.detalle_tel.OrderByDescending(d => d.id_detalle).Select(d => d.tipo_tel_id).FirstOrDefault())
                    .GroupBy(t => t).Select(g => new { Tipo = g.Key, Cantidad = g.Count() }).ToList();
                var equipos = ctx.equipo_telefonia.Where(e => e.fecha_baja == null)
                    .GroupBy(e => e.tipo).Select(g => new { Tipo = g.Key, Cantidad = g.Count() }).ToList();
                return new DTO_ResumenTelefonia
                {
                    Telefonos = tipos.Sum(t => t.Cantidad),
                    Analogicos = tipos.Where(t => t.Tipo.HasValue && analogicos.Contains(t.Tipo.Value)).Sum(t => t.Cantidad),
                    Digitales = tipos.Where(t => t.Tipo.HasValue && digitales.Contains(t.Tipo.Value)).Sum(t => t.Cantidad),
                    Gateways = equipos.Where(e => e.Tipo == Gateway).Sum(e => e.Cantidad),
                    Centrales = equipos.Where(e => e.Tipo == Central).Sum(e => e.Cantidad)
                };
            }
        }

        private static equipo_telefonia Activo(SGEIContext ctx, byte tipo, int id)
        {
            return ctx.equipo_telefonia.FirstOrDefault(e => e.id_equipo_telefonia == id && e.tipo == tipo && e.fecha_baja == null);
        }
    }
}
