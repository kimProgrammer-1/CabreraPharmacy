Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Public Module SidebarBranding
    Public Sub Apply(sidebar As Panel, logo As PictureBox, brandName As Label, logoutButton As Button)
        If sidebar Is Nothing Then Return

        If logo IsNot Nothing Then
            logo.Image = My.Resources.Resources.ed8bb44f_0265_4bb2_a677_771c15e67760
            logo.BackColor = Color.White
            logo.SizeMode = PictureBoxSizeMode.Zoom
            logo.SetBounds(Math.Max(0, (sidebar.ClientSize.Width - 76) \ 2), 22, 76, 76)

            Try
                Dim picProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If picProp IsNot Nothing Then picProp.SetValue(logo, True, Nothing)
            Catch
            End Try

            Dim buildLogoPath As Func(Of RectangleF, Single, Drawing2D.GraphicsPath) =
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

            Dim logoRadius As Single = 13.0F

            Dim updateLogoRegion As Action =
                Sub()
                    If logo.Width <= 1 OrElse logo.Height <= 1 Then Return
                    Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(logo.Width), CSng(logo.Height))
                    Using path As Drawing2D.GraphicsPath = buildLogoPath(clipRect, logoRadius + 1.5F)
                        Dim oldRegion = logo.Region
                        logo.Region = New Region(path)
                        oldRegion?.Dispose()
                    End Using
                End Sub

            updateLogoRegion()
            logo.Invalidate()

            If logo.AccessibleDescription <> "SmoothRoundedSidebarLogo" Then
                logo.AccessibleDescription = "SmoothRoundedSidebarLogo"

                AddHandler logo.HandleCreated,
                    Sub()
                        updateLogoRegion()
                        logo.Invalidate()
                    End Sub

                AddHandler logo.Resize,
                    Sub()
                        updateLogoRegion()
                        logo.Invalidate()
                    End Sub

                AddHandler logo.Paint,
                    Sub(sender, e)
                        If logo.ClientSize.Width <= 2 OrElse logo.ClientSize.Height <= 2 Then Return

                        Dim g As Graphics = e.Graphics
                        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                        g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                        g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                        g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                        Dim sidebarBg As Color = If(sidebar.BackColor <> Color.Transparent, sidebar.BackColor, Color.FromArgb(20, 100, 60))
                        g.Clear(sidebarBg)

                        Dim drawRect As New RectangleF(2.0F, 2.0F, logo.ClientSize.Width - 4.0F, logo.ClientSize.Height - 4.0F)
                        Dim safeRadius As Single = Math.Min(logoRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                        Using cardPath As Drawing2D.GraphicsPath = buildLogoPath(drawRect, safeRadius),
                              whiteBrush As New SolidBrush(Color.White),
                              softEdgePen As New Pen(Color.FromArgb(232, 244, 238), 1.35F)
                            softEdgePen.LineJoin = Drawing2D.LineJoin.Round
                            softEdgePen.StartCap = Drawing2D.LineCap.Round
                            softEdgePen.EndCap = Drawing2D.LineCap.Round
                            g.FillPath(whiteBrush, cardPath)
                            g.DrawPath(softEdgePen, cardPath)
                        End Using

                        If logo.Image IsNot Nothing Then
                            Dim pad As Single = 6.5F
                            Dim innerRect As New RectangleF(
                                drawRect.Left + pad,
                                drawRect.Top + pad,
                                Math.Max(1.0F, drawRect.Width - pad * 2.0F),
                                Math.Max(1.0F, drawRect.Height - pad * 2.0F)
                            )
                            Dim imgRatio As Single = CSng(logo.Image.Width) / Math.Max(1.0F, CSng(logo.Image.Height))
                            Dim boxRatio As Single = innerRect.Width / Math.Max(1.0F, innerRect.Height)
                            Dim targetRect As RectangleF

                            If imgRatio > boxRatio Then
                                Dim h As Single = innerRect.Width / imgRatio
                                targetRect = New RectangleF(innerRect.Left, innerRect.Top + (innerRect.Height - h) / 2.0F, innerRect.Width, h)
                            Else
                                Dim w As Single = innerRect.Height * imgRatio
                                targetRect = New RectangleF(innerRect.Left + (innerRect.Width - w) / 2.0F, innerRect.Top, w, innerRect.Height)
                            End If

                            Using clipCard As Drawing2D.GraphicsPath = buildLogoPath(drawRect, safeRadius)
                                g.SetClip(clipCard)
                                g.DrawImage(logo.Image, targetRect)
                                g.ResetClip()
                            End Using
                        End If
                    End Sub
            End If
        End If

        If brandName IsNot Nothing Then
            brandName.Text = "Cabrera's"
            brandName.AutoSize = False
            brandName.SetBounds(10, 101, sidebar.ClientSize.Width - 20, 24)
            brandName.TextAlign = ContentAlignment.MiddleCenter
            brandName.Font = New Font("Segoe UI", 13.0F, FontStyle.Bold)
            brandName.ForeColor = Color.White
            brandName.BackColor = Color.Transparent
        End If

        Dim subtitle = TryCast(sidebar.Controls("sidebarBrandSubtitle"), Label)
        If subtitle Is Nothing Then
            subtitle = New Label With {.Name = "sidebarBrandSubtitle", .AutoSize = False}
            sidebar.Controls.Add(subtitle)
        End If
        subtitle.Text = "Drugstore and Medical Supplies"
        subtitle.SetBounds(10, 125, sidebar.ClientSize.Width - 20, 30)
        subtitle.TextAlign = ContentAlignment.TopCenter
        subtitle.Font = New Font("Segoe UI", 8.5F, FontStyle.Regular)
        subtitle.ForeColor = Color.FromArgb(218, 237, 225)
        subtitle.BackColor = Color.Transparent
        subtitle.BringToFront()



        If logoutButton Is Nothing Then Return
        logoutButton.Text = "↪   Log Out"
        logoutButton.Size = New Size(sidebar.ClientSize.Width - 28, 40)
        logoutButton.Location = New Point(14, Math.Max(12, sidebar.ClientSize.Height - 56))
        logoutButton.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
        logoutButton.BackColor = Color.FromArgb(16, 122, 72)
        logoutButton.ForeColor = Color.White
        logoutButton.Font = New Font("Segoe UI", 9.5F, FontStyle.Bold)
        logoutButton.TextAlign = ContentAlignment.MiddleCenter
        logoutButton.FlatStyle = FlatStyle.Flat
        logoutButton.FlatAppearance.BorderSize = 0
        logoutButton.FlatAppearance.MouseOverBackColor = Color.Transparent
        logoutButton.FlatAppearance.MouseDownBackColor = Color.Transparent
        logoutButton.UseVisualStyleBackColor = False
        logoutButton.Cursor = Cursors.Hand

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(logoutButton, True, Nothing)
        Catch
        End Try

        Dim buildLogoutPath As Func(Of RectangleF, Single, Drawing2D.GraphicsPath) =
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

        Dim logoutRadius As Single = 11.5F

        Dim updateLogoutRegion As Action =
        Sub()
            If logoutButton.Width <= 1 OrElse logoutButton.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(logoutButton.Width), CSng(logoutButton.Height))
            Using path As Drawing2D.GraphicsPath = buildLogoutPath(clipRect, logoutRadius + 1.0F)
                Dim oldRegion = logoutButton.Region
                logoutButton.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateLogoutRegion()
        logoutButton.Invalidate()

        If logoutButton.AccessibleDescription <> "SmoothRoundedSidebarLogout" Then
            logoutButton.AccessibleDescription = "SmoothRoundedSidebarLogout"

            Dim isHovered As Boolean = False
            Dim isPressed As Boolean = False

            AddHandler logoutButton.HandleCreated,
            Sub()
                updateLogoutRegion()
                logoutButton.Invalidate()
            End Sub

            AddHandler logoutButton.Resize,
            Sub()
                updateLogoutRegion()
                logoutButton.Invalidate()
            End Sub

            AddHandler logoutButton.MouseEnter,
            Sub()
                isHovered = True
                logoutButton.Invalidate()
            End Sub

            AddHandler logoutButton.MouseLeave,
            Sub()
                isHovered = False
                isPressed = False
                logoutButton.Invalidate()
            End Sub

            AddHandler logoutButton.MouseDown,
            Sub(sender, e)
                If e.Button = MouseButtons.Left Then
                    isPressed = True
                    logoutButton.Invalidate()
                End If
            End Sub

            AddHandler logoutButton.MouseUp,
            Sub()
                isPressed = False
                logoutButton.Invalidate()
            End Sub

            AddHandler logoutButton.Paint,
            Sub(sender, e)
                If logoutButton.ClientSize.Width <= 2 OrElse logoutButton.ClientSize.Height <= 2 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                Dim parentBg As Color = If(logoutButton.Parent IsNot Nothing AndAlso logoutButton.Parent.BackColor <> Color.Transparent, logoutButton.Parent.BackColor, Color.White)
                g.Clear(parentBg)

                Dim fillColor As Color
                If isPressed Then
                    fillColor = Color.FromArgb(12, 96, 56)
                ElseIf isHovered Then
                    fillColor = Color.FromArgb(24, 140, 84)
                Else
                    fillColor = Color.FromArgb(16, 122, 72)
                End If

                Dim rimColor As Color = Color.FromArgb(54, 148, 102)
                Dim drawRect As New RectangleF(1.5F, 1.5F, logoutButton.ClientSize.Width - 3.0F, logoutButton.ClientSize.Height - 3.0F)
                Dim safeRadius As Single = Math.Min(logoutRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Using fillPath As Drawing2D.GraphicsPath = buildLogoutPath(drawRect, safeRadius),
                      brush As New SolidBrush(fillColor),
                      rimPen As New Pen(rimColor, 1.25F)
                    rimPen.LineJoin = Drawing2D.LineJoin.Round
                    rimPen.StartCap = Drawing2D.LineCap.Round
                    rimPen.EndCap = Drawing2D.LineCap.Round
                    g.FillPath(brush, fillPath)
                    g.DrawPath(rimPen, fillPath)
                End Using

                TextRenderer.DrawText(
                    g,
                    logoutButton.Text,
                    logoutButton.Font,
                    Rectangle.Round(drawRect),
                    Color.White,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                )
            End Sub
        End If
    End Sub

    Private Sub SetRoundedRegion(control As Control, radius As Integer)
        If control Is Nothing OrElse control.Width <= 0 OrElse control.Height <= 0 Then Return
        Dim diameter = Math.Min(radius * 2, Math.Min(control.Width, control.Height))
        Dim bounds As New Rectangle(0, 0, control.Width, control.Height)
        Using path As New GraphicsPath()
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
            path.CloseFigure()
            Dim oldRegion = control.Region
            control.Region = New Region(path)
            If oldRegion IsNot Nothing Then oldRegion.Dispose()
        End Using
    End Sub
End Module
