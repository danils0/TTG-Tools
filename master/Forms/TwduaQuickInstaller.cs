using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TTG_Tools
{
    public sealed class TwduaQuickInstaller : Form
    {
        private const string GameName = "The Walking Dead: The Telltale Definitive Series";
        private const string ArchivePrefix = "WDC_pc_TWDUA_";
        private readonly TextBox tsvPathTextBox;
        private readonly TextBox archivePathTextBox;
        private readonly Button installButton;
        private readonly ProgressBar progressBar;
        private readonly ListBox logListBox;
        private bool isWorking;

        public TwduaQuickInstaller()
        {
            Text = Loc.T("TwduaQuickInstaller.$this", "TWDUA Quick Install");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(660, 390);

            var description = new Label
            {
                AutoSize = false,
                Location = new Point(14, 12),
                Size = new Size(632, 48),
                Text = Loc.T(
                    "TwduaQuickInstaller.description",
                    "Install a TSV into an existing TWDUA archive. The TSV filename (without extension) must match a LANDb resource in the archive. A backup is created automatically. Close the game first.")
            };
            Controls.Add(description);

            var tsvLabel = new Label
            {
                AutoSize = false,
                Location = new Point(14, 72),
                Size = new Size(130, 23),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = Loc.T("TwduaQuickInstaller.tsvLabel", "Translation TSV:")
            };
            Controls.Add(tsvLabel);

            tsvPathTextBox = new TextBox
            {
                Location = new Point(148, 72),
                Size = new Size(434, 23),
                ReadOnly = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(tsvPathTextBox);

            var browseTsvButton = new Button
            {
                Location = new Point(588, 71),
                Size = new Size(58, 25),
                Text = Loc.T("TwduaQuickInstaller.browse", "Browse...")
            };
            browseTsvButton.Click += BrowseTsvButton_Click;
            Controls.Add(browseTsvButton);

            var archiveLabel = new Label
            {
                AutoSize = false,
                Location = new Point(14, 108),
                Size = new Size(130, 23),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = Loc.T("TwduaQuickInstaller.archiveLabel", "Existing TWDUA archive:")
            };
            Controls.Add(archiveLabel);

            archivePathTextBox = new TextBox
            {
                Location = new Point(148, 108),
                Size = new Size(434, 23),
                ReadOnly = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(archivePathTextBox);

            var browseArchiveButton = new Button
            {
                Location = new Point(588, 107),
                Size = new Size(58, 25),
                Text = Loc.T("TwduaQuickInstaller.browse", "Browse...")
            };
            browseArchiveButton.Click += BrowseArchiveButton_Click;
            Controls.Add(browseArchiveButton);

            installButton = new Button
            {
                Location = new Point(514, 146),
                Size = new Size(132, 28),
                Text = Loc.T("TwduaQuickInstaller.install", "Install TSV"),
                Enabled = false
            };
            installButton.Click += InstallButton_Click;
            Controls.Add(installButton);

            progressBar = new ProgressBar
            {
                Location = new Point(14, 184),
                Size = new Size(632, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(progressBar);

            logListBox = new ListBox
            {
                Location = new Point(14, 211),
                Size = new Size(632, 165),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                HorizontalScrollbar = true
            };
            logListBox.Items.Add(Loc.T("TwduaQuickInstaller.waiting", "Select a TSV and a TWDUA archive."));
            Controls.Add(logListBox);
        }

        private void BrowseTsvButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = Loc.T("TwduaQuickInstaller.tsvLabel", "Translation TSV:");
                dialog.Filter = "Tab-separated values (*.tsv)|*.tsv|All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    tsvPathTextBox.Text = dialog.FileName;
            }

            UpdateInstallButton();
        }

        private void BrowseArchiveButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = Loc.T("TwduaQuickInstaller.archiveLabel", "Existing TWDUA archive:");
                dialog.Filter = "TWDUA TTARCH2 archive (WDC_pc_TWDUA_*.ttarch2)|WDC_pc_TWDUA_*.ttarch2|TTARCH2 archives (*.ttarch2)|*.ttarch2";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    archivePathTextBox.Text = dialog.FileName;
            }

            UpdateInstallButton();
        }

        private void UpdateInstallButton()
        {
            installButton.Enabled = !isWorking
                && File.Exists(tsvPathTextBox.Text)
                && File.Exists(archivePathTextBox.Text);
        }

        private async void InstallButton_Click(object sender, EventArgs e)
        {
            if (isWorking) return;

            string tsvPath = tsvPathTextBox.Text;
            string archivePath = archivePathTextBox.Text;

            try
            {
                ValidateTsv(tsvPath);
                ValidateArchiveName(archivePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string confirmation = Loc.T(
                "TwduaQuickInstaller.confirmText",
                "Make sure the game is closed. Only the selected TWDUA archive will be replaced. The matching Lua descriptor and original game archives will remain unchanged. A backup will be saved next to the selected archive. Continue?");
            if (MessageBox.Show(
                this,
                confirmation,
                Loc.T("TwduaQuickInstaller.confirmTitle", "Confirm TWDUA update"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            isWorking = true;
            installButton.Enabled = false;
            progressBar.Style = ProgressBarStyle.Marquee;
            logListBox.Items.Clear();
            Log("Starting TWDUA TSV installation...");

            try
            {
                InstallResult result = await Task.Run(() => InstallCore(tsvPath, archivePath));
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                Log(Loc.T("TwduaQuickInstaller.logDone", "Installation completed successfully."));
                string successText = string.Format(
                    CultureInfo.CurrentCulture,
                    Loc.T("TwduaQuickInstaller.successText", "The TSV was installed in {0}. Backup: {1}"),
                    result.LayoutName,
                    result.BackupPath);
                MessageBox.Show(
                    this,
                    successText,
                    Loc.T("TwduaQuickInstaller.successTitle", "Translation installed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 0;
                Log("ERROR: " + ex.Message);
                MessageBox.Show(
                    this,
                    ex.Message,
                    Loc.T("TwduaQuickInstaller.errorTitle", "TWDUA quick install failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                isWorking = false;
                UpdateInstallButton();
            }
        }

        private InstallResult InstallCore(string tsvPath, string archivePath)
        {
            ValidateTsv(tsvPath);
            ValidateArchiveName(archivePath);

            string archiveDirectory = Path.GetDirectoryName(Path.GetFullPath(archivePath));
            string archiveFileName = Path.GetFileName(archivePath);
            string layoutName = archiveFileName.Substring(
                ArchivePrefix.Length,
                archiveFileName.Length - ArchivePrefix.Length - Path.GetExtension(archiveFileName).Length);

            string descriptorPath = Path.Combine(
                archiveDirectory,
                "_resdesc_50_TWDUA_" + layoutName + ".lua");
            if (!File.Exists(descriptorPath))
            {
                throw new InvalidOperationException(string.Format(
                    CultureInfo.CurrentCulture,
                    Loc.T("TwduaQuickInstaller.missingDescriptor", "The matching TWDUA descriptor was not found: {0}"),
                    Path.GetFileName(descriptorPath)));
            }

            if (MainMenu.gamelist == null)
                throw new InvalidOperationException(Loc.T("TwduaQuickInstaller.noGameKey", "The TTDS encryption key is not available in the current TTG Tools game list."));

            var game = MainMenu.gamelist.FirstOrDefault(item => item.gamename == GameName);
            if (game == null || game.key == null || game.key.Length == 0)
                throw new InvalidOperationException(Loc.T("TwduaQuickInstaller.noGameKey", "The TTDS encryption key is not available in the current TTG Tools game list."));

            byte[] key = (byte[])game.key.Clone();
            int tsvRows = ValidateTsv(tsvPath);
            string tsvStem = Path.GetFileNameWithoutExtension(tsvPath);

            string workRoot = Path.Combine(
                Path.GetTempPath(),
                "TTGTools_TWDUA_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workRoot);
            bool completed = false;

            try
            {
                string extractedFolder = Path.Combine(workRoot, "extracted");
                string importedInputFolder = Path.Combine(workRoot, "import-input");
                string importedOutputFolder = Path.Combine(workRoot, "import-output");
                string packedArchive = Path.Combine(workRoot, archiveFileName);
                string verifyFolder = Path.Combine(workRoot, "verify");

                Log(Loc.T("TwduaQuickInstaller.logReading", "Reading the selected TWDUA archive..."));
                ArchiveUnpacker.Ttarch2CliInfo archiveInfo =
                    ArchiveUnpacker.ExtractTtarch2Cli(archivePath, extractedFolder, key);

                if (archiveInfo.Version < 1 || archiveInfo.Version > 2)
                    throw new InvalidDataException("The selected archive uses an unsupported TTARCH2 sub-version.");

                EnsureSafeArchiveFileList(extractedFolder, archiveInfo.FileCount);
                string[] landbMatches = Directory.GetFiles(extractedFolder, "*", SearchOption.AllDirectories)
                    .Where(path => String.Equals(Path.GetExtension(path), ".landb", StringComparison.OrdinalIgnoreCase)
                        && String.Equals(Path.GetFileNameWithoutExtension(path), tsvStem, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (landbMatches.Length == 0)
                {
                    throw new InvalidOperationException(string.Format(
                        CultureInfo.CurrentCulture,
                        Loc.T("TwduaQuickInstaller.noLandb", "No LANDb resource named {0} was found in the selected archive. The TSV filename must match the resource filename (without extension)."),
                        tsvStem));
                }

                if (landbMatches.Length != 1)
                    throw new InvalidOperationException(Loc.T("TwduaQuickInstaller.multipleLandb", "More than one LANDb resource has the selected TSV filename. The archive was not changed."));

                string extractedLandb = landbMatches[0];
                Directory.CreateDirectory(importedInputFolder);
                Directory.CreateDirectory(importedOutputFolder);

                string inputLandb = Path.Combine(importedInputFolder, Path.GetFileName(extractedLandb));
                string inputTsv = Path.ChangeExtension(inputLandb, ".tsv");
                File.Copy(extractedLandb, inputLandb, true);
                File.Copy(tsvPath, inputTsv, true);

                Log(string.Format(CultureInfo.CurrentCulture, "Validated {0} TSV rows.", tsvRows));
                Log(Loc.T("TwduaQuickInstaller.logImport", "Importing the TSV into the matching LANDb resource..."));

                int encodingVersion = MainMenu.settings != null && MainMenu.settings.versionEnc == 1 ? 7 : 2;
                string oldOutputFolder = MainMenu.settings.pathForOutputFolder;
                string importMessage;
                try
                {
                    MainMenu.settings.pathForOutputFolder = importedOutputFolder;
                    importMessage = Texts.LandbWorker.DoWork(inputLandb, inputTsv, false, key, encodingVersion);
                }
                finally
                {
                    MainMenu.settings.pathForOutputFolder = oldOutputFolder;
                }

                Log(importMessage ?? "The LANDb importer returned no status.");
                if (String.IsNullOrEmpty(importMessage)
                    || importMessage.IndexOf("successfully imported", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    throw new InvalidOperationException(string.Format(
                        CultureInfo.CurrentCulture,
                        Loc.T("TwduaQuickInstaller.noImport", "TTG Tools could not import this TSV into the matching LANDb resource: {0}"),
                        importMessage ?? "No importer status."));
                }

                string importedLandb = Path.Combine(importedOutputFolder, Path.GetFileName(extractedLandb));
                if (!File.Exists(importedLandb) || new FileInfo(importedLandb).Length == 0)
                    throw new InvalidDataException(Loc.T("TwduaQuickInstaller.noOutputLandb", "The imported LANDb file was not created."));

                File.Copy(importedLandb, extractedLandb, true);
                string importedHash = CalculateSha256(importedLandb);

                Log(Loc.T("TwduaQuickInstaller.logPacking", "Rebuilding the TWDUA archive..."));
                int compressionAlgorithm = archiveInfo.CompressionAlgorithm == 2 ? 1 : 0;
                ArchivePacker.PackTtarch2Cli(
                    extractedFolder,
                    packedArchive,
                    key,
                    archiveInfo.Version,
                    archiveInfo.IsCompressed,
                    archiveInfo.IsEncrypted,
                    false, // Keep existing .lua/.lenc data unchanged; do not encrypt it a second time.
                    true,
                    compressionAlgorithm,
                    2);

                if (!File.Exists(packedArchive) || new FileInfo(packedArchive).Length == 0)
                    throw new InvalidDataException("The TTARCH2 packer did not create an output archive.");

                Log(Loc.T("TwduaQuickInstaller.logVerify", "Verifying the rebuilt archive..."));
                ArchiveUnpacker.Ttarch2CliInfo verifiedInfo =
                    ArchiveUnpacker.ExtractTtarch2Cli(packedArchive, verifyFolder, key);
                EnsureSafeArchiveFileList(verifyFolder, verifiedInfo.FileCount);

                if (verifiedInfo.FileCount != archiveInfo.FileCount)
                    throw new InvalidDataException("The rebuilt archive has a different number of entries. The original archive was not changed.");

                string verifiedLandb = Directory.GetFiles(verifyFolder, "*", SearchOption.AllDirectories)
                    .FirstOrDefault(path => String.Equals(Path.GetExtension(path), ".landb", StringComparison.OrdinalIgnoreCase)
                        && String.Equals(Path.GetFileName(path), Path.GetFileName(extractedLandb), StringComparison.OrdinalIgnoreCase));
                if (String.IsNullOrEmpty(verifiedLandb) || CalculateSha256(verifiedLandb) != importedHash)
                    throw new InvalidDataException("The imported LANDb resource did not survive the archive rebuild. The original archive was not changed.");

                string[] originalNames = GetRelativeFileNames(extractedFolder);
                string[] verifiedNames = GetRelativeFileNames(verifyFolder);
                if (!originalNames.SequenceEqual(verifiedNames, StringComparer.OrdinalIgnoreCase))
                    throw new InvalidDataException("The rebuilt archive does not contain the same file list as the original archive. The original archive was not changed.");

                string backupPath = archivePath + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                if (File.Exists(backupPath))
                    backupPath = archivePath + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);

                Log(Loc.T("TwduaQuickInstaller.logBackup", "Creating the backup..."));
                try
                {
                    File.Copy(archivePath, backupPath, false);
                }
                catch (Exception ex)
                {
                    throw new IOException(
                        Loc.T("TwduaQuickInstaller.backupFailed", "Could not write to the selected archive folder. Close the game and run TTG Tools with sufficient permissions. The archive has not been replaced."),
                        ex);
                }

                string replacementTemp = archivePath + ".tmp-" + Guid.NewGuid().ToString("N");
                try
                {
                    File.Copy(packedArchive, replacementTemp, false);
                    Log(Loc.T("TwduaQuickInstaller.logReplace", "Replacing the selected TWDUA archive..."));
                    File.Replace(replacementTemp, archivePath, null);
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(replacementTemp)) File.Delete(replacementTemp); } catch { }
                    throw new IOException(
                        "The TWDUA archive could not be replaced. The original file should remain in place. Close the game and run TTG Tools as administrator if the folder is protected.\r\nBackup: "
                        + backupPath + "\r\nDetails: " + ex.Message,
                        ex);
                }

                completed = true;
                try { Directory.Delete(workRoot, true); } catch { }
                return new InstallResult { LayoutName = layoutName, BackupPath = backupPath };
            }
            catch (Exception ex)
            {
                Log("Temporary work files were kept at: " + workRoot);
                throw new InvalidOperationException(ex.Message + Environment.NewLine + "Temporary files: " + workRoot, ex);
            }
            finally
            {
                if (completed)
                {
                    try { if (Directory.Exists(workRoot)) Directory.Delete(workRoot, true); } catch { }
                }
            }
        }

        private static void ValidateArchiveName(string archivePath)
        {
            if (String.IsNullOrEmpty(archivePath) || !File.Exists(archivePath)
                || !String.Equals(Path.GetExtension(archivePath), ".ttarch2", StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(archivePath).StartsWith(ArchivePrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(Loc.T(
                    "TwduaQuickInstaller.invalidArchive",
                    "Select an existing file named WDC_pc_TWDUA_<layout>.ttarch2."));
            }
        }

        private static int ValidateTsv(string tsvPath)
        {
            if (String.IsNullOrEmpty(tsvPath) || !File.Exists(tsvPath)
                || !String.Equals(Path.GetExtension(tsvPath), ".tsv", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select a TSV file.");

            int rowCount = 0;
            int lineNumber = 0;
            using (var reader = new StreamReader(tsvPath, Encoding.UTF8, true))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    string[] columns = line.Split('\t');
                    uint id;
                    if ((columns.Length != 3 && columns.Length != 4)
                        || !UInt32.TryParse(columns[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                    {
                        throw new InvalidDataException(string.Format(
                            CultureInfo.CurrentCulture,
                            Loc.T("TwduaQuickInstaller.invalidTsv", "The TSV must contain rows with 3 or 4 tab-separated columns and a numeric ID in the first column. Invalid row: {0}"),
                            lineNumber));
                    }

                    rowCount++;
                }
            }

            if (rowCount == 0)
                throw new InvalidDataException(Loc.T("TwduaQuickInstaller.emptyTsv", "The TSV file contains no data rows."));

            return rowCount;
        }

        private static void EnsureSafeArchiveFileList(string folder, int expectedCount)
        {
            string[] files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
            if (files.Length != expectedCount)
                throw new InvalidDataException("The archive extractor did not produce the expected number of files.");

            string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string[] relativeNames = files.Select(path => path.Substring(root.Length)).ToArray();

            if (relativeNames.Any(name => name.IndexOf(Path.DirectorySeparatorChar) >= 0
                || name.IndexOf(Path.AltDirectorySeparatorChar) >= 0))
            {
                throw new InvalidDataException(Loc.T(
                    "TwduaQuickInstaller.archiveLayout",
                    "Only flat TTARCH2 file lists without duplicate filenames can be safely repacked by the current TTG Tools packer. This archive contains paths or duplicate names, so no changes were made."));
            }

            string duplicate = relativeNames
                .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .FirstOrDefault();
            if (!String.IsNullOrEmpty(duplicate))
            {
                throw new InvalidDataException(Loc.T(
                    "TwduaQuickInstaller.archiveLayout",
                    "Only flat TTARCH2 file lists without duplicate filenames can be safely repacked by the current TTG Tools packer. This archive contains paths or duplicate names, so no changes were made."));
            }
        }

        private static string[] GetRelativeFileNames(string folder)
        {
            string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .Select(path => path.Substring(root.Length))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static string CalculateSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        private void Log(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(Log), message); } catch { }
                return;
            }

            logListBox.Items.Add(message);
            if (logListBox.Items.Count > 0)
                logListBox.TopIndex = logListBox.Items.Count - 1;
        }

        private sealed class InstallResult
        {
            public string LayoutName;
            public string BackupPath;
        }
    }
}
