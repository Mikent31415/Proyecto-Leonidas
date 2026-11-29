namespace ArchivosLeonida.Estructuras
{
    public class PilaConBicola<T>
    {
        private readonly Bicola<T> bicola = new Bicola<T>();

        public int Cantidad => bicola.Cantidad;
        public bool EstaVacia() => bicola.EstaVacia();
        public void Apilar(T dato) => bicola.InsertarFrente(dato);
        public T Desapilar() => bicola.EliminarFrente();
        public T Cima() => bicola.VerFrente();
        public void Limpiar() => bicola.Limpiar();
        public string ObtenerRepresentacion(string separador = "\r\n") => bicola.ObtenerRepresentacion(separador);
    }
}
