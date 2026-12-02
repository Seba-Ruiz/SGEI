using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using login_v6.Helpers;
using login_v6.Seguridad;
using login_v6.Servicio;
using Microsoft.AspNet.Identity;
using Negocio.DTO;
using Negocio.Servicio;
using Negocio.Recursos;

namespace login_v6.Controllers
{
    /// <summary>
    /// Menú Tickets: board de trabajo por estado (Pendiente, En curso, Terminado), grilla con todos los tickets,
    /// detalle con la conversación y el historial de cambios, y conformidad de servicio firmada. Permisos:
    ///   administrador: todo · operador: ve solo los tickets que creó o tiene asignados, puede crearlos (sin
    ///   conformidad) pero no editarlos ni eliminarlos · cambio de estado: cualquiera de los asignados o un administrador ·
    ///   comentarios: cualquiera que vea el ticket; cada uno edita o elimina los suyos ·
    ///   conformidad: cualquiera que vea el ticket puede tomar la firma.
    /// Lógica en Negocio/Servicio/Tickets.cs; el HTML de Summernote se sanea al guardar (HtmlSeguro).
    /// </summary>
    [Authorize]
    public class TicketsController : Controller
    {
        /// <summary>Largo máximo del HTML de una descripción o un comentario (incluye las imágenes pegadas).</summary>
        private const int LargoMaximoHtml = 12 * 1024 * 1024;

        private readonly Tickets servicio = new Tickets();

        private string UsuarioId { get { return User.Identity.GetUserId(); } }

        /// <summary>Para el operador, el id con el que se filtran sus tickets; para el administrador, null (ve todos).</summary>
        private string SoloDeUsuario { get { return User.EsAdministrador() ? null : UsuarioId; } }

        /// <summary>El operador solo ve los tickets que creó o tiene asignados.</summary>
        private bool PuedeVer(int id)
        {
            return servicio.PuedeVer(id, UsuarioId, User.EsAdministrador());
        }

        // ================================================================== Board y grilla

        public ActionResult Index()
        {
            ViewBag.UsuarioId = UsuarioId;
            ViewBag.EsAdministrador = User.EsAdministrador();
            return View(servicio.Board(SoloDeUsuario));
        }

        public ActionResult Lista()
        {
            return View(servicio.Listar(SoloDeUsuario));
        }

        // ================================================================== Detalle

        public ActionResult Ver(int id)
        {
            if (!PuedeVer(id)) { return HttpNotFound(); }
            var t = servicio.Detalle(id);
            if (t == null) { return HttpNotFound(); }
            ViewBag.Conformidad = t.ConformidadFirmada ? servicio.Conformidad(id) : null;
            ViewBag.UsuarioId = UsuarioId;
            ViewBag.EsAdministrador = User.EsAdministrador();
            ViewBag.PuedeMover = PuedeMover(t);
            ViewBag.Incidentes = new ConsultasUnificadas().IncidentesDeTicket(id);
            return View(t);
        }

        /// <summary>Cambio de estado desde el board (AJAX, responde JSON) o desde el combo del detalle.</summary>
        [HttpPost]
        public ActionResult Estado(int id, byte estado)
        {
            if (!PuedeVer(id)) { return HttpNotFound(); }
            var antes = servicio.Tarjeta(id);
            var error = servicio.CambiarEstado(id, estado, UsuarioId, User.EsAdministrador());
            if (error == null && antes != null && antes.Estado != estado) { NotificarCambioDeEstado(antes, estado); }
            if (Request.IsAjaxRequest())
            {
                if (error != null)
                {
                    Response.StatusCode = 400;
                    Response.TrySkipIisCustomErrors = true;
                    return Json(new { ok = false, mensaje = error });
                }
                var t = servicio.Tarjeta(id);
                return Json(new
                {
                    ok = true,
                    mensaje = string.Format(Message.Ticket_EstadoCambiado, id, EstadosTicket.Nombre(estado)),
                    semaforo = t.Semaforo,
                    plazo = t.TextoPlazo
                });
            }

            if (error != null) { TempData["ticket.error"] = error; }
            else { this.AvisoExito(string.Format(Message.Ticket_EstadoCambiado, id, EstadosTicket.Nombre(estado))); }
            return RedirectToAction("Ver", new { id });
        }

        // ================================================================== Alta (todos), edición y eliminación (administradores)

