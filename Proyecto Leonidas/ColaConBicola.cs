namespace ArchivosLeonida.Estructuras
{
    public class ColaConBicola<T>
    {
        private readonly Bicola<T> bicola = new Bicola<T>();

        public int Cantidad => bicola.Cantidad;
        public bool EstaVacia() => bicola.EstaVacia();
        public void Encolar(T dato) => bicola.InsertarFinal(dato);
        public T Desencolar() => bicola.EliminarFrente();
        public T Frente() => bicola.VerFrente();
        public void Limpiar() => bicola.Limpiar();
        public string ObtenerRepresentacion(string separador = "\r\n") => bicola.ObtenerRepresentacion(separador);
    }
}
