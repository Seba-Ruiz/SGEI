using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace login_v6
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // No exponer la versión de MVC en los headers de respuesta.
            MvcHandler.DisableMvcResponseHeader = true;

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            // Corre en segundo plano las consultas más usadas para que la primera pantalla no tarde (App_Start/Calentamiento.cs).
            Calentamiento.Iniciar();
        }
    }
}
