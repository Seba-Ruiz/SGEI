using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Model;

namespace Negocio.Dominio
{
    public class servicio_dominio
    {
        public void Eliminar(int id)
        {
            try
            {
                using (var ctx = new SGEIContext())
                {
                    servicio servicios = ctx.servicio.Find(id);
                    servicios.fecha_baja = DateTime.Now;

                    ctx.SaveChanges();
                }
            }
            catch (Exception E)
            {
                throw E;
            }
        }


        public List<servicio> Listar()
        {
            var servicios = new List<servicio>();
            try
            {
                using (var ctx = new SGEIContext())

                    servicios = ctx.servicio
                        .Where(x => x.fecha_baja == null)
                        .OrderBy(x => x.nombre)
                        .ToList();
            }
            catch (Exception E)
            {

                throw E;
            }
            return servicios;
        }

        public servicio Obtener(int? id)
        {
            var servicios = new servicio();
            try
            {
                using (var ctx = new SGEIContext())

                    servicios = ctx.servicio.Where(x => x.id_servicio == id)
                                                .SingleOrDefault();

            }
            catch (Exception E)
            {
                throw E;
            }
            return servicios;
        }

        public void Guardar(servicio servicios)
        {
            try
            {
                using (var ctx = new SGEIContext())
                {
                    if (servicios.id_servicio > 0) //Registro que ya existe
                    {
                        ctx.Entry(servicios).State = EntityState.Modified;
                    }
                    else // Registro que es nuevo
                    {
                        ctx.Entry(servicios).State = EntityState.Added;
                    }
                    ctx.SaveChanges();
                }
            }
            catch (Exception E)
            {
                throw E;
            }
        }
    }
}
