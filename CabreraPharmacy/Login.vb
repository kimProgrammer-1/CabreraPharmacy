Imports MySql.Data.MySqlClient

Public Class Login

    Private loginDesignScaled As Boolean
    Private serverStatusBar As Panel
    Private serverStatusLabel As Label
    Private serverSettingsButton As Button

    Private Sub Login_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        KeyPreview = True
        ' Password starts hidden; use the existing hidepass PictureBox as the toggle.
        PasswordField.UseSystemPasswordChar = True
        hidepass.Visible = True
        passvisible.Visible = False
        hidepass.BringToFront()
        hidepass.Cursor = Cursors.Hand
        passvisible.Cursor = Cursors.Hand

        ' Old placeholder PictureBoxes are no longer used.
        picHide.Visible = False
        View.Visible = False

        InitializeServerSettingsBar()
        TryConnectAndInitializeDatabase(promptToConfigureOnFailure:=True)
    End Sub

    Private Sub InitializeServerSettingsBar()
        If serverStatusBar IsNot Nothing Then Return

        serverStatusBar = New Panel With {
            .Name = "serverStatusBar",
            .Height = 40,
            .Width = 440,
            .BackColor = Color.FromArgb(245, 249, 246),
            .BorderStyle = BorderStyle.FixedSingle,
            .Padding = New Padding(10, 5, 10, 5)
        }

        serverStatusLabel = New Label With {
            .AutoSize = False,
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(40, 72, 56),
            .TextAlign = ContentAlignment.MiddleLeft,
            .AutoEllipsis = True,
            .Text = "● Checking server: " & DatabaseConfig.GetDisplayEndpoint()
        }

        serverSettingsButton = New Button With {
            .Text = "Server Settings",
            .Dock = DockStyle.Right,
            .Width = 114,
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(20, 100, 60),
            .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.25F, FontStyle.Bold),
            .Cursor = Cursors.Hand
        }
        serverSettingsButton.FlatAppearance.BorderSize = 0
        AddHandler serverSettingsButton.Click, AddressOf OpenServerSettings_Click

        serverStatusBar.Controls.Add(serverStatusLabel)
        serverStatusBar.Controls.Add(serverSettingsButton)
        Me.Controls.Add(serverStatusBar)
        serverStatusBar.BringToFront()
        PositionServerSettingsBar()
    End Sub

    Private Sub PositionServerSettingsBar()
        If serverStatusBar Is Nothing OrElse serverStatusBar.IsDisposed Then Return
        Dim barWidth = Math.Min(460, Math.Max(300, ClientSize.Width - 32))
        serverStatusBar.Size = New Size(barWidth, 38)
        serverStatusBar.Location = New Point(
            Math.Max(12, ClientSize.Width - serverStatusBar.Width - 16),
            Math.Max(12, ClientSize.Height - serverStatusBar.Height - 14))
        serverStatusBar.BringToFront()
    End Sub

    Private Sub UpdateServerStatusBadge(isConnected As Boolean)
        If serverStatusLabel Is Nothing OrElse serverStatusLabel.IsDisposed Then Return
        Dim endpoint = DatabaseConfig.GetDisplayEndpoint()
        If isConnected Then
            serverStatusBar.BackColor = Color.FromArgb(236, 247, 241)
            serverStatusLabel.ForeColor = Color.FromArgb(20, 108, 64)
            serverStatusLabel.Text = "● Connected: " & endpoint
        Else
            serverStatusBar.BackColor = Color.FromArgb(255, 243, 232)
            serverStatusLabel.ForeColor = Color.FromArgb(175, 68, 12)
            serverStatusLabel.Text = "● Offline: " & endpoint
        End If
    End Sub

    Private Function TryConnectAndInitializeDatabase(promptToConfigureOnFailure As Boolean) As Boolean
        Try
            ReloadConnectionConfig()
            EnsureDatabase()
            UpdateServerStatusBadge(True)
            Return True
        Catch ex As Exception
            UpdateServerStatusBadge(False)
            If promptToConfigureOnFailure Then
                Dim answer = ThemedMessageBox.Show(
                    Me,
                    "Unable to connect to the shared database (" & DatabaseConfig.GetDisplayEndpoint() & ")." & Environment.NewLine &
                    ex.Message & Environment.NewLine & Environment.NewLine &
                    "Would you like to open LAN Server Settings now?",
                    "Database unavailable",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)
                If answer = DialogResult.Yes Then
                    OpenServerSettings_Click(Me, EventArgs.Empty)
                End If
            End If
            Return False
        End Try
    End Function

    Private Sub OpenServerSettings_Click(sender As Object, e As EventArgs)
        Using dialog As New DatabaseSettingsDialog()
            If dialog.ShowDialog(Me) = DialogResult.OK Then
                TryConnectAndInitializeDatabase(promptToConfigureOnFailure:=False)
            End If
        End Using
    End Sub

    Private Sub ApplySmoothLoginButtonStyle()
        If LoginBtn Is Nothing Then Return

        LoginBtn.FlatStyle = FlatStyle.Flat
        LoginBtn.UseVisualStyleBackColor = False
        LoginBtn.Cursor = Cursors.Hand
        LoginBtn.FlatAppearance.BorderSize = 0
        LoginBtn.FlatAppearance.MouseOverBackColor = Color.Transparent
        LoginBtn.FlatAppearance.MouseDownBackColor = Color.Transparent

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(LoginBtn, True, Nothing)
        Catch
        End Try

        Dim buildLoginBtnPath As Func(Of RectangleF, Single, Drawing2D.GraphicsPath) =
        Function(rect As RectangleF, radius As Single) As Drawing2D.GraphicsPath
            Dim p As New Drawing2D.GraphicsPath()
            Dim d As Single = Math.Max(1.0F, radius * 2.0F)
            d = Math.Min(d, Math.Min(rect.Width, rect.Height))
            If radius <= 0.0F OrElse rect.Width <= 0.0F OrElse rect.Height <= 0.0F Then
                p.AddRectangle(rect)
                p.CloseFigure()
                Return p
            End If
            p.AddArc(rect.Left, rect.Top, d, d, 180.0F, 90.0F)
            p.AddArc(rect.Right - d, rect.Top, d, d, 270.0F, 90.0F)
            p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0.0F, 90.0F)
            p.AddArc(rect.Left, rect.Bottom - d, d, d, 90.0F, 90.0F)
            p.CloseFigure()
            Return p
        End Function

        Dim loginBtnRadius As Single = 10.0F

        Dim updateLoginBtnRegion As Action =
        Sub()
            If LoginBtn.Width <= 1 OrElse LoginBtn.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(LoginBtn.Width), CSng(LoginBtn.Height))
            Using path As Drawing2D.GraphicsPath = buildLoginBtnPath(clipRect, loginBtnRadius + 1.0F)
                Dim oldRegion = LoginBtn.Region
                LoginBtn.Region = New Region(path)
                If oldRegion IsNot Nothing Then oldRegion.Dispose()
            End Using
        End Sub

        updateLoginBtnRegion()

        If LoginBtn.AccessibleDescription <> "SmoothLoginRoundedButton" Then
            LoginBtn.AccessibleDescription = "SmoothLoginRoundedButton"

            Dim isHovered As Boolean = False
            Dim isPressed As Boolean = False

            AddHandler LoginBtn.HandleCreated,
            Sub(sender, e)
                updateLoginBtnRegion()
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.Resize,
            Sub(sender, e)
                updateLoginBtnRegion()
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.EnabledChanged,
            Sub(sender, e)
                If Not LoginBtn.Enabled Then
                    isHovered = False
                    isPressed = False
                End If
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.MouseEnter,
            Sub(sender, e)
                If Not LoginBtn.Enabled Then Return
                isHovered = True
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.MouseLeave,
            Sub(sender, e)
                isHovered = False
                isPressed = False
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.MouseDown,
            Sub(sender, e)
                If LoginBtn.Enabled AndAlso e.Button = MouseButtons.Left Then
                    isPressed = True
                    LoginBtn.Invalidate()
                End If
            End Sub

            AddHandler LoginBtn.MouseUp,
            Sub(sender, e)
                isPressed = False
                LoginBtn.Invalidate()
            End Sub

            AddHandler LoginBtn.Paint,
            Sub(sender, e)
                If LoginBtn.ClientSize.Width <= 2 OrElse LoginBtn.ClientSize.Height <= 2 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                Dim hostBg As Color = Me.BackColor
                If LoginBtn.Parent IsNot Nothing AndAlso LoginBtn.Parent.BackColor <> Color.Transparent Then
                    hostBg = LoginBtn.Parent.BackColor
                End If
                g.Clear(hostBg)

                Dim baseFill As Color = If(LoginBtn.BackColor <> Color.Transparent, LoginBtn.BackColor, Color.FromArgb(20, 100, 60))
                Dim fillColor As Color
                If Not LoginBtn.Enabled Then
                    fillColor = Color.FromArgb(
                        Math.Min(255, (baseFill.R + 255) \ 2),
                        Math.Min(255, (baseFill.G + 255) \ 2),
                        Math.Min(255, (baseFill.B + 255) \ 2)
                    )
                ElseIf isPressed Then
                    fillColor = Color.FromArgb(
                        Math.Max(0, baseFill.R - 18),
                        Math.Max(0, baseFill.G - 22),
                        Math.Max(0, baseFill.B - 14)
                    )
                ElseIf isHovered Then
                    fillColor = Color.FromArgb(
                        Math.Min(255, baseFill.R + 12),
                        Math.Min(255, baseFill.G + 24),
                        Math.Min(255, baseFill.B + 16)
                    )
                Else
                    fillColor = baseFill
                End If

                Dim drawRect As New RectangleF(1.0F, 1.0F, LoginBtn.ClientSize.Width - 2.0F, LoginBtn.ClientSize.Height - 2.0F)
                Dim safeRadius As Single = Math.Min(loginBtnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Using fillPath As Drawing2D.GraphicsPath = buildLoginBtnPath(drawRect, safeRadius),
                      brush As New SolidBrush(fillColor)
                    g.FillPath(brush, fillPath)
                End Using

                Dim textColor As Color = If(LoginBtn.ForeColor <> Color.Transparent, LoginBtn.ForeColor, Color.White)
                TextRenderer.DrawText(
                    g,
                    LoginBtn.Text,
                    LoginBtn.Font,
                    Rectangle.Round(drawRect),
                    textColor,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                )
            End Sub
        End If

        LoginBtn.Invalidate()
    End Sub

    Private Sub Login_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
        If e.Control AndAlso e.Shift AndAlso e.KeyCode = Keys.D Then
            e.SuppressKeyPress = True
            OpenServerSettings_Click(Me, EventArgs.Empty)
            Return
        End If
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            LoginBtn.PerformClick()
        End If
    End Sub

    Private Sub Login_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        If loginDesignScaled Then
            PositionServerSettingsBar()
            Return
        End If

        'Scale the existing login design to use most of the maximized window.
        Dim widthScale As Single = CSng(ClientSize.Width / 1000.0F)
        Dim heightScale As Single = CSng(ClientSize.Height / 650.0F)
        Dim scale As Single = Math.Min(2.0F, Math.Max(1.0F, Math.Min(widthScale, heightScale)))

        NavBar.Scale(New SizeF(scale, scale))
        ApplySmoothLoginButtonStyle()
        loginDesignScaled = True
        LayoutPasswordVisibilityIcons()
        CenterLoginDesign()
        PositionServerSettingsBar()
    End Sub

    Private Sub Login_Resize(sender As Object, e As EventArgs) Handles MyBase.Resize
        If loginDesignScaled Then CenterLoginDesign()
        PositionServerSettingsBar()
    End Sub

    Private Sub CenterLoginDesign()
        NavBar.Left = Math.Max(0, (ClientSize.Width - NavBar.Width) \ 2)
        NavBar.Top = Math.Max(0, (ClientSize.Height - NavBar.Height) \ 2)
    End Sub

    Private Sub LayoutPasswordVisibilityIcons()
        If PasswordField Is Nothing OrElse hidepass Is Nothing OrElse passvisible Is Nothing Then Return
        ' Keep the password field at its full width and overlay the eye icons inside its right edge.
        Dim iconLeft = PasswordField.Right - hidepass.Width - 6
        Dim iconTop = PasswordField.Top + (PasswordField.Height - hidepass.Height) \ 2
        hidepass.SetBounds(iconLeft, iconTop, hidepass.Width, hidepass.Height)
        passvisible.SetBounds(iconLeft, iconTop, passvisible.Width, passvisible.Height)
        If hidepass.Visible Then hidepass.BringToFront()
        If passvisible.Visible Then passvisible.BringToFront()
    End Sub

    Private Sub NavBar_SizeChanged(sender As Object, e As EventArgs)
        ApplyRoundedRegion(NavBar, Math.Min(24, Math.Min(NavBar.Width, NavBar.Height) \ 4))
    End Sub

    Private Sub LoginIcon_SizeChanged(sender As Object, e As EventArgs)
        ApplyRoundedRegion(LoginIcon, Math.Min(34, Math.Min(LoginIcon.Width, LoginIcon.Height) \ 2))
    End Sub

    Private Sub LoginBtn_SizeChanged(sender As Object, e As EventArgs)
        ApplyRoundedRegion(LoginBtn, Math.Min(18, Math.Max(1, LoginBtn.Height \ 2)))
    End Sub

    Private Sub ApplyRoundedRegion(control As Control, corner As Integer)
        If control.Width <= 0 OrElse control.Height <= 0 Then Return

        corner = Math.Max(1, Math.Min(corner, Math.Min(control.Width, control.Height)))
        Using path As New Drawing2D.GraphicsPath()
            path.AddArc(0, 0, corner, corner, 180, 90)
            path.AddArc(control.Width - corner, 0, corner, corner, 270, 90)
            path.AddArc(control.Width - corner, control.Height - corner, corner, corner, 0, 90)
            path.AddArc(0, control.Height - corner, corner, corner, 90, 90)
            path.CloseFigure()

            Dim previousRegion = control.Region
            control.Region = New Region(path)
            If previousRegion IsNot Nothing Then previousRegion.Dispose()
        End Using
    End Sub

    Private Sub imageLogin_Paint(sender As Object, e As PaintEventArgs)
        Dim bounds = imageLogin.ClientRectangle
        e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Using gradient As New Drawing2D.LinearGradientBrush(bounds,
                Color.FromArgb(53, 158, 108), Color.FromArgb(20, 100, 60),
                Drawing2D.LinearGradientMode.ForwardDiagonal)
            e.Graphics.FillRectangle(gradient, bounds)
        End Using
        Using lightShape As New SolidBrush(Color.FromArgb(48, Color.White))
            e.Graphics.FillPolygon(lightShape, {
                New Point(0, 0), New Point(bounds.Width, 0),
                New Point(bounds.Width \ 2, bounds.Height \ 3), New Point(0, bounds.Height \ 4)})
        End Using
        Using warmShape As New SolidBrush(Color.FromArgb(35, 8, 68, 42))
            e.Graphics.FillPolygon(warmShape, {
                New Point(0, CInt(bounds.Height * 0.65)),
                New Point(CInt(bounds.Width * 0.64), CInt(bounds.Height * 0.42)),
                New Point(bounds.Width, CInt(bounds.Height * 0.64)),
                New Point(bounds.Width, bounds.Height), New Point(0, bounds.Height)})
        End Using
        Using detailPen As New Pen(Color.FromArgb(54, Color.White), 1.0F)
            e.Graphics.DrawArc(detailPen, CInt(bounds.Width * 0.45), -40,
                               CInt(bounds.Width * 0.7), 170, 15, 145)
            e.Graphics.DrawLine(detailPen, 0, CInt(bounds.Height * 0.25), bounds.Width, 0)
        End Using
    End Sub

    Private Sub LoginBtn_Click(sender As Object, e As EventArgs) Handles LoginBtn.Click
        Dim username = UsernameField.Text.Trim()
        Dim password = PasswordField.Text

        If String.IsNullOrWhiteSpace(username) AndAlso String.IsNullOrEmpty(password) Then
            ThemedMessageBox.Show(
                "Username and password are required.",
                "Login",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            Return
        End If

        If String.IsNullOrWhiteSpace(username) Then
            ThemedMessageBox.Show("Username is required.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Information)
            UsernameField.Focus()
            Return
        End If

        If String.IsNullOrEmpty(password) Then
            ThemedMessageBox.Show("Password is required.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Information)
            PasswordField.Focus()
            Return
        End If

        Try
            Dim userId As Integer
            Dim fullName As String
            Dim staffInitials As String
            Dim role As String

            Using connection = GetConnection()
                connection.Open()

                Const query = "SELECT user_id AS UserID, " &
                              "username AS Username, " &
                              "full_name AS FullName, " &
                              "staff_initials AS StaffInitials, " &
                              "role AS Role, " &
                              "password_hash AS PasswordHash, " &
                              "is_active AS IsActive " &
                              "FROM users " &
                              "WHERE username = @username LIMIT 1"

                Using command As New MySqlCommand(query, connection)
                    command.Parameters.AddWithValue("@username", username)

                    Using reader = command.ExecuteReader()
                        If Not reader.Read() Then
                            ThemedMessageBox.Show("Username was not found.", "Login failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                            UsernameField.Focus()
                            Return
                        End If

                        If Not VerifyPassword(password, reader.GetString("PasswordHash")) Then
                            ThemedMessageBox.Show("Incorrect password.", "Login failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                            PasswordField.Clear()
                            PasswordField.Focus()
                            Return
                        End If

                        If Not reader.GetBoolean("IsActive") Then
                            ThemedMessageBox.Show("This account is inactive. Please contact the Super Admin.", "Login failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                            PasswordField.Clear()
                            PasswordField.Focus()
                            Return
                        End If

                        userId = reader.GetInt32("UserID")
                        fullName = reader.GetString("FullName")
                        staffInitials = If(reader.IsDBNull(reader.GetOrdinal("StaffInitials")), String.Empty, reader.GetString("StaffInitials"))
                        role = reader.GetString("Role")
                    End Using
                End Using
            End Using

            Dim normalizedRole = role.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "")

            ' Routes to the correct form based on the user's role in the database
            Select Case normalizedRole
                Case "superadmin", "superadministrator"
                    CompleteLogin(userId, username, fullName, staffInitials, role, New SuperAdmin())

                Case "admin", "administrator"
                    CompleteLogin(userId, username, fullName, staffInitials, role, New Admin())

                Case "staff"
                    CompleteLogin(userId, username, fullName, staffInitials, role, New Staff())

                Case Else
                    ThemedMessageBox.Show(
                        "This account has an unrecognized role.",
                        "Login failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning)

                    PasswordField.Clear()
                    PasswordField.Focus()
            End Select

        Catch ex As Exception
            UpdateServerStatusBadge(False)
            ThemedMessageBox.Show(
                "Login could not be completed. " & ex.Message & Environment.NewLine & Environment.NewLine &
                "Check the Host PC connection using 'Server Settings' below.",
                "Login error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub CompleteLogin(userId As Integer,
                          username As String,
                          fullName As String,
                          staffInitials As String,
                          role As String,
                          page As Form)

        UpdateServerStatusBadge(True)
        CurrentUserID = userId
        CurrentUsername = username
        CurrentFullName = fullName
        CurrentStaffInitials = staffInitials
        CurrentRole = role

        MyBase.Hide()

        page.StartPosition = FormStartPosition.CenterParent
        page.ShowDialog(Me)   'Login is the owner of the user-level form.
        page.Dispose()

        'Clear the previous session.
        CurrentUserID = 0
        CurrentUsername = ""
        CurrentFullName = ""
        CurrentStaffInitials = ""
        CurrentRole = ""

        PasswordField.Clear()
        Me.Show()
        Me.Activate()
        PositionServerSettingsBar()
        TryConnectAndInitializeDatabase(promptToConfigureOnFailure:=False)
        UsernameField.Focus()
    End Sub

    ' --- PASSWORD VISIBILITY TOGGLES ---
    Private Sub passvisible_Click(sender As Object, e As EventArgs) Handles passvisible.Click
        PasswordField.UseSystemPasswordChar = True
        passvisible.Visible = False
        hidepass.Visible = True
        hidepass.BringToFront()
    End Sub

    Private Sub hidepass_Click(sender As Object, e As EventArgs) Handles hidepass.Click
        PasswordField.UseSystemPasswordChar = False
        hidepass.Visible = False
        passvisible.Visible = True
        passvisible.BringToFront()
    End Sub

    Private Sub imageLogin_Click(sender As Object, e As EventArgs)

    End Sub
End Class
