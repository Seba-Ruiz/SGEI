using System;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Model;
using Negocio.Dominio;
using login_v6.Seguridad;
using login_v6.Helpers;
using Negocio.Recursos;

namespace login_v6.Controllers
{
    /// <summary>
    /// Gestión de usuarios. Listar, ver y editar a otros usuarios (incluido su rol) es solo
    /// para el Administrador; cada usuario puede editar únicamente sus propios datos personales.
    /// </summary>
    public class UsuarioController : Controller
    {
        private readonly usuario_dominio user = new usuario_dominio();

        private ApplicationUserManager UserManager
        {
            get { return HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>(); }
        }

        /// <summary>Lista los usuarios existentes.</summary>
        [SoloAdministrador]
        public ActionResult Index()
        {
            return View(user.Listar());
        }

        /// <summary>Detalle del usuario seleccionado en el Index.</summary>
        [SoloAdministrador]
        public ActionResult Detalle(string id)
        {
            var usuario = user.Obtener(id);
            if (usuario == null)
            {
                return HttpNotFound();
            }

            var tipoRol = user.obtenerTipoRol(id);
            ViewBag.tipoRol = tipoRol != null ? tipoRol.Name : "Sin rol";
            return View(usuario);
        }

        /// <summary>Edición de datos y tipo de usuario (Administrador u Operario).</summary>
        [SoloAdministrador]
        public ActionResult Editar(string id)
        {
            var usuario = user.Obtener(id);
            if (usuario == null)
            {
                return HttpNotFound();
            }

            CargarRoles(id);
            return View(usuario);
        }

