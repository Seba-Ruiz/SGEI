using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using Negocio.Recursos;

namespace login_v6.Helpers
{
    /// <summary>
    /// Mensajes de Negocio/Recursos/Message.resx para los scripts. Las claves Js_* se publican en la página como
    /// window.SGEI_MENSAJES y se usan con SGEI.mensaje("Js_Clave", dato1, dato2...) (Scripts/app/sgei.js).
    /// </summary>
    public static class MensajesHelper
    {
        private const string Prefijo = "Js_";
        private static string json;

        /// <summary>&lt;script&gt;window.SGEI_MENSAJES = {...};&lt;/script&gt; (se arma una vez: el resx no cambia sin reiniciar).</summary>
        public static IHtmlString MensajesJs(this HtmlHelper html)
        {
            if (json == null)
            {
                var conjunto = Message.ResourceManager.GetResourceSet(CultureInfo.CurrentUICulture, true, true);
                var mensajes = conjunto.Cast<DictionaryEntry>()
                    .Where(e => ((string)e.Key).StartsWith(Prefijo))
                    .OrderBy(e => (string)e.Key)
                    .ToDictionary(e => (string)e.Key, e => (string)e.Value);
                // JavaScriptSerializer escapa < y > como < / >: el texto no puede cerrar el <script>.
                json = new JavaScriptSerializer().Serialize(mensajes);
            }
            return new HtmlString("<script>window.SGEI_MENSAJES = " + json + ";</script>");
        }
    }
}
