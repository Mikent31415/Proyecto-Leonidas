using System;
using System.Drawing;

namespace ArchivosLeonida.Modelos
{
    public class Pagina : IDisposable
    {
        public int Numero { get; set; }
        public Image? Imagen { get; set; }
        public string Descripcion { get; set; }

        public Pagina(int numero, Image? imagen, string descripcion)
        {
            Numero = numero;
            Imagen = imagen;
            Descripcion = descripcion;
        }

        public void Dispose()
        {
            Imagen?.Dispose();
        }
    }
}