        /// <summary>Cada usuario edita sus propios datos personales (sin rol).</summary>
        public ActionResult EditarSinRol(string id)
        {
            if (!EsUsuarioActual(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }

            var usuario = user.Obtener(id);
            if (usuario == null)
            {
                return HttpNotFound();
            }

            CargarRoles(id);
            return View(usuario);
        }

        /// <summary>Guarda los datos personales y, si cambió, el nuevo rol del usuario.</summary>
        [HttpPost]
        [SoloAdministrador]
        public ActionResult confirmarEditar(string id, string PhoneNumber, string nombre, string apellido, string tipoRol)
        {
            if (!user.ActualizarDatosPersonales(id, PhoneNumber, nombre, apellido))
            {
                return HttpNotFound();
            }
            login_v6.Helpers.UsuarioActual.Olvidar(id);

            var rolesDominio = new rol_dominio();
            var rolActual = user.obtenerTipoRol(id);
            var rolValido = rolesDominio.Listar().Any(r => r.Id == tipoRol);

            if (rolValido && (rolActual == null || rolActual.Id != tipoRol))
            {
                rolesDominio.Guardar(new AspNetUserRoles
                {
                    RoleId = tipoRol,
                    UserId = id,
                    fecha_rol = DateTime.Now
                });

                // Invalida la sesión del usuario para que el nuevo rol se aplique de inmediato.
                UserManager.UpdateSecurityStamp(id);
            }

            return View();
        }

        /// <summary>Guarda los datos personales del usuario logueado.</summary>
        [HttpPost]
        public ActionResult confirmarEditarSinRol(string id, string PhoneNumber, string nombre, string apellido)
        {
            if (!EsUsuarioActual(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }

            if (!user.ActualizarDatosPersonales(id, PhoneNumber, nombre, apellido))
            {
                return HttpNotFound();
            }
            login_v6.Helpers.UsuarioActual.Olvidar(id);

            return View();
        }

        // ================================================================== Contraseñas (administrador)

        /// <summary>
        /// El administrador le asigna una contraseña nueva a un usuario (con las mismas reglas que al registrarse).
        /// Se cierran las sesiones que el usuario tenía abiertas.
        /// </summary>
        [HttpPost]
        [SoloAdministrador]
        [ValidateAntiForgeryToken]
        public async System.Threading.Tasks.Task<ActionResult> AsignarContrasena(string id, string nueva, string confirmar)
        {
            var usuario = string.IsNullOrEmpty(id) ? null : await UserManager.FindByIdAsync(id);
            if (usuario == null) { this.AvisoError(Message.Usuario_NoExiste); return RedirectToAction("Index"); }

            string error = null;
            if (string.IsNullOrEmpty(nueva)) { error = Message.Usuario_IndicarContrasena; }
            else if (nueva != confirmar) { error = Message.Usuario_ContrasenasNoCoinciden; }
            else
            {
                // Se valida antes de quitar la contraseña actual, para no dejar al usuario sin contraseña.
                var validacion = await UserManager.PasswordValidator.ValidateAsync(nueva);
                if (!validacion.Succeeded) { error = string.Format(Message.Usuario_ContrasenaNoAsignada, string.Join(" ", validacion.Errors)); }
                else
                {
                    var token = await UserManager.GeneratePasswordResetTokenAsync(usuario.Id);
                    var resultado = await UserManager.ResetPasswordAsync(usuario.Id, token, nueva);
                    if (!resultado.Succeeded) { error = string.Format(Message.Usuario_ContrasenaNoAsignada, string.Join(" ", resultado.Errors)); }
                    else { await UserManager.UpdateSecurityStampAsync(usuario.Id); }
                }
            }

            if (error != null) { this.AvisoError(error); }
            else { this.AvisoExito(string.Format(Message.Usuario_ContrasenaAsignada, usuario.Email ?? usuario.UserName)); }
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Envía al usuario un mail con el link para restablecer la contraseña (Account/ResetPassword). Si el mail no
        /// sale, se avisa al administrador.
        /// </summary>
        [HttpPost]
        [SoloAdministrador]
        [ValidateAntiForgeryToken]
        public async System.Threading.Tasks.Task<ActionResult> EnviarReseteo(string id)
        {
            var usuario = string.IsNullOrEmpty(id) ? null : await UserManager.FindByIdAsync(id);
            if (usuario == null) { this.AvisoError(Message.Usuario_NoExiste); return RedirectToAction("Index"); }
            if (string.IsNullOrWhiteSpace(usuario.Email)) { this.AvisoError(string.Format(Message.Usuario_SinMail, usuario.UserName)); return RedirectToAction("Index"); }

            var token = await UserManager.GeneratePasswordResetTokenAsync(usuario.Id);
            var link = Url.Action("ResetPassword", "Account", new { userId = usuario.Id, code = token }, Request.Url.Scheme);
            var admin = login_v6.Helpers.UsuarioActual.Datos(User);
            var destinatario = new Negocio.Servicio.Tickets().Usuario(usuario.Id);
            var mail = new login_v6.Servicio.MailNotificacion(
                new Negocio.DTO.NotificacionNueva { TextoBoton = Message.Usuario_MailReseteoBoton }.Dato("Usuario", usuario.Email),
                new Negocio.DTO.DTO_Notificacion
                {
                    Titulo = Message.Usuario_MailReseteoTitulo,
                    Mensaje = string.Format(Message.Usuario_MailReseteoMensaje, admin != null ? admin.Nombre : User.Identity.Name),
                    Origen = admin != null ? admin.Nombre : null,
                    Fecha = DateTime.Now
                },
                destinatario != null ? destinatario.Nombre : usuario.Email, link, null);
            var error = await new login_v6.Models.MailSender().Enviar(usuario.Email, mail.Asunto, mail.Html, mail.TextoPlano);

            if (error != null) { this.AvisoError(string.Format(Message.Usuario_MailReseteoError, usuario.Email, error)); }
            else { this.AvisoExito(string.Format(Message.Usuario_MailReseteoEnviado, usuario.Email)); }
            return RedirectToAction("Index");
        }

        private bool EsUsuarioActual(string id)
        {
            return !string.IsNullOrEmpty(id) && id == User.Identity.GetUserId();
        }

        private void CargarRoles(string id)
        {
            var tipoRol = user.obtenerTipoRol(id);
            ViewBag.tipo = new SelectList(new rol_dominio().Listar(), "Id", "Name", tipoRol != null ? tipoRol.Id : null);
        }
    }
}
