using ArchivosLeonida.Estructuras;
using ArchivosLeonida.Logica;
using ArchivosLeonida.Modelos;
using ArchivosLeonida.UI;
using Proyecto_Leonidas;
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Proyecto_Leonidas
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }
    }
}
// Archivo: ProcesadorFases.cs
namespace ArchivosLeonida.Logica
{
    public static class ProcesadorFases
    {
        // FASE 1: FileReader(ruta) -> string
        public static string FileReader(string ruta)
        {
            if (!File.Exists(ruta))
                throw new FileNotFoundException("No se encontró el archivo transmisiones.txt.", ruta);

            return File.ReadAllText(ruta, Encoding.UTF8);
        }

        public static string GenerarVistaPreviaArchivo(string contenido, int maxLineas = 40, int maxCharsLinea = 80)
        {
            StringBuilder sb = new StringBuilder();
            using StringReader reader = new StringReader(contenido);
            string? linea;
            int contador = 0;

            while ((linea = reader.ReadLine()) != null)
            {
                contador++;
                if (contador <= maxLineas)
                {
                    string corta = linea.Length > maxCharsLinea
                        ? linea.Substring(0, maxCharsLinea) + $"... [Total: {linea.Length} chars]"
                        : linea;
                    sb.AppendLine($"L{contador:D3}: {corta}");
                }
            }

            if (contador > maxLineas)
                sb.AppendLine($"... ({contador - maxLineas} líneas adicionales omitidas en vista previa)");

            return sb.ToString();
        }

