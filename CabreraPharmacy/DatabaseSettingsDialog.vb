Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms

Public Class DatabaseSettingsDialog
    Inherits Form

    Private ReadOnly serverTextBox As New TextBox()
    Private ReadOnly portNumeric As New NumericUpDown()
    Private ReadOnly databaseTextBox As New TextBox()
    Private ReadOnly usernameTextBox As New TextBox()
    Private ReadOnly passwordTextBox As New TextBox()
    Private ReadOnly showPasswordCheckBox As New CheckBox()
    Private ReadOnly syncIntervalCombo As New ComboBox()
    Private ReadOnly sslModeCombo As New ComboBox()
    Private ReadOnly statusLabel As New Label()
    Private ReadOnly testButton As New Button()
    Private ReadOnly saveButton As New Button()
    Private ReadOnly closeDialogButton As New Button()
    Private ReadOnly localPresetButton As New Button()
    Private isTesting As Boolean

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SavedSettings As DatabaseSettings

    Public Sub New()
        Dim current = DatabaseConfig.Current

        Text = "LAN Database & Sync Settings"
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(520, 498)
        BackColor = Color.White
        Font = New Font("Segoe UI", 9.5F)

        Dim headerPanel As New Panel With {
            .Dock = DockStyle.Top,
            .Height = 64,
            .BackColor = Color.FromArgb(20, 100, 60),
            .Padding = New Padding(20, 10, 20, 10)
        }
        headerPanel.Controls.Add(New Label With {
            .Text = "Multi-Device LAN Database Settings",
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 12.5F, FontStyle.Bold),
            .AutoSize = True,
            .Location = New Point(18, 10)
        })
        Dim headerSubtitle As New Label With {
            .Text = "Point all 3 devices to the Host PC's shared MySQL server for live sync.",
            .ForeColor = Color.FromArgb(45, 92, 68),
            .Font = New Font("Segoe UI", 8.5F),
            .AutoSize = True,
            .Location = New Point(19, 36)
        }
        headerPanel.Controls.Add(headerSubtitle)

        Dim contentPanel As New Panel With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(20, 14, 20, 10),
            .BackColor = Color.White
        }

        Dim y As Integer = 14
        Dim addLabel As Action(Of String, Integer, Integer) =
            Sub(caption, xPos, yPos)
                contentPanel.Controls.Add(New Label With {
                    .Text = caption,
                    .AutoSize = True,
                    .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
                    .ForeColor = Color.FromArgb(40, 62, 52),
                    .Location = New Point(xPos, yPos)
                })
            End Sub

        ' Server + Port row
        addLabel("MySQL Host / LAN IP (e.g., 192.168.1.100 or localhost)", 20, y)
        addLabel("Port", 386, y)
        y += 20

        serverTextBox.Location = New Point(20, y)
        serverTextBox.Size = New Size(354, 28)
        serverTextBox.Text = current.Server
        serverTextBox.PlaceholderText = "192.168.1.100"
        contentPanel.Controls.Add(serverTextBox)

        portNumeric.Location = New Point(386, y)
        portNumeric.Size = New Size(112, 28)
        portNumeric.Minimum = 1
        portNumeric.Maximum = 65535
        portNumeric.Value = Math.Max(1D, Math.Min(65535D, CDec(current.Port)))
        contentPanel.Controls.Add(portNumeric)
        y += 38

        ' Database + SSL row
        addLabel("Database Name", 20, y)
        addLabel("SSL Mode", 316, y)
        y += 20

        databaseTextBox.Location = New Point(20, y)
        databaseTextBox.Size = New Size(284, 28)
        databaseTextBox.Text = current.Database
        contentPanel.Controls.Add(databaseTextBox)

        sslModeCombo.Location = New Point(316, y)
        sslModeCombo.Size = New Size(182, 28)
        sslModeCombo.DropDownStyle = ComboBoxStyle.DropDownList
        sslModeCombo.Items.AddRange(New Object() {"Preferred", "None", "Required"})
        Dim sslIndex = sslModeCombo.FindStringExact(current.SslMode)
        sslModeCombo.SelectedIndex = If(sslIndex >= 0, sslIndex, 0)
        contentPanel.Controls.Add(sslModeCombo)
        y += 38

        ' Username + Sync Interval row
        addLabel("MySQL Username (e.g., cabrera_pos or root)", 20, y)
        addLabel("Real-Time Sync Interval", 316, y)
        y += 20

        usernameTextBox.Location = New Point(20, y)
        usernameTextBox.Size = New Size(284, 28)
        usernameTextBox.Text = current.Username
        contentPanel.Controls.Add(usernameTextBox)

        syncIntervalCombo.Location = New Point(316, y)
        syncIntervalCombo.Size = New Size(182, 28)
        syncIntervalCombo.DropDownStyle = ComboBoxStyle.DropDownList
        syncIntervalCombo.Items.AddRange(New Object() {
            "1 second (Fastest)",
            "2 seconds (Recommended)",
            "3 seconds (Balanced)",
            "5 seconds (Light LAN)"
        })
        Select Case current.SyncIntervalMs
            Case <= 1500
                syncIntervalCombo.SelectedIndex = 0
            Case <= 2500
                syncIntervalCombo.SelectedIndex = 1
            Case <= 4000
                syncIntervalCombo.SelectedIndex = 2
            Case Else
                syncIntervalCombo.SelectedIndex = 3
        End Select
        contentPanel.Controls.Add(syncIntervalCombo)
        y += 38

        ' Password row
        addLabel("MySQL Password", 20, y)
        y += 20

        passwordTextBox.Location = New Point(20, y)
        passwordTextBox.Size = New Size(354, 28)
        passwordTextBox.UseSystemPasswordChar = True
        passwordTextBox.Text = current.Password
        contentPanel.Controls.Add(passwordTextBox)

        showPasswordCheckBox.Text = "Show password"
        showPasswordCheckBox.AutoSize = True
        showPasswordCheckBox.Location = New Point(386, y + 4)
        AddHandler showPasswordCheckBox.CheckedChanged,
            Sub(sender, e) passwordTextBox.UseSystemPasswordChar = Not showPasswordCheckBox.Checked
        contentPanel.Controls.Add(showPasswordCheckBox)
        y += 40

        ' Quick host preset + tip
        localPresetButton.Text = "Use This PC (localhost)"
        localPresetButton.Size = New Size(176, 30)
        localPresetButton.Location = New Point(20, y)
        localPresetButton.FlatStyle = FlatStyle.Flat
        localPresetButton.BackColor = Color.FromArgb(240, 247, 243)
        localPresetButton.ForeColor = Color.FromArgb(20, 100, 60)
        localPresetButton.Cursor = Cursors.Hand
        AddHandler localPresetButton.Click,
            Sub(sender, e)
                serverTextBox.Text = "localhost"
                portNumeric.Value = 3306
                databaseTextBox.Text = "cabreradb"
                statusLabel.ForeColor = Color.FromArgb(55, 75, 65)
                statusLabel.Text = "Filled Host PC defaults (localhost:3306). Click Test Connection to verify."
            End Sub
        contentPanel.Controls.Add(localPresetButton)

        Dim configPathNote As New Label With {
            .Text = "Device: " & Environment.MachineName,
            .AutoSize = True,
            .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 8.5F),
            .Location = New Point(210, y + 7)
        }
        contentPanel.Controls.Add(configPathNote)
        y += 42

        ' Status panel
        Dim statusBox As New Panel With {
            .Location = New Point(20, y),
            .Size = New Size(478, 72),
            .BackColor = Color.FromArgb(245, 249, 247),
            .BorderStyle = BorderStyle.FixedSingle,
            .Padding = New Padding(10, 8, 10, 8)
        }
        statusLabel.Dock = DockStyle.Fill
        statusLabel.Font = New Font("Segoe UI", 8.75F)
        statusLabel.ForeColor = Color.FromArgb(45, 68, 56)
        statusLabel.Text = "Current endpoint: " & DatabaseConfig.GetDisplayEndpoint(current) & Environment.NewLine &
                           "Click 'Test Connection' to verify LAN reachability before saving."
        statusBox.Controls.Add(statusLabel)
        contentPanel.Controls.Add(statusBox)

        ' Footer buttons
        Dim footerPanel As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 62,
            .BackColor = Color.FromArgb(248, 250, 248),
            .Padding = New Padding(20, 12, 20, 12)
        }

        testButton.Text = "Test Connection"
        testButton.Size = New Size(136, 36)
        testButton.Location = New Point(20, 13)
        testButton.FlatStyle = FlatStyle.Flat
        testButton.BackColor = Color.White
        testButton.ForeColor = Color.FromArgb(20, 100, 60)
        testButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        testButton.Cursor = Cursors.Hand
        AddHandler testButton.Click, AddressOf TestButton_Click

        closeDialogButton.Text = "Cancel"
        closeDialogButton.Size = New Size(96, 36)
        closeDialogButton.Location = New Point(268, 13)
        closeDialogButton.FlatStyle = FlatStyle.Flat
        closeDialogButton.BackColor = Color.FromArgb(236, 240, 242)
        closeDialogButton.ForeColor = Color.FromArgb(50, 62, 68)
        closeDialogButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        closeDialogButton.DialogResult = DialogResult.Cancel
        closeDialogButton.Cursor = Cursors.Hand

        saveButton.Text = "Save && Apply"
        saveButton.Size = New Size(124, 36)
        saveButton.Location = New Point(374, 13)
        saveButton.FlatStyle = FlatStyle.Flat
        saveButton.BackColor = Color.FromArgb(20, 100, 60)
        saveButton.ForeColor = Color.White
        saveButton.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        saveButton.Cursor = Cursors.Hand
        AddHandler saveButton.Click, AddressOf SaveButton_Click

        footerPanel.Controls.AddRange({testButton, closeDialogButton, saveButton})

        Controls.Add(contentPanel)
        Controls.Add(footerPanel)
        Controls.Add(headerPanel)

        AcceptButton = saveButton
        CancelButton = closeDialogButton
        ThemedDialogStyler.Apply(Me)
    End Sub

    Private Function BuildSettingsFromInputs() As DatabaseSettings
        Dim intervalMs As Integer = 2000
        Select Case syncIntervalCombo.SelectedIndex
            Case 0
                intervalMs = 1000
            Case 1
                intervalMs = 2000
            Case 2
                intervalMs = 3000
            Case 3
                intervalMs = 5000
        End Select

        Return New DatabaseSettings With {
            .Server = serverTextBox.Text.Trim(),
            .Port = CUInt(portNumeric.Value),
            .Database = databaseTextBox.Text.Trim(),
            .Username = usernameTextBox.Text.Trim(),
            .Password = passwordTextBox.Text,
            .SslMode = Convert.ToString(sslModeCombo.SelectedItem),
            .SyncIntervalMs = intervalMs,
            .DeviceName = Environment.MachineName
        }
    End Function

    Private Async Sub TestButton_Click(sender As Object, e As EventArgs)
        If isTesting Then Return
        If String.IsNullOrWhiteSpace(serverTextBox.Text) Then
            statusLabel.ForeColor = Color.FromArgb(175, 45, 45)
            statusLabel.Text = "Enter the MySQL Host IP or hostname before testing."
            serverTextBox.Focus()
            Return
        End If

        Dim candidate = BuildSettingsFromInputs()
        isTesting = True
        testButton.Enabled = False
        saveButton.Enabled = False
        statusLabel.ForeColor = Color.FromArgb(55, 75, 65)
        statusLabel.Text = "Testing connection to " & DatabaseConfig.GetDisplayEndpoint(candidate) & "..."

        Try
            Dim result = Await Task.Run(Function() DatabaseConfig.TestConnection(candidate))
            If Me.IsDisposed Then Return

            If result.Success Then
                Dim schemaNote = If(result.SchemaReady, "Schema OK", "Core tables not initialized yet")
                Dim v001Note = If(result.V001Ready, "V001 active", "V001 missing")
                statusLabel.ForeColor = Color.FromArgb(20, 110, 62)
                statusLabel.Text = result.Message & Environment.NewLine &
                                   schemaNote & "  |  " & v001Note &
                                   If(result.ServerTime.HasValue, "  |  Server Time: " & result.ServerTime.Value.ToString("hh:mm:ss tt"), String.Empty)
            Else
                statusLabel.ForeColor = Color.FromArgb(175, 45, 45)
                statusLabel.Text = "Connection failed: " & result.Message
            End If
        Finally
            If Not Me.IsDisposed Then
                isTesting = False
                testButton.Enabled = True
                saveButton.Enabled = True
            End If
        End Try
    End Sub

    Private Sub SaveButton_Click(sender As Object, e As EventArgs)
        If String.IsNullOrWhiteSpace(serverTextBox.Text) Then
            ThemedMessageBox.Show(Me, "MySQL Host / LAN IP is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            serverTextBox.Focus()
            Return
        End If
        If String.IsNullOrWhiteSpace(databaseTextBox.Text) Then
            ThemedMessageBox.Show(Me, "Database name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            databaseTextBox.Focus()
            Return
        End If
        If String.IsNullOrWhiteSpace(usernameTextBox.Text) Then
            ThemedMessageBox.Show(Me, "MySQL username is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            usernameTextBox.Focus()
            Return
        End If

        Try
            Dim settings = BuildSettingsFromInputs()
            Dim savedPath = DatabaseConfig.Save(settings)
            ApplyDatabaseSettings(settings)
            SavedSettings = settings
            ThemedMessageBox.Show(
                Me,
                "Saved LAN database settings to:" & Environment.NewLine & savedPath & Environment.NewLine & Environment.NewLine &
                "Active server: " & DatabaseConfig.GetDisplayEndpoint(settings),
                "Settings Saved",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ThemedMessageBox.Show(Me, "Could not save database settings: " & ex.Message, "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class
