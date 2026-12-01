Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Public Module ThemedMessageBox
    Private ReadOnly accentGreen As Color = Color.FromArgb(21, 145, 105)
    Private ReadOnly darkGreen As Color = Color.FromArgb(20, 100, 60)
    Private ReadOnly paleGreen As Color = Color.FromArgb(240, 248, 244)
    Private ReadOnly borderGreen As Color = Color.FromArgb(211, 226, 218)
    Private ReadOnly neutralButton As Color = Color.FromArgb(239, 242, 244)

    Public Function Show(text As String,
                         Optional caption As String = "",
                         Optional buttons As MessageBoxButtons = MessageBoxButtons.OK,
                         Optional icon As MessageBoxIcon = MessageBoxIcon.None,
                         Optional defaultButton As MessageBoxDefaultButton = MessageBoxDefaultButton.Button1) As DialogResult
        Return ShowCore(Nothing, text, caption, buttons, icon, defaultButton)
    End Function

    Public Function Show(owner As IWin32Window,
                         text As String,
                         Optional caption As String = "",
                         Optional buttons As MessageBoxButtons = MessageBoxButtons.OK,
                         Optional icon As MessageBoxIcon = MessageBoxIcon.None,
                         Optional defaultButton As MessageBoxDefaultButton = MessageBoxDefaultButton.Button1) As DialogResult
        Return ShowCore(owner, text, caption, buttons, icon, defaultButton)
    End Function

    Private Function ShowCore(owner As IWin32Window,
                              message As String,
                              caption As String,
                              buttons As MessageBoxButtons,
                              icon As MessageBoxIcon,
                              defaultButton As MessageBoxDefaultButton) As DialogResult
        ' Never pop blocking modal dialogs during background live-sync refreshes.
        If LiveSyncService.SuppressErrorDialogs Then
            Return PrimaryResult(buttons)
        End If

        ' Capture the active form before creating the modal dialog. Many validation
        ' alerts call this helper without explicitly passing an owner.
        Dim ownerForm = TryCast(owner, Form)
        If ownerForm IsNot Nothing AndAlso Not ownerForm.TopLevel Then
            ownerForm = TryCast(ownerForm.TopLevelControl, Form)
        End If
        If ownerForm Is Nothing Then ownerForm = Form.ActiveForm
        If ownerForm IsNot Nothing AndAlso String.Equals(ownerForm.Name, "themedDialogDimOverlay", StringComparison.Ordinal) Then
            ownerForm = ownerForm.Owner
        End If
        If ownerForm IsNot Nothing AndAlso Not ownerForm.TopLevel Then
            ownerForm = TryCast(ownerForm.TopLevelControl, Form)
        End If
        If ownerForm Is Nothing Then
            For i As Integer = Application.OpenForms.Count - 1 To 0 Step -1
                Dim candidate = Application.OpenForms(i)
                If candidate IsNot Nothing AndAlso Not candidate.IsDisposed AndAlso candidate.Visible AndAlso candidate.TopLevel AndAlso
                   Not String.Equals(candidate.Name, "themedDialogDimOverlay", StringComparison.Ordinal) Then
                    ownerForm = candidate
                    Exit For
                End If
            Next
        End If
        Dim dialogOwner As IWin32Window = If(ownerForm, owner)
        Dim titleText = If(String.IsNullOrWhiteSpace(caption), "Notice", caption)
        Dim messageText = If(message, String.Empty)
        Const dialogWidth As Integer = 460
        Const headerHeight As Integer = 48
        Const footerHeight As Integer = 68
        Const horizontalPadding As Integer = 24
        Const iconSize As Integer = 54
        Const iconGap As Integer = 18
        Dim messageWidth = dialogWidth - horizontalPadding * 2 - iconSize - iconGap
        Dim messageFont As New Font("Segoe UI", 10.0F, FontStyle.Regular)
        Dim measuredMessage = TextRenderer.MeasureText(messageText, messageFont,
            New Size(messageWidth, 1200), TextFormatFlags.WordBreak Or TextFormatFlags.TextBoxControl)
        Dim bodyHeight = Math.Max(94, measuredMessage.Height + 34)
        Dim screenHeight = Screen.PrimaryScreen.WorkingArea.Height
        bodyHeight = Math.Min(bodyHeight, Math.Max(112, screenHeight - headerHeight - footerHeight - 100))

        Using dialog As New Form With {
            .Text = titleText,
            .ClientSize = New Size(dialogWidth, headerHeight + bodyHeight + footerHeight),
            .FormBorderStyle = FormBorderStyle.None,
            .StartPosition = FormStartPosition.CenterParent,
            .ShowInTaskbar = False,
            .MinimizeBox = False,
            .MaximizeBox = False,
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F),
            .KeyPreview = True
        }
            Dim header As New Panel With {
                .Dock = DockStyle.Top,
                .Height = headerHeight,
                .BackColor = paleGreen
            }
            Dim title As New Label With {
                .Text = titleText,
                .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold),
                .ForeColor = darkGreen,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Location = New Point(18, 0),
                .Size = New Size(dialogWidth - 72, headerHeight)
            }
            Dim closeButton As New Button With {
                .Text = "×",
                .Font = New Font("Segoe UI Symbol", 15.0F),
                .ForeColor = Color.FromArgb(96, 112, 103),
                .BackColor = paleGreen,
                .FlatStyle = FlatStyle.Flat,
                .UseVisualStyleBackColor = False,
                .Size = New Size(42, 38),
                .Location = New Point(dialogWidth - 48, 5),
                .Cursor = Cursors.Hand,
                .TabStop = False
            }
            closeButton.FlatAppearance.BorderSize = 0
            closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 239, 231)
            AddHandler closeButton.Click,
                Sub(sender, e)
                    dialog.DialogResult = CloseResult(buttons)
                    dialog.Close()
                End Sub
            header.Controls.Add(title)
            header.Controls.Add(closeButton)

            Dim body As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 2,
                .RowCount = 1,
                .Padding = New Padding(horizontalPadding, 16, horizontalPadding, 10),
                .BackColor = Color.White
            }
            body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, iconSize + iconGap))
            body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            body.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

            Dim iconBadge As New Panel With {
                .Size = New Size(iconSize, iconSize),
                .Margin = New Padding(0, 1, iconGap, 0),
                .BackColor = Color.Transparent
            }
            AddHandler iconBadge.Paint, Sub(sender, e) PaintDialogIcon(e.Graphics, iconBadge.ClientRectangle, icon, messageText)
            Dim bodyText As New Label With {
                .Text = messageText,
                .Dock = DockStyle.Fill,
                .Font = messageFont,
                .ForeColor = Color.FromArgb(47, 61, 54),
                .TextAlign = ContentAlignment.MiddleLeft,
                .AutoEllipsis = False,
                .Padding = New Padding(0, 0, 2, 0)
            }
            body.Controls.Add(iconBadge, 0, 0)
            body.Controls.Add(bodyText, 1, 0)

            Dim footer As New Panel With {
                .Dock = DockStyle.Bottom,
                .Height = footerHeight,
                .BackColor = paleGreen,
                .Padding = New Padding(8, 12, 16, 12)
            }
            AddHandler footer.Paint,
                Sub(sender, e)
                    Using separator As New Pen(borderGreen)
                        e.Graphics.DrawLine(separator, 0, 0, footer.Width, 0)
                    End Using
                End Sub
            Dim actions As New FlowLayoutPanel With {
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .FlowDirection = FlowDirection.RightToLeft,
                .WrapContents = False,
                .BackColor = paleGreen,
                .Margin = New Padding(0)
            }
            Dim buttonSpecs = GetButtonSpecs(buttons)
            For Each spec In buttonSpecs
                Dim actionButton = CreateActionButton(spec.Text, spec.Result = PrimaryResult(buttons), spec.Result)
                actions.Controls.Add(actionButton)
                If spec.Result = DefaultResult(buttons, defaultButton) Then dialog.AcceptButton = actionButton
                If spec.Result = CloseResult(buttons) Then dialog.CancelButton = actionButton
            Next
            footer.Controls.Add(actions)

            dialog.Controls.Add(body)
            dialog.Controls.Add(footer)
            dialog.Controls.Add(header)
            AddHandler dialog.Paint,
                Sub(sender, e)
                    If dialog.ClientSize.Width < 2 OrElse dialog.ClientSize.Height < 2 Then Return
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using borderPen As New Pen(borderGreen, 1.0F)
                        Dim bounds As New Rectangle(0, 0, dialog.ClientSize.Width - 1, dialog.ClientSize.Height - 1)
                        Using path As New GraphicsPath()
                            Dim radius = 14
                            Dim diameter = radius * 2
                            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
                            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
                            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
                            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
                            path.CloseFigure()
                            e.Graphics.DrawPath(borderPen, path)
                        End Using
                    End Using
                End Sub
            AddHandler dialog.Resize, Sub(sender, e) ApplyRoundedRegion(dialog, 14)
            AddHandler dialog.Shown, Sub(sender, e) ApplyRoundedRegion(dialog, 14)
            ThemedDialogStyler.AttachDimOverlay(dialog, ownerForm)

            If dialogOwner IsNot Nothing AndAlso (Not TypeOf dialogOwner Is Form OrElse DirectCast(dialogOwner, Form).Handle <> IntPtr.Zero) Then
                Return dialog.ShowDialog(dialogOwner)
            End If
            Return dialog.ShowDialog()
        End Using
    End Function

    Private Function GetButtonSpecs(buttons As MessageBoxButtons) As List(Of (Text As String, Result As DialogResult))
        Select Case buttons
            Case MessageBoxButtons.OKCancel
                Return New List(Of (String, DialogResult)) From {("OK", DialogResult.OK), ("Cancel", DialogResult.Cancel)}
            Case MessageBoxButtons.YesNo
                Return New List(Of (String, DialogResult)) From {("Yes", DialogResult.Yes), ("No", DialogResult.No)}
            Case MessageBoxButtons.YesNoCancel
                Return New List(Of (String, DialogResult)) From {("Yes", DialogResult.Yes), ("No", DialogResult.No), ("Cancel", DialogResult.Cancel)}
            Case MessageBoxButtons.RetryCancel
                Return New List(Of (String, DialogResult)) From {("Retry", DialogResult.Retry), ("Cancel", DialogResult.Cancel)}
            Case MessageBoxButtons.AbortRetryIgnore
                Return New List(Of (String, DialogResult)) From {("Abort", DialogResult.Abort), ("Retry", DialogResult.Retry), ("Ignore", DialogResult.Ignore)}
            Case Else
                Return New List(Of (String, DialogResult)) From {("OK", DialogResult.OK)}
        End Select
    End Function

    Private Function CreateActionButton(label As String, isPrimary As Boolean, result As DialogResult) As Button
        Dim button As New Button With {
            .Text = label,
            .DialogResult = result,
            .Size = New Size(If(label.Length > 7, 104, 88), 36),
            .Margin = New Padding(8, 0, 0, 0),
            .Padding = New Padding(9, 0, 9, 0),
            .BackColor = If(isPrimary, accentGreen, neutralButton),
            .ForeColor = If(isPrimary, Color.White, darkGreen),
            .FlatStyle = FlatStyle.Flat,
            .UseVisualStyleBackColor = False,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Cursor = Cursors.Hand
        }
        button.FlatAppearance.BorderSize = 0
        button.FlatAppearance.MouseOverBackColor = If(isPrimary, Color.FromArgb(18, 127, 91), Color.FromArgb(228, 235, 231))
        button.FlatAppearance.MouseDownBackColor = If(isPrimary, darkGreen, Color.FromArgb(218, 228, 222))
        AddHandler button.Resize, Sub(sender, e) ApplyRoundedRegion(button, 11)
        ApplyRoundedRegion(button, 11)
        Return button
    End Function

    Private Function PrimaryResult(buttons As MessageBoxButtons) As DialogResult
        Select Case buttons
            Case MessageBoxButtons.YesNo, MessageBoxButtons.YesNoCancel : Return DialogResult.Yes
            Case MessageBoxButtons.RetryCancel : Return DialogResult.Retry
            Case MessageBoxButtons.AbortRetryIgnore : Return DialogResult.Abort
            Case Else : Return DialogResult.OK
        End Select
    End Function

    Private Function CloseResult(buttons As MessageBoxButtons) As DialogResult
        Select Case buttons
            Case MessageBoxButtons.OKCancel, MessageBoxButtons.YesNoCancel, MessageBoxButtons.RetryCancel : Return DialogResult.Cancel
            Case MessageBoxButtons.YesNo : Return DialogResult.No
            Case MessageBoxButtons.AbortRetryIgnore : Return DialogResult.Ignore
            Case Else : Return DialogResult.OK
        End Select
    End Function

    Private Function DefaultResult(buttons As MessageBoxButtons, defaultButton As MessageBoxDefaultButton) As DialogResult
        Dim specs = GetButtonSpecs(buttons)
        Dim index As Integer
        Select Case defaultButton
            Case MessageBoxDefaultButton.Button2 : index = 1
            Case MessageBoxDefaultButton.Button3 : index = 2
            Case Else : index = 0
        End Select
        Return specs(Math.Min(index, specs.Count - 1)).Result
    End Function

    Private Sub PaintDialogIcon(graphics As Graphics, bounds As Rectangle, icon As MessageBoxIcon, message As String)
        graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim isSuccess = message.IndexOf("success", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                        message.IndexOf("successfully", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                        message.IndexOf("recorded!", StringComparison.OrdinalIgnoreCase) >= 0
        Dim isWarning = icon = MessageBoxIcon.Warning OrElse icon = MessageBoxIcon.Exclamation
        Dim isError = icon = MessageBoxIcon.Error OrElse icon = MessageBoxIcon.Hand OrElse icon = MessageBoxIcon.Stop
        Dim isQuestion = icon = MessageBoxIcon.Question
        Dim fill = If(isWarning OrElse isError, Color.FromArgb(225, 243, 234), paleGreen)
        Using badgeBrush As New SolidBrush(fill)
            graphics.FillEllipse(badgeBrush, 1, 1, bounds.Width - 2, bounds.Height - 2)
        End Using
        If isWarning Then
            Dim triangle = {New Point(bounds.Width \ 2, 11), New Point(10, bounds.Height - 11), New Point(bounds.Width - 10, bounds.Height - 11)}
            Using outline As New Pen(darkGreen, 2.2F), symbolBrush As New SolidBrush(darkGreen)
                outline.LineJoin = LineJoin.Round
                graphics.DrawPolygon(outline, triangle)
                Using symbolFont As New Font("Segoe UI", 17.0F, FontStyle.Bold)
                    TextRenderer.DrawText(graphics, "!", symbolFont, New Rectangle(16, 17, bounds.Width - 32, bounds.Height - 24), darkGreen,
                                          TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                End Using
            End Using
            Return
        End If

        Dim glyph = If(isSuccess, "✓", If(isError, "×", If(isQuestion, "?", "i")))
        Using glyphFont As New Font("Segoe UI", If(isError, 25.0F, 21.0F), FontStyle.Bold)
            TextRenderer.DrawText(graphics, glyph, glyphFont, bounds, darkGreen,
                                  TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
        End Using
    End Sub

    Private Sub ApplyRoundedRegion(control As Control, radius As Integer)
        If control Is Nothing OrElse control.Width < 2 OrElse control.Height < 2 Then Return
        Dim diameter = Math.Min(radius * 2, Math.Min(control.Width, control.Height))
        Using path As New GraphicsPath()
            path.AddArc(0, 0, diameter, diameter, 180, 90)
            path.AddArc(control.Width - diameter - 1, 0, diameter, diameter, 270, 90)
            path.AddArc(control.Width - diameter - 1, control.Height - diameter - 1, diameter, diameter, 0, 90)
            path.AddArc(0, control.Height - diameter - 1, diameter, diameter, 90, 90)
            path.CloseFigure()
            control.Region = New Region(path)
        End Using
    End Sub
End Module

Public Module ThemedInputDialog
    Private ReadOnly darkGreen As Color = Color.FromArgb(20, 100, 60)
    Private ReadOnly accentGreen As Color = Color.FromArgb(21, 145, 105)
    Private ReadOnly paleGreen As Color = Color.FromArgb(240, 248, 244)
    Private ReadOnly borderGreen As Color = Color.FromArgb(211, 226, 218)

    Public Function ShowInput(owner As IWin32Window,
                              titleText As String,
                              promptText As String,
                              Optional initialValue As String = "") As String
        Dim value As String = String.Empty
        Const dialogWidth As Integer = 460
        Using dialog As New Form With {
            .Text = titleText,
            .ClientSize = New Size(dialogWidth, 226),
            .FormBorderStyle = FormBorderStyle.None,
            .StartPosition = FormStartPosition.CenterParent,
            .ShowInTaskbar = False,
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F)
        }
            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 48, .BackColor = paleGreen}
            header.Controls.Add(New Label With {.Text = titleText, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(18, 0), .Size = New Size(420, 48), .TextAlign = ContentAlignment.MiddleLeft})
            Dim content As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(22, 14, 22, 10)}
            content.Controls.Add(New Label With {.Text = promptText, .Font = New Font("Segoe UI", 9.5F), .ForeColor = Color.FromArgb(47, 61, 54), .Location = New Point(22, 8), .Size = New Size(400, 42), .TextAlign = ContentAlignment.MiddleLeft})
            Dim input As New TextBox With {.Text = If(initialValue, String.Empty), .Location = New Point(22, 56), .Size = New Size(400, 27), .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0)}
            content.Controls.Add(input)
            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 64, .BackColor = paleGreen, .Padding = New Padding(10, 12, 16, 10)}
            AddHandler footer.Paint,
                Sub(sender, e)
                    Using p As New Pen(borderGreen)
                        e.Graphics.DrawLine(p, 0, 0, footer.Width, 0)
                    End Using
                End Sub
            Dim actions As New FlowLayoutPanel With {.Dock = DockStyle.Right, .AutoSize = True, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False, .BackColor = paleGreen}
            Dim ok As New Button With {.Text = "OK", .Size = New Size(88, 36), .BackColor = accentGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .DialogResult = DialogResult.OK, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand, .Margin = New Padding(8, 0, 0, 0)}
            Dim cancel As New Button With {.Text = "Cancel", .Size = New Size(88, 36), .BackColor = Color.FromArgb(239, 242, 244), .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .DialogResult = DialogResult.Cancel, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand, .Margin = New Padding(8, 0, 0, 0)}
            For Each button In {ok, cancel}
                button.FlatAppearance.BorderSize = 0
                button.FlatAppearance.MouseOverBackColor = If(button Is ok, Color.FromArgb(18, 127, 91), Color.FromArgb(228, 235, 231))
                AddHandler button.Resize, Sub(sender, e) ApplyRoundedRegion(button, 8)
            Next
            actions.Controls.Add(ok)
            actions.Controls.Add(cancel)
            footer.Controls.Add(actions)
            dialog.Controls.Add(content)
            dialog.Controls.Add(footer)
            dialog.Controls.Add(header)
            dialog.AcceptButton = ok
            dialog.CancelButton = cancel
            AddHandler dialog.Shown, Sub(sender, e) ApplyRoundedRegion(dialog, 14)
            ThemedDialogStyler.AttachDimOverlay(dialog, Form.ActiveForm)
            If owner IsNot Nothing Then
                If dialog.ShowDialog(owner) = DialogResult.OK Then value = input.Text
            ElseIf dialog.ShowDialog() = DialogResult.OK Then
                value = input.Text
            End If
        End Using
        Return value
    End Function

    Private Sub ApplyRoundedRegion(control As Control, radius As Integer)
        If control Is Nothing OrElse control.Width < 2 OrElse control.Height < 2 Then Return
        Dim diameter = Math.Min(radius * 2, Math.Min(control.Width, control.Height))
        Using path As New GraphicsPath()
            path.AddArc(0, 0, diameter, diameter, 180, 90)
            path.AddArc(control.Width - diameter - 1, 0, diameter, diameter, 270, 90)
            path.AddArc(control.Width - diameter - 1, control.Height - diameter - 1, diameter, diameter, 0, 90)
            path.AddArc(0, control.Height - diameter - 1, diameter, diameter, 90, 90)
            path.CloseFigure()
            control.Region = New Region(path)
        End Using
    End Sub