        // FASE 2: ChannelEnqueuer(contenido) -> (canal1, canal2, canal3)
        public static (ColaConBicola<Registro> canal1, ColaConBicola<Registro> canal2, ColaConBicola<Registro> canal3) ChannelEnqueuer(string contenido)
        {
            var canal1 = new ColaConBicola<Registro>();
            var canal2 = new ColaConBicola<Registro>();
            var canal3 = new ColaConBicola<Registro>();

            using StringReader reader = new StringReader(contenido);
            string? linea;

            while ((linea = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;

                Registro? reg = ParsearLineaConPila(linea);
                if (reg == null) continue;

                switch (reg.Canal)
                {
                    case 1: canal1.Encolar(reg); break;
                    case 2: canal2.Encolar(reg); break;
                    case 3: canal3.Encolar(reg); break;
                }
            }

            return (canal1, canal2, canal3);
        }

        private static Registro? ParsearLineaConPila(string linea)
        {
            PilaConBicola<char> pilaDelimitadores = new PilaConBicola<char>();
            StringBuilder buffer = new StringBuilder();
            Registro registro = new Registro();
            bool leyendoCampo = false;

            for (int i = 0; i < linea.Length; i++)
            {
                char c = linea[i];

                if (!leyendoCampo)
                {
                    if (c == '(' || c == '[' || c == '<' || c == '{')
                    {
                        pilaDelimitadores.Apilar(c);
                        buffer.Clear();
                        leyendoCampo = true;
                    }
                }
                else
                {
                    char apertura = pilaDelimitadores.Cima();
                    bool esCierreValido =
                        (apertura == '(' && c == ')') ||
                        (apertura == '[' && c == ']') ||
                        (apertura == '<' && c == '>') ||
                        (apertura == '{' && c == '}');

                    if (esCierreValido)
                    {
                        pilaDelimitadores.Desapilar();
                        string valor = buffer.ToString().Trim();

                        switch (apertura)
                        {
                            case '(':
                                if (int.TryParse(valor, out int id)) registro.Id = id;
                                break;
                            case '[':
                                if (int.TryParse(valor, out int canal)) registro.Canal = canal;
                                break;
                            case '<':
                                registro.Operacion = valor.ToUpperInvariant();
                                break;
                            case '{':
                                registro.Payload = valor;
                                break;
                        }

                        leyendoCampo = false;
                    }
                    else
                    {
                        buffer.Append(c);
                    }
                }
            }

            return string.IsNullOrEmpty(registro.Operacion) ? null : registro;
        }

        // FASE 3: RoundRobinSimulator(canal1, canal2, canal3) -> (colaGuardado, colaEliminados)
        public static (ColaConBicola<Registro> colaGuardado, ColaConBicola<Registro> colaEliminados) RoundRobinSimulator(
            ColaConBicola<Registro> canal1,
            ColaConBicola<Registro> canal2,
            ColaConBicola<Registro> canal3)
        {
            var colaGuardado = new ColaConBicola<Registro>();
            var colaEliminados = new ColaConBicola<Registro>();

            while (!canal1.EstaVacia() || !canal2.EstaVacia() || !canal3.EstaVacia())
            {
                // Turno estricto de 1 registro por canal: 1 -> 2 -> 3
                if (!canal1.EstaVacia())
                    ProcesarRegistroEnMaquina(canal1.Desencolar(), colaGuardado, colaEliminados);

                if (!canal2.EstaVacia())
                    ProcesarRegistroEnMaquina(canal2.Desencolar(), colaGuardado, colaEliminados);

                if (!canal3.EstaVacia())
                    ProcesarRegistroEnMaquina(canal3.Desencolar(), colaGuardado, colaEliminados);
            }

            return (colaGuardado, colaEliminados);
        }

        private static void ProcesarRegistroEnMaquina(
            Registro reg,
            ColaConBicola<Registro> colaGuardado,
            ColaConBicola<Registro> colaEliminados)
        {
            switch (reg.Operacion)
            {
                case "AUDIO":
                case "IMAGEN":
                case "TEXTO":
                    colaGuardado.Encolar(reg);
                    break;

                case "DESTRUIR":
                    colaEliminados.Encolar(reg);
                    break;

                case "INVERTIR":
                    InvertirColaConPila(colaGuardado);
                    // El registro INVERTIR se descarta tras invertir colaGuardado
                    break;
            }
        }

        private static void InvertirColaConPila(ColaConBicola<Registro> cola)
        {
            PilaConBicola<Registro> pilaAux = new PilaConBicola<Registro>();

            while (!cola.EstaVacia())
                pilaAux.Apilar(cola.Desencolar());

            while (!pilaAux.EstaVacia())
                cola.Encolar(pilaAux.Desapilar());
        }

        // FASE 4: Destroyer(colaEliminados) -> string
        public static string Destroyer(ColaConBicola<Registro> colaEliminados)
        {
            if (colaEliminados.EstaVacia())
                return "No había registros pendientes en colaEliminados.";

            StringBuilder reporte = new StringBuilder();
            reporte.AppendLine("=== REPORTE DE REGISTROS DESTRUIDOS ===");
            int total = 0;

            while (!colaEliminados.EstaVacia())
            {
                Registro eliminado = colaEliminados.Desencolar();
                total++;
                reporte.AppendLine($"[{total:D2}] {eliminado}");
            }

            reporte.AppendLine($"Total purgado definitivamente: {total} registro(s).");
            return reporte.ToString();
        }

        // FASE 5: StoryBuilder(colaGuardado) -> (Bicola<Pagina>, audioBase64)
        public static (Bicola<Pagina> paginas, string audioBase64) StoryBuilder(ColaConBicola<Registro> colaGuardado)
        {
            Bicola<Pagina> bicolaPaginas = new Bicola<Pagina>();
            Image? imagenActual = null;
            string audioBase64 = string.Empty;
            int numeroPagina = 1;

            while (!colaGuardado.EstaVacia())
            {
                Registro reg = colaGuardado.Desencolar();

                switch (reg.Operacion)
                {
                    case "AUDIO":
                        audioBase64 = reg.Payload;
                        break;

                    case "IMAGEN":
                        imagenActual = DecodificarImagenBase64(reg.Payload);
                        break;

                    case "TEXTO":
                        string textoDesencriptado = InvertirTextoConPila(reg.Payload);
                        // Se clona la imagen vigente para que cada página conserve su propia instancia segura
                        Image? copiaImagen = imagenActual != null ? new Bitmap(imagenActual) : null;
                        bicolaPaginas.InsertarFinal(new Pagina(numeroPagina++, copiaImagen, textoDesencriptado));
                        break;
                }
            }

            imagenActual?.Dispose();
            return (bicolaPaginas, audioBase64);
        }

        private static string InvertirTextoConPila(string textoEncriptado)
        {
            PilaConBicola<char> pila = new PilaConBicola<char>();
            for (int i = 0; i < textoEncriptado.Length; i++)
                pila.Apilar(textoEncriptado[i]);

            StringBuilder sb = new StringBuilder(textoEncriptado.Length);
            while (!pila.EstaVacia())
                sb.Append(pila.Desapilar());

            return sb.ToString();
        }

        private static Image? DecodificarImagenBase64(string base64)
        {
            if (string.IsNullOrWhiteSpace(base64)) return null;

            // Limpia posible encabezado data:image/...;base64,
            int coma = base64.IndexOf(',');
            string limpio = coma >= 0 ? base64.Substring(coma + 1) : base64;

            byte[] bytes = Convert.FromBase64String(limpio);
            using MemoryStream ms = new MemoryStream(bytes);
            using Image temp = Image.FromStream(ms);
            return new Bitmap(temp);
        }
    }
}

// ============================================================================
// INTERFAZ GRÁFICA (PORTADA + PIPELINE FASES 1-5 + CARRUSEL FASE 6)
// ============================================================================

// Archivo: FormPortada.cs
namespace ArchivosLeonida.UI
{
    public class FormPortada : Form
    {
        public FormPortada()
        {
            Text = "Archivos Leonida - Portada";
            Size = new Size(720, 460);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Label lblTitulo = new Label
            {
                Text = "ARCHIVOS LEONIDA\nSistema de Recuperación de Transmisiones",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 210, 255),
                AutoSize = false,
                Size = new Size(660, 80),
                Location = new Point(20, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblIntegrantes = new Label
            {
                Text = "INTEGRANTES DEL EQUIPO:\n\n" +
                       "1. Miguel Narváez  —  C.I: V-32.021.785\n" +
                       "2. Alexander Mata  —  C.I: V-32.893.207",
                Font = new Font("Segoe UI", 12, FontStyle.Regular),
                ForeColor = Color.Gainsboro,
                AutoSize = false,
                Size = new Size(660, 150),
                Location = new Point(20, 135),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Button btnIniciar = new Button
            {
                Text = "Iniciar Sistema (Fases 1 - 6)",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Size = new Size(280, 48),
                Location = new Point(210, 320),
                BackColor = Color.FromArgb(0, 140, 210),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnIniciar.FlatAppearance.BorderSize = 0;
            btnIniciar.Click += (s, e) =>
            {
                Hide();
                using FormPrincipal principal = new FormPrincipal();
                principal.ShowDialog();
                Close();
            };

            Controls.Add(lblTitulo);
            Controls.Add(lblIntegrantes);
            Controls.Add(btnIniciar);
        }
    }
}

// Archivo: FormPrincipal.cs
namespace ArchivosLeonida.UI
{
    public class FormPrincipal : Form
    {
        private string contenidoCrudo = string.Empty;
        private ColaConBicola<Registro>? canal1;
        private ColaConBicola<Registro>? canal2;
        private ColaConBicola<Registro>? canal3;
        private ColaConBicola<Registro>? colaGuardado;
        private ColaConBicola<Registro>? colaEliminados;

        private Button btnFase1 = null!;
        private Button btnFase2 = null!;
        private Button btnFase3 = null!;
        private Button btnFase4 = null!;
        private Button btnFase5y6 = null!;
        private TextBox txtConsola = null!;
        private Label lblEstado = null!;

        public FormPrincipal()
        {
            InicializarComponentes();
        }

        private void InicializarComponentes()
        {
            Text = "Archivos Leonida - Procesamiento de Fases (1 a 5)";
            Size = new Size(980, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(28, 30, 36);
            ForeColor = Color.White;

            lblEstado = new Label
            {
                Text = "Estado: Esperando carga de transmisiones.txt (Fase 1).",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(130, 220, 255),
                Location = new Point(20, 15),
                Size = new Size(920, 25)
            };

            btnFase1 = CrearBoton("Fase 1: Leer Archivo", 20, 50, true);
            btnFase2 = CrearBoton("Fase 2: Encolar Canales", 205, 50, false);
            btnFase3 = CrearBoton("Fase 3: Round-Robin", 390, 50, false);
            btnFase4 = CrearBoton("Fase 4: Destroyer", 575, 50, false);
            btnFase5y6 = CrearBoton("Fase 5 y 6: Historia y Carrusel", 760, 50, false);

            btnFase1.Click += BtnFase1_Click;
            btnFase2.Click += BtnFase2_Click;
            btnFase3.Click += BtnFase3_Click;
            btnFase4.Click += BtnFase4_Click;
            btnFase5y6.Click += BtnFase5y6_Click;

            txtConsola = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = new Font("Consolas", 10),
                BackColor = Color.FromArgb(18, 20, 24),
                ForeColor = Color.FromArgb(220, 230, 240),
                Location = new Point(20, 105),
                Size = new Size(920, 485)
            };

            Controls.AddRange(new Control[] { lblEstado, btnFase1, btnFase2, btnFase3, btnFase4, btnFase5y6, txtConsola });
        }

        private Button CrearBoton(string texto, int x, int y, bool habilitado)
        {
            Button btn = new Button
            {
                Text = texto,
                Location = new Point(x, y),
                Size = new Size(180, 40),
                Enabled = habilitado,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                BackColor = habilitado ? Color.FromArgb(0, 130, 200) : Color.FromArgb(60, 65, 75),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void ActivarBoton(Button btn, bool estado)
        {
            btn.Enabled = estado;
            btn.BackColor = estado ? Color.FromArgb(0, 130, 200) : Color.FromArgb(60, 65, 75);
        }

        private void BtnFase1_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog ofd = new OpenFileDialog
            {
                Title = "Seleccionar archivo transmisiones.txt",
                Filter = "Archivos de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            try
            {
                contenidoCrudo = ProcesadorFases.FileReader(ofd.FileName);
                txtConsola.Text = "=== FASE 1: VISTA PREVIA DE TRANSMISIONES.TXT ===\r\n\r\n" +
                                  ProcesadorFases.GenerarVistaPreviaArchivo(contenidoCrudo);

                lblEstado.Text = $"Fase 1 completada ({contenidoCrudo.Length} caracteres cargados).";
                ActivarBoton(btnFase2, true);
                ActivarBoton(btnFase3, false);
                ActivarBoton(btnFase4, false);
                ActivarBoton(btnFase5y6, false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error en Fase 1: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFase2_Click(object? sender, EventArgs e)
        {
            try
            {
                (canal1, canal2, canal3) = ProcesadorFases.ChannelEnqueuer(contenidoCrudo);

                txtConsola.Text =
                    $"=== FASE 2: COLAS DE CANALES (SIN EXTRAER ELEMENTOS) ===\r\n\r\n" +
                    $"--- CANAL 1 ({canal1.Cantidad} registros) ---\r\n{canal1.ObtenerRepresentacion()}\r\n\r\n" +
                    $"--- CANAL 2 ({canal2.Cantidad} registros) ---\r\n{canal2.ObtenerRepresentacion()}\r\n\r\n" +
                    $"--- CANAL 3 ({canal3.Cantidad} registros) ---\r\n{canal3.ObtenerRepresentacion()}";

                lblEstado.Text = "Fase 2 completada: Registros clasificados en los 3 canales.";
                ActivarBoton(btnFase2, false);
                ActivarBoton(btnFase3, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error en Fase 2: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFase3_Click(object? sender, EventArgs e)
        {
            if (canal1 == null || canal2 == null || canal3 == null) return;

            try
            {
                (colaGuardado, colaEliminados) = ProcesadorFases.RoundRobinSimulator(canal1, canal2, canal3);

                txtConsola.Text =
                    $"=== FASE 3: RESULTADO SIMULACIÓN ROUND-ROBIN ===\r\n\r\n" +
                    $"--- COLA DE GUARDADO ({colaGuardado.Cantidad} registros) ---\r\n{colaGuardado.ObtenerRepresentacion()}\r\n\r\n" +
                    $"--- COLA DE ELIMINADOS PENDIENTES ({colaEliminados.Cantidad} registros) ---\r\n{colaEliminados.ObtenerRepresentacion()}";

                lblEstado.Text = "Fase 3 completada: Turnos Round-Robin ejecutados.";
                ActivarBoton(btnFase3, false);
                ActivarBoton(btnFase4, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error en Fase 3: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFase4_Click(object? sender, EventArgs e)
        {
            if (colaEliminados == null) return;

            // Primero se muestran los registros en colaEliminados antes de confirmar
            txtConsola.Text =
                $"=== FASE 4: REGISTROS MARCADOS PARA DESTRUCCIÓN ({colaEliminados.Cantidad}) ===\r\n\r\n" +
                colaEliminados.ObtenerRepresentacion();

            DialogResult confirmacion = MessageBox.Show(
                $"Se encontraron {colaEliminados.Cantidad} registro(s) en colaEliminados.\n¿Desea confirmar y ejecutar la destrucción definitiva?",
                "Confirmación Destroyer (Fase 4)",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmacion == DialogResult.Yes)
            {
                string reporte = ProcesadorFases.Destroyer(colaEliminados);
                txtConsola.Text = reporte;
                lblEstado.Text = "Fase 4 completada: colaEliminados purgada.";
                ActivarBoton(btnFase4, false);
                ActivarBoton(btnFase5y6, true);
            }
            else
            {
                lblEstado.Text = "Fase 4 en espera: El usuario canceló la destrucción.";
            }
        }

        private void BtnFase5y6_Click(object? sender, EventArgs e)
        {
            if (colaGuardado == null) return;

            try
            {
                var (bicolaPaginas, audioBase64) = ProcesadorFases.StoryBuilder(colaGuardado);

                if (bicolaPaginas.EstaVacia())
                {
                    MessageBox.Show("No se generaron páginas de texto para mostrar en el carrusel.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                lblEstado.Text = $"Fase 5 completada ({bicolaPaginas.Cantidad} páginas construidas). Abriendo Carrusel...";
                ActivarBoton(btnFase5y6, false);

                using FormCarrusel carrusel = new FormCarrusel(bicolaPaginas, audioBase64);
                carrusel.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error en Fase 5/6: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

// Archivo: FormCarrusel.cs (FASE 6: Carrusel con rotación directa de Bicola + Audio en bucle)
namespace ArchivosLeonida.UI
{
    public class FormCarrusel : Form
    {
        private readonly Bicola<Pagina> bicolaPaginas;
        private readonly string audioBase64;
        private string? aliasAudio;
        private string? archivoAudioTemporal;
        private bool audioAbierto;

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        private static extern int mciSendString(string command, StringBuilder? returnValue, int returnLength, IntPtr callback);

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

        private Label lblIndicadorPagina = null!;
        private Label lblEstadoAudio = null!;
        private PictureBox picImagen = null!;
        private TextBox txtDescripcion = null!;
        private Button btnAnterior = null!;
        private Button btnSiguiente = null!;

        public FormCarrusel(Bicola<Pagina> bicolaPaginas, string audioBase64)
        {
            this.bicolaPaginas = bicolaPaginas;
            this.audioBase64 = audioBase64;
            KeyPreview = true; // Permite capturar flechas izquierda/derecha sin importar el control enfocado

            InicializarComponentes();
            IniciarAudioEnBucle();
            MostrarPaginaFrente();
        }

        private void InicializarComponentes()
        {
            Text = "Archivos Leonida - Visor de Historia (Fase 6: Carrusel)";
            Size = new Size(860, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(20, 22, 28);
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            lblIndicadorPagina = new Label
            {
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 210, 255),
                Location = new Point(20, 15),
                Size = new Size(800, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            lblEstadoAudio = new Label
            {
                Text = "Audio: verificando...",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Gainsboro,
                Location = new Point(20, 42),
                Size = new Size(800, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };

            picImagen = new PictureBox
            {
                Location = new Point(80, 65),
                Size = new Size(680, 360),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(12, 14, 18),
                BorderStyle = BorderStyle.FixedSingle
            };

            txtDescripcion = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(30, 33, 42),
                ForeColor = Color.White,
                Location = new Point(80, 430),
                Size = new Size(680, 130)
            };

            btnAnterior = new Button
            {
                Text = "< Anterior (←)",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(200, 578),
                Size = new Size(180, 42),
                BackColor = Color.FromArgb(0, 130, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAnterior.FlatAppearance.BorderSize = 0;
            btnAnterior.Click += (s, e) => NavegarAnterior();

            btnSiguiente = new Button
            {
                Text = "Siguiente (→) >",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(460, 578),
                Size = new Size(180, 42),
                BackColor = Color.FromArgb(0, 130, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnSiguiente.FlatAppearance.BorderSize = 0;
            btnSiguiente.Click += (s, e) => NavegarSiguiente();

            Controls.AddRange(new Control[] { lblIndicadorPagina, lblEstadoAudio, picImagen, txtDescripcion, btnAnterior, btnSiguiente });

            KeyDown += FormCarrusel_KeyDown;
            FormClosing += FormCarrusel_FormClosing;
        }

        private void MostrarPaginaFrente()
        {
            if (bicolaPaginas.EstaVacia()) return;

            Pagina actual = bicolaPaginas.VerFrente();
            lblIndicadorPagina.Text = $"Página #{actual.Numero} de {bicolaPaginas.Cantidad}";
            picImagen.Image = actual.Imagen;
            txtDescripcion.Text = actual.Descripcion;
        }

        // Rotación circular hacia adelante: EliminarFrente -> InsertarFinal -> VerFrente
        private void NavegarSiguiente()
        {
            if (bicolaPaginas.Cantidad <= 1) return;

            Pagina frente = bicolaPaginas.EliminarFrente();
            bicolaPaginas.InsertarFinal(frente);
            MostrarPaginaFrente();
        }

        // Rotación circular hacia atrás: EliminarFinal -> InsertarFrente -> VerFrente
        private void NavegarAnterior()
        {
            if (bicolaPaginas.Cantidad <= 1) return;

            Pagina final = bicolaPaginas.EliminarFinal();
            bicolaPaginas.InsertarFrente(final);
            MostrarPaginaFrente();
        }

        private void FormCarrusel_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Right)
            {
                NavegarSiguiente();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Left)
            {
                NavegarAnterior();
                e.Handled = true;
            }
        }

        private void IniciarAudioEnBucle()
        {
            if (string.IsNullOrWhiteSpace(audioBase64))
            {
                lblEstadoAudio.Text = "Audio no disponible: no se encontró un registro AUDIO.";
                return;
            }

            try
            {
                int coma = audioBase64.IndexOf(',');
                string limpio = (coma >= 0 ? audioBase64.Substring(coma + 1) : audioBase64).Trim();
                byte[] bytesAudio = Convert.FromBase64String(limpio);

                bool esMp3 = bytesAudio.Length >= 3 &&
                    bytesAudio[0] == (byte)'I' && bytesAudio[1] == (byte)'D' && bytesAudio[2] == (byte)'3';
                if (!esMp3)
                    throw new InvalidDataException("El contenido del registro AUDIO no tiene la firma ID3 de un archivo MP3.");

                aliasAudio = "LeonidasAudio" + Guid.NewGuid().ToString("N");
                archivoAudioTemporal = Path.Combine(Path.GetTempPath(), aliasAudio + ".mp3");
                File.WriteAllBytes(archivoAudioTemporal, bytesAudio);

                EjecutarComandoMci($"open \"{archivoAudioTemporal}\" type mpegvideo alias {aliasAudio}");
                audioAbierto = true;
                EjecutarComandoMci($"play {aliasAudio} repeat");
                lblEstadoAudio.Text = "Audio MP3 reproduciéndose en bucle.";
            }
            catch (Exception ex)
            {
                string detalleLimpieza = CerrarAudio();
                lblEstadoAudio.Text = $"No se pudo reproducir el MP3: {ex.Message}{detalleLimpieza}";
            }
        }

        private static void EjecutarComandoMci(string comando)
        {
            int codigoError = mciSendString(comando, null, 0, IntPtr.Zero);
            if (codigoError != 0)
            {
                StringBuilder mensaje = new StringBuilder(256);
                string detalle = mciGetErrorString(codigoError, mensaje, mensaje.Capacity)
                    ? mensaje.ToString()
                    : $"Código MCI {codigoError}.";
                throw new InvalidOperationException(detalle);
            }
        }

        private string CerrarAudio()
        {
            StringBuilder errores = new StringBuilder();
            if (aliasAudio != null && audioAbierto)
            {
                int errorDetener = mciSendString($"stop {aliasAudio}", null, 0, IntPtr.Zero);
                if (errorDetener != 0)
                    AgregarErrorMci(errores, errorDetener);

                int errorCerrar = mciSendString($"close {aliasAudio}", null, 0, IntPtr.Zero);
                if (errorCerrar != 0)
                    AgregarErrorMci(errores, errorCerrar);

                audioAbierto = false;
            }

            if (archivoAudioTemporal != null)
            {
                try
                {
                    File.Delete(archivoAudioTemporal);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    if (errores.Length > 0) errores.Append(' ');
                    errores.Append($"No se pudo eliminar el archivo temporal de audio: {ex.Message}");
                }

                archivoAudioTemporal = null;
            }

            aliasAudio = null;
            return errores.Length == 0 ? string.Empty : $" Error al liberar audio: {errores}";
        }

        private static void AgregarErrorMci(StringBuilder errores, int codigoError)
        {
            StringBuilder mensaje = new StringBuilder(256);
            string detalle = mciGetErrorString(codigoError, mensaje, mensaje.Capacity)
                ? mensaje.ToString()
                : $"Código MCI {codigoError}.";
            if (errores.Length > 0) errores.Append(' ');
            errores.Append(detalle);
        }

        private void FormCarrusel_FormClosing(object? sender, FormClosingEventArgs e)
        {
            string detalleLimpieza = CerrarAudio();
            if (!string.IsNullOrEmpty(detalleLimpieza))
                lblEstadoAudio.Text += detalleLimpieza;

            while (!bicolaPaginas.EstaVacia())
            {
                bicolaPaginas.EliminarFrente().Dispose();
            }
        }
    }
}