        public ActionResult Nuevo()
        {
            return Formulario(new DTO_TicketFormulario { Prioridad = PrioridadesTicket.Media, FechaPrevista = DateTime.Today.AddDays(7) });
        }

        [SoloAdministrador]
        public ActionResult Editar(int id)
        {
            var f = servicio.Formulario(id);
            return f == null ? (ActionResult)HttpNotFound() : Formulario(f);
        }

        [HttpPost]
        [ValidateInput(false)] // La descripción es HTML de Summernote: se sanea en el servicio (HtmlSeguro).
        public ActionResult Guardar(DTO_TicketFormulario f)
        {
            // El operador puede crear tickets, pero no editarlos ni pedir conformidad de servicio.
            var esAdministrador = User.EsAdministrador();
            if (f.Id != 0 && !esAdministrador) { return new HttpStatusCodeResult(403, Message.Ticket_SoloAdministradorEdita); }
            if (!esAdministrador) { f.RequiereConformidad = false; }

            f.Solicitante = string.IsNullOrWhiteSpace(f.Solicitante) ? null : f.Solicitante.Trim();
            if (f.Solicitante != null && f.Solicitante.Length > Tickets.LargoSolicitante)
            {
                ModelState.AddModelError("Solicitante", string.Format(Message.Comun_MaximoCaracteres, Tickets.LargoSolicitante));
            }
            if (f.ServicioId == null) { ModelState.AddModelError("ServicioId", Message.Ticket_ElegirServicio); }
            else if (!servicio.ServiciosParaElegir(f.ServicioId).Any(s => s.Id == f.ServicioId))
            {
                ModelState.AddModelError("ServicioId", Message.Ticket_ElegirServicio);
            }
            f.Titulo = (f.Titulo ?? "").Trim();
            if (f.Titulo.Length == 0) { ModelState.AddModelError("Titulo", Message.Ticket_IndicarTitulo); }
            else if (f.Titulo.Length > Tickets.LargoTitulo) { ModelState.AddModelError("Titulo", string.Format(Message.Comun_MaximoCaracteres, Tickets.LargoTitulo)); }

            var nuevo = f.Id == 0;
            var asignadosAntes = nuevo ? new List<string>() : (servicio.Formulario(f.Id)?.AsignadosIds ?? new List<string>());
            f.AsignadosIds = (f.AsignadosIds ?? new List<string>()).Where(a => !string.IsNullOrEmpty(a)).Distinct().ToList();
            // Una sola consulta para todos los usuarios elegidos (antes se leía la tabla completa por cada uno).
            var usuarios = servicio.UsuariosPorId();
            var asignados = f.AsignadosIds.Select(a => usuarios.ContainsKey(a) ? usuarios[a] : null).ToList();
            if (asignados.Count == 0) { ModelState.AddModelError("AsignadosIds", Message.Ticket_ElegirAsignados); }
            else if (asignados.Any(a => a == null)) { ModelState.AddModelError("AsignadosIds", Message.Ticket_AsignadoNoExiste); }
            else
            {
                // Uno dado de baja puede quedar si ya estaba asignado, pero no se puede sumar.
                var deBaja = asignados.Where(a => !a.Activo && !asignadosAntes.Contains(a.Id)).Select(a => a.Nombre).ToList();
                if (deBaja.Count > 0) { ModelState.AddModelError("AsignadosIds", string.Format(Message.Ticket_AsignadosDeBaja, string.Join(", ", deBaja))); }
            }

            if (f.Prioridad == null || !PrioridadesTicket.EsValida(f.Prioridad.Value)) { ModelState.AddModelError("Prioridad", Message.Ticket_ElegirPrioridad); }

            if (f.FechaPrevista == null) { ModelState.AddModelError("FechaPrevista", Message.Ticket_IndicarFechaPrevista); }
            else if (f.Id == 0 && f.FechaPrevista.Value.Date < DateTime.Today) { ModelState.AddModelError("FechaPrevista", Message.Comun_FechaAnteriorAHoy); }

            if (string.IsNullOrEmpty(f.TipoEquipo)) { f.TipoEquipo = null; f.EquipoId = null; }
            else if (!TiposEquipo.EsValido(f.TipoEquipo)) { ModelState.AddModelError("TipoEquipo", Message.Comun_TipoEquipoDesconocido); }
            else if (f.EquipoId == null) { ModelState.AddModelError("EquipoId", Message.Ticket_ElegirEquipoOSinEquipo); }

            // Incidente que se carga en el equipo: salvo en impresoras (usan el título), se elige del catálogo de ese
            // tipo. No se pide si el ticket ya lo cargó en ese mismo equipo.
            var cargaIncidente = f.TipoEquipo != null && f.EquipoId != null && TiposEquipo.EsValido(f.TipoEquipo)
                && (f.Id == 0 || !new ConsultasUnificadas().EquiposConIncidenteDeTicket(f.Id).Contains(f.TipoEquipo + ":" + f.EquipoId));
            if (!cargaIncidente || f.TipoEquipo == TiposEquipo.Impresora) { f.IncidenteCatalogoId = null; }
            else if (f.IncidenteCatalogoId == null || !new ConsultasUnificadas().CatalogoIncidentes(f.TipoEquipo).Any(o => o.Id == f.IncidenteCatalogoId))
            {
                ModelState.AddModelError("IncidenteCatalogoId", Message.Ticket_ElegirIncidente);
            }

            if (f.Descripcion != null && f.Descripcion.Length > LargoMaximoHtml) { ModelState.AddModelError("Descripcion", Message.Ticket_DescripcionMuyGrande); }

            if (!ModelState.IsValid) { return Formulario(f); }

            var id = servicio.Guardar(f, UsuarioId);
            NotificarAsignacion(id, nuevo, f.AsignadosIds.Except(asignadosAntes).ToList());
            var incidente = cargaIncidente ? CargarIncidente(id, f) : null;
            this.AvisoExito((nuevo
                ? string.Format(Message.Ticket_Creado, id, Avisos.Nombre(f.Titulo), string.Join(", ", asignados.Select(a => a.Nombre)))
                : string.Format(Message.Ticket_Guardado, id, Avisos.Nombre(f.Titulo)))
                + (incidente != null ? string.Format(Message.Ticket_IncidenteCargado, TiposEquipo.ConArticulo(f.TipoEquipo)) : ""));
            return nuevo ? RedirectToAction("Index") : RedirectToAction("Ver", new { id });
        }

