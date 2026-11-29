namespace ArchivosLeonida.Modelos
{
    public class Registro
    {
        public int Id { get; set; }
        public int Canal { get; set; }
        public string Operacion { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;

        public override string ToString()
        {
            string preview = Payload.Length > 35
                ? Payload.Substring(0, 35) + $"... [{Payload.Length} chars]"
                : Payload;

            return $"ID: {Id:D3} | Canal: {Canal} | Op: {Operacion,-8} | Payload: {preview}";
        }
    }
}
