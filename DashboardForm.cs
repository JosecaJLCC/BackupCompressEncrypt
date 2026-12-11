using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BDPCompressEncrypt
{
    public class DashboardForm : Form
    {
        private TabControl tabControlPrincipal;
        private TabPage tabCifrar;
        private TabPage tabDescifrar;

        // Controles de Cifrado
        private TextBox txtOrigenCifrar, txtEncryptionKey;
        private Button btnExaminarCifrar, btnShowEncryptionKey, btnIniciarCifrado;
        private Panel panelDragDropCifrar;
        private Label lblDragCifrar;
        private ListBox listLogsCifrar;
        private string[]? archivosArrastradosCifrar = null;

        // Controles de Descifrado
        private TextBox txtOrigenDescifrar, txtPasswordDescifrado;
        private Button btnExaminarDescifrar, btnVerClaveDescifrar, btnIniciarDescifrado;
        private Panel panelDragDropDescifrar;
        private Label lblDragDescifrar;
        private ListBox listLogsDescifrado;
        private string[]? archivosArrastradosDescifrar = null;

        private System.Windows.Forms.Timer timerLogsServicio;
        private int ultimaCantidadLineasLog = 0;

        private bool claveCifradoVisible = false;
        private bool claveDescifradoVisible = false;

        private readonly Color AzulCorporativo = Color.FromArgb(14, 54, 90);

        public DashboardForm()
        {
            ConfigurarVentanaPrincipal();
            IniciarMonitorLogsServicio();
        }

        private static Image? CargarIcono(string nombre)
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, nombre);
            return File.Exists(ruta) ? Image.FromFile(ruta) : null;
        }

        private void ConfigurarVentanaPrincipal()
        {
            this.Text = "Cifrado y Descifrado BDP";
            this.Size = new Size(560, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            tabControlPrincipal = new TabControl() { Dock = DockStyle.Fill };
            tabControlPrincipal.SizeMode = TabSizeMode.Fixed;
            tabControlPrincipal.ItemSize = new Size(this.ClientSize.Width / 2 - 2, 32);

            ImageList tabIcons = new ImageList { ImageSize = new Size(20, 20) };
            var imgEnc = CargarIcono("Encrypted.png");
            var imgDec = CargarIcono("EncryptedOff.png");
            if (imgEnc != null) tabIcons.Images.Add(imgEnc);
            if (imgDec != null) tabIcons.Images.Add(imgDec);
            tabControlPrincipal.ImageList = tabIcons;

            tabCifrar = new TabPage("Cifrado (.bak / .zip)") { ImageIndex = imgEnc != null ? 0 : -1 };
            tabDescifrar = new TabPage("Descifrado (.enc / .zip)") { ImageIndex = imgDec != null ? 1 : -1 };

            ConstruirPestañaCifrado(tabCifrar);
            ConstruirPestañaDescifrado(tabDescifrar);

            tabControlPrincipal.TabPages.Add(tabCifrar);
            tabControlPrincipal.TabPages.Add(tabDescifrar);

            this.Controls.Add(tabControlPrincipal);
        }

        // ==========================================
        // MONITOR EN VIVO DEL LOG DEL SERVICIO WINDOWS
        // ==========================================
        private void IniciarMonitorLogsServicio()
        {
            RefrescarLogsDesdeServicio();
            timerLogsServicio = new System.Windows.Forms.Timer { Interval = 2000 };
            timerLogsServicio.Tick += (s, e) => RefrescarLogsDesdeServicio();
            timerLogsServicio.Start();
        }

        private void RefrescarLogsDesdeServicio()
        {
            try
            {
                if (!File.Exists(ColaArchivoHelper.RutaLog)) return;

                string[] lineas = File.ReadAllLines(ColaArchivoHelper.RutaLog);
                if (lineas.Length == ultimaCantidadLineasLog) return;

                ultimaCantidadLineasLog = lineas.Length;
                var ultimas = lineas.TakeLast(150).ToArray();

                listLogsCifrar.BeginUpdate();
                listLogsCifrar.Items.Clear();
                listLogsCifrar.Items.AddRange(ultimas);
                if (listLogsCifrar.Items.Count > 0)
                    listLogsCifrar.TopIndex = listLogsCifrar.Items.Count - 1;
                listLogsCifrar.EndUpdate();

                listLogsDescifrado.BeginUpdate();
                listLogsDescifrado.Items.Clear();
                listLogsDescifrado.Items.AddRange(ultimas);
                if (listLogsDescifrado.Items.Count > 0)
                    listLogsDescifrado.TopIndex = listLogsDescifrado.Items.Count - 1;
                listLogsDescifrado.EndUpdate();
            }
            catch { }
        }

        // ==========================================
        // PESTAÑA 1: CIFRADO SECUENCIAL (.bak / .zip -> .enc)
        // ==========================================
        private void ConstruirPestañaCifrado(TabPage tab)
        {
            AgregarLabel(tab, "Carpeta origen (procesa todos los .bak y .zip):", 20, 20);
            txtOrigenCifrar = new TextBox()
            {
                Width = 340,
                Location = new Point(20, 42),
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = AzulCorporativo,
                PlaceholderText = "Seleccione una carpeta o arrastre archivos abajo"
            };
            txtOrigenCifrar.TextChanged += (s, e) =>
            {
                if (!txtOrigenCifrar.Text.StartsWith("[Archivos arrastrados:"))
                {
                    archivosArrastradosCifrar = null;
                    lblDragCifrar.Text = "📥 Arrastre y suelte sus archivos .bak o .zip aquí";
                }
            };

            btnExaminarCifrar = CrearBotonExaminar(new Point(380, 39), BtnExaminarCifrar_Click);

            panelDragDropCifrar = new Panel()
            {
                Location = new Point(20, 82),
                Size = new Size(500, 85),
                BackColor = Color.FromArgb(240, 240, 240),
                BorderStyle = BorderStyle.FixedSingle,
                AllowDrop = true
            };
            lblDragCifrar = new Label()
            {
                Text = "📥 Arrastre y suelte sus archivos .bak o .zip aquí",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                ForeColor = AzulCorporativo
            };
            panelDragDropCifrar.Controls.Add(lblDragCifrar);
            panelDragDropCifrar.DragEnter += PanelDragDropCifrar_DragEnter;
            panelDragDropCifrar.DragDrop += PanelDragDropCifrar_DragDrop;
            lblDragCifrar.DragEnter += PanelDragDropCifrar_DragEnter;
            lblDragCifrar.DragDrop += PanelDragDropCifrar_DragDrop;

            AgregarLabel(tab, "Clave de cifrado AES-256:", 20, 185);
            txtEncryptionKey = new TextBox()
            {
                Location = new Point(20, 207),
                Width = 500,
                PasswordChar = '•',
                PlaceholderText = "Ingrese la clave AES-256",
                ForeColor = AzulCorporativo
            };
            btnShowEncryptionKey = CrearBotonOjo(txtEncryptionKey, BtnShowEncryptionKey_Click);

            btnIniciarCifrado = new Button()
            {
                Text = "   ENCOLAR CIFRADO EN SEGUNDO PLANO",
                Location = new Point(20, 255),
                Size = new Size(500, 45),
                BackColor = AzulCorporativo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleCenter,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                FlatStyle = FlatStyle.Flat
            };
            var imgKey = CargarIcono("Key.png");
            if (imgKey != null) btnIniciarCifrado.Image = new Bitmap(imgKey, new Size(20, 20));
            btnIniciarCifrado.Click += BtnIniciarCifrado_Click;

            listLogsCifrar = new ListBox()
            {
                Location = new Point(20, 315),
                Size = new Size(500, 280),
                BackColor = Color.Black,
                ForeColor = Color.Lime,
                Font = new Font("Consolas", 9),
                HorizontalScrollbar = true
            };
            listLogsCifrar.Items.Add($"[{DateTime.Now:HH:mm:ss}] Listo. Seleccione una carpeta o arrastre archivos .bak / .zip");

            tab.Controls.AddRange(new Control[]
            {
                txtOrigenCifrar, btnExaminarCifrar, panelDragDropCifrar,
                txtEncryptionKey, btnIniciarCifrado, listLogsCifrar
            });
        }

        private void BtnIniciarCifrado_Click(object? sender, EventArgs e)
        {
            string password = txtEncryptionKey.Text;
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Debe ingresar una contraseña AES-256.", "Contraseña faltante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> archivosEspecificos = new();
            string? carpetaObjetivo = null;

            if (archivosArrastradosCifrar != null && archivosArrastradosCifrar.Length > 0)
            {
                archivosEspecificos = archivosArrastradosCifrar.Where(File.Exists).ToList();
                if (archivosEspecificos.Count == 0)
                {
                    MessageBox.Show("Los archivos arrastrados ya no existen en la ruta original.", "Sin archivos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                carpetaObjetivo = txtOrigenCifrar.Text.Trim();
                if (string.IsNullOrWhiteSpace(carpetaObjetivo) || !Directory.Exists(carpetaObjetivo))
                {
                    MessageBox.Show("Seleccione una carpeta válida o arrastre archivos .bak / .zip.", "Origen faltante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                bool hayArchivos = Directory.GetFiles(carpetaObjetivo, "*.*", SearchOption.TopDirectoryOnly)
                    .Any(f => f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
                              f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

                if (!hayArchivos)
                {
                    MessageBox.Show("No se encontraron archivos .bak ni .zip en la carpeta seleccionada.", "Sin archivos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            var tarea = new TareaManual
            {
                TipoOperacion = "CIFRAR",
                CarpetaObjetivo = carpetaObjetivo,
                ArchivosEspecificos = archivosEspecificos,
                ClaveProtegidaDpapi = ColaArchivoHelper.ProtegerClave(password)
            };

            ColaArchivoHelper.EncolarTarea(tarea);
            RefrescarLogsDesdeServicio();

            txtEncryptionKey.Clear();
            archivosArrastradosCifrar = null;
            lblDragCifrar.Text = "📥 Arrastre y suelte sus archivos .bak o .zip aquí";
            if (txtOrigenCifrar.Text.StartsWith("[Archivos arrastrados:")) txtOrigenCifrar.Clear();

            MessageBox.Show(
                $"Orden [{tarea.Id}] enviada al Servicio de Windows.\n\nLos archivos se cifrarán secuencialmente en segundo plano. Ya puedes cerrar esta ventana o tu sesión RDP.",
                "Proceso en segundo plano",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ==========================================
        // PESTAÑA 2: DESCIFRADO SECUENCIAL (.enc / .zip -> .bak)
        // ==========================================
        private void ConstruirPestañaDescifrado(TabPage tab)
        {
            AgregarLabel(tab, "Carpeta origen (procesa todos los .enc y .zip):", 20, 20);
            txtOrigenDescifrar = new TextBox()
            {
                Width = 340,
                Location = new Point(20, 42),
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = AzulCorporativo,
                PlaceholderText = "Seleccione una carpeta o arrastre archivos abajo"
            };
            txtOrigenDescifrar.TextChanged += (s, e) =>
            {
                if (!txtOrigenDescifrar.Text.StartsWith("[Archivos arrastrados:"))
                {
                    archivosArrastradosDescifrar = null;
                    lblDragDescifrar.Text = "📥 Arrastre y suelte sus archivos .enc o .zip aquí";
                }
            };

            btnExaminarDescifrar = CrearBotonExaminar(new Point(380, 39), BtnExaminarDescifrar_Click);

            panelDragDropDescifrar = new Panel()
            {
                Location = new Point(20, 82),
                Size = new Size(500, 85),
                BackColor = Color.FromArgb(240, 240, 240),
                BorderStyle = BorderStyle.FixedSingle,
                AllowDrop = true
            };
            lblDragDescifrar = new Label()
            {
                Text = "📥 Arrastre y suelte sus archivos .enc o .zip aquí",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                ForeColor = AzulCorporativo
            };
            panelDragDropDescifrar.Controls.Add(lblDragDescifrar);
            panelDragDropDescifrar.DragEnter += PanelDragDropDescifrar_DragEnter;
            panelDragDropDescifrar.DragDrop += PanelDragDropDescifrar_DragDrop;
            lblDragDescifrar.DragEnter += PanelDragDropDescifrar_DragEnter;
            lblDragDescifrar.DragDrop += PanelDragDropDescifrar_DragDrop;

            AgregarLabel(tab, "Contraseña AES-256 (requerida si hay archivos .enc):", 20, 185);
            txtPasswordDescifrado = new TextBox()
            {
                Location = new Point(20, 207),
                Width = 500,
                PasswordChar = '•',
                Text = "",
                PlaceholderText = "Clave AES-256",
                ForeColor = AzulCorporativo
            };
            btnVerClaveDescifrar = CrearBotonOjo(txtPasswordDescifrado, BtnVerClaveDescifrar_Click);

            btnIniciarDescifrado = new Button()
            {
                Text = "   ENCOLAR DESCIFRADO EN SEGUNDO PLANO",
                Location = new Point(20, 255),
                Size = new Size(500, 45),
                BackColor = AzulCorporativo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleCenter,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                FlatStyle = FlatStyle.Flat
            };
            var imgKeyOff = CargarIcono("KeyOff.png");
            if (imgKeyOff != null) btnIniciarDescifrado.Image = new Bitmap(imgKeyOff, new Size(20, 20));
            btnIniciarDescifrado.Click += BtnIniciarDescifrado_Click;

            listLogsDescifrado = new ListBox()
            {
                Location = new Point(20, 315),
                Size = new Size(500, 280),
                BackColor = Color.Black,
                ForeColor = Color.Lime,
                Font = new Font("Consolas", 9),
                HorizontalScrollbar = true
            };
            listLogsDescifrado.Items.Add($"[{DateTime.Now:HH:mm:ss}] Listo. Seleccione una carpeta o arrastre archivos .enc / .zip");

            tab.Controls.AddRange(new Control[]
            {
                txtOrigenDescifrar, btnExaminarDescifrar, panelDragDropDescifrar,
                txtPasswordDescifrado, btnIniciarDescifrado, listLogsDescifrado
            });
        }

        private void BtnIniciarDescifrado_Click(object? sender, EventArgs e)
        {
            string password = txtPasswordDescifrado.Text;
            List<string> archivosEspecificos = new();
            string? carpetaObjetivo = null;

            if (archivosArrastradosDescifrar != null && archivosArrastradosDescifrar.Length > 0)
            {
                archivosEspecificos = archivosArrastradosDescifrar.Where(File.Exists).ToList();
                if (archivosEspecificos.Count == 0)
                {
                    MessageBox.Show("Los archivos arrastrados ya no existen en la ruta original.", "Sin archivos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                carpetaObjetivo = txtOrigenDescifrar.Text.Trim();
                if (string.IsNullOrWhiteSpace(carpetaObjetivo) || !Directory.Exists(carpetaObjetivo))
                {
                    MessageBox.Show("Seleccione una carpeta válida o arrastre archivos .enc / .zip.", "Origen faltante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                archivosEspecificos = Directory.GetFiles(carpetaObjetivo, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWith(".enc", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f)
                    .ToList();

                if (archivosEspecificos.Count == 0)
                {
                    MessageBox.Show("No se encontraron archivos .enc ni .zip en la carpeta seleccionada.", "Sin archivos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                archivosEspecificos.Clear(); // El servicio escaneará la carpeta completa
            }

            bool hayEnc = archivosEspecificos.Count > 0
                ? archivosEspecificos.Any(f => f.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
                : Directory.GetFiles(carpetaObjetivo!, "*.enc", SearchOption.TopDirectoryOnly).Length > 0;

            if (hayEnc && string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Ingrese la contraseña AES-256 para descifrar los archivos .enc.", "Contraseña requerida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var tarea = new TareaManual
            {
                TipoOperacion = "DESCIFRAR",
                CarpetaObjetivo = carpetaObjetivo,
                ArchivosEspecificos = archivosEspecificos,
                ClaveProtegidaDpapi = string.IsNullOrWhiteSpace(password) ? "" : ColaArchivoHelper.ProtegerClave(password)
            };

            ColaArchivoHelper.EncolarTarea(tarea);
            RefrescarLogsDesdeServicio();

            txtPasswordDescifrado.Clear();
            archivosArrastradosDescifrar = null;
            lblDragDescifrar.Text = "📥 Arrastre y suelte sus archivos .enc o .zip aquí";
            if (txtOrigenDescifrar.Text.StartsWith("[Archivos arrastrados:")) txtOrigenDescifrar.Clear();

            MessageBox.Show(
                $"Orden [{tarea.Id}] enviada al Servicio de Windows.\n\nLos archivos se restaurarán secuencialmente en segundo plano. Ya puedes cerrar esta ventana o tu sesión RDP.",
                "Proceso en segundo plano",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ==========================================
        // EVENTOS DE DRAG & DROP Y EXPLORADORES
        // ==========================================
        private void PanelDragDropCifrar_DragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void PanelDragDropCifrar_DragDrop(object? sender, DragEventArgs e)
        {
            string[]? archivos = (string[]?)e.Data?.GetData(DataFormats.FileDrop);
            if (archivos == null || archivos.Length == 0) return;

            string[] validos = archivos
                .Where(f => File.Exists(f) &&
                           (f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            if (validos.Length == 0)
            {
                MessageBox.Show("Solo se permiten archivos con extensión .bak o .zip en esta pestaña.", "Archivo no compatible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            archivosArrastradosCifrar = validos;
            txtOrigenCifrar.Text = validos.Length == 1
                ? $"[Archivos arrastrados: {Path.GetFileName(validos[0])}]"
                : $"[Archivos arrastrados: {validos.Length} archivo(s)]";
            lblDragCifrar.Text = $"✅ {validos.Length} archivo(s) listo(s) para cifrar";
        }

        private void PanelDragDropDescifrar_DragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void PanelDragDropDescifrar_DragDrop(object? sender, DragEventArgs e)
        {
            string[]? archivos = (string[]?)e.Data?.GetData(DataFormats.FileDrop);
            if (archivos == null || archivos.Length == 0) return;

            string[] validos = archivos
                .Where(f => File.Exists(f) &&
                           (f.EndsWith(".enc", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            if (validos.Length == 0)
            {
                MessageBox.Show("Solo se permiten archivos con extensión .enc o .zip en esta pestaña.", "Archivo no compatible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            archivosArrastradosDescifrar = validos;
            txtOrigenDescifrar.Text = validos.Length == 1
                ? $"[Archivos arrastrados: {Path.GetFileName(validos[0])}]"
                : $"[Archivos arrastrados: {validos.Length} archivo(s)]";
            lblDragDescifrar.Text = $"✅ {validos.Length} archivo(s) listo(s) para restaurar";
        }

        private void BtnExaminarCifrar_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog fbd = new FolderBrowserDialog()
            {
                Description = "Seleccione la carpeta con los archivos .bak o .zip a cifrar",
                UseDescriptionForTitle = true
            };
            if (!string.IsNullOrWhiteSpace(txtOrigenCifrar.Text) && Directory.Exists(txtOrigenCifrar.Text))
                fbd.SelectedPath = txtOrigenCifrar.Text;

            if (fbd.ShowDialog() == DialogResult.OK)
            {
                archivosArrastradosCifrar = null;
                txtOrigenCifrar.Text = fbd.SelectedPath;
            }
        }

        private void BtnExaminarDescifrar_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog fbd = new FolderBrowserDialog()
            {
                Description = "Seleccione la carpeta con los archivos .enc o .zip a descifrar/descomprimir",
                UseDescriptionForTitle = true
            };
            if (!string.IsNullOrWhiteSpace(txtOrigenDescifrar.Text) && Directory.Exists(txtOrigenDescifrar.Text))
                fbd.SelectedPath = txtOrigenDescifrar.Text;

            if (fbd.ShowDialog() == DialogResult.OK)
            {
                archivosArrastradosDescifrar = null;
                txtOrigenDescifrar.Text = fbd.SelectedPath;
            }
        }

        // ==========================================
        // UTILIDADES VISUALES
        // ==========================================
        private Button CrearBotonExaminar(Point ubicacion, EventHandler onClick)
        {
            Button btn = new Button()
            {
                Text = "Examinar",
                Location = ubicacion,
                BackColor = AzulCorporativo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Size = new Size(140, 28),
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleRight,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Padding = new Padding(2, 0, 0, 0),
                FlatStyle = FlatStyle.Flat
            };
            var imgFolder = CargarIcono("OpenFolder.png");
            if (imgFolder != null) btn.Image = new Bitmap(imgFolder, new Size(18, 18));
            btn.Click += onClick;
            return btn;
        }

        private Button CrearBotonOjo(TextBox txtTarget, EventHandler onClick)
        {
            Button btn = new Button()
            {
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                BackColor = SystemColors.Window,
                Size = new Size(25, txtTarget.ClientSize.Height + 2),
                Dock = DockStyle.Right
            };
            var imgEye = CargarIcono("CloseEye.png");
            if (imgEye != null)
            {
                btn.BackgroundImage = imgEye;
                btn.BackgroundImageLayout = ImageLayout.Zoom;
            }
            else
            {
                btn.Text = "👁";
            }
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            txtTarget.Controls.Add(btn);
            txtTarget.Padding = new Padding(0, 0, btn.Width, 0);
            return btn;
        }

        private void BtnShowEncryptionKey_Click(object? sender, EventArgs e)
        {
            claveCifradoVisible = !claveCifradoVisible;
            txtEncryptionKey.PasswordChar = claveCifradoVisible ? '\0' : '•';
            var img = CargarIcono(claveCifradoVisible ? "OpenEye.png" : "CloseEye.png");
            if (img != null) btnShowEncryptionKey.BackgroundImage = img;
        }

        private void BtnVerClaveDescifrar_Click(object? sender, EventArgs e)
        {
            claveDescifradoVisible = !claveDescifradoVisible;
            txtPasswordDescifrado.PasswordChar = claveDescifradoVisible ? '\0' : '•';
            var img = CargarIcono(claveDescifradoVisible ? "OpenEye.png" : "CloseEye.png");
            if (img != null) btnVerClaveDescifrar.BackgroundImage = img;
        }

        private void AgregarLabel(TabPage tab, string text, int x, int y)
        {
            tab.Controls.Add(new Label()
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            });
        }
    }
}