        [HttpPost]
        [SoloAdministrador]
        public ActionResult Eliminar(int id)
        {
            var titulo = servicio.Eliminar(id, User.Identity.Name);
            if (titulo != null) { this.AvisoExito(string.Format(Message.Ticket_Eliminado, id, Avisos.Nombre(titulo))); }
            return RedirectToAction("Index");
        }

        // ================================================================== Notificaciones (campana + mail)

        /// <summary>
        /// Al crear un ticket, o al sumar personas a uno existente, se le avisa a cada persona que se agregó (salvo a uno
        /// mismo). Cada una recibe su notificación y su mail.
        /// </summary>
        private void NotificarAsignacion(int id, bool nuevo, List<string> agregados)
        {
            var destinatarios = agregados.Where(a => a != UsuarioId).ToList();
            if (destinatarios.Count == 0) { return; }
            var t = servicio.Tarjeta(id);
            if (t == null) { return; }
            var autor = UsuarioActual.Datos(User).Nombre;
            foreach (var destinatario in destinatarios)
            {
                var companeros = t.Asignados.Where(a => a.Id != destinatario).Select(a => a.Nombre).ToList();
                Notificador.Enviar(new NotificacionNueva
                {
                    UsuarioId = destinatario,
                    OrigenUsuarioId = UsuarioId,
                    Tipo = TiposNotificacion.TicketAsignado,
                    Titulo = string.Format(nuevo ? Message.Notificacion_TicketAsignadoTitulo : Message.Notificacion_TicketSumadoTitulo, t.Id),
                    Mensaje = string.Format(nuevo ? Message.Notificacion_TicketAsignadoMensaje : Message.Notificacion_TicketSumadoMensaje,
                        autor, t.Titulo, PrioridadesTicket.Nombre(t.Prioridad).ToLowerInvariant(), t.FechaPrevista.ToString("dd/MM/yyyy")),
                    Url = "~/Tickets/Ver/" + t.Id,
                    ReferenciaTipo = "TICKET",
                    ReferenciaId = t.Id,
                    TextoBoton = "Ver ticket"
                }
                .Dato("Ticket", "#" + t.Id + " · " + t.Titulo)
                .Dato("Prioridad", PrioridadesTicket.Nombre(t.Prioridad))
                .Dato("Estado", EstadosTicket.Nombre(t.Estado))
                .Dato("Fecha prevista", t.FechaPrevista.ToString("dd/MM/yyyy"))
                .Dato("También asignados", companeros.Count == 0 ? null : string.Join(", ", companeros))
                .Dato("Equipo", t.Equipo));
            }
        }

