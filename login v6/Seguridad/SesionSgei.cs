using System;
using System.Threading.Tasks;
using System.Web;
using login_v6.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin;
using Microsoft.Owin.Security.Cookies;

namespace login_v6.Seguridad
{
    /// <summary>
    /// Duración de la sesión y opción "Recordarme" del login.
    /// Con "Recordarme" la sesión sigue abierta al cerrar el navegador y vence a los 30 días sin uso; además el equipo
    /// recuerda el correo (nunca la contraseña). Sin "Recordarme" termina al cerrar el navegador o a las 8 horas sin uso.
    /// </summary>
    public static class SesionSgei
    {
        public static readonly TimeSpan DuracionNormal = TimeSpan.FromHours(8);
        public static readonly TimeSpan DuracionRecordada = TimeSpan.FromDays(30);

        /// <summary>Cada cuánto, como mucho, se controla al usuario contra la base y se renueva el vencimiento.</summary>
        private static readonly TimeSpan IntervaloRenovacion = TimeSpan.FromMinutes(30);

        // El correo se recuerda más que la sesión: sirve justamente cuando la sesión ya venció.
        private static readonly TimeSpan DuracionCorreo = TimeSpan.FromDays(180);
        private const string CookieCorreo = "SGEI.Correo";

        public static CookieAuthenticationProvider CrearProveedor()
        {
            var validar = SecurityStampValidator.OnValidateIdentity<ApplicationUserManager, ApplicationUser>(
                validateInterval: IntervaloRenovacion,
                regenerateIdentity: (manager, user) => user.GenerateUserIdentityAsync(manager));

            return new CookieAuthenticationProvider
            {
                // Valida la marca de seguridad (cambia, por ejemplo, con la contraseña) y emite la cookie de nuevo, con lo
                // que el vencimiento vuelve a empezar. Los pedidos de SignalR salen solos de cualquier pestaña abierta:
                // no cuentan como uso; si no, la sesión de una PC abandonada no vencería nunca.
                OnValidateIdentity = context => context.Request.Path.StartsWithSegments(new PathString("/signalr"))
                    ? Task.FromResult(0)
                    : validar(context),
                OnResponseSignIn = context =>
                {
                    if (context.Properties.IsPersistent)
                    {
                        context.Properties.ExpiresUtc = (context.Properties.IssuedUtc ?? DateTimeOffset.UtcNow).Add(DuracionRecordada);
                    }
                }
            };
        }

        /// <summary>true si el usuario actual entró con "Recordarme": hay que conservarlo al volver a emitir la sesión.</summary>
        public static async Task<bool> EsRecordadaAsync(HttpContextBase contexto)
        {
            var sesion = await contexto.GetOwinContext().Authentication.AuthenticateAsync(DefaultAuthenticationTypes.ApplicationCookie);
            return sesion != null && sesion.Properties != null && sesion.Properties.IsPersistent;
        }

        /// <summary>Correo recordado en este equipo, o null.</summary>
        public static string CorreoRecordado(HttpRequestBase request)
        {
            var cookie = request.Cookies[CookieCorreo];
            return cookie == null || string.IsNullOrWhiteSpace(cookie.Value) ? null : HttpUtility.UrlDecode(cookie.Value);
        }

        /// <summary>Guarda el correo en este equipo o, si no se tildó "Recordarme", borra el que hubiera.</summary>
        public static void RecordarCorreo(HttpContextBase contexto, string correo, bool recordar)
        {
            if (!recordar && contexto.Request.Cookies[CookieCorreo] == null) { return; }

            contexto.Response.Cookies.Set(new HttpCookie(CookieCorreo, recordar ? HttpUtility.UrlEncode(correo) : "")
            {
                HttpOnly = true,
                Secure = contexto.Request.IsSecureConnection,
                SameSite = System.Web.SameSiteMode.Lax,
                Expires = recordar ? DateTime.Now.Add(DuracionCorreo) : DateTime.Now.AddDays(-1)
            });
        }
    }
}
