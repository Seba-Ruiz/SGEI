using System;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using login_v6.Helpers;
using Model;
using Negocio.Dominio;
using Negocio.Recursos;
using Negocio.Servicio;

namespace login_v6.Controllers
{
    /// <summary>
    /// ABM de gateways y centrales telefónicas: las dos pantallas son iguales y usan las vistas de Views/EquiposTelefonia.
    /// Las URLs son /Gateways y /Centrales (GatewaysController y CentralesController, más abajo).
    /// </summary>
    [Authorize]
    public abstract class EquiposTelefoniaController : Controller
    {
        private const string VistaFormulario = "~/Views/EquiposTelefonia/Formulario.cshtml";
        private readonly EquiposTelefonia equipos = new EquiposTelefonia();
        private readonly byte tipo;

        protected EquiposTelefoniaController(byte tipo)
        {
            this.tipo = tipo;
        }

        private bool EsGateway { get { return tipo == EquiposTelefonia.Gateway; } }
        /// <summary>"el gateway", "la central telefónica".</summary>
        private string Que { get { return EsGateway ? Message.Telefonia_ElGateway : Message.Telefonia_LaCentral; } }
        /// <summary>Tipo para el control de nombre repetido (NombresUnicos).</summary>
        private string ClaveNombre { get { return EsGateway ? "gateway" : "central"; } }

        public ActionResult Index()
        {
            ViewBag.EsGateway = EsGateway;
            return View("~/Views/EquiposTelefonia/Index.cshtml", equipos.Listar(tipo));
        }

        public ActionResult Alta()
        {
            return Formulario(new equipo_telefonia());
        }

        public ActionResult Editar(int id)
        {
            var equipo = equipos.Obtener(tipo, id);
            return equipo == null ? VolverPorqueNoExiste() : Formulario(equipo);
        }

        [HttpPost]
        public ActionResult Guardar([Bind(Include = "id_equipo_telefonia,marca,modelo,ip,descripcion")] equipo_telefonia model)
        {
            model.marca = Texto("marca", model.marca, Message.Telefonia_IndicarMarca);
            model.modelo = Texto("modelo", model.modelo, Message.Telefonia_IndicarModelo);
            model.descripcion = Texto("descripcion", model.descripcion, Message.Telefonia_IndicarDescripcion);
            model.ip = (model.ip ?? "").Trim();
            if (!Regex.IsMatch(model.ip, "^" + EquiposTelefonia.PatronIp + "$")) { ModelState.AddModelError("ip", Message.Telefonia_IpInvalida); }
            var repetido = NombresUnicos.Equipo(ClaveNombre, model.descripcion, model.id_equipo_telefonia);
            if (repetido != null) { ModelState.AddModelError("descripcion", NombresUnicos.MensajeEquipo(ClaveNombre, repetido)); }
            if (!ModelState.IsValid) { return Formulario(model); }

            var nuevo = !(model.id_equipo_telefonia > 0);
            var id = equipos.Guardar(tipo, model);
            if (id == null) { return VolverPorqueNoExiste(); }
            Auditar(id.Value, nuevo ? "ALTA" : "EDITAR");
            this.AvisoGuardado(nuevo, Que, model.descripcion);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult Baja(int id)
        {
            var equipo = equipos.Obtener(tipo, id);
            if (equipo == null) { return VolverPorqueNoExiste(); }
            var conectados = equipos.DarDeBaja(tipo, id);
            if (conectados > 0)
            {
                this.AvisoError(string.Format(Message.Telefonia_GatewayConTelefonos, Avisos.Nombre(equipo.descripcion), conectados));
                return RedirectToAction("Index");
            }
            Auditar(id, "BAJA");
            this.AvisoExito(string.Format(Message.Equipo_DadoDeBaja, Que, Avisos.Nombre(equipo.descripcion)));
            return RedirectToAction("Index");
        }

        private ActionResult Formulario(equipo_telefonia equipo)
        {
            ViewBag.EsGateway = EsGateway;
            ViewBag.ClaveNombre = ClaveNombre;
            ViewBag.Sugerencias = equipos.Sugerencias(tipo);
            return View(VistaFormulario, equipo);
        }

        private ActionResult VolverPorqueNoExiste()
        {
            this.AvisoError(Message.Comun_RegistroNoExiste);
            return RedirectToAction("Index");
        }

        /// <summary>El texto sin espacios de más; si quedó vacío deja el error en el campo.</summary>
        private string Texto(string campo, string valor, string mensaje)
        {
            valor = (valor ?? "").Trim();
            if (valor.Length == 0) { ModelState.AddModelError(campo, mensaje); }
            return valor;
        }

        private void Auditar(int id, string accion)
        {
            new auditoria_dominio().Guardar(new Auditoria
            {
                fecha_hora = DateTime.Now,
                tipo_equipo = EsGateway ? "GATEWAY" : "CENTRAL",
                id_equipo = id,
                accion = accion,
                usuario = User.Identity.Name
            });
        }
    }

    public class GatewaysController : EquiposTelefoniaController
    {
        public GatewaysController() : base(EquiposTelefonia.Gateway) { }
    }

    public class CentralesController : EquiposTelefoniaController
    {
        public CentralesController() : base(EquiposTelefonia.Central) { }
    }
}