        /// <summary>Al cambiar el estado se le avisa a quien creó el ticket (salvo que lo haya cambiado él mismo).</summary>
        private void NotificarCambioDeEstado(DTO_TicketTarjeta antes, byte estado)
        {
            if (antes.CreadoPorId == null || antes.CreadoPorId == UsuarioId) { return; }
            var autor = UsuarioActual.Datos(User).Nombre;
            var anterior = EstadosTicket.Nombre(antes.Estado);
            var nuevo = EstadosTicket.Nombre(estado);
            Notificador.Enviar(new NotificacionNueva
            {
                UsuarioId = antes.CreadoPorId,
                OrigenUsuarioId = UsuarioId,
                Tipo = TiposNotificacion.TicketEstado,
                Titulo = string.Format(Message.Notificacion_TicketEstadoTitulo, antes.Id, nuevo),
                Mensaje = string.Format(Message.Notificacion_TicketEstadoMensaje, autor, antes.Titulo, anterior, nuevo),
                Url = "~/Tickets/Ver/" + antes.Id,
                ReferenciaTipo = "TICKET",
                ReferenciaId = antes.Id,
                TextoBoton = "Ver ticket"
            }
            .Dato("Ticket", "#" + antes.Id + " · " + antes.Titulo)
            .Dato("Estado anterior", anterior)
            .Dato("Estado nuevo", nuevo)
            .Dato("Asignado a", antes.AsignadosTexto)
            .Dato("Prioridad", PrioridadesTicket.Nombre(antes.Prioridad))
            .Dato("Fecha prevista", antes.FechaPrevista.ToString("dd/MM/yyyy")));
        }

