using PortableCreator.IconEdit;
using PortableCreator.Properties;
using PortableCreator.Services;
using System;
using System.CodeDom.Compiler;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PortableCreator
{
    public partial class Form1 : Form
    {
        private readonly string _appPath = AppDomain.CurrentDomain.BaseDirectory;
        private readonly string _desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        
        private string _exePathDone = string.Empty;
        private string _sourceCode = string.Empty;
        private string _fullIconsPath = string.Empty;

        public Form1()
        {
            InitializeComponent();
        }

        private void CreateBtn_Click(object? sender, EventArgs e)
        {
            _sourceCode = SourceCodeService.GetSourceCodeFromFile(_appPath, txtSource.Text);
            
            if (projectName.Text.Length < 1 || exePath.Text.Length < 3)
            {
                MessageBox.Show(
                    LocalizationService.GetText("ProjectNameEmpty"), 
                    LocalizationService.GetText("Warning"), 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Warning);
                return;
            }

            _sourceCode = SourceCodeService.SetProjectName(_sourceCode, projectName.Text);
            CheckData();
        }

        private void CheckData()
        {
            try
            {
                _exePathDone = ExePathProcessor.ProcessExePath(exePath.Text, _appPath);
                _sourceCode = SourceCodeService.SetExePath(_sourceCode, exePath.Text, _appPath);

                if (clearLogs.Checked)
                {
                    _sourceCode = SourceCodeService.EnableLogClearing(_sourceCode);
                }

                if (blockConnection.Checked)
                {
                    _sourceCode = SourceCodeService.EnableNetworkBlocking(_sourceCode);
                }

                if (customArgs.Text.Length > 1)
                {
                    _sourceCode = SourceCodeService.SetCustomArguments(_sourceCode, customArgs.Text);
                }

                Generate();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(
                    LocalizationService.IsRussian ? $"Этот .exe файл отсутствует по указанному пути:\r\n\"{_exePathDone}\"" : $".exe file not found at specified path:\r\n\"{_exePathDone}\"",
                    LocalizationService.GetText("Warning"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void Generate()
        {
            var customIconPath = Path.Combine(_appPath, "customicon.ico");
            var iconPath = Path.Combine(_appPath, "icon.ico");

            IconService.EnsureIconExists(iconPath, customIconPath, _exePathDone);

            txtStatus.Clear();
            
            var resxPath = "StringResource.resx";
            SourceCodeService.CreateResourceFile(resxPath, _exePathDone, customArgs.Text);

            var projectNameValue = string.IsNullOrWhiteSpace(projectName.Text) ? "Generated" : projectName.Text;
            var outputPath = Path.Combine(_appPath, $"{projectNameValue}.exe");
            
            var (success, errorText) = CompilationService.Compile(
                _sourceCode, 
                outputPath, 
                File.Exists(iconPath) && new FileInfo(iconPath).Length > 0 ? iconPath : null,
                resxPath);

            if (success)
            {
                txtStatus.Text = $"\n\r{outputPath} Compiled !";
                
                CleanupService.CleanupAfterCompilation(_appPath, iconPath);

                MessageBox.Show(
                    LocalizationService.GetText("LauncherCreated"), 
                    LocalizationService.GetText("Done"), 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Information);
            }
            else
            {
                txtStatus.Text = $"Error occurred during compilation : \r\n{errorText}";
                
                if (File.Exists(iconPath))
                    File.Delete(iconPath);

                MessageBox.Show(txtStatus.Text, 
                    LocalizationService.GetText("Error"), 
                    MessageBoxButtons.OK, 
                    MessageBoxIcon.Error);
            }
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            InitializeDragDrop();
            DirectoryService.CreateIconsDirectory(_appPath);
            DirectoryService.EnsureStandardDirectoriesExist(_appPath);
            DirectoryService.EnsureStandardFilesExist(_appPath);
        }

        private void DrvsExport_Click(object? sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = LocalizationService.GetText("SelectFolder")
            };

            if (fbd.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(fbd.SelectedPath))
                return;

            var (isValid, _) = DriverExportService.ValidateDriverFolder(fbd.SelectedPath);
            
            if (!isValid)
            {
                MessageBox.Show(
                    LocalizationService.GetText("InvalidDriverFolder"),
                    LocalizationService.GetText("Error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            if (DriverExportService.PerformDriverExport(fbd.SelectedPath, _desktopPath))
            {
                MessageBox.Show(
                    LocalizationService.GetText("DriversOnDesktop"),
                    LocalizationService.GetText("Done"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void englishLang_Click(object? sender, EventArgs e)
        {
            LocalizationService.SetEnglish();
            UpdateUILanguage();
        }

        private void russianLang_Click(object? sender, EventArgs e)
        {
            LocalizationService.SetRussian();
            UpdateUILanguage();
        }

        private void UpdateUILanguage()
        {
            label4.Text = LocalizationService.GetText("LauncherSettings");
            label1.Text = LocalizationService.GetText("ProjectName");
            label2.Text = LocalizationService.GetText("ExePath");
            clearLogs.Text = LocalizationService.GetText("ClearLogs");
            blockConnection.Text = LocalizationService.GetText("BlockConnection");
            label3.Text = LocalizationService.GetText("Arguments");
            drvsExport.Text = LocalizationService.GetText("DriversExport");
            createBtn.Text = LocalizationService.GetText("Create");
        }

        private void InitializeDragDrop()
        {
            _fullIconsPath = DirectoryService.CreateIconsDirectory(_appPath);
            IconService.HandleIconDragDrop(pictureBox2, Path.Combine(_appPath, "customicon.ico"));
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            CleanupService.CleanupOnExit(_appPath);
        }
    }
}
