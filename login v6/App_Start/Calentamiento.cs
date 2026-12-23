using System;
using System.Diagnostics;
using System.Web.Hosting;
using Negocio.Servicio;

namespace login_v6
{
    /// <summary>
    /// Calentamiento al arrancar el sitio. La primera consulta de Entity Framework arma el modelo de la base y cada
    /// consulta LINQ se traduce a SQL la primera vez que se usa: eso hace lenta la primera pantalla de cada tipo
    /// después de que IIS reinicia la aplicación (por ejemplo, tras el tiempo de inactividad del grupo de aplicaciones).
    /// Acá se corren en segundo plano las consultas de las pantallas más usadas, para que el primer usuario no espere.
    /// Si algo falla solo se registra: el sitio funciona igual.
    /// </summary>
    public static class Calentamiento
    {
        public static void Iniciar()
        {
            HostingEnvironment.QueueBackgroundWorkItem(ct =>
            {
                var reloj = Stopwatch.StartNew();
                Paso("listados de equipos", () =>
                {
                    var st = new stores();
                    st.u_computadora();
                    st.u_impresora_01();
                    st.u_telefono_01();
                    st.u_camara_01();
                    st.u_sw_01();
                    st.u_es_01();
                });
                Paso("tickets", () =>
                {
                    var tickets = new Tickets();
                    var board = tickets.Board();
                    tickets.UsuariosParaAsignar();
                    var dashboard = new Dashboard();
                    dashboard.TicketsPorEstado(board);
                    dashboard.TicketsPorUsuario(board);
                });
                Paso("dashboard", () =>
                {
                    var dashboard = new Dashboard();
                    dashboard.IncidentesPorMes();
                    dashboard.ComputadorasPorSistemaOperativo();
                    new EquiposTelefonia().Resumen();
                });
                Paso("incidentes y equipos", () =>
                {
                    var consultas = new ConsultasUnificadas();
                    consultas.ListarIncidentes();
                    foreach (var tipo in TiposEquipo.Todos) { consultas.CatalogoIncidentes(tipo); }
                });
                Paso("notificaciones", () => new Notificaciones().CantidadSinLeer(""));
                Trace.TraceInformation("SGEI: calentamiento terminado en {0} ms.", reloj.ElapsedMilliseconds);
            });
        }

        private static void Paso(string nombre, Action accion)
        {
            try
            {
                accion();
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("SGEI: falló el calentamiento de {0}: {1}", nombre, ex.Message);
            }
        }
    }
}