        /// <summary>
        /// Carga el incidente del ticket en su equipo (una sola vez por equipo). Si falla, el ticket queda guardado igual
        /// y se registra el error. Devuelve el id del incidente, o null.
        /// </summary>
        private int? CargarIncidente(int idTicket, DTO_TicketFormulario f)
        {
            try
            {
                return new ConsultasUnificadas().CrearIncidenteDesdeTicket(idTicket, f.Titulo, f.TipoEquipo, f.EquipoId.Value, f.IncidenteCatalogoId, User.Identity.Name, UsuarioId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("No se pudo cargar el incidente del ticket {0}: {1}", idTicket, ex);
                return null;
            }
        }

        private ActionResult Formulario(DTO_TicketFormulario f)
        {
            var consultas = new ConsultasUnificadas();
            var equipos = TiposEquipo.Todos.ToDictionary(
                t => t,
                t => consultas.EquiposParaElegir(t, false, t == f.TipoEquipo ? f.EquipoId : null)
                         .Select(e => new { id = e.Id, texto = e.Texto }).ToList());
            // Catálogo de incidentes de cada tipo (el que se carga en el equipo al guardar) y equipos en los que el
            // ticket ya lo cargó ("tipo:clave").
            var catalogos = TiposEquipo.Todos.ToDictionary(
                t => t,
                t => consultas.CatalogoIncidentes(t).Select(o => new { id = o.Id, texto = o.Texto }).ToList());
            var generados = f.Id == 0 ? new List<string>() : consultas.EquiposConIncidenteDeTicket(f.Id);
            ViewBag.Datos = new { equipos, catalogos, generados };
            ViewBag.Usuarios = servicio.UsuariosParaAsignar(f.AsignadosIds);
            ViewBag.Servicios = servicio.ServiciosParaElegir(f.ServicioId);
            ViewBag.EsAdministrador = User.EsAdministrador();
            return View("Formulario", f);
        }

        // ================================================================== Conformidad de servicio

        /// <summary>
        /// Pantalla del técnico: busca el ticket por número y muestra todo su detalle para el solicitante, con el
        /// recuadro para firmar la conformidad. Operadores y administradores (el operador, solo sus tickets).
        /// </summary>
        public ActionResult Conformidad(int? id, int? numero)
        {
            if (id == null && numero != null) { return RedirectToAction("Conformidad", new { id = numero }); }
            if (id == null) { return View("ConformidadBuscar"); }
            if (!PuedeVer(id.Value))
            {
                ViewBag.Error = string.Format(Message.Conformidad_TicketNoEncontrado, id);
                ViewBag.Numero = id;
                return View("ConformidadBuscar");
            }
            var t = servicio.Detalle(id.Value);
            if (t == null) { return HttpNotFound(); }
            ViewBag.Conformidad = t.ConformidadFirmada ? servicio.Conformidad(id.Value) : null;
            ViewBag.Incidentes = new ConsultasUnificadas().IncidentesDeTicket(id.Value);
            return View(t);
        }

        /// <summary>Guarda la firma de conformidad (imagen PNG en data URL) y el nombre de quien firma.</summary>
        [HttpPost]
        public ActionResult FirmarConformidad(int id, string firmante, string firma)
        {
            if (!PuedeVer(id)) { return HttpNotFound(); }
            byte[] png = null;
            const string prefijo = "data:image/png;base64,";
            if (!string.IsNullOrEmpty(firma) && firma.StartsWith(prefijo, StringComparison.Ordinal)
                && firma.Length < Tickets.MaximoFirmaBytes * 2)
            {
                try { png = Convert.FromBase64String(firma.Substring(prefijo.Length)); }
                catch (FormatException) { png = null; }
            }
            var error = servicio.FirmarConformidad(id, firmante, png, UsuarioId);
            if (error != null)
            {
                TempData["conformidad.error"] = error;
                TempData["conformidad.firmante"] = firmante;
                return RedirectToAction("Conformidad", new { id });
            }
            this.AvisoExito(string.Format(Message.Conformidad_Firmada, id, (firmante ?? "").Trim()));
            return RedirectToAction("Conformidad", new { id });
        }

        // ================================================================== Comentarios

        [HttpPost]
        [ValidateInput(false)] // HTML de Summernote: se sanea en el servicio (HtmlSeguro).
        public ActionResult Comentar(int id, string texto)
        {
            if (!PuedeVer(id)) { return HttpNotFound(); }
            var error = ValidarComentario(texto);
            if (error != null)
            {
                TempData["ticket.error"] = error;
                TempData["ticket.borrador"] = texto != null && texto.Length <= LargoMaximoHtml ? texto : null;
                return RedirectToAction("Ver", new { id });
            }
            var idComentario = servicio.Comentar(id, UsuarioId, texto);
            if (idComentario == null) { return HttpNotFound(); }
            this.AvisoExito(string.Format(Message.Comentario_Agregado, id));
            return Redirect(Url.Action("Ver", new { id }) + "#comentario-" + idComentario);
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult EditarComentario(int id, string texto)
        {
            var idTicket = servicio.TicketDeComentario(id);
            if (idTicket == null) { return RedirectToAction("Index"); }
            int ignorado;
            var error = ValidarComentario(texto) ?? servicio.EditarComentario(id, UsuarioId, texto, out ignorado);
            if (error != null)
            {
                TempData["ticket.error"] = error;
                return Redirect(Url.Action("Ver", new { id = idTicket }) + "#comentario-" + id);
            }
            this.AvisoExito(Message.Comentario_Guardado);
            return Redirect(Url.Action("Ver", new { id = idTicket }) + "#comentario-" + id);
        }

        [HttpPost]
        public ActionResult EliminarComentario(int id)
        {
            int idTicket;
            var error = servicio.EliminarComentario(id, UsuarioId, out idTicket);
            if (idTicket == 0) { return RedirectToAction("Index"); }
            if (error != null) { TempData["ticket.error"] = error; }
            else { this.AvisoExito(Message.Comentario_Eliminado); }
            return Redirect(Url.Action("Ver", new { id = idTicket }) + "#actividad");
        }

        private static string ValidarComentario(string texto)
        {
            if (HtmlSeguro.EstaVacio(texto)) { return Message.Comentario_Vacio; }
            if (texto.Length > LargoMaximoHtml) { return Message.Comentario_MuyGrande; }
            return null;
        }

        private bool PuedeMover(DTO_TicketTarjeta t)
        {
            return User.EsAdministrador() || t.EstaAsignado(UsuarioId);
        }
    }
}