End Module

Public Module ThemedDialogStyler
    Private ReadOnly darkGreen As Color = Color.FromArgb(20, 100, 60)
    Private ReadOnly accentGreen As Color = Color.FromArgb(21, 145, 105)
    Private ReadOnly paleGreen As Color = Color.FromArgb(240, 248, 244)
    Private ReadOnly borderGreen As Color = Color.FromArgb(211, 226, 218)
    Private ReadOnly neutralButton As Color = Color.FromArgb(239, 242, 244)

    Public Sub Apply(dialog As Form)
        If dialog Is Nothing Then Return
        dialog.FormBorderStyle = FormBorderStyle.None
        dialog.ShowInTaskbar = False
        dialog.MinimizeBox = False
        dialog.MaximizeBox = False
        dialog.BackColor = Color.White
        dialog.Font = New Font("Segoe UI", 9.0F)
        AddHandler dialog.Resize, Sub(sender, e) ApplyRoundedRegion(dialog, 14)
        AddHandler dialog.Shown, Sub(sender, e) ApplyRoundedRegion(dialog, 14)
        AddHandler dialog.Paint,
            Sub(sender, e)
                If dialog.ClientSize.Width < 2 OrElse dialog.ClientSize.Height < 2 Then Return
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                Using borderPen As New Pen(borderGreen, 1.0F)
                    Dim bounds As New Rectangle(0, 0, dialog.ClientSize.Width - 1, dialog.ClientSize.Height - 1)
                    Using path = CreateRoundedPath(bounds, 14)
                        e.Graphics.DrawPath(borderPen, path)
                    End Using
                End Using
            End Sub

        AttachDimOverlay(dialog, Form.ActiveForm)

        Dim header = dialog.Controls.OfType(Of Panel)().
            Where(Function(panel) panel.Dock = DockStyle.Top AndAlso panel.Height >= 44 AndAlso panel.Height <= 100).
            OrderBy(Function(panel) panel.Height).
            FirstOrDefault()
        If header Is Nothing AndAlso Not String.IsNullOrWhiteSpace(dialog.Text) Then
            header = CreateHeader(dialog)
        End If
        If header IsNot Nothing Then ApplyHeader(dialog, header)
        ApplyButtonStyles(dialog.Controls)
    End Sub

    Private ReadOnly attachedDialogs As New System.Runtime.CompilerServices.ConditionalWeakTable(Of Form, Object)()

    Private NotInheritable Class DimOverlayForm
        Inherits Form

        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property

        Protected Overrides ReadOnly Property CreateParams As CreateParams
            Get
                Dim cp = MyBase.CreateParams
                Const WS_EX_TRANSPARENT As Integer = &H20
                Const WS_EX_TOOLWINDOW As Integer = &H80
                Const WS_EX_NOACTIVATE As Integer = &H8000000
                cp.ExStyle = cp.ExStyle Or WS_EX_TRANSPARENT Or WS_EX_TOOLWINDOW Or WS_EX_NOACTIVATE
                Return cp
            End Get
        End Property
    End Class

    Public Sub AttachDimOverlay(dialog As Form, Optional ownerHint As Form = Nothing)
        If dialog Is Nothing Then Return
        Dim marker As Object = Nothing
        If attachedDialogs.TryGetValue(dialog, marker) Then Return
        attachedDialogs.Add(dialog, New Object())

        Dim originalOwner = ownerHint
        AddHandler dialog.Shown,
            Sub(sender, e)
                If dialog.IsDisposed OrElse Not dialog.Visible Then Return
                Dim owner = If(dialog.Owner, originalOwner)
                If owner IsNot Nothing AndAlso String.Equals(owner.Name, "themedDialogDimOverlay", StringComparison.Ordinal) Then
                    owner = owner.Owner
                End If
                If owner IsNot Nothing AndAlso Not owner.TopLevel Then
                    owner = TryCast(owner.TopLevelControl, Form)
                End If
                If owner Is Nothing OrElse owner Is dialog OrElse owner.IsDisposed OrElse Not owner.Visible Then Return

                Dim overlay As New DimOverlayForm With {
                    .Name = "themedDialogDimOverlay",
                    .FormBorderStyle = FormBorderStyle.None,
                    .ShowInTaskbar = False,
                    .StartPosition = FormStartPosition.Manual,
                    .Bounds = owner.Bounds,
                    .BackColor = Color.Black,
                    .Opacity = 0.36,
                    .ShowIcon = False
                }
                Dim syncBounds As EventHandler = Sub(syncSender, syncArgs)
                                                     If Not owner.IsDisposed AndAlso Not overlay.IsDisposed Then overlay.Bounds = owner.Bounds
                                                 End Sub
                Dim keepDialogInFront As EventHandler =
                    Sub(focusSender, focusArgs)
                        If Not dialog.IsDisposed AndAlso dialog.Visible Then
                            dialog.BringToFront()
                            dialog.Activate()
                        End If
                    End Sub
                Dim cleanupOverlay As Action =
                    Sub()
                        Try
                            RemoveHandler owner.Move, syncBounds
                            RemoveHandler owner.Resize, syncBounds
                        Catch
                        End Try
                        If Not overlay.IsDisposed Then
                            Try
                                overlay.Close()
                                overlay.Dispose()
                            Catch
                            End Try
                        End If
                    End Sub

                AddHandler owner.Move, syncBounds
                AddHandler owner.Resize, syncBounds
                AddHandler overlay.Activated, keepDialogInFront
                AddHandler overlay.Click, keepDialogInFront
                AddHandler dialog.FormClosed, Sub(closeSender, closeArgs) cleanupOverlay()
                AddHandler dialog.Disposed, Sub(disposeSender, disposeArgs) cleanupOverlay()

                Try
                    overlay.Show(owner)
                    dialog.BringToFront()
                    dialog.Activate()
                Catch
                    cleanupOverlay()
                End Try
            End Sub
    End Sub

    Private Function CreateHeader(dialog As Form) As Panel
        Const headerHeight As Integer = 50
        For Each control As Control In dialog.Controls
            If control.Dock = DockStyle.None Then
                control.Top += headerHeight
            End If
        Next
        dialog.ClientSize = New Size(dialog.ClientSize.Width, dialog.ClientSize.Height + headerHeight)
        Dim header As New Panel With {
            .Name = "themedDialogHeader",
            .Dock = DockStyle.Top,
            .Height = headerHeight,
            .BackColor = paleGreen
        }
        header.Controls.Add(New Label With {
            .Text = dialog.Text,
            .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold),
            .ForeColor = darkGreen,
            .Location = New Point(54, 0),
            .Size = New Size(Math.Max(100, dialog.ClientSize.Width - 110), headerHeight),
            .TextAlign = ContentAlignment.MiddleLeft
        })
        dialog.Controls.Add(header)
        header.BringToFront()
        Return header
    End Function

    Private Sub ApplyHeader(dialog As Form, header As Panel)
        If header.Controls.ContainsKey("themedDialogIcon") Then Return
        header.BackColor = paleGreen
        Dim titleLabel = header.Controls.OfType(Of Label)().
            Where(Function(label) label.Font.Bold AndAlso label.Font.Size >= 11.0F).
            OrderBy(Function(label) label.Top).
            FirstOrDefault()
        If titleLabel IsNot Nothing Then
            titleLabel.Location = New Point(Math.Max(titleLabel.Left, 54), titleLabel.Top)
            titleLabel.ForeColor = darkGreen
        End If

        For Each subtitle In header.Controls.OfType(Of Label)().Where(Function(label) label IsNot titleLabel AndAlso label.Left < 54)
            subtitle.Location = New Point(54, subtitle.Top)
        Next

        Dim badgeSize = Math.Min(34, Math.Max(26, header.Height - 14))
        Dim badge As New Panel With {
            .Name = "themedDialogIcon",
            .BackColor = Color.FromArgb(225, 243, 234),
            .Location = New Point(12, Math.Max(6, (header.Height - badgeSize) \ 2)),
            .Size = New Size(badgeSize, badgeSize)
        }
        AddHandler badge.Paint, Sub(sender, e) PaintHeaderIcon(e.Graphics, badge.ClientRectangle, dialog.Text)
        AddHandler badge.Resize, Sub(sender, e) ApplyRoundedRegion(badge, badgeSize \ 2)
        header.Controls.Add(badge)
        badge.BringToFront()

        If Not header.Controls.OfType(Of Button)().Any(Function(button) button.Name = "themedDialogClose") Then
            Dim closeButton As New Button With {
                .Name = "themedDialogClose",
                .Text = "×",
                .Font = New Font("Segoe UI Symbol", 14.0F),
                .ForeColor = Color.FromArgb(86, 105, 94),
                .BackColor = paleGreen,
                .FlatStyle = FlatStyle.Flat,
                .UseVisualStyleBackColor = False,
                .Size = New Size(32, 32),
                .Location = New Point(Math.Max(0, header.ClientSize.Width - 38), Math.Max(5, (header.Height - 32) \ 2)),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
                .Cursor = Cursors.Hand,
                .TabStop = False
            }
            closeButton.FlatAppearance.BorderSize = 0
            closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 239, 231)
            AddHandler closeButton.Click,
                Sub(sender, e)
                    dialog.DialogResult = DialogResult.Cancel
                    dialog.Close()
                End Sub
            header.Controls.Add(closeButton)
            closeButton.BringToFront()
        End If
    End Sub

    Private Sub ApplyButtonStyles(controls As Control.ControlCollection)
        For Each control As Control In controls
            Dim button = TryCast(control, Button)
            If button IsNot Nothing AndAlso button.Width >= 62 AndAlso button.Height >= 26 Then
                Dim label = If(button.Text, String.Empty).Trim()
                Dim isSecondary = button.DialogResult = DialogResult.Cancel OrElse
                                  button.DialogResult = DialogResult.No OrElse
                                  label.Equals("Cancel", StringComparison.OrdinalIgnoreCase) OrElse
                                  label.Equals("Close", StringComparison.OrdinalIgnoreCase) OrElse
                                  label.Equals("No", StringComparison.OrdinalIgnoreCase) OrElse
                                  label.StartsWith("Back", StringComparison.OrdinalIgnoreCase)
                button.FlatStyle = FlatStyle.Flat
                button.UseVisualStyleBackColor = False
                button.BackColor = If(isSecondary, neutralButton, accentGreen)
                button.ForeColor = If(isSecondary, darkGreen, Color.White)
                button.FlatAppearance.BorderSize = 0
                button.FlatAppearance.MouseOverBackColor = If(isSecondary, Color.FromArgb(228, 235, 231), Color.FromArgb(18, 127, 91))
                button.FlatAppearance.MouseDownBackColor = If(isSecondary, Color.FromArgb(218, 228, 222), darkGreen)
                AddHandler button.Resize, Sub(sender, e) ApplyRoundedRegion(button, 11)
                ApplyRoundedRegion(button, 11)
            End If
            If control.HasChildren Then ApplyButtonStyles(control.Controls)
        Next
    End Sub

    Private Sub PaintHeaderIcon(graphics As Graphics, bounds As Rectangle, title As String)
        graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim label = If(title, String.Empty).ToLowerInvariant()
        Using linePen As New Pen(darkGreen, 2.0F), fill As New SolidBrush(darkGreen)
            linePen.StartCap = LineCap.Round
            linePen.EndCap = LineCap.Round
            If label.Contains("pin") OrElse label.Contains("password") Then
                graphics.DrawEllipse(linePen, 7, 9, 12, 12)
                graphics.DrawLine(linePen, 18, 20, 27, 28)
                graphics.DrawLine(linePen, 23, 24, 26, 21)
                graphics.DrawLine(linePen, 26, 27, 29, 24)
            ElseIf label.Contains("account") OrElse label.Contains("employee") OrElse label.Contains("client") Then
                graphics.FillEllipse(fill, 12, 6, 10, 10)
                graphics.DrawArc(linePen, 7, 17, 21, 15, 180, 180)
            ElseIf label.Contains("price") OrElse label.Contains("expense") Then
                Using symbolFont As New Font("Segoe UI", 16.0F, FontStyle.Bold)
                    TextRenderer.DrawText(graphics, "₱", symbolFont, bounds, darkGreen,
                                          TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                End Using
            ElseIf label.Contains("cancel") OrElse label.Contains("delete") OrElse label.Contains("remove") OrElse label.Contains("confirm") Then
                Dim triangle = {New Point(bounds.Width \ 2, 5), New Point(5, bounds.Height - 5), New Point(bounds.Width - 5, bounds.Height - 5)}
                linePen.LineJoin = LineJoin.Round
                graphics.DrawPolygon(linePen, triangle)
                Using symbolFont As New Font("Segoe UI", 13.0F, FontStyle.Bold)
                    TextRenderer.DrawText(graphics, "!", symbolFont, New Rectangle(9, 8, bounds.Width - 18, bounds.Height - 12), darkGreen,
                                          TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                End Using
            ElseIf label.Contains("transaction") OrElse label.Contains("receipt") OrElse label.Contains("report") Then
                graphics.DrawRectangle(linePen, 8, 5, 18, 24)
                graphics.DrawLine(linePen, 12, 12, 22, 12)
                graphics.DrawLine(linePen, 12, 17, 22, 17)
                graphics.DrawLine(linePen, 12, 22, 20, 22)
            Else
                Using symbolFont As New Font("Segoe UI", 17.0F, FontStyle.Bold)
                    TextRenderer.DrawText(graphics, "i", symbolFont, bounds, darkGreen,
                                          TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                End Using
            End If
        End Using
    End Sub

    Private Sub ApplyRoundedRegion(control As Control, radius As Integer)
        If control Is Nothing OrElse control.Width < 2 OrElse control.Height < 2 Then Return
        Dim bounds As New Rectangle(0, 0, control.Width - 1, control.Height - 1)
        Using path = CreateRoundedPath(bounds, radius)
            control.Region = New Region(path)
        End Using
    End Sub

    Private Function CreateRoundedPath(bounds As Rectangle, radius As Integer) As GraphicsPath
        Dim path As New GraphicsPath()
        Dim diameter = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)))
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
        path.CloseFigure()
        Return path
    End Function
End Module
