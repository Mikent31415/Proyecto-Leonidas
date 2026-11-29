using System;
using System.Text;

namespace ArchivosLeonida.Estructuras
{
    public class Bicola<T>
    {
        private Nodo<T>? frente;
        private Nodo<T>? final;
        private int cantidad;

        public Bicola()
        {
            frente = null;
            final = null;
            cantidad = 0;
        }

        public int Cantidad => cantidad;

        public bool EstaVacia() => cantidad == 0;

        public void InsertarFrente(T dato)
        {
            Nodo<T> nuevo = new Nodo<T>(dato);
            if (EstaVacia())
            {
                frente = final = nuevo;
            }
            else
            {
                nuevo.Siguiente = frente;
                frente!.Anterior = nuevo;
                frente = nuevo;
            }
            cantidad++;
        }

        public void InsertarFinal(T dato)
        {
            Nodo<T> nuevo = new Nodo<T>(dato);
            if (EstaVacia())
            {
                frente = final = nuevo;
            }
            else
            {
                nuevo.Anterior = final;
                final!.Siguiente = nuevo;
                final = nuevo;
            }
            cantidad++;
        }

        public T EliminarFrente()
        {
            if (EstaVacia())
                throw new InvalidOperationException("La bicola está vacía.");

            T dato = frente!.Dato;
            frente = frente.Siguiente;

            if (frente == null)
                final = null;
            else
                frente.Anterior = null;

            cantidad--;
            return dato;
        }

        public T EliminarFinal()
        {
            if (EstaVacia())
                throw new InvalidOperationException("La bicola está vacía.");

            T dato = final!.Dato;
            final = final.Anterior;

            if (final == null)
                frente = null;
            else
                final.Siguiente = null;

            cantidad--;
            return dato;
        }

        public T VerFrente()
        {
            if (EstaVacia())
                throw new InvalidOperationException("La bicola está vacía.");
            return frente!.Dato;
        }

        public T VerFinal()
        {
            if (EstaVacia())
                throw new InvalidOperationException("La bicola está vacía.");
            return final!.Dato;
        }

        public void Limpiar()
        {
            frente = null;
            final = null;
            cantidad = 0;
        }

        public string ObtenerRepresentacion(string separador = "\r\n")
        {
            if (EstaVacia()) return "(Vacía)";

            StringBuilder sb = new StringBuilder();
            Nodo<T>? actual = frente;
            while (actual != null)
            {
                sb.Append(actual.Dato?.ToString());
                if (actual.Siguiente != null)
                    sb.Append(separador);
                actual = actual.Siguiente;
            }
            return sb.ToString();
        }
    }
}
