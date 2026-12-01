Imports System.Drawing
Imports System.Windows.Forms
Imports System.Data
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Diagnostics
Imports System.IO
Imports MySql.Data.MySqlClient
Imports System.Threading.Tasks

Public Class Admin

    'FOR ROUNDED BUTTONS SA SIDE NAV INI HEHE
    Private Sub Form_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        MakeButtonRounded(navDashboard, 15)
        MakeButtonRounded(navPriceManager, 15)
        MakeButtonRounded(navInventory, 15)
        MakeButtonRounded(navReports, 15)


    End Sub

    Private Sub MakeButtonRounded(btn As Button,
                                  radius As Integer,
                                  Optional borderColor As Color = Nothing,
                                  Optional borderThickness As Integer = 0,
                                  Optional hoverTintColor As Color = Nothing)
        If btn Is Nothing Then Return

        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent
        btn.UseVisualStyleBackColor = False

        Try
            Dim prop = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If prop IsNot Nothing Then prop.SetValue(btn, True, Nothing)
        Catch
        End Try

        Dim isHovered As Boolean = False
        Dim isPressed As Boolean = False

        Dim applyClip As Action =
            Sub()
                If btn.Width <= 1 OrElse btn.Height <= 1 Then Return
                Dim clipRect As New RectangleF(0.5F, 0.5F, btn.Width - 1.0F, btn.Height - 1.0F)
                Using path As GraphicsPath = GetRoundPath(clipRect, CSng(radius))
                    Dim previousRegion = btn.Region
                    btn.Region = New Region(path)
                    If previousRegion IsNot Nothing Then previousRegion.Dispose()
                End Using
            End Sub

        applyClip()

        AddHandler btn.HandleCreated,
            Sub(sender As Object, e As EventArgs)
                applyClip()
                btn.Invalidate()
            End Sub

        AddHandler btn.Resize,
            Sub(sender As Object, e As EventArgs)
                applyClip()
                btn.Invalidate()
            End Sub

        AddHandler btn.MouseEnter,
            Sub(sender As Object, e As EventArgs)
                isHovered = True
                btn.Invalidate()
            End Sub

        AddHandler btn.MouseLeave,
            Sub(sender As Object, e As EventArgs)
                isHovered = False
                isPressed = False
                btn.Invalidate()
            End Sub

        AddHandler btn.MouseDown,
            Sub(sender As Object, e As MouseEventArgs)
                If e.Button = MouseButtons.Left Then
                    isPressed = True
                    btn.Invalidate()
                End If
            End Sub

        AddHandler btn.MouseUp,
            Sub(sender As Object, e As MouseEventArgs)
                isPressed = False
                btn.Invalidate()
            End Sub

        AddHandler btn.Paint,
            Sub(sender As Object, e As PaintEventArgs)
                Dim target = TryCast(sender, Button)
                If target Is Nothing OrElse target.ClientSize.Width <= 1 OrElse target.ClientSize.Height <= 1 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = SmoothingMode.AntiAlias
                g.PixelOffsetMode = PixelOffsetMode.HighQuality
                g.CompositingQuality = CompositingQuality.HighQuality
                g.InterpolationMode = InterpolationMode.HighQualityBicubic

                Dim parentBg As Color = If(target.Parent IsNot Nothing AndAlso target.Parent.BackColor <> Color.Transparent,
                                           target.Parent.BackColor,
                                           Me.BackColor)

                g.Clear(parentBg)

                Dim drawRect As New RectangleF(1.0F, 1.0F, target.ClientSize.Width - 2.0F, target.ClientSize.Height - 2.0F)
                Dim effectiveRadius As Single = Math.Min(CSng(radius), Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Dim fillColor As Color = target.BackColor
                If isPressed Then
                    fillColor = ControlPaint.Dark(fillColor, 0.06F)
                ElseIf isHovered Then
                    If hoverTintColor <> Color.Empty Then
                        fillColor = hoverTintColor
                    ElseIf fillColor.GetBrightness() > 0.85F Then
                        fillColor = ControlPaint.Dark(fillColor, 0.03F)
                    Else
                        fillColor = ControlPaint.Light(fillColor, 0.08F)
                    End If
                End If

                Using fillPath As GraphicsPath = GetRoundPath(drawRect, effectiveRadius)
                    Using bgBrush As New SolidBrush(fillColor)
                        g.FillPath(bgBrush, fillPath)
                    End Using

                    If borderThickness > 0 AndAlso borderColor <> Color.Empty Then
                        Dim inset As Single = borderThickness
                        Dim borderRect As New RectangleF(
                            drawRect.X + inset * 0.5F,
                            drawRect.Y + inset * 0.5F,
                            Math.Max(1.0F, drawRect.Width - inset),
                            Math.Max(1.0F, drawRect.Height - inset)
                        )
                        Using pathBorder As GraphicsPath = GetRoundPath(borderRect, Math.Max(1.0F, effectiveRadius - inset * 0.5F)),
                              penBorder As New Pen(borderColor, borderThickness)
                            penBorder.Alignment = PenAlignment.Center
                            g.DrawPath(penBorder, pathBorder)
                        End Using
                    End If
                End Using

                Dim leftPad As Integer = Math.Max(18, target.Padding.Left)
                Dim rightPad As Integer = Math.Max(10, target.Padding.Right)
                Dim textRect As New Rectangle(
                    leftPad,
                    target.Padding.Top,
                    Math.Max(10, target.ClientSize.Width - leftPad - rightPad),
                    Math.Max(10, target.ClientSize.Height - target.Padding.Top - target.Padding.Bottom)
                )

                TextRenderer.DrawText(
                    g,
                    target.Text,
                    target.Font,
                    textRect,
                    target.ForeColor,
                    TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis
                )
            End Sub
    End Sub

    'HANGGANG DITO

    Private Function GetRoundPath(rect As RectangleF, radius As Single) As Drawing2D.GraphicsPath
        Dim path As New Drawing2D.GraphicsPath()
        If rect.Width <= 0 OrElse rect.Height <= 0 Then
            path.AddRectangle(rect)
            Return path
        End If

        Dim r As Single = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2.0F)
        If r <= 0 Then
            path.AddRectangle(rect)
            Return path
        End If

        Dim d As Single = r * 2.0F
        path.StartFigure()
        path.AddArc(rect.X, rect.Y, d, d, 180, 90)
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    Private ReadOnly _smoothFilterButtonStates As New Dictionary(Of Button, Action(Of Boolean))()

    Private Sub ApplySmoothFilterButtonStyle(btn As Button,
                                         radius As Single,
                                         activeFillColor As Color,
                                         inactiveFillColor As Color,
                                         inactiveHoverColor As Color,
                                         activeTextColor As Color,
                                         inactiveTextColor As Color,
                                         Optional initiallyActive As Boolean = False)
        If btn Is Nothing Then Return

        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent
        btn.UseVisualStyleBackColor = False

        Try
            Dim prop = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If prop IsNot Nothing Then prop.SetValue(btn, True, Nothing)
        Catch
        End Try

        Dim isActive As Boolean = initiallyActive
        Dim isHovered As Boolean = False
        Dim isPressed As Boolean = False

        Dim updateRegion As Action =
        Sub()
            If btn.Width <= 1 OrElse btn.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.5F, 0.5F, btn.Width - 1.0F, btn.Height - 1.0F)
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, radius)
                Dim oldRegion = btn.Region
                btn.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateRegion()

        AddHandler btn.HandleCreated,
        Sub()
            updateRegion()
            btn.Invalidate()
        End Sub

        AddHandler btn.Resize,
        Sub()
            updateRegion()
            btn.Invalidate()
        End Sub

        AddHandler btn.MouseEnter,
        Sub()
            If btn.Enabled Then
                isHovered = True
                btn.Invalidate()
            End If
        End Sub

        AddHandler btn.MouseLeave,
        Sub()
            isHovered = False
            isPressed = False
            btn.Invalidate()
        End Sub

        AddHandler btn.MouseDown,
        Sub(sender, e)
            If btn.Enabled AndAlso e.Button = MouseButtons.Left Then
                isPressed = True
                btn.Invalidate()
            End If
        End Sub

        AddHandler btn.MouseUp,
        Sub()
            isPressed = False
            btn.Invalidate()
        End Sub

        AddHandler btn.Paint,
        Sub(sender, e)
            Dim target = TryCast(sender, Button)
            If target Is Nothing OrElse target.ClientSize.Width <= 1 OrElse target.ClientSize.Height <= 1 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
            g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

            Dim surfaceBg As Color = If(target.Parent IsNot Nothing AndAlso target.Parent.BackColor <> Color.Transparent,
                                        target.Parent.BackColor,
                                        Color.White)
            g.Clear(surfaceBg)

            Dim fillColor As Color
            If isActive Then
                fillColor = activeFillColor
            ElseIf isPressed Then
                fillColor = inactiveHoverColor
            ElseIf isHovered Then
                fillColor = inactiveHoverColor
            Else
                fillColor = inactiveFillColor
            End If

            Dim currentTextColor As Color = If(isActive, activeTextColor, inactiveTextColor)

            Dim drawRect As New RectangleF(1.0F, 1.0F, target.ClientSize.Width - 2.0F, target.ClientSize.Height - 2.0F)
            Dim safeRadius As Single = Math.Min(radius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius)
                Using brush As New SolidBrush(fillColor)
                    g.FillPath(brush, fillPath)
                End Using
            End Using

            TextRenderer.DrawText(
                g,
                target.Text,
                target.Font,
                target.ClientRectangle,
                currentTextColor,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            )
        End Sub

        _smoothFilterButtonStates(btn) =
        Sub(active As Boolean)
            isActive = active
            btn.Invalidate()
        End Sub
    End Sub

    Private Sub SetSmoothFilterButtonActive(btn As Button, active As Boolean)
        If btn Is Nothing Then Return
        Dim updater As Action(Of Boolean) = Nothing
        If _smoothFilterButtonStates.TryGetValue(btn, updater) AndAlso updater IsNot Nothing Then
            updater(active)
        Else
            btn.Invalidate()
        End If
    End Sub



    ' ColorDef
    Private darkGreen As Color = Color.FromArgb(20, 100, 60)
    Private activeGreen As Color = Color.FromArgb(25, 120, 75)
    Private lightGray As Color = Color.FromArgb(246, 248, 250)
    Private yellow As Color = Color.FromArgb(255, 215, 0)

    ' Navigation state
    Private navButtons As Button()
    Private contentPanels As Dictionary(Of String, Panel)
    Private inventoryRows As DataTable
    Private inventoryFilteredRows As New List(Of DataRow)()
    Private inventorySortColumn As String = String.Empty
    Private inventorySortAscending As Boolean = True
    Private inventorySearchBox As TextBox
    Private inventoryCountLabel As Label
    Private inventoryShowingLabel As Label
    Private inventorySearchDebounceTimer As System.Windows.Forms.Timer
    Private inventoryFilterButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private inventoryActiveFilter As String = "All"
    Private inventoryParentFilterButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private inventorySelectedParentCategory As String = "All"
    Private priceManagerProducts As DataTable
    Private priceManagerCategories As DataTable
    Private priceManagerSearchBox As TextBox
    Private priceManagerCountLabel As Label
    Private priceManagerCategoryFilter As ComboBox
    Private priceManagerProductList As FlowLayoutPanel
    Private Const PriceManagerPageSize As Integer = 40
    Private priceManagerCurrentPage As Integer = 1
    Private priceManagerTotalPages As Integer = 1
    Private priceManagerPager As FlowLayoutPanel
    Private priceManagerPageShowingLabel As Label
    Private priceManagerSearchDebounceTimer As System.Windows.Forms.Timer
    Private priceManagerSelectedParentCategory As String = "All"
    Private priceManagerUpdatingCategoryFilter As Boolean
    Private priceManagerParentFilterButtons As Dictionary(Of String, Button)
    Private salesReportPeriod As String = "Daily"
    Private salesReportType As String = "All"
    Private salesReportPeriodButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private salesReportTypeButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private salesReportDatePicker As DateTimePicker
    Private salesReportMonthCombo As ComboBox
    Private salesReportYearCombo As ComboBox
    Private salesReportFilterPanel As Panel
    Private salesReportGrid As DataGridView
    ' CHANGE: Holds the no-transactions illustration shown over the report grid.
    Private salesReportEmptyState As Panel
    Private salesReportTotalLabel As Label
    Private salesReportDetailsLabel As Label
    Private empSalesReportPeriod As String = "Daily"
    Private empSalesReportPeriodButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private empSalesReportDatePicker As DateTimePicker
    Private empSalesReportMonthCombo As ComboBox
    Private empSalesReportYearCombo As ComboBox
    Private empSalesReportFilterPanel As Panel
    Private empSalesReportTotalLabel As Label
    Private empSalesReportEmptyState As Panel
    Private WithEvents dgvExpenses As DataGridView
    Private expReportPeriod As String = "Daily"
    Private expReportPeriodButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private expReportDatePicker As DateTimePicker
    Private expReportMonthCombo As ComboBox
    Private expReportYearCombo As ComboBox
    Private expReportFilterPanel As Panel
    Private expReportTotalLabel As Label
    Private expReportEmptyState As Panel
    Private trendButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private trendLabels As New List(Of String)
    Private trendValues As New List(Of Decimal)
    Private Shared ReadOnly AllMonthNames As String() = {
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"
    }
    Private Shared ReadOnly AllYearOptions As String() = {"2025", "2026", "2027"}
    Private finReportPeriod As String = "Monthly"
    Private finReportPeriodButtons As New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
    Private finReportDatePicker As DateTimePicker
    Private finReportMonthCombo As ComboBox
    Private finReportYearCombo As ComboBox
    Private finReportFilterPanel As Panel
    Private finReportGrid As DataGridView
    Private finReportTotalLabel As Label
    Private finReportDetailsLabel As Label
    Private finReportEmptyState As Panel
    Private adminHasCustomPhoto As Boolean = False
    Private dashboardRevenue As Decimal
    Private dashboardExpenses As Decimal
    Private dashboardLowStock As Integer
    Private dashboardExpired As Integer
    Private dashboardNearExpiry As Integer
    Private dashboardTodayTransactions As Integer
    Private activeTrendPeriod As String = "7 Days"
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property IsEmbeddedInSuperAdmin As Boolean = False
    Private liveSyncTimer As System.Windows.Forms.Timer
    Private lastSyncSnapshot As SyncSnapshot
    Private pendingSyncChanges As SyncChangeMask = SyncChangeMask.None
    Private isSyncPolling As Boolean = False
    Private liveSyncConnected As Boolean = True
    Private liveSyncBadge As Label
    Private activeReportRefreshAction As Action
    Private activeReportChangeMask As SyncChangeMask = SyncChangeMask.None

    Private Sub Admin_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.WindowState = FormWindowState.Maximized
        Me.FormBorderStyle = FormBorderStyle.None
        ' Welcome logic
        ' Make sure CurrentFullName is declared globally in a module (like SessionModule)
        welcomeadmin_label.Text = CurrentFullName
        userRoleLabel.Text = If(String.IsNullOrWhiteSpace(CurrentRole), "Admin", CurrentRole)
        LoadAdminHeaderAvatar()
        titleLabel.AutoSize = False
        titleLabel.Font = New Font("Segoe UI", 24.0F, FontStyle.Bold)
        titleLabel.SetBounds(16, 27, 400, 36)
        subtitleLabel.AutoSize = False
        subtitleLabel.SetBounds(24, 65, 520, 16)

        ' Map nav buttons and views
        navButtons = {navDashboard, navPriceManager, navInventory, navReports}
        For index As Integer = 0 To navButtons.Length - 1
            navButtons(index).SetBounds(19, 171 + (index * 46), 130, 38)
        Next
        SidebarBranding.Apply(sidebar, logoBox, PharName, logoutadmin_button)
        contentPanels = New Dictionary(Of String, Panel) From {
            {"Dashboard", dashboardView},
            {"Price Manager", priceManagerView},
            {"Inventory", inventoryView},
            {"Reports", reportsView}
        }

        ' Dynamic values that the Designer can't serialize
        card1Footer.Text = DateTime.Now.ToString("MMMM dd, yyyy")

        InitializeDashboardUi()
        InitializeInventoryUi()
        InitializePriceManagerUi()
        InitializeReportsUi()
        WireDashboardCardClicks()
        UiSelectionStyler.ApplyToForm(Me)
        ShowView("Dashboard")
        LoadSalesTrend("7 Days")
        InitializeLiveSync()
    End Sub

    Private Sub WireDashboardCardClicks()
        ' 8 Dashboard Summary KPI Cards
        MakeDashboardCardClickable(card1, Sub() OpenSalesReportFromDashboard("Daily", "All"))
        MakeDashboardCardClickable(card2, Sub() OpenSalesReportFromDashboard("Yearly", "Retail"))
        MakeDashboardCardClickable(card3, Sub() OpenSalesReportFromDashboard("Yearly", "Wholesale"))
        MakeDashboardCardClickable(card4, Sub() OpenInventoryReportFromDashboard("All"))
        MakeDashboardCardClickable(card5, Sub() OpenInventoryReportFromDashboard("Low Stock"))
        MakeDashboardCardClickable(card6, Sub()
                                              ShowView("Reports")
                                              ShowExpiredStockReport()
                                          End Sub)
        MakeDashboardCardClickable(card7, Sub()
                                              ShowView("Reports")
                                              ShowNearExpiryReport()
                                          End Sub)
        MakeDashboardCardClickable(card8, Sub()
                                              expReportPeriod = "Daily"
                                              ShowView("Reports")
                                              ShowExpenseReport()
                                          End Sub)

        ' Revenue vs. Expenses card -> Financial Report (Daily)
        MakeDashboardCardClickable(revenuePanel, Sub()
                                                     finReportPeriod = "Daily"
                                                     ShowView("Reports")
                                                     ShowFinancialReport()
                                                 End Sub, applyHoverTint:=False)

        ' Inventory Alert cards -> Matching Reports
        MakeDashboardCardClickable(inventoryAlertLowStock, Sub() OpenInventoryReportFromDashboard("Low Stock"), applyHoverTint:=False)
        MakeDashboardCardClickable(inventoryAlertNearExpiry, Sub()
                                                                 ShowView("Reports")
                                                                 ShowNearExpiryReport()
                                                             End Sub, applyHoverTint:=False)
        MakeDashboardCardClickable(inventoryAlertExpired, Sub()
                                                              ShowView("Reports")
                                                              ShowExpiredStockReport()
                                                          End Sub, applyHoverTint:=False)
    End Sub

    Private Sub MakeDashboardCardClickable(card As Control, onClick As Action, Optional applyHoverTint As Boolean = True)
        If card Is Nothing Then Return
        Dim normalColor = card.BackColor
        Dim hoverColor = Color.FromArgb(242, 250, 245)

        Dim setCardBg As Action(Of Color) =
            Sub(bg As Color)
                If Not applyHoverTint Then Return
                card.BackColor = bg
                For Each child As Control In card.Controls
                    If TypeOf child Is TextBox OrElse TypeOf child Is Label Then
                        If child.BackColor <> Color.Transparent Then child.BackColor = bg
                    End If
                Next
            End Sub

        Dim attachControl As Action(Of Control) = Nothing
        attachControl =
            Sub(ctrl As Control)
                ctrl.Cursor = Cursors.Hand
                AddHandler ctrl.Click, Sub(s, e) onClick()
                If applyHoverTint Then
                    AddHandler ctrl.MouseEnter, Sub(s, e) setCardBg(hoverColor)
                    AddHandler ctrl.MouseLeave,
                        Sub(s, e)
                            If Not card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)) Then
                                setCardBg(normalColor)
                            End If
                        End Sub
                End If
                For Each child As Control In ctrl.Controls
                    attachControl(child)
                Next
            End Sub

        attachControl(card)
    End Sub

    Private Sub OpenSalesReportFromDashboard(period As String, saleType As String)
        salesReportPeriod = period
        salesReportType = saleType
        ShowView("Reports")
        ShowSalesReport()
    End Sub

    Private Sub OpenInventoryReportFromDashboard(statusFilter As String)
        ShowView("Reports")
        ShowInventoryStockReport(statusFilter)
    End Sub

    ' Keep the user info panel pinned to the top-right corner
    Private Sub HeaderPanel_Layout(sender As Object, e As LayoutEventArgs) Handles headerPanel.Layout
        userPanel.Location = New Point(headerPanel.ClientSize.Width - userPanel.Width - 20,
                                       Math.Max(0, (headerPanel.ClientSize.Height - userPanel.Height) \ 2))
    End Sub

    Private Sub LoadAdminHeaderAvatar()
        If userAvatar Is Nothing Then Return
        Try
            Dim photoBytes As Byte() = Nothing
            Dim initials As String = "AD"
            If Not String.IsNullOrWhiteSpace(CurrentFullName) Then
                Dim parts = CurrentFullName.Trim().Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
                If parts.Length = 1 Then
                    initials = parts(0).Substring(0, Math.Min(2, parts(0).Length)).ToUpperInvariant()
                ElseIf parts.Length > 1 Then
                    initials = (parts(0)(0).ToString() & parts(parts.Length - 1)(0).ToString()).ToUpperInvariant()
                End If
            End If
            Using conn = GetConnection()
                conn.Open()
                Try
                    If Not ColumnExists(conn, "users", "profile_photo") Then
                        Using ensureCmd As New MySqlCommand("ALTER TABLE users ADD COLUMN profile_photo LONGBLOB DEFAULT NULL;", conn)
                            ensureCmd.ExecuteNonQuery()
                        End Using
                    End If
                Catch
                End Try
                Const sql = "SELECT staff_initials, profile_photo FROM users WHERE user_id = @id OR full_name = @fullName LIMIT 1"
                Using cmd As New MySqlCommand(sql, conn)
                    cmd.Parameters.AddWithValue("@id", CurrentUserID)
                    cmd.Parameters.AddWithValue("@fullName", If(CurrentFullName, ""))
                    Using reader = cmd.ExecuteReader()
                        If reader.Read() Then
                            If Not reader.IsDBNull(0) AndAlso Not String.IsNullOrWhiteSpace(reader.GetString(0)) Then
                                initials = reader.GetString(0).Trim()
                            End If
                            If Not reader.IsDBNull(1) Then
                                photoBytes = DirectCast(reader.GetValue(1), Byte())
                            End If
                        End If
                    End Using
                End Using
            End Using

            Dim diameter = Math.Max(36, Math.Min(userAvatar.Width, userAvatar.Height))
            userAvatar.Region = Nothing
            userAvatar.BackColor = Color.Transparent
            userAvatar.BackgroundImageLayout = ImageLayout.Stretch
            Dim oldImage = userAvatar.BackgroundImage
            userAvatar.BackgroundImage = SuperAdmin.CreateCircularAvatarImage(photoBytes, initials, diameter)
            oldImage?.Dispose()
            adminHasCustomPhoto = True
        Catch
            adminHasCustomPhoto = False
            ApplyRoundedRegion(userAvatar, userAvatar.Width \ 2)
        End Try
    End Sub

    Private Sub UserAvatar_Paint(sender As Object, e As PaintEventArgs) Handles userAvatar.Paint
        If adminHasCustomPhoto Then Return
        Dim graphics = e.Graphics
        graphics.SmoothingMode = SmoothingMode.AntiAlias

        Dim scale = Math.Min(userAvatar.ClientSize.Width, userAvatar.ClientSize.Height) / 38.0F
        If scale <= 0 Then Return

        Dim headSize = 10.0F * scale
        Dim centerX = userAvatar.ClientSize.Width / 2.0F
        Using iconBrush As New SolidBrush(Color.FromArgb(20, 100, 60))
            graphics.FillEllipse(iconBrush,
                                 centerX - headSize / 2.0F,
                                 6.0F * scale,
                                 headSize,
                                 headSize)

            Using shoulders As New GraphicsPath()
                Dim bodyLeft = centerX - 12.0F * scale
                Dim bodyTop = 18.0F * scale
                Dim bodyWidth = 24.0F * scale
                Dim bodyHeight = 22.0F * scale
                shoulders.AddArc(bodyLeft, bodyTop, bodyWidth, bodyHeight, 180.0F, 180.0F)
                shoulders.AddLine(bodyLeft + bodyWidth, bodyTop + bodyHeight / 2.0F,
                                  bodyLeft + bodyWidth, userAvatar.ClientSize.Height - 4.0F * scale)
                shoulders.AddLine(bodyLeft + bodyWidth, userAvatar.ClientSize.Height - 4.0F * scale,
                                  bodyLeft, userAvatar.ClientSize.Height - 4.0F * scale)
                shoulders.AddLine(bodyLeft, userAvatar.ClientSize.Height - 4.0F * scale,
                                  bodyLeft, bodyTop + bodyHeight / 2.0F)
                shoulders.CloseFigure()
                graphics.FillPath(iconBrush, shoulders)
            End Using
        End Using

        Using outline As New Pen(Color.FromArgb(176, 222, 198), 1.0F)
            graphics.DrawEllipse(outline, 0.5F, 0.5F,
                                 userAvatar.ClientSize.Width - 1.0F,
                                 userAvatar.ClientSize.Height - 1.0F)
        End Using
    End Sub

    Private Sub NavButton_Click(sender As Object, e As EventArgs) Handles navDashboard.Click, navPriceManager.Click, navInventory.Click, navReports.Click
        Dim btn = TryCast(sender, Button)
        If btn IsNot Nothing Then
            ShowView(CStr(btn.Tag))
        End If
    End Sub

    Private Sub UpdateDashboardCounts()
        inventoryAlertLowStockCount.Text = dashboardLowStock.ToString(CultureInfo.InvariantCulture)
        inventoryAlertNearExpiryCount.Text = dashboardNearExpiry.ToString(CultureInfo.InvariantCulture)
        inventoryAlertExpiredCount.Text = dashboardExpired.ToString(CultureInfo.InvariantCulture)
        quickOverviewRestockValue.Text = dashboardLowStock.ToString(CultureInfo.InvariantCulture) & " products"
        quickOverviewExpiryValue.Text = dashboardNearExpiry.ToString(CultureInfo.InvariantCulture) & " products"
        quickOverviewTransactionsValue.Text = dashboardTodayTransactions.ToString(CultureInfo.InvariantCulture)
        salesTrendPanel?.Invalidate()
        salesTrendPlot?.Invalidate()
        revenuePanel?.Invalidate()
    End Sub


    Private Sub logoutadmin_button_Click(sender As Object, e As EventArgs) Handles logoutadmin_button.Click
        If Not LogoutConfirmationDialog.Confirm(Me) Then Return
        Me.Close()
    End Sub

    ' Switch the visible view and highlight the active nav button
    Private Sub ShowView(viewName As String)
        bodyPanel.Padding = If(String.Equals(viewName, "Dashboard", StringComparison.Ordinal),
                               New Padding(20, 0, 20, 12),
                               New Padding(20, 12, 20, 12))
        For Each kvp In contentPanels
            kvp.Value.Visible = (kvp.Key = viewName)
        Next

        For Each btn In navButtons
            Dim isActive As Boolean = (CStr(btn.Tag) = viewName)
            btn.BackColor = If(isActive, Color.White, darkGreen)
            btn.ForeColor = If(isActive, darkGreen, Color.White)
            btn.UseVisualStyleBackColor = False
        Next

        ' Trigger backend data retrieval based on the active view
        Select Case viewName
            Case "Dashboard"
                LoadDashboardStats()
            Case "Inventory"
                LoadInventoryData()
            Case "Price Manager"
                LoadPriceManagerData()
        End Select

        titleLabel.Text = viewName
        subtitleLabel.Text = GetSubtitle(viewName)
    End Sub

    Private Function GetSubtitle(viewName As String) As String
        Select Case viewName
            Case "Dashboard"
                Return "Overview of Cabrera's Drugstore and Medical Supplies"
            Case "Price Manager"
                Return "Manage retail and wholesale product prices"
            Case "Inventory"
                Return "Track stock levels and product expiry"
            Case "Reports"
                Return "Sales and inventory reports"
            Case Else
                Return String.Empty
        End Select
    End Function

    Private Sub InitializeDashboardUi()
        trendButtons.Clear()
        trendButtons.Add("7 Days", trend7DaysButton)
        trendButtons.Add("This Month", trendThisMonthButton)
        trendButtons.Add("This Year", trendThisYearButton)
        AddHandler trend7DaysButton.Click, AddressOf SalesTrendFilter_Click
        AddHandler trendThisMonthButton.Click, AddressOf SalesTrendFilter_Click
        AddHandler trendThisYearButton.Click, AddressOf SalesTrendFilter_Click
        AddHandler inventoryViewAllLink.Click, AddressOf InventoryViewAllLink_Click
        AddHandler salesTrendPlot.Paint, AddressOf SalesTrendPlot_Paint
        AddHandler revenuePanel.Paint, AddressOf RevenuePanel_Paint
        AddHandler dashboardView.Resize, AddressOf DashboardView_Resize
        AddHandler inventoryAlertsPanel.Resize, AddressOf DashboardPanels_Resize
        AddHandler quickOverviewPanel.Resize, AddressOf DashboardPanels_Resize
        AddHandler revenuePanel.Resize, AddressOf RevenuePanel_Resize
        dashboardDateLabel.Text = Date.Today.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture)
        summaryArea.RowStyles(0).SizeType = SizeType.Absolute
        summaryArea.RowStyles(0).Height = 46
        dashboardDateLabel.Dock = DockStyle.None
        dashboardDateLabel.Margin = New Padding(8, 2, 0, 0)
        dashboardDateLabel.BackColor = Color.FromArgb(226, 238, 231)
        dashboardDateLabel.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        dashboardDateLabel.TextAlign = ContentAlignment.MiddleCenter
        dashboardView.Padding = Padding.Empty
        For Each control As Control In {card1, card2, card3, card4, card5, card6, card7, card8,
                                       dashboardDateLabel, salesTrendPanel, revenuePanel,
                                       inventoryAlertsPanel, quickOverviewPanel}
            MoveDashboardControlToSurface(control)
        Next
        For Each card As Control In {card1, card2, card3, card4, card5, card6, card7, card8,
                                    salesTrendPanel, revenuePanel, inventoryAlertsPanel, quickOverviewPanel,
                                    inventoryAlertLowStock, inventoryAlertNearExpiry, inventoryAlertExpired}
            AddSubtleCardOutline(card)
        Next
        dashboardLayout.Visible = False
        quickOverviewRestock.Text = "Products to Restock"
        quickOverviewExpiry.Text = "Expiring Products"
        quickOverviewTransactions.Text = "Today's Transactions"
        LayoutAdminDashboardSurface()
        RefreshDashboardRegions()
    End Sub

    Private Sub MoveDashboardControlToSurface(control As Control)
        If control.Parent IsNot Nothing Then control.Parent.Controls.Remove(control)
        dashboardView.Controls.Add(control)
        control.Dock = DockStyle.None
        control.Anchor = AnchorStyles.Top Or AnchorStyles.Left
        control.Visible = True
    End Sub

    Private Sub RevenuePanel_Resize(sender As Object, e As EventArgs)
        revenueNetIncomeLabel.SetBounds(16, Math.Max(146, revenuePanel.ClientSize.Height - 52), Math.Max(1, revenuePanel.ClientSize.Width - 32), 36)
    End Sub

    Private Sub InventoryViewAllLink_Click(sender As Object, e As EventArgs)
        ShowView("Inventory")
    End Sub

    Private Sub ApplyRoundedRegion(control As Control, radius As Integer)
        If control.Width <= 0 OrElse control.Height <= 0 Then Return
        Using path As New GraphicsPath()
            Dim diameter = Math.Min(radius * 2, Math.Min(control.Width, control.Height))
            Dim bounds = New Rectangle(0, 0, control.Width, control.Height)
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
            path.CloseFigure()
            Dim newRegion As New Region(path)
            Dim oldRegion = control.Region
            control.Region = newRegion
            oldRegion?.Dispose()
        End Using
    End Sub

    Private Sub AddSubtleCardOutline(card As Control)
        AddHandler card.Paint,
            Sub(sender, e)
                If card.ClientSize.Width <= 1 OrElse card.ClientSize.Height <= 1 Then Return
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                Using outline As New Pen(Color.FromArgb(224, 230, 237))
                    Using path As New GraphicsPath()
                        Dim rect As New Rectangle(0, 0, card.ClientSize.Width - 1, card.ClientSize.Height - 1)
                        Dim diameter = Math.Min(20, Math.Min(rect.Width, rect.Height))
                        path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90)
                        path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90)
                        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90)
                        path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90)
                        path.CloseFigure()
                        e.Graphics.DrawPath(outline, path)
                    End Using
                End Using
            End Sub
    End Sub

    Private Sub StyleReportBackButton(button As Button)
        If button Is Nothing Then Return

        button.Text = String.Empty
        button.AccessibleName = "Back to Reports"
        button.TextAlign = ContentAlignment.MiddleCenter
        button.BackColor = darkGreen
        button.ForeColor = Color.White
        button.FlatStyle = FlatStyle.Flat
        button.FlatAppearance.BorderSize = 0
        button.FlatAppearance.MouseOverBackColor = Color.Transparent
        button.FlatAppearance.MouseDownBackColor = Color.Transparent
        button.UseVisualStyleBackColor = False

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(button, True, Nothing)
        Catch
        End Try

        Dim isHovered As Boolean = False
        Dim isPressed As Boolean = False
        Dim btnRadius As Single = 8.0F

        Dim updateBackRegion As Action =
        Sub()
            If button.Width <= 1 OrElse button.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(button.Width), CSng(button.Height))
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, btnRadius + 1.0F)
                Dim oldRegion = button.Region
                button.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateBackRegion()

        AddHandler button.HandleCreated,
        Sub()
            updateBackRegion()
            button.Invalidate()
        End Sub

        AddHandler button.Resize,
        Sub()
            updateBackRegion()
            button.Invalidate()
        End Sub

        AddHandler button.MouseEnter,
        Sub()
            isHovered = True
            button.Invalidate()
        End Sub

        AddHandler button.MouseLeave,
        Sub()
            isHovered = False
            isPressed = False
            button.Invalidate()
        End Sub

        AddHandler button.MouseDown,
        Sub(sender, e)
            If e.Button = MouseButtons.Left Then
                isPressed = True
                button.Invalidate()
            End If
        End Sub

        AddHandler button.MouseUp,
        Sub()
            isPressed = False
            button.Invalidate()
        End Sub

        AddHandler button.Paint,
        Sub(sender, e)
            If button.ClientSize.Width <= 2 OrElse button.ClientSize.Height <= 2 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.CompositingQuality = CompositingQuality.HighQuality
            g.InterpolationMode = InterpolationMode.HighQualityBicubic

            Dim parentBg As Color = If(button.Parent IsNot Nothing AndAlso button.Parent.BackColor <> Color.Transparent, button.Parent.BackColor, Color.White)
            g.Clear(parentBg)

            Dim fillColor As Color = If(isPressed OrElse isHovered, activeGreen, darkGreen)
            Dim rimColor As Color = Color.FromArgb(54, 140, 96)
            Dim drawRect As New RectangleF(1.5F, 1.5F, button.ClientSize.Width - 3.0F, button.ClientSize.Height - 3.0F)
            Dim safeRadius As Single = Math.Min(btnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                  brush As New SolidBrush(fillColor),
                  rimPen As New Pen(rimColor, 1.25F)
                rimPen.LineJoin = LineJoin.Round
                rimPen.StartCap = LineCap.Round
                rimPen.EndCap = LineCap.Round
                g.FillPath(brush, fillPath)
                g.DrawPath(rimPen, fillPath)
            End Using

            Dim centerX = button.ClientSize.Width \ 2
            Dim centerY = button.ClientSize.Height \ 2
            Using arrowPen As New Pen(Color.White, 2.0F)
                arrowPen.StartCap = LineCap.Round
                arrowPen.EndCap = LineCap.Round
                arrowPen.LineJoin = LineJoin.Round
                g.DrawLine(arrowPen, centerX + 7, centerY, centerX - 7, centerY)
                g.DrawLine(arrowPen, centerX - 7, centerY, centerX + 1, centerY - 6)
                g.DrawLine(arrowPen, centerX - 7, centerY, centerX + 1, centerY + 6)
            End Using
        End Sub
    End Sub

    Private Sub StyleReportActionButton(button As Button)
        If button Is Nothing Then Return

        button.FlatStyle = FlatStyle.Flat
        button.FlatAppearance.BorderSize = 0
        button.FlatAppearance.MouseOverBackColor = Color.Transparent
        button.FlatAppearance.MouseDownBackColor = Color.Transparent
        button.UseVisualStyleBackColor = False

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(button, True, Nothing)
        Catch
        End Try

        Dim isHovered As Boolean = False
        Dim isPressed As Boolean = False
        Dim btnRadius As Single = 8.0F

        Dim updateActionRegion As Action =
        Sub()
            If button.Width <= 1 OrElse button.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(button.Width), CSng(button.Height))
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, btnRadius + 1.0F)
                Dim oldRegion = button.Region
                button.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateActionRegion()

        AddHandler button.HandleCreated,
        Sub()
            updateActionRegion()
            button.Invalidate()
        End Sub

        AddHandler button.Resize,
        Sub()
            updateActionRegion()
            button.Invalidate()
        End Sub

        AddHandler button.MouseEnter,
        Sub()
            isHovered = True
            button.Invalidate()
        End Sub

        AddHandler button.MouseLeave,
        Sub()
            isHovered = False
            isPressed = False
            button.Invalidate()
        End Sub

        AddHandler button.MouseDown,
        Sub(sender, e)
            If e.Button = MouseButtons.Left Then
                isPressed = True
                button.Invalidate()
            End If
        End Sub

        AddHandler button.MouseUp,
        Sub()
            isPressed = False
            button.Invalidate()
        End Sub

        AddHandler button.Paint,
        Sub(sender, e)
            If button.ClientSize.Width <= 2 OrElse button.ClientSize.Height <= 2 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.CompositingQuality = CompositingQuality.HighQuality
            g.InterpolationMode = InterpolationMode.HighQualityBicubic

            Dim parentBg As Color = If(button.Parent IsNot Nothing AndAlso button.Parent.BackColor <> Color.Transparent, button.Parent.BackColor, Color.White)
            g.Clear(parentBg)

            Dim baseFill As Color = If(button.BackColor <> Color.Transparent, button.BackColor, activeGreen)
            Dim hoverFill As Color = If(baseFill = darkGreen, activeGreen, Color.FromArgb(24, 132, 82))
            Dim fillColor As Color = If(isPressed OrElse isHovered, hoverFill, baseFill)
            Dim rimColor As Color = Color.FromArgb(54, 140, 96)
            Dim textColor As Color = If(button.ForeColor <> Color.Transparent, button.ForeColor, Color.White)

            Dim drawRect As New RectangleF(1.5F, 1.5F, button.ClientSize.Width - 3.0F, button.ClientSize.Height - 3.0F)
            Dim safeRadius As Single = Math.Min(btnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                  brush As New SolidBrush(fillColor),
                  rimPen As New Pen(rimColor, 1.25F)
                rimPen.LineJoin = LineJoin.Round
                rimPen.StartCap = LineCap.Round
                rimPen.EndCap = LineCap.Round
                g.FillPath(brush, fillPath)
                g.DrawPath(rimPen, fillPath)
            End Using

            TextRenderer.DrawText(
                g,
                button.Text,
                button.Font,
                Rectangle.Round(drawRect),
                textColor,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            )
        End Sub
    End Sub

    Private Sub FormatSummaryCard(card As Panel)
        Dim title = TryCast(card.Controls.OfType(Of Label)().FirstOrDefault(Function(control) control.Name.EndsWith("Title", StringComparison.Ordinal)), Label)
        Dim value = TryCast(card.Controls.OfType(Of Label)().FirstOrDefault(Function(control) control.Name.EndsWith("Value", StringComparison.Ordinal)), Label)
        Dim footer = TryCast(card.Controls.OfType(Of Label)().FirstOrDefault(Function(control) control.Name.EndsWith("Footer", StringComparison.Ordinal)), Label)
        If title Is Nothing OrElse value Is Nothing OrElse footer Is Nothing Then Return

        Dim width = Math.Max(1, card.ClientSize.Width - 32)
        title.SetBounds(16, 12, width, 22)
        value.SetBounds(16, 40, width, 32)
        footer.SetBounds(16, 74, width, 18)
    End Sub

    Private Sub RefreshDashboardRegions()
        ApplyRoundedRegion(dashboardDateLabel, 10)
        For Each card As Panel In {card1, card2, card3, card4, card5, card6, card7, card8}
            ApplyRoundedRegion(card, 12)
        Next
        For Each panel As Panel In {salesTrendPanel, revenuePanel, inventoryAlertsPanel, quickOverviewPanel}
            ApplyRoundedRegion(panel, 14)
        Next
        For Each alertCard As Panel In {inventoryAlertLowStock, inventoryAlertNearExpiry, inventoryAlertExpired}
            ApplyRoundedRegion(alertCard, 10)
        Next
    End Sub

    Private Sub UpdateQuickOverviewRows()
        Dim overviewRows = {quickOverviewRestock, quickOverviewExpiry, quickOverviewTransactions}
        Dim values = {quickOverviewRestockValue, quickOverviewExpiryValue, quickOverviewTransactionsValue}
        Dim icons = {quickOverviewRestockIcon, quickOverviewExpiryIcon, quickOverviewTransactionsIcon}
        For index = 0 To overviewRows.Length - 1
            Dim availableWidth = Math.Max(1, quickOverviewPanel.ClientSize.Width - 44)
            overviewRows(index).SetBounds(44, 38 + index * 28, Math.Max(1, availableWidth - 126), 24)
            values(index).SetBounds(quickOverviewPanel.ClientSize.Width - 126, 38 + index * 28, 110, 24)
            icons(index).SetBounds(16, 38 + index * 28, 24, 24)
        Next
        quickOverviewSeparator1.SetBounds(16, 64, Math.Max(1, quickOverviewPanel.ClientSize.Width - 32), 1)
        quickOverviewSeparator2.SetBounds(16, 92, Math.Max(1, quickOverviewPanel.ClientSize.Width - 32), 1)
    End Sub


    Private Sub DashboardView_Resize(sender As Object, e As EventArgs)
        LayoutAdminDashboardSurface()
        For Each card As Panel In {card1, card2, card3, card4, card5, card6, card7, card8}
            FormatSummaryCard(card)
        Next
        ResizeDashboardPanels()
        RefreshDashboardRegions()
    End Sub

    Private Sub LayoutAdminDashboardSurface()
        If dashboardView.ClientSize.Width <= 0 OrElse dashboardView.ClientSize.Height <= 0 Then Return

        Dim left = 0
        Dim rightMargin = 0
        Dim cardInset = 8
        Dim dateTop = 10
        Dim firstCardsTop = dateTop + 36
        Dim summaryHeight = 118
        Dim rowGap = 12
        Dim availableWidth = Math.Max(1, dashboardView.ClientSize.Width - left - rightMargin)
        Dim secondCardsTop = firstCardsTop + summaryHeight + rowGap
        Dim chartTop = secondCardsTop + summaryHeight + rowGap
        Dim panelHeightBudget = Math.Max(1, dashboardView.ClientSize.Height - chartTop - rowGap - 20)
        Dim preferredChartHeight = Math.Max(220, CInt(Me.ClientSize.Height * 0.3))
        Dim chartHeight = Math.Max(1, Math.Min(preferredChartHeight, CInt(panelHeightBudget * 0.58)))
        Dim bottomHeight = Math.Max(1, panelHeightBudget - chartHeight)
        Dim bottomTop = chartTop + chartHeight + rowGap

        dashboardView.AutoScroll = False
        dashboardView.AutoScrollMinSize = Size.Empty
        dashboardDateLabel.SetBounds(left + cardInset, dateTop, 244, 28)

        Dim cellWidth = availableWidth / 4.0R
        Dim cards = {card1, card2, card3, card4, card5, card6, card7, card8}
        For index = 0 To cards.Length - 1
            Dim row = index \ 4
            Dim column = index Mod 4
            Dim rowTop = If(row = 0, firstCardsTop, secondCardsTop)
            Dim cardX = left + CInt(Math.Round(column * cellWidth)) + cardInset
            Dim cardWidth = Math.Max(1, CInt(Math.Round(cellWidth)) - cardInset * 2)
            cards(index).Margin = Padding.Empty
            cards(index).SetBounds(cardX, rowTop + cardInset, cardWidth, summaryHeight - cardInset * 2)
        Next

        Dim chartLeftWidth = CInt(availableWidth * 0.6) - 10
        Dim chartRightWidth = Math.Max(1, availableWidth - chartLeftWidth - 10)
        salesTrendPanel.SetBounds(left, chartTop, chartLeftWidth, chartHeight)
        revenuePanel.SetBounds(left + chartLeftWidth + 10, chartTop, chartRightWidth, chartHeight)
        inventoryAlertsPanel.SetBounds(left, bottomTop, chartLeftWidth, bottomHeight)
        quickOverviewPanel.SetBounds(left + chartLeftWidth + 10, bottomTop, chartRightWidth, bottomHeight)

        salesTrendPlot.SetBounds(16, 58, Math.Max(1, salesTrendPanel.ClientSize.Width - 32), Math.Max(1, salesTrendPanel.ClientSize.Height - 78))
        trendFiltersPanel.Top = 8
        trendFiltersPanel.Left = salesTrendPanel.ClientSize.Width - trendFiltersPanel.Width - 16
        RevenuePanel_Resize(revenuePanel, EventArgs.Empty)
        ResizeDashboardPanels()
    End Sub

    Private Sub DashboardPanels_Resize(sender As Object, e As EventArgs)
        ResizeDashboardPanels()
    End Sub

    Private Sub SalesTrendFilter_Click(sender As Object, e As EventArgs)
        Dim button = TryCast(sender, Button)
        If button Is Nothing Then Return
        LoadSalesTrend(Convert.ToString(button.Tag, CultureInfo.InvariantCulture))
    End Sub

    Private Sub LoadSalesTrend(period As String)
        Dim today = Date.Today
        Dim startDate As DateTime
        Dim endDate = today.AddDays(1)
        Select Case period
            Case "This Month"
                startDate = New DateTime(today.Year, today.Month, 1)
            Case "This Year"
                startDate = New DateTime(today.Year, 1, 1)
            Case Else
                period = "7 Days"
                startDate = today.AddDays(-6)
        End Select

        activeTrendPeriod = period
        trendLabels.Clear()
        trendValues.Clear()
        dashboardTodayTransactions = 0
        Try
            Dim transactions = New SalesRepository().GetTransactionReport(Nothing, Nothing, startDate, endDate)
            dashboardTodayTransactions = transactions.AsEnumerable().Count(Function(row) Not row.IsNull("SaleDate") AndAlso CDate(row("SaleDate")).Date = today)
            UpdateDashboardCounts()
            If period = "This Year" Then
                For monthOffset = 0 To 11
                    Dim monthStart = New DateTime(today.Year, 1, 1).AddMonths(monthOffset)
                    Dim monthEnd = monthStart.AddMonths(1)
                    trendLabels.Add(monthStart.ToString("MMM", CultureInfo.CurrentCulture))
                    trendValues.Add(transactions.AsEnumerable().Where(Function(row) Not row.IsNull("SaleDate") AndAlso CDate(row("SaleDate")) >= monthStart AndAlso CDate(row("SaleDate")) < monthEnd).Sum(Function(row) Convert.ToDecimal(row("Total"), CultureInfo.InvariantCulture)))
                Next
            Else
                Dim dayCount = If(period = "This Month", Date.DaysInMonth(today.Year, today.Month), 7)
                startDate = If(period = "This Month", New DateTime(today.Year, today.Month, 1), today.AddDays(-6))
                For dayOffset = 0 To dayCount - 1
                    Dim day = startDate.AddDays(dayOffset)
                    trendLabels.Add(If(period = "This Month", day.Day.ToString(CultureInfo.InvariantCulture), day.ToString("ddd", CultureInfo.CurrentCulture)))
                    trendValues.Add(transactions.AsEnumerable().Where(Function(row) Not row.IsNull("SaleDate") AndAlso CDate(row("SaleDate")).Date = day.Date).Sum(Function(row) Convert.ToDecimal(row("Total"), CultureInfo.InvariantCulture)))
                Next
            End If
        Catch ex As Exception
            trendLabels.Clear()
            trendValues.Clear()
            dashboardTodayTransactions = 0
            UpdateDashboardCounts()
        End Try

        For Each item In trendButtons
            Dim active = String.Equals(item.Key, period, StringComparison.OrdinalIgnoreCase)
            item.Value.BackColor = If(active, darkGreen, Color.White)
            item.Value.ForeColor = If(active, Color.White, darkGreen)
            item.Value.FlatAppearance.BorderSize = If(active, 0, 1)
        Next
        salesTrendPanel?.Controls("salesTrendPlot")?.Invalidate()
        revenuePanel?.Invalidate()
    End Sub

    Private Sub SalesTrendPlot_Paint(sender As Object, e As PaintEventArgs)
        Dim plot = TryCast(sender, Panel)
        If plot Is Nothing Then Return
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim bounds = plot.ClientRectangle
        Dim chart = New Rectangle(bounds.Left + 56, bounds.Top + 10, Math.Max(1, bounds.Width - 72), Math.Max(1, bounds.Height - 38))
        Using gridPen As New Pen(Color.FromArgb(235, 235, 235)), axisFont As New Font("Segoe UI", 7.0F), valueFont As New Font("Segoe UI", 6.5F), textBrush As New SolidBrush(Color.Gray), salesBrush As New SolidBrush(darkGreen)
            For index = 0 To 3
                Dim y = chart.Top + CInt(chart.Height * index / 3.0F)
                e.Graphics.DrawLine(gridPen, chart.Left, y, chart.Right, y)
                Dim scaleValue = If(trendValues.Count = 0, 0D, CDec(trendValues.Max()) * (3 - index) / 3D)
                e.Graphics.DrawString("₱" & scaleValue.ToString("N0", CultureInfo.CurrentCulture), axisFont, textBrush, bounds.Left, y - 7)
            Next
            If trendValues.Count > 0 Then
                Dim maximum = Math.Max(1D, CDbl(trendValues.Max()))
                Dim groupWidth = CSng(chart.Width) / trendValues.Count
                Dim barWidth = Math.Max(2.0F, Math.Min(18.0F, groupWidth * 0.28F))
                For index = 0 To trendValues.Count - 1
                    Dim groupCenter = chart.Left + CSng(index + 0.5F) * groupWidth
                    Dim salesHeight = CInt(CDbl(trendValues(index)) / maximum * chart.Height)
                    Dim salesRect As New RectangleF(groupCenter - barWidth - 1, chart.Bottom - salesHeight, barWidth, Math.Max(0, salesHeight))
                    e.Graphics.FillRectangle(salesBrush, salesRect)
                    If salesHeight > 18 AndAlso (trendValues.Count <= 14 OrElse index Mod 5 = 0) Then
                        e.Graphics.DrawString("₱" & trendValues(index).ToString("N0", CultureInfo.CurrentCulture), valueFont, textBrush, salesRect.X - 8, salesRect.Y - 12)
                    End If
                    If index Mod Math.Max(1, trendValues.Count \ 10) = 0 OrElse index = trendValues.Count - 1 Then
                        Dim label = trendLabels(index)
                        Dim labelSize = e.Graphics.MeasureString(label, axisFont)
                        e.Graphics.DrawString(label, axisFont, textBrush, groupCenter - labelSize.Width / 2.0F, chart.Bottom + 5)
                    End If
                Next
            End If
        End Using
    End Sub

    Private Sub RevenuePanel_Paint(sender As Object, e As PaintEventArgs)
        Dim panel = TryCast(sender, Panel)
        If panel Is Nothing Then Return
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Dim center = New Point(86, Math.Min(111, panel.ClientSize.Height \ 2 - 9))
        Using trackPen As New Pen(Color.FromArgb(225, 230, 226), 15.0F),
              revPen As New Pen(darkGreen, 15.0F),
              expPen As New Pen(Color.Firebrick, 15.0F),
              textFont As New Font("Segoe UI", 7.5F),
              boldFont As New Font("Segoe UI", 8.0F, FontStyle.Bold),
              brush As New SolidBrush(Color.FromArgb(25, 25, 25)),
              grayBrush As New SolidBrush(Color.DimGray)
            Dim ringBounds As New Rectangle(center.X - 34, center.Y - 34, 68, 68)
            Dim sales = Math.Max(0D, dashboardRevenue)
            Dim expenses = Math.Max(0D, dashboardExpenses)
            Dim total = sales + expenses
            e.Graphics.DrawArc(trackPen, ringBounds, -90, 359)
            If total > 0D Then
                Dim revSweep = CSng(Math.Round((sales / total) * 359D))
                If revSweep > 0 Then e.Graphics.DrawArc(revPen, ringBounds, -90, revSweep)
                If 359 - revSweep > 0 Then e.Graphics.DrawArc(expPen, ringBounds, -90 + revSweep, 359 - revSweep)
            End If
            Dim centerLabel = If(total > 0D, Math.Round((sales / total) * 100D).ToString("0") & "%", "0%")
            Dim centerSize = e.Graphics.MeasureString(centerLabel, boldFont)
            e.Graphics.DrawString(centerLabel, boldFont, grayBrush, center.X - centerSize.Width / 2.0F, center.Y - 6)
            e.Graphics.DrawString("Revenue", textFont, grayBrush, 140, 62)
            e.Graphics.DrawString("₱" & sales.ToString("N2", CultureInfo.CurrentCulture) & " today", boldFont, brush, 140, 77)
            e.Graphics.DrawString("Expenses", textFont, grayBrush, 140, 103)
            e.Graphics.DrawString("₱" & expenses.ToString("N2", CultureInfo.CurrentCulture) & " today", boldFont, brush, 140, 118)
        End Using
    End Sub

    Private Sub ResizeDashboardPanels()
        If dashboardLayout Is Nothing OrElse inventoryAlertsPanel Is Nothing OrElse quickOverviewPanel Is Nothing Then Return
        Dim alertWidth = Math.Max(1, (inventoryAlertsPanel.ClientSize.Width - 52) \ 3)
        Dim alertHeight = Math.Max(54, inventoryAlertsPanel.ClientSize.Height - 54)
        inventoryAlertLowStock.SetBounds(16, 42, alertWidth, alertHeight)
        inventoryAlertNearExpiry.SetBounds(26 + alertWidth, 42, alertWidth, alertHeight)
        inventoryAlertExpired.SetBounds(36 + alertWidth * 2, 42, alertWidth, alertHeight)
        inventoryViewAllLink.Left = inventoryAlertsPanel.ClientSize.Width - inventoryViewAllLink.Width - 16
        UpdateQuickOverviewRows()
        RefreshDashboardRegions()
    End Sub

    Private Sub InitializeReportsUi()
        activeReportRefreshAction = Nothing
        activeReportChangeMask = SyncChangeMask.None
        For Each existing As Control In reportsView.Controls.Cast(Of Control)().ToArray()
            existing.Dispose()
        Next
        reportsView.Controls.Clear()
        reportsView.BackColor = lightGray
        reportsView.Padding = New Padding(14)

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 76))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim heading As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12), .Padding = New Padding(18, 12, 18, 10)}
        AddSubtleCardOutline(heading)
        AddHandler heading.Resize, Sub(sender, e) ApplyRoundedRegion(heading, 12)
        heading.Controls.Add(New Label With {.Text = "Select reports to view.", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .Location = New Point(18, 42)})
        heading.Controls.Add(New Label With {.Text = "Business Reports", .AutoSize = True, .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(35, 55, 45), .Location = New Point(18, 12)})

        Dim reportList As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoScroll = True, .WrapContents = True, .FlowDirection = FlowDirection.LeftToRight, .BackColor = lightGray, .Padding = New Padding(0), .Margin = New Padding(0)}
        AddHandler reportList.ClientSizeChanged, AddressOf ReportsList_Resize
        Dim reportDefinitions As New List(Of Tuple(Of String, String)) From {
            Tuple.Create("Sales Report", "Detailed breakdown of retail and wholesale transactions within a selected period."),
            Tuple.Create("Inventory Stock Report", "Complete list of products with current stock levels, batches, and expiry information."),
            Tuple.Create("Near Expiry Report", "Product batches approaching expiration that require priority FEFO dispensing."),
            Tuple.Create("Expired Stock Report", "Expired product batches requiring quarantine, return, or disposal."),
            Tuple.Create("Financial Report", "Revenue, discounts, recorded expenses, and net profit summary."),
            Tuple.Create("Expenses Report", "Recorded business expenses categorized by type and date range."),
            Tuple.Create("Employee Sales Report", "Sales performance by cashier for accountability and monitoring.")
        }
        For Each definition In reportDefinitions
            reportList.Controls.Add(CreateReportCard(definition.Item1, definition.Item2, reportList.ClientSize.Width))
        Next

        layout.Controls.Add(heading, 0, 0)
        layout.Controls.Add(reportList, 0, 1)
        reportsView.Controls.Add(layout)
        ApplyRoundedRegion(heading, 12)
    End Sub

    Private Sub ReportsList_Resize(sender As Object, e As EventArgs)
        Dim reportList = TryCast(sender, FlowLayoutPanel)
        If reportList Is Nothing Then Return
        Dim cardWidth = Math.Max(300, (reportList.ClientSize.Width - 30) \ 2)
        For Each reportCard As Control In reportList.Controls
            reportCard.Width = cardWidth
            If reportCard.Controls.Count > 1 Then reportCard.Controls(1).Width = cardWidth - 32
            ApplyRoundedRegion(reportCard, 12)
            If reportCard.Controls.Count > 2 Then ApplyRoundedRegion(reportCard.Controls(2), 8)
        Next
    End Sub

    Private Function CreateReportCard(title As String, description As String, availableWidth As Integer) As Panel
        Dim cardWidth = If(availableWidth > 0, Math.Max(300, (availableWidth - 30) \ 2), 440)
        Dim card As New Panel With {.Width = cardWidth, .Height = 136, .BackColor = Color.White, .Margin = New Padding(0, 0, 14, 14), .Padding = New Padding(16), .BorderStyle = BorderStyle.None}
        AddSubtleCardOutline(card)

        Dim titleLabel As New Label With {.Text = title, .AutoSize = True, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(35, 45, 40), .Location = New Point(16, 14)}
        Dim descriptionLabel As New Label With {.Text = description, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .Location = New Point(16, 44), .Size = New Size(card.Width - 32, 36), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}

        Dim viewButton As New Button With {
        .Text = "View Report",
        .Size = New Size(132, 34),
        .Location = New Point(16, 88),
        .BackColor = activeGreen,
        .ForeColor = Color.White,
        .FlatStyle = FlatStyle.Flat,
        .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
        .Cursor = Cursors.Hand,
        .UseVisualStyleBackColor = False
    }
        viewButton.FlatAppearance.BorderSize = 0
        viewButton.FlatAppearance.MouseOverBackColor = Color.Transparent
        viewButton.FlatAppearance.MouseDownBackColor = Color.Transparent

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(viewButton, True, Nothing)
        Catch
        End Try

        Dim btnHovered As Boolean = False
        Dim btnPressed As Boolean = False
        Dim btnRadius As Single = 8.0F

        Dim updateViewButtonRegion As Action =
        Sub()
            If viewButton.Width <= 1 OrElse viewButton.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(viewButton.Width), CSng(viewButton.Height))
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, btnRadius + 1.0F)
                Dim oldRegion = viewButton.Region
                viewButton.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateViewButtonRegion()

        AddHandler viewButton.HandleCreated,
        Sub()
            updateViewButtonRegion()
            viewButton.Invalidate()
        End Sub

        AddHandler viewButton.Resize,
        Sub()
            updateViewButtonRegion()
            viewButton.Invalidate()
        End Sub

        AddHandler viewButton.MouseEnter,
        Sub()
            btnHovered = True
            viewButton.Invalidate()
        End Sub

        AddHandler viewButton.MouseLeave,
        Sub()
            btnHovered = False
            btnPressed = False
            viewButton.Invalidate()
        End Sub

        AddHandler viewButton.MouseDown,
        Sub(sender, e)
            If e.Button = MouseButtons.Left Then
                btnPressed = True
                viewButton.Invalidate()
            End If
        End Sub

        AddHandler viewButton.MouseUp,
        Sub()
            btnPressed = False
            viewButton.Invalidate()
        End Sub

        AddHandler viewButton.Paint,
        Sub(sender, e)
            If viewButton.ClientSize.Width <= 2 OrElse viewButton.ClientSize.Height <= 2 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
            g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

            Dim bgColor As Color = If(card.BackColor <> Color.Transparent, card.BackColor, Color.White)
            g.Clear(bgColor)

            Dim fillColor As Color = If(btnPressed OrElse btnHovered, Color.FromArgb(24, 132, 82), activeGreen)
            Dim rimColor As Color = Color.FromArgb(54, 140, 96)
            Dim drawRect As New RectangleF(1.5F, 1.5F, viewButton.ClientSize.Width - 3.0F, viewButton.ClientSize.Height - 3.0F)
            Dim safeRadius As Single = Math.Min(btnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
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
                viewButton.Text,
                viewButton.Font,
                Rectangle.Round(drawRect),
                Color.White,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            )
        End Sub

        card.Controls.Add(titleLabel)
        card.Controls.Add(descriptionLabel)
        card.Controls.Add(viewButton)

        AddHandler card.Resize,
        Sub(sender, e)
            ApplyRoundedRegion(card, 12)
            updateViewButtonRegion()
            viewButton.Invalidate()
        End Sub
        ApplyRoundedRegion(card, 12)

        Select Case title
            Case "Sales Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowSalesReport()
            Case "Inventory Stock Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowInventoryStockReport()
            Case "Near Expiry Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowNearExpiryReport()
            Case "Expired Stock Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowExpiredStockReport()
            Case "Financial Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowFinancialReport()
            Case "Expenses Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowExpenseReport()
            Case "Employee Sales Report"
                AddHandler viewButton.Click, Sub(sender, e) ShowEmployeeSalesReport()
        End Select

        card.Cursor = Cursors.Hand
        titleLabel.Cursor = Cursors.Hand
        descriptionLabel.Cursor = Cursors.Hand
        AddHandler card.Click, Sub(s, e) viewButton.PerformClick()
        AddHandler titleLabel.Click, Sub(s, e) viewButton.PerformClick()
        AddHandler descriptionLabel.Click, Sub(s, e) viewButton.PerformClick()

        Return card
    End Function

    'HELPER SA REPORT FITERS
    Private Sub ApplySmoothSalesFilterButtonStyle(btn As Button, host As Control, Optional radius As Single = 8.5F)
        If btn Is Nothing Then Return

        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent
        btn.UseVisualStyleBackColor = False

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(btn, True, Nothing)
        Catch
        End Try

        Dim hovered As Boolean = False
        Dim pressed As Boolean = False

        Dim updateBtnRegion As Action =
        Sub()
            If btn.Width <= 1 OrElse btn.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btn.Width), CSng(btn.Height))
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, radius + 1.0F)
                Dim oldRegion = btn.Region
                btn.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateBtnRegion()

        AddHandler btn.HandleCreated,
        Sub()
            updateBtnRegion()
            btn.Invalidate()
        End Sub

        AddHandler btn.Resize,
        Sub()
            updateBtnRegion()
            btn.Invalidate()
        End Sub

        AddHandler btn.MouseEnter,
        Sub()
            hovered = True
            btn.Invalidate()
        End Sub

        AddHandler btn.MouseLeave,
        Sub()
            hovered = False
            pressed = False
            btn.Invalidate()
        End Sub

        AddHandler btn.MouseDown,
        Sub(sender, e)
            If e.Button = MouseButtons.Left Then
                pressed = True
                btn.Invalidate()
            End If
        End Sub

        AddHandler btn.MouseUp,
        Sub()
            pressed = False
            btn.Invalidate()
        End Sub

        AddHandler btn.Paint,
        Sub(sender, e)
            If btn.ClientSize.Width <= 2 OrElse btn.ClientSize.Height <= 2 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.CompositingQuality = CompositingQuality.HighQuality
            g.InterpolationMode = InterpolationMode.HighQualityBicubic

            Dim bgColor As Color = If(host IsNot Nothing AndAlso host.BackColor <> Color.Transparent, host.BackColor, Color.White)
            g.Clear(bgColor)

            Dim isActive As Boolean = (btn.ForeColor = Color.White) OrElse (btn.BackColor = darkGreen) OrElse (btn.BackColor = activeGreen)

            Dim fillColor As Color
            Dim rimColor As Color
            Dim textColor As Color

            If isActive Then
                fillColor = If(pressed OrElse hovered, Color.FromArgb(24, 132, 82), darkGreen)
                rimColor = Color.FromArgb(54, 140, 96)
                textColor = Color.White
            Else
                fillColor = If(pressed OrElse hovered, Color.FromArgb(222, 240, 230), Color.FromArgb(235, 246, 240))
                rimColor = Color.FromArgb(216, 232, 223)
                textColor = darkGreen
            End If

            Dim drawRect As New RectangleF(1.5F, 1.5F, btn.ClientSize.Width - 3.0F, btn.ClientSize.Height - 3.0F)
            Dim safeRadius As Single = Math.Min(radius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                  brush As New SolidBrush(fillColor),
                  rimPen As New Pen(rimColor, 1.25F)
                rimPen.LineJoin = LineJoin.Round
                rimPen.StartCap = LineCap.Round
                rimPen.EndCap = LineCap.Round
                g.FillPath(brush, fillPath)
                g.DrawPath(rimPen, fillPath)
            End Using

            TextRenderer.DrawText(
                g,
                btn.Text,
                btn.Font,
                Rectangle.Round(drawRect),
                textColor,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            )
        End Sub
    End Sub


    ' CHANGE: Reworked the sales report banner and body to match the reference image.
    Private Sub ShowSalesReport()
        activeReportRefreshAction = AddressOf LoadSalesReportRows
        activeReportChangeMask = SyncChangeMask.Sales Or SyncChangeMask.Wholesale Or SyncChangeMask.Users Or SyncChangeMask.Reconnected
        reportsView.Controls.Clear()
        reportsView.Padding = New Padding(14)
        reportsView.BackColor = lightGray

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 190))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12)}
        AddHandler header.Resize, Sub(sender, e) ApplyRoundedRegion(header, 16)
        AddHandler header.Paint, Sub(sender, e)
                                     Using brush As New LinearGradientBrush(header.ClientRectangle, Color.White, Color.FromArgb(214, 246, 230), 0.0F)
                                         e.Graphics.FillRectangle(brush, header.ClientRectangle)
                                     End Using
                                 End Sub

        header.Controls.Add(New Label With {.Text = "Sales Report", .AutoSize = True, .Font = New Font("Segoe UI", 17.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .Location = New Point(76, 18)})
        header.Controls.Add(New Label With {.Text = "Generated: " & DateTime.Now.ToString("MMMM dd, yyyy, h:mm tt", CultureInfo.CurrentCulture) & "  |  By: " & CurrentFullName, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(90, 105, 125), .Location = New Point(78, 51)})

        Dim backButton As New Button With {.Text = String.Empty, .Size = New Size(42, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Left, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        backButton.Location = New Point(18, 18)
        StyleReportBackButton(backButton)
        AddHandler backButton.Click, Sub(sender, e) InitializeReportsUi()
        header.Controls.Add(backButton)

        Dim printReportButton As New Button With {.Text = "▣  Print Report", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        printReportButton.FlatAppearance.BorderSize = 0
        StyleReportActionButton(printReportButton)
        printReportButton.Location = New Point(header.ClientSize.Width - printReportButton.Width - 18, 18)
        AddHandler header.Resize, Sub(sender, e) printReportButton.Left = header.ClientSize.Width - printReportButton.Width - 18
        AddHandler printReportButton.Click, AddressOf PrintSalesReport
        header.Controls.Add(printReportButton)

        ' CHANGE: Period and sale type filters appear in separate rows.
        salesReportPeriodButtons.Clear()
        salesReportTypeButtons.Clear()
        AddSalesReportButtonGroup(header, {"Daily", "Monthly", "Yearly"}, salesReportPeriodButtons, 76, 88, AddressOf SelectSalesReportPeriod, 100, 38)
        AddSalesReportButtonGroup(header, {"All", "Retail", "Wholesale"}, salesReportTypeButtons, 76, 135, AddressOf SelectSalesReportType, 100, 34)
        For Each kvp In salesReportPeriodButtons
            ApplySmoothSalesFilterButtonStyle(kvp.Value, header, 8.5F)
        Next
        For Each kvp In salesReportTypeButtons
            ApplySmoothSalesFilterButtonStyle(kvp.Value, header, 8.5F)
        Next
        UpdateSalesReportButtonStyles()

        ' CHANGE: Side-by-side date filter and transaction card.
        Dim body As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = lightGray, .Margin = New Padding(0)}
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 270))
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        salesReportFilterPanel = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(14), .Margin = New Padding(0, 0, 12, 0)}
        AddHandler salesReportFilterPanel.Resize, Sub(sender, e) ApplyRoundedRegion(salesReportFilterPanel, 16)
        salesReportDetailsLabel = New Label With {.Text = "▤  Transaction Details", .Dock = DockStyle.Top, .Height = 42, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(25, 40, 55), .Padding = New Padding(12, 10, 0, 0)}

        Dim reportPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(8), .Margin = New Padding(0)}
        AddHandler reportPanel.Resize, Sub(sender, e) ApplyRoundedRegion(reportPanel, 16)

        ' CHANGE: Mint header row, larger rows, and softer selection colors.
        salesReportGrid = New DataGridView With {
        .Dock = DockStyle.Fill,
        .ReadOnly = True,
        .AllowUserToAddRows = False,
        .AllowUserToDeleteRows = False,
        .AllowUserToResizeRows = False,
        .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        .MultiSelect = False,
        .RowHeadersVisible = False,
        .BackgroundColor = Color.White,
        .BorderStyle = BorderStyle.None,
        .GridColor = Color.FromArgb(225, 235, 230),
        .EnableHeadersVisualStyles = False,
        .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        .ColumnHeadersHeight = 42,
        .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
    }
        salesReportGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 245, 235)
        salesReportGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(25, 55, 45)
        salesReportGrid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        salesReportGrid.ColumnHeadersDefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        salesReportGrid.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        salesReportGrid.DefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        salesReportGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 245, 230)
        salesReportGrid.DefaultCellStyle.SelectionForeColor = Color.Black
        salesReportGrid.RowTemplate.Height = 40
        AddHandler salesReportGrid.CellClick, AddressOf SalesReportGrid_CellClick

        ' CHANGE: Mint-green sales total strip.
        salesReportTotalLabel = New Label With {.Text = "TOTAL SALES: ₱0.00", .Dock = DockStyle.Bottom, .Height = 46, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .BackColor = Color.FromArgb(225, 245, 235), .TextAlign = ContentAlignment.MiddleRight, .Padding = New Padding(0, 0, 18, 0)}

        ' CHANGE: Empty state is displayed when the selected date/filter has no sales.
        salesReportEmptyState = New Panel With {.BackColor = Color.White, .Visible = False}
        salesReportEmptyState.Controls.Add(New Label With {.Name = "emptyMessage", .Text = "Try selecting a different date or filter.", .Font = New Font("Segoe UI", 10.0F), .ForeColor = Color.FromArgb(40, 50, 70), .TextAlign = ContentAlignment.MiddleCenter})
        salesReportEmptyState.Controls.Add(New Label With {.Name = "emptyTitle", .Text = "No transactions found", .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .TextAlign = ContentAlignment.MiddleCenter})
        salesReportEmptyState.Controls.Add(New Label With {.Name = "emptyIcon", .Text = "▤", .Font = New Font("Segoe UI Symbol", 54.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(57, 165, 125), .TextAlign = ContentAlignment.BottomCenter})
        AddHandler salesReportGrid.SizeChanged, Sub(sender, e) PositionSalesReportEmptyState()
        salesReportGrid.Controls.Add(salesReportEmptyState)

        reportPanel.Controls.Add(salesReportGrid)
        reportPanel.Controls.Add(salesReportTotalLabel)
        reportPanel.Controls.Add(salesReportDetailsLabel)
        body.Controls.Add(salesReportFilterPanel, 0, 0)
        body.Controls.Add(reportPanel, 1, 0)
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(body, 0, 1)
        reportsView.Controls.Add(layout)

        ConfigureSalesReportFilters()
        ApplyRoundedRegion(header, 16)
        PositionSalesReportEmptyState()
    End Sub

    ' CHANGE: Centers the empty-state message under the table headers.
    Private Sub PositionSalesReportEmptyState()
        If salesReportGrid Is Nothing OrElse salesReportEmptyState Is Nothing Then Return
        Dim stateHeight = Math.Max(0, salesReportGrid.ClientSize.Height - salesReportGrid.ColumnHeadersHeight)
        salesReportEmptyState.SetBounds(0, salesReportGrid.ColumnHeadersHeight, salesReportGrid.ClientSize.Width, stateHeight)
        Dim contentHeight = 176
        Dim top = Math.Max(8, (stateHeight - contentHeight) \ 2)
        Dim center = salesReportEmptyState.ClientSize.Width \ 2
        salesReportEmptyState.Controls("emptyIcon").SetBounds(center - 60, top, 120, 94)
        salesReportEmptyState.Controls("emptyTitle").SetBounds(0, top + 98, salesReportEmptyState.ClientSize.Width, 36)
        salesReportEmptyState.Controls("emptyMessage").SetBounds(0, top + 138, salesReportEmptyState.ClientSize.Width, 30)
        UpdateSalesReportEmptyState()
    End Sub

    Private Function CreateReportEmptyState(grid As DataGridView, heading As String, description As String) As Panel
        Dim state As New Panel With {.BackColor = Color.White, .Visible = False}
        state.Controls.Add(New Label With {.Name = "emptyIcon", .Text = "▤", .Font = New Font("Segoe UI Symbol", 48.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(57, 165, 125), .TextAlign = ContentAlignment.BottomCenter})
        state.Controls.Add(New Label With {.Name = "emptyTitle", .Text = heading, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .TextAlign = ContentAlignment.MiddleCenter})
        state.Controls.Add(New Label With {.Name = "emptyMessage", .Text = description, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 85, 100), .TextAlign = ContentAlignment.MiddleCenter})
        grid.Controls.Add(state)
        AddHandler grid.SizeChanged, Sub(sender, e) PositionReportEmptyState(grid, state)
        AddHandler grid.DataSourceChanged, Sub(sender, e) UpdateReportEmptyState(grid, state)
        PositionReportEmptyState(grid, state)
        Return state
    End Function

    Private Sub PositionReportEmptyState(grid As DataGridView, state As Panel)
        If grid Is Nothing OrElse state Is Nothing Then Return
        Dim stateHeight = Math.Max(0, grid.ClientSize.Height - grid.ColumnHeadersHeight)
        state.SetBounds(0, grid.ColumnHeadersHeight, grid.ClientSize.Width, stateHeight)
        Dim contentHeight = 146
        Dim top = Math.Max(8, (stateHeight - contentHeight) \ 2)
        Dim center = state.ClientSize.Width \ 2
        state.Controls("emptyIcon").SetBounds(center - 48, top, 96, 76)
        state.Controls("emptyTitle").SetBounds(0, top + 78, state.ClientSize.Width, 30)
        state.Controls("emptyMessage").SetBounds(0, top + 111, state.ClientSize.Width, 26)
        UpdateReportEmptyState(grid, state)
    End Sub

    Private Sub UpdateReportEmptyState(grid As DataGridView, state As Panel)
        If grid Is Nothing OrElse state Is Nothing Then Return
        state.Visible = grid.Rows.Count = 0
        If state.Visible Then state.BringToFront()
    End Sub

    ' CHANGE: Refreshes empty-state visibility after loading report rows.
    Private Sub UpdateSalesReportEmptyState()
        If salesReportGrid Is Nothing OrElse salesReportEmptyState Is Nothing Then Return
        salesReportEmptyState.Visible = salesReportGrid.Rows.Count = 0
    End Sub

    Private Sub AddSalesReportButtonGroup(parent As Control, options As String(), buttons As Dictionary(Of String, Button), left As Integer, top As Integer, onSelect As Action(Of String), Optional buttonWidth As Integer = 94, Optional buttonHeight As Integer = 29)
        Dim x = left
        For Each optionText In options
            Dim button As New Button With {
                .Text = optionText,
                .Size = New Size(buttonWidth, buttonHeight),
                .Location = New Point(x, top),
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .BackColor = Color.FromArgb(235, 246, 240),
                .ForeColor = darkGreen,
                .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand,
                .UseVisualStyleBackColor = False
            }
            button.FlatAppearance.BorderSize = 0
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(222, 240, 230)
            AddHandler button.Resize, Sub(sender, e) ApplyRoundedRegion(button, 8)
            ApplyRoundedRegion(button, 8)

            AddHandler button.Click, Sub(sender, e) onSelect(optionText)
            buttons(optionText) = button
            parent.Controls.Add(button)
            x += button.Width + 8
        Next
    End Sub

    Private Sub SelectSalesReportPeriod(period As String)
        If String.Equals(salesReportPeriod, period, StringComparison.OrdinalIgnoreCase) Then Return
        salesReportPeriod = period
        UpdateSalesReportButtonStyles()
        ConfigureSalesReportFilters()
    End Sub

    Private Sub SelectSalesReportType(saleType As String)
        If String.Equals(salesReportType, saleType, StringComparison.OrdinalIgnoreCase) Then Return
        salesReportType = saleType
        UpdateSalesReportButtonStyles()
        LoadSalesReportRows()
    End Sub

    ' CHANGE: Apply the green active states to the period and sale type filters.
    Private Sub UpdateSalesReportButtonStyles()
        For Each pair In salesReportPeriodButtons
            Dim isSelected = String.Equals(pair.Key, salesReportPeriod, StringComparison.OrdinalIgnoreCase)
            pair.Value.BackColor = If(isSelected, darkGreen, Color.FromArgb(235, 246, 240))
            pair.Value.ForeColor = If(isSelected, Color.White, darkGreen)
            pair.Value.FlatAppearance.BorderSize = 0
            pair.Value.FlatAppearance.MouseOverBackColor = If(isSelected, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
        For Each pair In salesReportTypeButtons
            Dim isSelected = String.Equals(pair.Key, salesReportType, StringComparison.OrdinalIgnoreCase)
            pair.Value.BackColor = If(isSelected, darkGreen, Color.FromArgb(235, 246, 240))
            pair.Value.ForeColor = If(isSelected, Color.White, darkGreen)
            pair.Value.FlatAppearance.BorderSize = 0
            pair.Value.FlatAppearance.MouseOverBackColor = If(isSelected, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
    End Sub

    ' CHANGE: Build a wider, styled date filter panel for the selected report period.
    Private Sub ConfigureSalesReportFilters()
        If salesReportFilterPanel Is Nothing Then Return
        salesReportFilterPanel.Controls.Clear()
        salesReportDatePicker = Nothing
        salesReportMonthCombo = Nothing
        salesReportYearCombo = Nothing
        Dim period = salesReportPeriod
        AddFilterHeader(If(String.Equals(period, "Daily", StringComparison.Ordinal), "Filter by date", "Filter by " & period.ToLowerInvariant()))

        If String.Equals(period, "Daily", StringComparison.Ordinal) Then
            salesReportFilterPanel.Controls.Add(New Label With {.Text = "Date", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 90, 115), .Location = New Point(14, 60)})
            salesReportDatePicker = New DateTimePicker With {
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "MMMM dd, yyyy",
                .MinDate = New DateTime(2020, 1, 1),
                .MaxDate = Date.Today.AddYears(2),
                .Value = Date.Today,
                .Location = New Point(14, 84),
                .Width = Math.Max(190, salesReportFilterPanel.ClientSize.Width - 28),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .Font = New Font("Segoe UI", 10.0F)
            }
            salesReportFilterPanel.Controls.Add(salesReportDatePicker)
        ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
            salesReportMonthCombo = AddFilterCombo("Month", AllMonthNames, Date.Today.ToString("MMMM", CultureInfo.InvariantCulture), 60)
            salesReportYearCombo = AddFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 145)
        Else
            salesReportYearCombo = AddFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 60)
        End If

        If salesReportDatePicker IsNot Nothing Then AddHandler salesReportDatePicker.ValueChanged, Sub(sender, e) LoadSalesReportRows()
        If salesReportMonthCombo IsNot Nothing Then AddHandler salesReportMonthCombo.SelectedIndexChanged, Sub(sender, e) LoadSalesReportRows()
        If salesReportYearCombo IsNot Nothing Then AddHandler salesReportYearCombo.SelectedIndexChanged, Sub(sender, e) LoadSalesReportRows()
        LoadSalesReportRows()
    End Sub

    ' CHANGE: Add a small filter icon before the heading.
    Private Sub AddFilterHeader(text As String)
        salesReportFilterPanel.Controls.Add(New Label With {.Text = "▼  " & text, .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(14, 14)})
    End Sub

    Private Function AddFilterCombo(labelText As String, items As String(), selected As String, top As Integer) As ComboBox
        salesReportFilterPanel.Controls.Add(New Label With {.Text = labelText, .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, top)})
        Dim combo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, top + 20), .Width = 190}
        combo.Items.AddRange(items.Cast(Of Object)().ToArray())
        combo.SelectedItem = selected
        salesReportFilterPanel.Controls.Add(combo)
        Return combo
    End Function

    Private Sub LoadSalesReportRows()
        If salesReportGrid Is Nothing Then Return
        Try
            Dim period = salesReportPeriod
            Dim year As Integer = Date.Today.Year
            If Not String.Equals(period, "Daily", StringComparison.Ordinal) Then
                If salesReportYearCombo Is Nothing OrElse salesReportYearCombo.SelectedItem Is Nothing Then Return
                year = Integer.Parse(Convert.ToString(salesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
            End If
            Dim startDate As DateTime
            Dim endDate As DateTime
            Dim periodCaption As String

            If String.Equals(period, "Daily", StringComparison.Ordinal) Then
                If salesReportDatePicker Is Nothing Then Return
                startDate = salesReportDatePicker.Value.Date
                endDate = startDate.AddDays(1)
                periodCaption = startDate.ToString("MMMM dd, yyyy", CultureInfo.CurrentCulture)
            ElseIf String.Equals(period, "Yearly", StringComparison.Ordinal) Then
                startDate = New DateTime(year, 1, 1)
                endDate = startDate.AddYears(1)
                periodCaption = year.ToString(CultureInfo.InvariantCulture)
            Else
                If salesReportMonthCombo Is Nothing OrElse salesReportMonthCombo.SelectedItem Is Nothing Then Return
                Dim month = DateTime.ParseExact(Convert.ToString(salesReportMonthCombo.SelectedItem), "MMMM", CultureInfo.InvariantCulture).Month
                startDate = New DateTime(year, month, 1)
                endDate = startDate.AddMonths(1)
                periodCaption = startDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture)
            End If

            Dim selectedType = salesReportType
            Dim mode = If(String.Equals(selectedType, "All", StringComparison.Ordinal), Nothing, selectedType)
            Dim allRows = New SalesRepository().GetTransactionReport(mode, Nothing, startDate, endDate)
            Dim rows = allRows.Clone()
            For Each row As DataRow In allRows.Rows
                rows.ImportRow(row)
            Next

            ' CHANGE: Format the transaction table columns to match the reference layout.
            salesReportGrid.DataSource = rows
            If salesReportGrid.Columns.Contains("SaleDate") Then
                salesReportGrid.Columns("SaleDate").DefaultCellStyle.Format = "MMMM dd, yyyy h:mm tt"
                salesReportGrid.Columns("SaleDate").HeaderText = "Sale Date"
                salesReportGrid.Columns("SaleDate").FillWeight = 135
            End If
            If salesReportGrid.Columns.Contains("Total") Then
                salesReportGrid.Columns("Total").DefaultCellStyle.Format = "₱#,##0.00"
                salesReportGrid.Columns("Total").FillWeight = 90
            End If
            If salesReportGrid.Columns.Contains("TransactionID") Then
                salesReportGrid.Columns("TransactionID").HeaderText = "Transaction ID"
                salesReportGrid.Columns("TransactionID").FillWeight = 90
            End If
            If salesReportGrid.Columns.Contains("Customer") Then salesReportGrid.Columns("Customer").FillWeight = 120
            If salesReportGrid.Columns.Contains("Cashier") Then salesReportGrid.Columns("Cashier").FillWeight = 120
            If salesReportGrid.Columns.Contains("SaleType") Then
                salesReportGrid.Columns("SaleType").HeaderText = "Sale Type"
                salesReportGrid.Columns("SaleType").FillWeight = 90
            End If
            If salesReportGrid.Columns.Contains("Status") Then salesReportGrid.Columns("Status").FillWeight = 80

            Dim total As Decimal = rows.AsEnumerable().Sum(Function(row) If(row.IsNull("Total"), 0D, Convert.ToDecimal(row("Total"))))
            salesReportDetailsLabel.Text = "Transaction Details — " & periodCaption
            salesReportTotalLabel.Text = "TOTAL SALES: ₱" & total.ToString("N2", CultureInfo.CurrentCulture)
            UpdateSalesReportEmptyState()
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load the sales report. " & ex.Message, "Sales Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub PrintSalesReport(sender As Object, e As EventArgs)
        Try
            If salesReportGrid Is Nothing Then Return
            Dim rows = TryCast(salesReportGrid.DataSource, DataTable)
            If rows Is Nothing Then Return

            Dim period = salesReportPeriod
            Dim saleType = salesReportType
            Dim periodCaption = salesReportDetailsLabel.Text.Replace("Transaction Details — ", String.Empty)
            Dim title = period & " Sales Report"
            Dim saleDate As DateTime
            Dim reportStart As DateTime
            Dim reportEnd As DateTime
            Dim destinationFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "sales_report", period.ToLowerInvariant())
            Dim fileSuffix As String

            If String.Equals(period, "Daily", StringComparison.Ordinal) Then
                saleDate = salesReportDatePicker.Value.Date
                reportStart = saleDate
                reportEnd = saleDate.AddDays(1)
                fileSuffix = saleDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
                Dim year = Integer.Parse(Convert.ToString(salesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
                Dim month = DateTime.ParseExact(Convert.ToString(salesReportMonthCombo.SelectedItem), "MMMM", CultureInfo.InvariantCulture).Month
                saleDate = New DateTime(year, month, 1)
                reportStart = saleDate
                reportEnd = saleDate.AddMonths(1)
                destinationFolder = Path.Combine(destinationFolder, year.ToString(CultureInfo.InvariantCulture), saleDate.ToString("MMMM", CultureInfo.InvariantCulture))
                fileSuffix = saleDate.ToString("MMMM_yyyy", CultureInfo.InvariantCulture)
            Else
                Dim year = Integer.Parse(Convert.ToString(salesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
                saleDate = New DateTime(year, 1, 1)
                reportStart = saleDate
                reportEnd = saleDate.AddYears(1)
                destinationFolder = Path.Combine(destinationFolder, year.ToString(CultureInfo.InvariantCulture))
                fileSuffix = year.ToString(CultureInfo.InvariantCulture)
            End If

            Dim mode = If(String.Equals(saleType, "All", StringComparison.OrdinalIgnoreCase), Nothing, saleType)
            Dim itemDetails = New SalesRepository().GetSalesReportItemDetails(mode, reportStart, reportEnd)
            Dim total = rows.AsEnumerable().Sum(Function(row) If(row.IsNull("Total"), 0D, Convert.ToDecimal(row("Total"))))
            Dim retailRows = rows.AsEnumerable().Where(Function(row) String.Equals(Convert.ToString(row("SaleType")), "Retail", StringComparison.OrdinalIgnoreCase)).ToList()
            Dim wholesaleRows = rows.AsEnumerable().Where(Function(row) String.Equals(Convert.ToString(row("SaleType")), "Wholesale", StringComparison.OrdinalIgnoreCase)).ToList()
            Dim itemCount = itemDetails.AsEnumerable().Sum(Function(row) If(row.IsNull("Quantity"), 0, Convert.ToInt32(row("Quantity"))))
            Dim lines As New List(Of String) From {
                "CABRERA'S DRUGSTORE AND MEDICAL SUPPLIES",
                title,
                "@META|Report Period: " & periodCaption & "|Sale Type: " & saleType,
                "@META|Generated: " & DateTime.Now.ToString("MMMM dd, yyyy h:mm tt", CultureInfo.CurrentCulture) & "|Prepared by: " & CurrentFullName,
                "@SECTION|SALES SUMMARY",
                "@SUMMARY|Transactions|" & rows.Rows.Count.ToString(CultureInfo.InvariantCulture) & "|Items Sold|" & itemCount.ToString(CultureInfo.InvariantCulture),
                "@TOTAL|TOTAL SALES|PHP " & total.ToString("N2", CultureInfo.InvariantCulture),
                "@SECTION|TRANSACTION DETAILS"
            }

            If String.Equals(saleType, "All", StringComparison.OrdinalIgnoreCase) Then
                lines.Insert(6, "@SUMMARY|Retail Sales|PHP " & retailRows.Sum(Function(row) Convert.ToDecimal(row("Total"))).ToString("N2", CultureInfo.InvariantCulture) & "|Wholesale Sales|PHP " & wholesaleRows.Sum(Function(row) Convert.ToDecimal(row("Total"))).ToString("N2", CultureInfo.InvariantCulture))
            ElseIf String.Equals(saleType, "Retail", StringComparison.OrdinalIgnoreCase) Then
                lines.Insert(6, "@SUMMARY|Retail Sales|PHP " & retailRows.Sum(Function(row) Convert.ToDecimal(row("Total"))).ToString("N2", CultureInfo.InvariantCulture))
            ElseIf String.Equals(saleType, "Wholesale", StringComparison.OrdinalIgnoreCase) Then
                lines.Insert(6, "@SUMMARY|Wholesale Sales|PHP " & wholesaleRows.Sum(Function(row) Convert.ToDecimal(row("Total"))).ToString("N2", CultureInfo.InvariantCulture))
            End If

            If String.Equals(period, "Yearly", StringComparison.OrdinalIgnoreCase) Then
                Dim monthlyTotals = Enumerable.Range(1, 12).Select(Function(monthNumber) New With {
                    .MonthLabel = New DateTime(saleDate.Year, monthNumber, 1).ToString("MMMM", CultureInfo.CurrentCulture),
                    .Sales = rows.AsEnumerable().Where(Function(row) Convert.ToDateTime(row("SaleDate")).Month = monthNumber).Sum(Function(row) If(row.IsNull("Total"), 0D, Convert.ToDecimal(row("Total"))))
                }).ToList()
                Dim insertAt = lines.FindIndex(Function(line) line.StartsWith("@TOTAL|", StringComparison.Ordinal))
                For monthIndex = 0 To monthlyTotals.Count - 1 Step 2
                    Dim leftMonth = monthlyTotals(monthIndex)
                    If monthIndex + 1 < monthlyTotals.Count Then
                        Dim rightMonth = monthlyTotals(monthIndex + 1)
                        lines.Insert(insertAt, "@MONTHSUMMARY|" & leftMonth.MonthLabel & "|PHP " & leftMonth.Sales.ToString("N2", CultureInfo.InvariantCulture) &
                                     "|" & rightMonth.MonthLabel & "|PHP " & rightMonth.Sales.ToString("N2", CultureInfo.InvariantCulture))
                    Else
                        lines.Insert(insertAt, "@MONTHSUMMARY|" & leftMonth.MonthLabel & "|PHP " & leftMonth.Sales.ToString("N2", CultureInfo.InvariantCulture))
                    End If
                    insertAt += 1
                Next
            End If

            Const tableHeader = "@TABLE|TRANSACTION ID|SALE DATE / TIME|CUSTOMER|CASHIER|TYPE|MEDICINE / DETAILS|QTY|UNIT PRICE|AMOUNT TOTAL"
            If String.Equals(period, "Yearly", StringComparison.OrdinalIgnoreCase) Then
                Dim monthGroups = itemDetails.AsEnumerable().GroupBy(Function(row) Convert.ToDateTime(row("SaleDate")).Month).OrderBy(Function(group) group.Key)
                For Each monthGroup In monthGroups
                    Dim monthRows = rows.AsEnumerable().Where(Function(row) Convert.ToDateTime(row("SaleDate")).Month = monthGroup.Key).ToList()
                    Dim monthDate = New DateTime(saleDate.Year, monthGroup.Key, 1)
                    Dim monthSales = monthRows.Sum(Function(row) Convert.ToDecimal(row("Total")))
                    lines.Add("@MONTH|" & monthDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture) &
                              "|Transactions: " & monthRows.Count.ToString(CultureInfo.InvariantCulture) &
                              "|Sales: PHP " & monthSales.ToString("N2", CultureInfo.InvariantCulture))
                    lines.Add(tableHeader)
                    For Each row As DataRow In monthGroup
                        AddSalesReportItemLine(lines, row)
                    Next
                Next
            Else
                lines.Add(tableHeader)
                For Each row As DataRow In itemDetails.Rows
                    AddSalesReportItemLine(lines, row)
                Next
            End If

            If itemDetails.Rows.Count = 0 Then lines.Add("@NOTE|No transaction items were recorded for this period.")

            Directory.CreateDirectory(destinationFolder)
            Dim reportFilePrefix = If(String.Equals(saleType, "Retail", StringComparison.OrdinalIgnoreCase),
                                      "retail_sales_report",
                                      If(String.Equals(saleType, "Wholesale", StringComparison.OrdinalIgnoreCase), "wholesale_sales_report", "sales_summary"))
            Dim outputPath = Path.Combine(destinationFolder, reportFilePrefix & "_" & fileSuffix & ".pdf")
            Staff.CreateReportPdf(outputPath, lines)
            Process.Start(New ProcessStartInfo(outputPath) With {.UseShellExecute = True})
        Catch ex As Exception
            ThemedMessageBox.Show("Unable to create or open the sales report PDF. " & ex.Message, "Sales Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub AddSalesReportItemLine(lines As List(Of String), row As DataRow)
        Dim saleAt = Convert.ToDateTime(row("SaleDate"))
        Dim medicineName = Convert.ToString(row("BrandName"))
        If Not String.IsNullOrWhiteSpace(Convert.ToString(row("GenericName"))) Then medicineName &= " / " & Convert.ToString(row("GenericName"))
        If Not String.IsNullOrWhiteSpace(Convert.ToString(row("Dosage"))) Then medicineName &= " / " & Convert.ToString(row("Dosage"))
        If Not String.IsNullOrWhiteSpace(Convert.ToString(row("Unit"))) Then medicineName &= " (" & Convert.ToString(row("Unit")) & ")"
        lines.Add(String.Join("|", {
            "@TABLE",
            Convert.ToString(row("TransactionID"), CultureInfo.InvariantCulture),
            saleAt.ToString("MM/dd/yyyy hh:mm tt", CultureInfo.InvariantCulture),
            Convert.ToString(row("Customer")),
            Convert.ToString(row("Cashier")),
            Convert.ToString(row("SaleType")),
            medicineName,
            Convert.ToString(row("Quantity"), CultureInfo.InvariantCulture),
            "PHP " & Convert.ToDecimal(row("UnitPrice")).ToString("N2", CultureInfo.InvariantCulture),
            "PHP " & Convert.ToDecimal(row("LineTotal")).ToString("N2", CultureInfo.InvariantCulture)
        }))
    End Sub

    Private Sub SalesReportGrid_CellClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse salesReportGrid Is Nothing OrElse Not salesReportGrid.Columns.Contains("TransactionID") Then Return
        Dim value = salesReportGrid.Rows(e.RowIndex).Cells("TransactionID").Value
        If value Is Nothing OrElse value Is DBNull.Value Then Return
        ShowTransactionDetailsDialog(Convert.ToInt64(value))
    End Sub

    Private Sub ShowTransactionDetailsDialog(saleId As Long)
        Try
            Dim details = New SalesRepository().GetSaleReceiptDetails(saleId)
            If details.Rows.Count = 0 Then
                ThemedMessageBox.Show("The transaction details could not be found.", "Transaction Details", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim sale = details.Rows(0)
            Dim saleDate = Convert.ToDateTime(sale("created_at"))
            Dim receiptNumber = "RCPT-" & saleId.ToString("D8", CultureInfo.InvariantCulture)
            Dim receiptLines = BuildSavedReceiptLines(details, receiptNumber, saleId, saleDate)

            Using dialog As New Form()
                dialog.FormBorderStyle = FormBorderStyle.None
                dialog.StartPosition = FormStartPosition.CenterParent
                dialog.ClientSize = New Size(700, 620)
                dialog.BackColor = Color.White
                dialog.Font = New Font("Segoe UI", 9.0F)
                dialog.ShowInTaskbar = False
                AddHandler dialog.Paint,
                    Sub(sender, e)
                        Using borderPen As New Pen(Color.Black, 2.0F)
                            e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.ClientSize.Width - 3, dialog.ClientSize.Height - 3)
                        End Using
                    End Sub

                Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 82, .BackColor = Color.White, .Padding = New Padding(22, 12, 22, 8)}
                header.Controls.Add(New Label With {.Text = "Transaction Details", .AutoSize = True, .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(20, 12)})
                header.Controls.Add(New Label With {.Text = receiptNumber & "  |  " & saleDate.ToString("MMMM dd, yyyy  h:mm tt", CultureInfo.CurrentCulture), .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .Location = New Point(22, 47)})

                Dim content As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = Color.White, .Padding = New Padding(22)}
                Dim isWholesaleReceipt = String.Equals(DbText(sale, "sale_mode"), "Wholesale", StringComparison.OrdinalIgnoreCase)
                Dim isEPaymentReceipt = String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase)
                Dim customerTin = DbText(sale, "customer_tin")
                Dim hasTin = Not String.IsNullOrWhiteSpace(customerTin)
                Dim customerPanelHeight = If(isWholesaleReceipt, 340, If(isEPaymentReceipt, 286, 224)) + If(hasTin, 54, 0)
                Dim customerPanel As New Panel With {.Location = New Point(20, 12), .Size = New Size(646, customerPanelHeight), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.White}
                customerPanel.Controls.Add(New Label With {.Text = "SALE INFORMATION", .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(16, 13)})
                AddReceiptDetailField(customerPanel, "Sale Type", DbText(sale, "sale_mode"), 16, 48)
                If isWholesaleReceipt Then
                    AddReceiptDetailField(customerPanel, "Wholesale Client", DbText(sale, "wholesale_company_name"), 326, 48)
                    AddReceiptDetailField(customerPanel, "FDA LTO No.", If(String.IsNullOrWhiteSpace(DbText(sale, "wholesale_customer_license")), DbText(sale, "customer_id_number"), DbText(sale, "wholesale_customer_license")), 16, 102)
                    AddReceiptDetailField(customerPanel, "Contact Person", If(String.IsNullOrWhiteSpace(DbText(sale, "contact_person")), DbText(sale, "customer_name"), DbText(sale, "contact_person")), 326, 102)
                    AddReceiptDetailField(customerPanel, "Contact No.", DbText(sale, "contact_number"), 16, 156)
                    AddReceiptDetailField(customerPanel, "Shipping Address", DbText(sale, "customer_address"), 326, 156)
                    AddReceiptDetailField(customerPanel, "Purchase Order No.", DbText(sale, "purchase_order_no"), 16, 210)
                    AddReceiptDetailField(customerPanel, "Purchase Order Date", If(sale.IsNull("purchase_order_date"), String.Empty, Convert.ToDateTime(sale("purchase_order_date")).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)), 326, 210)
                    Dim paymentDescription = If(String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase), "E-payment · " & DbText(sale, "payment_provider"), If(String.IsNullOrWhiteSpace(DbText(sale, "payment_method")), "Cash", DbText(sale, "payment_method")))
                    AddReceiptDetailField(customerPanel, "Mode of Payment", paymentDescription, 16, 264)
                    AddReceiptDetailField(customerPanel, "Cashier Initials", ReceiptStaffInitials(DbText(sale, "cashier_initials")), 326, 264)
                    If hasTin Then AddReceiptDetailField(customerPanel, "TIN ID", customerTin, 16, 318)
                Else
                    AddReceiptDetailField(customerPanel, "Customer Type", DbText(sale, "customer_type"), 326, 48)
                    AddReceiptDetailField(customerPanel, "Customer", If(String.IsNullOrWhiteSpace(DbText(sale, "customer_name")), "Walk-in", DbText(sale, "customer_name")), 16, 102)
                    If Not String.IsNullOrWhiteSpace(DbText(sale, "customer_id_number")) Then
                        AddReceiptDetailField(customerPanel, "Customer ID", DbText(sale, "customer_id_number"), 326, 102)
                    End If
                    Dim retailPayDesc = If(isEPaymentReceipt, "E-payment · " & DbText(sale, "payment_provider"), If(String.IsNullOrWhiteSpace(DbText(sale, "payment_method")), "Cash", DbText(sale, "payment_method")))
                    AddReceiptDetailField(customerPanel, "Mode of Payment", retailPayDesc, 16, 160)
                    AddReceiptDetailField(customerPanel, "Cashier Initials", ReceiptStaffInitials(DbText(sale, "cashier_initials")), 326, 160)
                    If isEPaymentReceipt Then
                        AddReceiptDetailField(customerPanel, "Account Name", DbText(sale, "payment_account_name"), 16, 214)
                        AddReceiptDetailField(customerPanel, "Reference No.", DbText(sale, "payment_reference_number"), 326, 214)
                    End If
                    If hasTin Then AddReceiptDetailField(customerPanel, "TIN ID", customerTin, 16, If(isEPaymentReceipt, 268, 214))
                End If

                Dim itemHeadingTop = customerPanel.Bottom + 16
                Dim itemHeading As New Label With {.Text = "ITEMS", .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(22, itemHeadingTop)}
                Dim itemsContainer As New Panel With {
                    .Location = New Point(20, itemHeadingTop + 30),
                    .Size = New Size(646, 224),
                    .BorderStyle = BorderStyle.FixedSingle,
                    .BackColor = Color.White
                }

                Dim itemGrid As New DataGridView With {
                    .Dock = DockStyle.Fill,
                    .ReadOnly = True,
                    .AllowUserToAddRows = False,
                    .AllowUserToDeleteRows = False,
                    .AllowUserToResizeRows = False,
                    .AutoGenerateColumns = False,
                    .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    .MultiSelect = False,
                    .RowHeadersVisible = False,
                    .BackgroundColor = Color.White,
                    .BorderStyle = BorderStyle.None,
                    .GridColor = Color.FromArgb(230, 234, 231),
                    .EnableHeadersVisualStyles = False
                }
                itemGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 239)
                itemGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black
                itemGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(235, 245, 239)
                itemGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.Black
                itemGrid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
                itemGrid.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
                itemGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 245, 230)
                itemGrid.DefaultCellStyle.SelectionForeColor = Color.Black
                itemGrid.RowTemplate.Height = 30
                itemGrid.Columns.AddRange(New DataGridViewColumn() {
                    New DataGridViewTextBoxColumn With {.Name = "Product", .DataPropertyName = "Product", .HeaderText = "Product", .FillWeight = 225, .SortMode = DataGridViewColumnSortMode.NotSortable},
                    New DataGridViewTextBoxColumn With {.Name = "ProductID", .DataPropertyName = "ProductID", .HeaderText = "Product ID", .FillWeight = 75, .SortMode = DataGridViewColumnSortMode.NotSortable},
                    New DataGridViewTextBoxColumn With {.Name = "Quantity", .DataPropertyName = "Quantity", .HeaderText = "Quantity", .FillWeight = 60, .SortMode = DataGridViewColumnSortMode.NotSortable},
                    New DataGridViewTextBoxColumn With {.Name = "UnitPrice", .DataPropertyName = "UnitPrice", .HeaderText = "Unit Price", .FillWeight = 75, .SortMode = DataGridViewColumnSortMode.NotSortable, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "₱#,##0.00"}},
                    New DataGridViewTextBoxColumn With {.Name = "LineTotal", .DataPropertyName = "LineTotal", .HeaderText = "Line Total", .FillWeight = 80, .SortMode = DataGridViewColumnSortMode.NotSortable, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "₱#,##0.00"}}
                })

                Dim itemRows As New DataTable()
                itemRows.Columns.Add("Product", GetType(String))
                itemRows.Columns.Add("ProductID", GetType(String))
                itemRows.Columns.Add("Quantity", GetType(Integer))
                itemRows.Columns.Add("UnitPrice", GetType(Decimal))
                itemRows.Columns.Add("LineTotal", GetType(Decimal))
                Dim itemsTotalAmount As Decimal = 0D
                For Each row As DataRow In details.Rows
                    If row.IsNull("sale_item_id") Then Continue For
                    Dim productName = DbText(row, "brand_name")
                    If Not String.IsNullOrWhiteSpace(DbText(row, "generic_name")) Then productName &= " - " & DbText(row, "generic_name")
                    If Not String.IsNullOrWhiteSpace(DbText(row, "dosage")) Then productName &= " - " & DbText(row, "dosage")
                    If Not String.IsNullOrWhiteSpace(DbText(row, "unit")) Then productName &= " (" & DbText(row, "unit") & ")"
                    Dim lineTotal = Convert.ToDecimal(row("line_total"))
                    itemsTotalAmount += lineTotal
                    itemRows.Rows.Add(productName, DbText(row, "product_id"), Convert.ToInt32(row("quantity")), Convert.ToDecimal(row("unit_price")), lineTotal)
                Next
                itemGrid.DataSource = itemRows

                Dim itemsTotalBar As New Panel With {
                    .Dock = DockStyle.Bottom,
                    .Height = 36,
                    .BackColor = Color.FromArgb(235, 245, 239),
                    .Padding = New Padding(10, 0, 12, 0)
                }
                itemsTotalBar.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(205, 224, 214)})
                itemsTotalBar.Controls.Add(New Label With {
                    .Text = "TOTAL",
                    .Dock = DockStyle.Left,
                    .Width = 120,
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                    .ForeColor = darkGreen,
                    .TextAlign = ContentAlignment.MiddleLeft
                })
                itemsTotalBar.Controls.Add(New Label With {
                    .Text = "₱" & itemsTotalAmount.ToString("N2", CultureInfo.CurrentCulture),
                    .Dock = DockStyle.Right,
                    .Width = 180,
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                    .ForeColor = darkGreen,
                    .TextAlign = ContentAlignment.MiddleRight
                })

                itemsContainer.Controls.Add(itemGrid)
                itemsContainer.Controls.Add(itemsTotalBar)

                Dim rxTop = itemHeadingTop + 274
                Dim hasPrescription = Not isWholesaleReceipt AndAlso
                                      details.AsEnumerable().Any(Function(row) Not row.IsNull("is_prescription") AndAlso Convert.ToBoolean(row("is_prescription")))
                If hasPrescription Then
                    Dim rxPanel As New Panel With {.Location = New Point(20, rxTop), .Size = New Size(646, 186), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.White}
                    rxPanel.Controls.Add(New Label With {.Text = "PRESCRIPTION INFORMATION", .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(16, 12)})
                    AddReceiptDetailField(rxPanel, "Prescription No.", DbText(sale, "prescription_no"), 16, 48)
                    AddReceiptDetailField(rxPanel, "Prescribing Practitioner", DbText(sale, "prescribing_practioner"), 326, 48)
                    AddReceiptDetailField(rxPanel, "PRC License No.", DbText(sale, "prc_liscense"), 16, 104)
                    AddReceiptDetailField(rxPanel, "Prescription Date", If(sale.IsNull("prescription_date"), String.Empty, Convert.ToDateTime(sale("prescription_date")).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)), 326, 104)
                    content.Controls.Add(rxPanel)
                    rxTop += 202
                End If

                Dim summaryHeading As New Label With {.Text = "SUMMARY", .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(22, rxTop)}
                Dim totalPanel As New Panel With {.Location = New Point(20, rxTop + 28), .Size = New Size(646, 188), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(248, 250, 248)}
                AddReceiptDetailField(totalPanel, "Subtotal", "₱" & Convert.ToDecimal(sale("subtotal")).ToString("N2", CultureInfo.CurrentCulture), 16, 18)
                AddReceiptDetailField(totalPanel, "Discount", "₱" & Convert.ToDecimal(sale("discount_amount")).ToString("N2", CultureInfo.CurrentCulture), 326, 18)
                AddReceiptDetailField(totalPanel, "Total Due", "₱" & Convert.ToDecimal(sale("total_amount")).ToString("N2", CultureInfo.CurrentCulture), 16, 78, True)
                AddReceiptDetailField(totalPanel, If(isEPaymentReceipt, "Amount Paid", "Cash Received"), "₱" & Convert.ToDecimal(sale("amount_received")).ToString("N2", CultureInfo.CurrentCulture), 326, 78)
                AddReceiptDetailField(totalPanel, "Change", "₱" & Convert.ToDecimal(sale("change_amount")).ToString("N2", CultureInfo.CurrentCulture), 16, 138)

                content.Controls.Add(customerPanel)
                content.Controls.Add(itemHeading)
                content.Controls.Add(itemsContainer)
                content.Controls.Add(summaryHeading)
                content.Controls.Add(totalPanel)

                Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 72, .BackColor = Color.White, .Padding = New Padding(16, 12, 16, 12)}
                Dim closeButton As New Button With {.Text = "Close", .Size = New Size(110, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .DialogResult = DialogResult.OK, .UseVisualStyleBackColor = False}
                closeButton.FlatAppearance.BorderColor = darkGreen
                closeButton.Location = New Point(footer.ClientSize.Width - closeButton.Width - 12, 12)
                AddHandler footer.Resize, Sub(sender, e) closeButton.Left = footer.ClientSize.Width - closeButton.Width - 12
                Dim printButton As New Button With {.Text = "Print Receipt", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False}
                printButton.FlatAppearance.BorderSize = 0
                printButton.Location = New Point(closeButton.Left - printButton.Width - 10, 12)
                AddHandler footer.Resize, Sub(sender, e) printButton.Left = closeButton.Left - printButton.Width - 10
                AddHandler printButton.Click,
                    Sub(sender, e)
                        Try
                            Dim path = Staff.CreateReceiptPdf(receiptNumber, saleDate, receiptLines)
                            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
                        Catch ex As Exception
                            ThemedMessageBox.Show("Unable to create or open the receipt PDF. " & ex.Message, "Print Receipt", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        End Try
                    End Sub
                footer.Controls.Add(printButton)
                footer.Controls.Add(closeButton)
                dialog.Controls.Add(content)
                dialog.Controls.Add(footer)
                dialog.Controls.Add(header)
                dialog.AcceptButton = closeButton
                ThemedDialogStyler.Apply(dialog)
                dialog.ShowDialog(Me)
            End Using
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load transaction details. " & ex.Message, "Transaction Details", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function BuildSavedReceiptLines(details As DataTable,
                                            receiptNumber As String,
                                            saleId As Long,
                                            saleDate As DateTime) As List(Of String)
        Dim sale = details.Rows(0)
        Dim lines As New List(Of String) From {
            "CABRERA'S DRUGSTORE AND MEDICAL SUPPLIES",
            "SALES RECEIPT",
            New String("-"c, 76),
            "Receipt No.: " & receiptNumber,
            "Transaction No.: " & saleId.ToString(CultureInfo.InvariantCulture),
            "Date and Time: " & saleDate.ToString("MM/dd/yyyy hh:mm tt", CultureInfo.InvariantCulture),
            "Sale Type: " & DbText(sale, "sale_mode"),
            "Cashier Initials: " & ReceiptStaffInitials(DbText(sale, "cashier_initials"))
        }
        If String.Equals(DbText(sale, "sale_mode"), "Wholesale", StringComparison.OrdinalIgnoreCase) Then
            If Not String.IsNullOrWhiteSpace(DbText(sale, "wholesale_company_name")) Then lines.Add("Company: " & DbText(sale, "wholesale_company_name"))
            Dim license = If(String.IsNullOrWhiteSpace(DbText(sale, "wholesale_customer_license")), DbText(sale, "customer_id_number"), DbText(sale, "wholesale_customer_license"))
            If Not String.IsNullOrWhiteSpace(license) Then lines.Add("FDA LTO No.: " & license)
            Dim contactPerson = If(String.IsNullOrWhiteSpace(DbText(sale, "contact_person")), DbText(sale, "customer_name"), DbText(sale, "contact_person"))
            If Not String.IsNullOrWhiteSpace(contactPerson) Then lines.Add("Contact Person: " & contactPerson)
            If Not String.IsNullOrWhiteSpace(DbText(sale, "contact_number")) Then lines.Add("Contact No.: " & DbText(sale, "contact_number"))
            If Not String.IsNullOrWhiteSpace(DbText(sale, "customer_address")) Then lines.Add("Shipping Address: " & DbText(sale, "customer_address"))
            If Not String.IsNullOrWhiteSpace(DbText(sale, "purchase_order_no")) Then lines.Add("Purchase Order No.: " & DbText(sale, "purchase_order_no"))
            If Not sale.IsNull("purchase_order_date") Then lines.Add("Purchase Order Date: " & Convert.ToDateTime(sale("purchase_order_date")).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture))
            Dim paymentDescription = If(String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase),
                                        "E-payment" & If(String.IsNullOrWhiteSpace(DbText(sale, "payment_provider")), String.Empty, " - " & DbText(sale, "payment_provider")),
                                        If(String.IsNullOrWhiteSpace(DbText(sale, "payment_method")), "Cash", DbText(sale, "payment_method")))
            lines.Add("Mode of Payment: " & paymentDescription)
            If Not String.IsNullOrWhiteSpace(DbText(sale, "payment_account_name")) Then lines.Add("Account Name: " & DbText(sale, "payment_account_name"))
            If Not String.IsNullOrWhiteSpace(DbText(sale, "payment_reference_number")) Then lines.Add("Payment Reference No.: " & DbText(sale, "payment_reference_number"))
        Else
            lines.Add("Customer Type: " & DbText(sale, "customer_type"))
            If Not String.IsNullOrWhiteSpace(DbText(sale, "customer_name")) Then lines.Add("Customer Name: " & DbText(sale, "customer_name"))
            If Not String.IsNullOrWhiteSpace(DbText(sale, "customer_id_number")) Then lines.Add("Customer ID: " & DbText(sale, "customer_id_number"))
            Dim retailPayDesc = If(String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase),
                                   "E-payment" & If(String.IsNullOrWhiteSpace(DbText(sale, "payment_provider")), String.Empty, " - " & DbText(sale, "payment_provider")),
                                   If(String.IsNullOrWhiteSpace(DbText(sale, "payment_method")), "Cash", DbText(sale, "payment_method")))
            lines.Add("Mode of Payment: " & retailPayDesc)
            If String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase) Then
                If Not String.IsNullOrWhiteSpace(DbText(sale, "payment_account_name")) Then lines.Add("Account Name: " & DbText(sale, "payment_account_name"))
                If Not String.IsNullOrWhiteSpace(DbText(sale, "payment_reference_number")) Then lines.Add("Payment Reference No.: " & DbText(sale, "payment_reference_number"))
            End If
        End If
        If Not String.IsNullOrWhiteSpace(DbText(sale, "customer_tin")) Then
            lines.Add("TIN: " & DbText(sale, "customer_tin"))
        End If
        lines.Add(New String("-"c, 76))
        lines.Add("ITEMS")
        For Each row As DataRow In details.Rows
            If row.IsNull("sale_item_id") Then Continue For
            Dim productName = DbText(row, "brand_name")
            If Not String.IsNullOrWhiteSpace(DbText(row, "generic_name")) Then productName &= " - " & DbText(row, "generic_name")
            If Not String.IsNullOrWhiteSpace(DbText(row, "dosage")) Then productName &= " - " & DbText(row, "dosage")
            lines.Add(productName)
            lines.Add("  " & DbText(row, "quantity") & " " & DbText(row, "unit") &
                      " x PHP " & Convert.ToDecimal(row("unit_price")).ToString("N2", CultureInfo.InvariantCulture) &
                      " = PHP " & Convert.ToDecimal(row("line_total")).ToString("N2", CultureInfo.InvariantCulture))
        Next
        If Not String.Equals(DbText(sale, "sale_mode"), "Wholesale", StringComparison.OrdinalIgnoreCase) AndAlso
           details.AsEnumerable().Any(Function(row) Not row.IsNull("is_prescription") AndAlso Convert.ToBoolean(row("is_prescription"))) Then
            lines.Add(New String("-"c, 76))
            lines.Add("PRESCRIPTION INFORMATION")
            lines.Add("Prescription No.: " & DbText(sale, "prescription_no"))
            lines.Add("Prescribing Practitioner: " & DbText(sale, "prescribing_practioner"))
            lines.Add("PRC License No.: " & DbText(sale, "prc_liscense"))
            If Not sale.IsNull("prescription_date") Then lines.Add("Prescription Date: " & Convert.ToDateTime(sale("prescription_date")).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture))
        End If
        lines.Add(New String("-"c, 76))
        lines.Add("Subtotal: PHP " & Convert.ToDecimal(sale("subtotal")).ToString("N2", CultureInfo.InvariantCulture))
        lines.Add("Discount: PHP " & Convert.ToDecimal(sale("discount_amount")).ToString("N2", CultureInfo.InvariantCulture))
        lines.Add("TOTAL DUE: PHP " & Convert.ToDecimal(sale("total_amount")).ToString("N2", CultureInfo.InvariantCulture))
        lines.Add(If(String.Equals(DbText(sale, "payment_method"), "E-payment", StringComparison.OrdinalIgnoreCase), "Amount Paid: PHP ", "Cash Received: PHP ") & Convert.ToDecimal(sale("amount_received")).ToString("N2", CultureInfo.InvariantCulture))
        lines.Add("Change: PHP " & Convert.ToDecimal(sale("change_amount")).ToString("N2", CultureInfo.InvariantCulture))
        lines.Add("Thank you for your purchase!")
        Return lines
    End Function

    Private Sub AddReceiptDetailField(panel As Panel, caption As String, value As String, x As Integer, y As Integer, Optional emphasized As Boolean = False)
        Dim fieldWidth = Math.Max(120, panel.ClientSize.Width \ 2 - 24)
        Dim valueLabel As New Label With {
            .Text = value,
            .AutoSize = True,
            .MaximumSize = New Size(fieldWidth, 0),
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .ForeColor = If(emphasized, darkGreen, Color.FromArgb(35, 45, 40)),
            .Location = New Point(x, y + 22)
        }
        panel.Controls.Add(New Label With {.Text = caption, .AutoSize = True, .MaximumSize = New Size(fieldWidth, 0), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(x, y)})
        panel.Controls.Add(valueLabel)
    End Sub

    Private Function DbText(row As DataRow, columnName As String) As String
        If Not row.Table.Columns.Contains(columnName) OrElse row.IsNull(columnName) Then Return String.Empty
        Return Convert.ToString(row(columnName), CultureInfo.CurrentCulture)
    End Function

    Private Sub userRoleLabel_Click(sender As Object, e As EventArgs) Handles userRoleLabel.Click
        ' Optional click logic for user role label
    End Sub


    ' BACKEND DATA RETRIEVAL METHODS


    Private Sub LoadDashboardStats()
        Try
            Dim summary = New SalesRepository().GetSummary()
            dashboardRevenue = summary.TodaySales
            dashboardTodayTransactions = summary.RetailTransactions + summary.WholesaleTransactions
            card1Value.Text = "P " & summary.TodaySales.ToString("N2")
            card1Footer.Text = DateTime.Today.ToString("MMMM dd, yyyy")
            card2Value.Text = "P " & summary.RetailSales.ToString("N2")
            card2Footer.Text = summary.RetailTransactions.ToString() & " Transactions"
            card3Value.Text = "P " & summary.WholesaleSales.ToString("N2")
            card3Footer.Text = summary.WholesaleTransactions.ToString() & " Transactions"
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load sales totals. " & ex.Message, "Sales dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        Try
            Dim nearDays = ExpiryMonitorSettings.LoadNearExpiryDays()
            Dim metrics = New ProductManager().GetDashboardInventoryMetrics(nearDays)

            card4Value.Text = metrics.TotalProducts.ToString()
            card4Footer.Text = "All Categories"
            card5Value.Text = metrics.LowStockCount.ToString()
            card5Footer.Text = "Need reordering"
            card6Value.Text = metrics.ExpiredCount.ToString()
            card6Footer.Text = "Requires disposal"
            card7Value.Text = metrics.NearExpiryCount.ToString()
            card7Footer.Text = "Expires within " & nearDays.ToString(CultureInfo.InvariantCulture) & " days"
            dashboardLowStock = metrics.LowStockCount
            dashboardExpired = metrics.ExpiredCount
            dashboardNearExpiry = metrics.NearExpiryCount
        Catch ex As Exception
            If LiveSyncService.SuppressErrorDialogs Then Throw
            ThemedMessageBox.Show("Could not load inventory totals. " & ex.Message, "Inventory dashboard", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

        Try
            dashboardExpenses = New SalesRepository().GetTodayTotalExpenses()
            card8Value.Text = "P " & dashboardExpenses.ToString("N2")
            card8Footer.Text = "Recorded today"
            If revenueNetIncomeLabel IsNot Nothing Then
                revenueNetIncomeLabel.Text = "Today's Net Income: ₱" & (dashboardRevenue - dashboardExpenses).ToString("N2", CultureInfo.CurrentCulture)
            End If
        Catch ex As Exception
            dashboardExpenses = 0D
            card8Value.Text = "P 0.00"
            card8Footer.Text = "Error loading expenses"
        End Try

        UpdateDashboardCounts()
    End Sub

    Private Sub LoadInventoryData()
        Try
            Dim prodManager As New ProductManager()
            inventoryRows = prodManager.GetProducts()
            If inventoryRows Is Nothing Then inventoryRows = New DataTable()
            If Not inventoryRows.Columns.Contains("Status") Then inventoryRows.Columns.Add("Status", GetType(String))
            Dim nearExpiryCutoff = Date.Today.AddDays(ExpiryMonitorSettings.LoadNearExpiryDays())
            For Each row As DataRow In inventoryRows.Rows
                row("Status") = GetInventoryStatus(row, nearExpiryCutoff).Label
            Next
            ApplyInventoryFilters()

        Catch ex As Exception
            If LiveSyncService.SuppressErrorDialogs Then Throw
            ThemedMessageBox.Show("Failed to load inventory: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub InitializeInventoryUi()
        Dim layout As New TableLayoutPanel With {
        .Name = "inventoryLayout",
        .Dock = DockStyle.Fill,
        .ColumnCount = 1,
        .RowCount = 2,
        .BackColor = lightGray,
        .Margin = New Padding(0),
        .Padding = New Padding(0, 0, 0, 0)
    }
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 176.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))

        Dim toolbar As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(12, 10, 12, 10), .Padding = New Padding(0)}
        AddSubtleCardOutline(toolbar)
        AddHandler toolbar.Resize, Sub(sender, e) ApplyRoundedRegion(toolbar, 14)
        ApplyRoundedRegion(toolbar, 14)
        Dim filterLabel As New Label With {
        .Text = "Filter by parent category",
        .AutoSize = True,
        .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
        .ForeColor = Color.Black,
        .Location = New Point(18, 12)
    }
        toolbar.Controls.Add(filterLabel)

        Dim filterPanel As New FlowLayoutPanel With {
        .Location = New Point(18, 39),
        .Size = New Size(560, 36),
        .WrapContents = False,
        .BackColor = Color.White,
        .Margin = New Padding(0),
        .Padding = New Padding(0)
    }
        For Each filterName In {"All", "Low Stock", "Near Expiry", "Expired", "In Stock"}
            Dim filterButton As New Button With {
            .Text = filterName,
            .Tag = filterName,
            .AutoSize = False,
            .Size = New Size(100, 34),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Color.FromArgb(235, 246, 240),
            .ForeColor = Color.FromArgb(20, 100, 60),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Margin = New Padding(0, 0, 8, 0),
            .Padding = New Padding(4, 2, 4, 2),
            .UseVisualStyleBackColor = False,
            .Cursor = Cursors.Hand
        }
            filterButton.FlatAppearance.BorderSize = 0
            filterButton.FlatAppearance.MouseOverBackColor = Color.Transparent
            filterButton.FlatAppearance.MouseDownBackColor = Color.Transparent

            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(filterButton, True, Nothing)
            Catch
            End Try

            Dim btnHovered As Boolean = False
            Dim btnPressed As Boolean = False
            Dim btnRadius As Single = 8.5F

            Dim updateStatusFilterRegion As Action =
            Sub()
                If filterButton.Width <= 1 OrElse filterButton.Height <= 1 Then Return
                Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(filterButton.Width), CSng(filterButton.Height))
                Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, btnRadius + 1.0F)
                    Dim oldRegion = filterButton.Region
                    filterButton.Region = New Region(path)
                    oldRegion?.Dispose()
                End Using
            End Sub

            updateStatusFilterRegion()

            AddHandler filterButton.HandleCreated,
            Sub()
                updateStatusFilterRegion()
                filterButton.Invalidate()
            End Sub

            AddHandler filterButton.Resize,
            Sub()
                updateStatusFilterRegion()
                filterButton.Invalidate()
            End Sub

            AddHandler filterButton.MouseEnter,
            Sub()
                btnHovered = True
                filterButton.Invalidate()
            End Sub

            AddHandler filterButton.MouseLeave,
            Sub()
                btnHovered = False
                btnPressed = False
                filterButton.Invalidate()
            End Sub

            AddHandler filterButton.MouseDown,
            Sub(sender, e)
                If e.Button = MouseButtons.Left Then
                    btnPressed = True
                    filterButton.Invalidate()
                End If
            End Sub

            AddHandler filterButton.MouseUp,
            Sub()
                btnPressed = False
                filterButton.Invalidate()
            End Sub

            AddHandler filterButton.Paint,
            Sub(sender, e)
                If filterButton.ClientSize.Width <= 2 OrElse filterButton.ClientSize.Height <= 2 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                Dim parentBg As Color = If(filterPanel.BackColor <> Color.Transparent, filterPanel.BackColor, Color.White)
                g.Clear(parentBg)

                Dim activeNow As Boolean = (filterButton.ForeColor = Color.White) OrElse (filterButton.BackColor = Color.FromArgb(20, 100, 60))

                Dim fillColor As Color
                Dim rimColor As Color
                If activeNow Then
                    fillColor = If(btnPressed OrElse btnHovered, Color.FromArgb(24, 132, 82), Color.FromArgb(20, 100, 60))
                    rimColor = Color.FromArgb(54, 140, 96)
                Else
                    fillColor = If(btnPressed OrElse btnHovered, Color.FromArgb(222, 240, 230), Color.FromArgb(235, 246, 240))
                    rimColor = Color.FromArgb(216, 232, 223)
                End If

                Dim textColor As Color = If(activeNow, Color.White, Color.FromArgb(20, 100, 60))

                Dim drawRect As New RectangleF(1.5F, 1.5F, filterButton.ClientSize.Width - 3.0F, filterButton.ClientSize.Height - 3.0F)
                Dim safeRadius As Single = Math.Min(btnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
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
                    filterButton.Text,
                    filterButton.Font,
                    Rectangle.Round(drawRect),
                    textColor,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                )
            End Sub

            AddHandler filterButton.Click, AddressOf InventoryFilterButton_Click
            inventoryFilterButtons(filterName) = filterButton
            filterPanel.Controls.Add(filterButton)
        Next
        toolbar.Controls.Add(New Label With {
        .Text = "Filter by status",
        .AutoSize = True,
        .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
        .ForeColor = Color.Black,
        .Location = New Point(18, 86)
    })
        toolbar.Controls.Add(filterPanel)
        Dim parentFilterPanel As New FlowLayoutPanel With {
        .Location = New Point(18, 39),
        .Size = New Size(520, 36),
        .WrapContents = False,
        .BackColor = Color.White,
        .Margin = New Padding(0),
        .Padding = New Padding(0)
    }
        For Each parentName In {"All", "Medicine", "Supplements", "Medical Supply"}
            Dim parentButton As New Button With {
            .Text = parentName,
            .Tag = parentName,
            .Size = New Size(120, 34),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = If(parentName = "All", Color.FromArgb(20, 100, 60), Color.FromArgb(235, 246, 240)),
            .ForeColor = If(parentName = "All", Color.White, Color.FromArgb(20, 100, 60)),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Margin = New Padding(0, 0, 8, 0),
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False
        }
            parentButton.FlatAppearance.BorderSize = 0
            parentButton.FlatAppearance.MouseOverBackColor = Color.Transparent
            parentButton.FlatAppearance.MouseDownBackColor = Color.Transparent

            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(parentButton, True, Nothing)
            Catch
            End Try

            Dim pBtnHovered As Boolean = False
            Dim pBtnPressed As Boolean = False
            Dim pBtnRadius As Single = 8.5F

            Dim updateParentFilterRegion As Action =
            Sub()
                If parentButton.Width <= 1 OrElse parentButton.Height <= 1 Then Return
                Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(parentButton.Width), CSng(parentButton.Height))
                Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, pBtnRadius + 1.0F)
                    Dim oldRegion = parentButton.Region
                    parentButton.Region = New Region(path)
                    oldRegion?.Dispose()
                End Using
            End Sub

            updateParentFilterRegion()

            AddHandler parentButton.HandleCreated,
            Sub()
                updateParentFilterRegion()
                parentButton.Invalidate()
            End Sub

            AddHandler parentButton.Resize,
            Sub()
                updateParentFilterRegion()
                parentButton.Invalidate()
            End Sub

            AddHandler parentButton.MouseEnter,
            Sub()
                pBtnHovered = True
                parentButton.Invalidate()
            End Sub

            AddHandler parentButton.MouseLeave,
            Sub()
                pBtnHovered = False
                pBtnPressed = False
                parentButton.Invalidate()
            End Sub

            AddHandler parentButton.MouseDown,
            Sub(sender, e)
                If e.Button = MouseButtons.Left Then
                    pBtnPressed = True
                    parentButton.Invalidate()
                End If
            End Sub

            AddHandler parentButton.MouseUp,
            Sub()
                pBtnPressed = False
                parentButton.Invalidate()
            End Sub

            AddHandler parentButton.Paint,
            Sub(sender, e)
                If parentButton.ClientSize.Width <= 2 OrElse parentButton.ClientSize.Height <= 2 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                Dim parentBg As Color = If(parentFilterPanel.BackColor <> Color.Transparent, parentFilterPanel.BackColor, Color.White)
                g.Clear(parentBg)

                Dim activeNow As Boolean = (parentButton.ForeColor = Color.White) OrElse (parentButton.BackColor = Color.FromArgb(20, 100, 60))

                Dim fillColor As Color
                Dim rimColor As Color
                If activeNow Then
                    fillColor = If(pBtnPressed OrElse pBtnHovered, Color.FromArgb(24, 132, 82), Color.FromArgb(20, 100, 60))
                    rimColor = Color.FromArgb(54, 140, 96)
                Else
                    fillColor = If(pBtnPressed OrElse pBtnHovered, Color.FromArgb(222, 240, 230), Color.FromArgb(235, 246, 240))
                    rimColor = Color.FromArgb(216, 232, 223)
                End If

                Dim textColor As Color = If(activeNow, Color.White, Color.FromArgb(20, 100, 60))

                Dim drawRect As New RectangleF(1.5F, 1.5F, parentButton.ClientSize.Width - 3.0F, parentButton.ClientSize.Height - 3.0F)
                Dim safeRadius As Single = Math.Min(pBtnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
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
                    parentButton.Text,
                    parentButton.Font,
                    Rectangle.Round(drawRect),
                    textColor,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                )
            End Sub

            AddHandler parentButton.Click, AddressOf InventoryParentFilterButton_Click
            inventoryParentFilterButtons(parentName) = parentButton
            parentFilterPanel.Controls.Add(parentButton)
        Next
        inventorySearchBox = New TextBox With {
        .Location = New Point(34, 8),
        .Size = New Size(360, 28),
        .Font = New Font("Segoe UI", 10.0F),
        .BackColor = Color.White,
        .ForeColor = Color.Black,
        .BorderStyle = BorderStyle.None,
        .PlaceholderText = "Search inventory..."
    }
        AddHandler inventorySearchBox.TextChanged, AddressOf InventorySearchBox_TextChanged

        Dim searchPanel As New Panel With {
        .Name = "inventorySearchPanel",
        .BackColor = Color.White,
        .Size = New Size(480, 42),
        .Padding = Padding.Empty
    }
        AddHandler searchPanel.Resize, Sub(sender, e) ApplyRoundedRegion(searchPanel, 8)
        AddHandler searchPanel.Paint,
        Sub(sender, e)
            Using outline As New Pen(Color.FromArgb(210, 220, 230))
                e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                Using path As New Drawing2D.GraphicsPath()
                    Dim bounds As New Rectangle(0, 0, Math.Max(1, searchPanel.Width - 1), Math.Max(1, searchPanel.Height - 1))
                    Dim diameter = 16
                    path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90)
                    path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90)
                    path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90)
                    path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90)
                    path.CloseFigure()
                    e.Graphics.DrawPath(outline, path)
                End Using
            End Using
        End Sub
        Dim searchIcon As New Label With {
        .Text = "⌕",
        .Font = New Font("Segoe UI Symbol", 18.0F),
        .ForeColor = Color.FromArgb(115, 128, 142),
        .TextAlign = ContentAlignment.MiddleCenter,
        .Location = New Point(8, 3),
        .Size = New Size(24, 34)
    }

        Dim clearButton As New Button With {
        .Text = "×",
        .AccessibleName = "Clear inventory filters",
        .Location = New Point(442, 6),
        .Size = New Size(30, 30),
        .FlatStyle = FlatStyle.Flat,
        .BackColor = Color.White,
        .ForeColor = Color.FromArgb(110, 120, 130),
        .Font = New Font("Segoe UI", 16.0F),
        .Margin = New Padding(0),
        .UseVisualStyleBackColor = False,
        .Cursor = Cursors.Hand
    }
        clearButton.FlatAppearance.BorderSize = 0
        clearButton.FlatAppearance.MouseOverBackColor = Color.Transparent
        clearButton.FlatAppearance.MouseDownBackColor = Color.Transparent

        Dim expiryMonitorButton As New Button With {
        .Text = "Expiry Monitor",
        .Location = New Point(0, 0),
        .Size = New Size(160, 38),
        .FlatStyle = FlatStyle.Flat,
        .BackColor = Color.FromArgb(20, 100, 60),
        .ForeColor = Color.White,
        .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
        .UseVisualStyleBackColor = False,
        .Cursor = Cursors.Hand
    }
        expiryMonitorButton.FlatAppearance.BorderSize = 0
        expiryMonitorButton.FlatAppearance.MouseOverBackColor = Color.Transparent
        expiryMonitorButton.FlatAppearance.MouseDownBackColor = Color.Transparent

        AddHandler expiryMonitorButton.Click,
        Sub(sender, e)
            Using monitor As New ExpiryManagementForm()
                monitor.ShowDialog(Me)
            End Using
        End Sub

        AddHandler clearButton.Click,
        Sub(sender, e)
            inventorySearchBox.Clear()
            SetInventoryFilter("All")
            SetInventoryParentFilter("All")
        End Sub

        searchPanel.Controls.Add(searchIcon)
        searchPanel.Controls.Add(inventorySearchBox)
        searchPanel.Controls.Add(clearButton)
        toolbar.Controls.Add(parentFilterPanel)

        Dim addProductButton As New Button With {
        .Text = "+  Add Product",
        .Location = New Point(0, 0),
        .Size = New Size(150, 38),
        .FlatStyle = FlatStyle.Flat,
        .BackColor = activeGreen,
        .ForeColor = Color.White,
        .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
        .UseVisualStyleBackColor = False,
        .Cursor = Cursors.Hand
    }
        addProductButton.FlatAppearance.BorderSize = 0
        addProductButton.FlatAppearance.MouseOverBackColor = Color.Transparent
        addProductButton.FlatAppearance.MouseDownBackColor = Color.Transparent

        AddHandler addProductButton.Click, Sub(sender, e) ShowAddProductModal()
        toolbar.Controls.Add(expiryMonitorButton)
        toolbar.Controls.Add(addProductButton)

        Dim attachSmoothActionButton As Action(Of Button, Control, Single, Color, Color, Color, Color) =
        Sub(btn As Button, host As Control, radius As Single, normalFill As Color, hoverFill As Color, textCol As Color, rimCol As Color)
            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(btn, True, Nothing)
            Catch
            End Try

            Dim hovered As Boolean = False
            Dim pressed As Boolean = False

            Dim updateBtnRegion As Action =
                Sub()
                    If btn.Width <= 1 OrElse btn.Height <= 1 Then Return
                    Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btn.Width), CSng(btn.Height))
                    Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, radius + 1.0F)
                        Dim oldRegion = btn.Region
                        btn.Region = New Region(path)
                        oldRegion?.Dispose()
                    End Using
                End Sub

            updateBtnRegion()

            AddHandler btn.HandleCreated,
                Sub()
                    updateBtnRegion()
                    btn.Invalidate()
                End Sub

            AddHandler btn.Resize,
                Sub()
                    updateBtnRegion()
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseEnter,
                Sub()
                    hovered = True
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseLeave,
                Sub()
                    hovered = False
                    pressed = False
                    btn.Invalidate()
                End Sub

            AddHandler btn.MouseDown,
                Sub(sender, e)
                    If e.Button = MouseButtons.Left Then
                        pressed = True
                        btn.Invalidate()
                    End If
                End Sub

            AddHandler btn.MouseUp,
                Sub()
                    pressed = False
                    btn.Invalidate()
                End Sub

            AddHandler btn.Paint,
                Sub(sender, e)
                    If btn.ClientSize.Width <= 2 OrElse btn.ClientSize.Height <= 2 Then Return

                    Dim g As Graphics = e.Graphics
                    g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                    g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                    g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                    g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                    Dim bgColor As Color = If(host IsNot Nothing AndAlso host.BackColor <> Color.Transparent, host.BackColor, Color.White)
                    g.Clear(bgColor)

                    Dim fillColor As Color = If(pressed OrElse hovered, hoverFill, normalFill)
                    Dim drawRect As New RectangleF(1.5F, 1.5F, btn.ClientSize.Width - 3.0F, btn.ClientSize.Height - 3.0F)
                    Dim safeRadius As Single = Math.Min(radius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                    Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                          brush As New SolidBrush(fillColor),
                          rimPen As New Pen(rimCol, 1.25F)
                        rimPen.LineJoin = Drawing2D.LineJoin.Round
                        rimPen.StartCap = Drawing2D.LineCap.Round
                        rimPen.EndCap = Drawing2D.LineCap.Round
                        g.FillPath(brush, fillPath)
                        g.DrawPath(rimPen, fillPath)
                    End Using

                    TextRenderer.DrawText(
                        g,
                        btn.Text,
                        btn.Font,
                        Rectangle.Round(drawRect),
                        textCol,
                        TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                    )
                End Sub
        End Sub

        attachSmoothActionButton(clearButton, searchPanel, 7.0F, Color.White, Color.FromArgb(242, 246, 244), Color.FromArgb(110, 120, 130), Color.White)
        attachSmoothActionButton(expiryMonitorButton, toolbar, 8.5F, Color.FromArgb(20, 100, 60), Color.FromArgb(24, 132, 82), Color.White, Color.FromArgb(54, 140, 96))
        attachSmoothActionButton(addProductButton, toolbar, 8.5F, activeGreen, Color.FromArgb(24, 132, 82), Color.White, Color.FromArgb(54, 140, 96))

        Dim positionInventoryActions As Action =
        Sub()
            expiryMonitorButton.Left = toolbar.ClientSize.Width - expiryMonitorButton.Width - 18
            addProductButton.Left = expiryMonitorButton.Left - addProductButton.Width - 10
            expiryMonitorButton.Top = 110
            addProductButton.Top = 110
            filterPanel.Top = 110
            filterPanel.Left = 18
            parentFilterPanel.Left = 18
        End Sub
        AddHandler toolbar.Resize, Sub(sender, e) positionInventoryActions()
        positionInventoryActions()

        Dim gridCard As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(12, 10, 12, 12), .Padding = New Padding(18, 12, 18, 10)}
        AddSubtleCardOutline(gridCard)
        AddHandler gridCard.Resize, Sub(sender, e) ApplyRoundedRegion(gridCard, 14)
        ApplyRoundedRegion(gridCard, 14)

        Dim listLayout As New TableLayoutPanel With {
        .Dock = DockStyle.Fill,
        .ColumnCount = 1,
        .RowCount = 3,
        .BackColor = Color.White,
        .Margin = Padding.Empty,
        .Padding = Padding.Empty
    }
        listLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        listLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 52.0F))
        listLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        listLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34.0F))

        Dim listHeader As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = Padding.Empty}
        Dim listTitle As New Label With {
        .Text = "Inventory List",
        .Font = New Font("Segoe UI", 15.0F, FontStyle.Bold),
        .ForeColor = Color.FromArgb(30, 36, 42),
        .AutoSize = True,
        .Location = New Point(0, 0)
    }
        inventoryCountLabel = New Label With {
        .Font = New Font("Segoe UI", 9.0F),
        .ForeColor = Color.FromArgb(95, 108, 121),
        .AutoSize = True,
        .Location = New Point(0, 27)
    }
        listHeader.Controls.Add(listTitle)
        listHeader.Controls.Add(inventoryCountLabel)
        listHeader.Controls.Add(searchPanel)
        AddHandler listHeader.Resize,
        Sub(sender, e)
            searchPanel.Width = Math.Max(300, Math.Min(480, listHeader.ClientSize.Width * 0.42))
            searchPanel.Height = 42
            searchPanel.Top = Math.Max(0, (listHeader.ClientSize.Height - searchPanel.Height) \ 2)
            searchPanel.Left = Math.Max(300, listHeader.ClientSize.Width - searchPanel.Width)
            inventorySearchBox.SetBounds(34, 8, Math.Max(120, searchPanel.ClientSize.Width - 78), 26)
            clearButton.SetBounds(searchPanel.ClientSize.Width - clearButton.Width - 6, 6, 30, 30)
        End Sub
        AddHandler listHeader.HandleCreated,
        Sub(sender, e)
            searchPanel.Width = Math.Max(300, Math.Min(480, listHeader.ClientSize.Width * 0.42))
            searchPanel.Height = 42
            searchPanel.Left = Math.Max(300, listHeader.ClientSize.Width - searchPanel.Width)
            searchPanel.Top = Math.Max(0, (listHeader.ClientSize.Height - searchPanel.Height) \ 2)
            inventorySearchBox.SetBounds(34, 8, Math.Max(120, searchPanel.ClientSize.Width - 78), 26)
            clearButton.SetBounds(searchPanel.ClientSize.Width - clearButton.Width - 6, 6, 30, 30)
        End Sub

        dgvInventory.Dock = DockStyle.Fill
        dgvInventory.BackgroundColor = Color.White
        dgvInventory.BorderStyle = BorderStyle.None
        dgvInventory.GridColor = Color.FromArgb(223, 230, 237)
        dgvInventory.EnableHeadersVisualStyles = False
        dgvInventory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(20, 125, 77)
        dgvInventory.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        dgvInventory.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(20, 125, 77)
        dgvInventory.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        dgvInventory.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        dgvInventory.ColumnHeadersDefaultCellStyle.Padding = New Padding(12, 0, 8, 0)
        dgvInventory.DefaultCellStyle.BackColor = Color.White
        dgvInventory.DefaultCellStyle.ForeColor = Color.Black
        dgvInventory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(229, 244, 236)
        dgvInventory.DefaultCellStyle.SelectionForeColor = Color.FromArgb(24, 54, 40)
        dgvInventory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252)
        dgvInventory.RowHeadersVisible = False
        dgvInventory.AllowUserToAddRows = False
        dgvInventory.AllowUserToDeleteRows = False
        dgvInventory.AllowUserToResizeColumns = False
        dgvInventory.AllowUserToResizeRows = False
        dgvInventory.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        dgvInventory.ColumnHeadersHeight = 40
        dgvInventory.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None
        dgvInventory.DefaultCellStyle.WrapMode = DataGridViewTriState.False
        dgvInventory.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
        dgvInventory.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
        dgvInventory.ReadOnly = True
        dgvInventory.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgvInventory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvInventory.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        dgvInventory.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
        dgvInventory.DefaultCellStyle.Padding = New Padding(12, 0, 8, 0)
        dgvInventory.RowTemplate.Height = 42
        dgvInventory.RowTemplate.MinimumHeight = 42
        dgvInventory.AutoGenerateColumns = False
        dgvInventory.VirtualMode = True
        dgvInventory.Columns.Clear()
        For Each colDef In {
            Tuple.Create("Item Placement", 95.0F),
            Tuple.Create("Category", 140.0F),
            Tuple.Create("Brand Name", 110.0F),
            Tuple.Create("Generic Name", 170.0F),
            Tuple.Create("Stock Quantity", 115.0F),
            Tuple.Create("Expiry Date", 105.0F),
            Tuple.Create("Status", 95.0F)
        }
            Dim col As New DataGridViewTextBoxColumn With {
                .Name = colDef.Item1,
                .HeaderText = colDef.Item1,
                .ReadOnly = True,
                .Resizable = DataGridViewTriState.False,
                .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                .FillWeight = colDef.Item2,
                .SortMode = DataGridViewColumnSortMode.Programmatic
            }
            dgvInventory.Columns.Add(col)
        Next
        EnableDoubleBuffering(dgvInventory)
        AddHandler dgvInventory.CellValueNeeded, AddressOf InventoryGrid_CellValueNeeded
        AddHandler dgvInventory.ColumnHeaderMouseClick, AddressOf InventoryGrid_ColumnHeaderMouseClick
        AddHandler dgvInventory.CellFormatting, AddressOf InventoryGrid_CellFormatting
        AddHandler dgvInventory.CellPainting, AddressOf InventoryGrid_CellPainting
        AddHandler dgvInventory.CellClick, AddressOf InventoryGrid_CellClick

        layout.Controls.Add(toolbar, 0, 0)
        Dim tableWrap As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = Padding.Empty}
        tableWrap.Controls.Add(dgvInventory)
        inventoryShowingLabel = New Label With {
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = Color.FromArgb(95, 108, 121),
            .TextAlign = ContentAlignment.MiddleLeft
        }

        inventorySearchDebounceTimer = New System.Windows.Forms.Timer With {.Interval = 220}
        AddHandler inventorySearchDebounceTimer.Tick,
            Sub(sender, e)
                inventorySearchDebounceTimer.Stop()
                ApplyInventoryFilters(resetScroll:=True)
            End Sub

        listLayout.Controls.Add(listHeader, 0, 0)
        listLayout.Controls.Add(tableWrap, 0, 1)
        listLayout.Controls.Add(inventoryShowingLabel, 0, 2)
        gridCard.Controls.Add(listLayout)
        layout.Controls.Add(gridCard, 0, 1)
        inventoryView.Controls.Clear()
        inventoryView.BackColor = lightGray
        inventoryView.Controls.Add(layout)
        SetInventoryFilter("All")
    End Sub

    Private Sub InventoryGrid_CellClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse e.RowIndex >= inventoryFilteredRows.Count Then Return
        ShowProductDetails(inventoryFilteredRows(e.RowIndex))
    End Sub

    Private Sub ShowProductDetails(product As DataRow)
        Dim productId = Convert.ToInt32(product("ID"))
        Dim manager As New ProductManager()
        Dim batches As DataTable
        Try
            batches = manager.GetProductBatches(productId)
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load batch details. " & ex.Message, "Product details", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try


        Dim details As New ProductDetailsWindow With {
            .Text = "Product Details",
            .StartPosition = FormStartPosition.CenterParent,
            .Size = New Size(620, 650),
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F),
            .FormBorderStyle = FormBorderStyle.None,
            .ControlBox = False,
            .MinimizeBox = False,
            .MaximizeBox = False,
            .ShowInTaskbar = False,
            .Padding = New Padding(1)
        }


        Dim content As New FlowLayoutPanel With {
            .Dock = DockStyle.Fill,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoScroll = True,
            .BackColor = Color.White,
            .Padding = New Padding(18),
            .Margin = New Padding(0)
        }

        Dim footer As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 62,
            .BackColor = Color.White,
            .Padding = New Padding(18, 8, 18, 8),
            .Margin = New Padding(0)
        }
        Dim closeButton As New Button With {.Text = "Close", .Size = New Size(96, 34), .Anchor = AnchorStyles.Right Or AnchorStyles.Top, .FlatStyle = FlatStyle.Flat, .BackColor = Color.White, .ForeColor = darkGreen}
        closeButton.Location = New Point(footer.ClientSize.Width - closeButton.Width - 18, 6)
        AddHandler closeButton.Click, Sub(sender, e) details.Close()
        footer.Controls.Add(closeButton)
        AddHandler footer.Resize, Sub(sender, e) closeButton.Left = footer.ClientSize.Width - closeButton.Width - 18

        Dim active = Not product.IsNull("Active") AndAlso Convert.ToBoolean(product("Active"))
        Dim sectionWidth As Integer = Math.Max(540, details.ClientSize.Width - content.Padding.Horizontal - 8)
        Dim header As New Panel With {.Width = sectionWidth, .Height = 62, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 10)}
        Dim title As New Label With {
            .Text = Convert.ToString(product("Brand Name")),
            .Font = New Font("Segoe UI", 18.0F, FontStyle.Bold),
            .ForeColor = darkGreen,
            .AutoSize = True,
            .Location = New Point(0, 0)
        }
        Dim productIdLabel As New Label With {
            .Text = "Product ID: " & productId.ToString(),
            .AutoSize = True,
            .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 9.0F),
            .Location = New Point(2, 36)
        }
        Dim state As New Label With {
            .Text = If(active, "Active", "Inactive"),
            .AutoSize = True,
            .ForeColor = If(active, Color.DarkGreen, Color.DarkRed),
            .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right
        }
        state.Location = New Point(sectionWidth - state.PreferredWidth, 12)
        header.Controls.Add(title)
        header.Controls.Add(productIdLabel)
        header.Controls.Add(state)
        content.Controls.Add(header)
        AddHandler content.ClientSizeChanged,
            Sub(sender, e)
                Dim scrollbarSpace = If(content.VerticalScroll.Visible, SystemInformation.VerticalScrollBarWidth, 0)
                sectionWidth = Math.Max(540, content.ClientSize.Width - content.Padding.Horizontal - 4 + scrollbarSpace)
                For Each control As Control In content.Controls
                    If TypeOf control Is Panel Then control.Width = sectionWidth
                Next
                state.Left = sectionWidth - state.Width
            End Sub

        AddProductDetailSection(content, "1. Product Information", {
            {"Brand Name", "Brand Name"}, {"Generic Name", "Generic Name"}, {"Category", "Category"},
            {"Dosage Strength", "Dosage"}, {"Manufacturer", "Manufacturer"}, {"CPR Number", "CPR Number"},
            {"Item Placement", "Item Placement"}
        }, product)
        AddProductDetailSection(content, "2. Inventory Information", {
            {"Total Stock", "Stock Quantity"}, {"Reorder Point", "Reorder Point"},
            {"Unit of Measure", "Unit"}, {"Quantity per Box", "Qty/Box"}
        }, product)

        Dim batchSection As New Panel With {.Width = sectionWidth, .Height = 184, .BackColor = Color.White, .Margin = New Padding(0, 10, 0, 14)}
        Dim batchHeading As New Label With {.Text = "3. Batch Information", .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = darkGreen, .AutoSize = True, .Location = New Point(0, 0)}
        batchSection.Controls.Add(batchHeading)
        Dim batchGrid As New DataGridView With {
            .Location = New Point(0, 38), .Size = New Size(sectionWidth - 12, 140), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
            .ReadOnly = True, .AllowUserToAddRows = False, .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False, .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .RowHeadersVisible = False,
            .BackgroundColor = Color.White, .BorderStyle = BorderStyle.None,
            .GridColor = Color.FromArgb(225, 232, 227),
            .EnableHeadersVisualStyles = False,
            .ColumnHeadersHeight = 32,
            .RowTemplate = New DataGridViewRow With {.Height = 30}
        }
        batchGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 239)
        batchGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black
        batchGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 230)
        batchGrid.DefaultCellStyle.SelectionForeColor = Color.Black
        batchGrid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        batchGrid.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        If Not batches.Columns.Contains("Status") Then batches.Columns.Add("Status", GetType(String))
        For Each batch As DataRow In batches.Rows
            Dim expiry = Convert.ToDateTime(batch("Expiry Date")).Date
            batch("Status") = If(expiry <= Date.Today, "Expired", If(expiry <= Date.Today.AddDays(ExpiryMonitorSettings.LoadNearExpiryDays()), "Near Expiry", "In Stock"))
        Next
        batchGrid.DataSource = batches
        If batchGrid.Columns.Contains("Batch ID") Then batchGrid.Columns("Batch ID").Visible = False
        If batchGrid.Columns.Contains("Expiry Date") Then batchGrid.Columns("Expiry Date").DefaultCellStyle.Format = "MMM dd, yyyy"
        Dim removeColumn As New DataGridViewButtonColumn With {
            .Name = "RemoveBatch",
            .HeaderText = "Action",
            .Text = "Remove",
            .UseColumnTextForButtonValue = True,
            .Width = 82,
            .AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            .FlatStyle = FlatStyle.Flat
        }
        batchGrid.Columns.Add(removeColumn)
        AddHandler batchGrid.CellFormatting,
            Sub(sender, e)
                If e.RowIndex < 0 OrElse e.ColumnIndex <> removeColumn.Index Then Return
                Dim rowView = TryCast(batchGrid.Rows(e.RowIndex).DataBoundItem, DataRowView)
                Dim isExpired = rowView IsNot Nothing AndAlso Not rowView.Row.IsNull("Expiry Date") AndAlso Convert.ToDateTime(rowView.Row("Expiry Date")).Date <= Date.Today
                e.Value = If(isExpired, "Retained", "—")
                e.CellStyle.ForeColor = Color.Gray
                e.CellStyle.BackColor = If(isExpired, Color.FromArgb(248, 248, 248), Color.White)
            End Sub
        AddHandler batchGrid.CellContentClick,
            Sub(sender, e)
                If e.RowIndex < 0 OrElse e.ColumnIndex <> removeColumn.Index Then Return
                Dim rowView = TryCast(batchGrid.Rows(e.RowIndex).DataBoundItem, DataRowView)
                If rowView Is Nothing OrElse Convert.ToDateTime(rowView.Row("Expiry Date")).Date > Date.Today Then Return
                ThemedMessageBox.Show("Expired batches remain in inventory for historical tracking. No stock or batch record was changed.",
                                "Batch retained", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End Sub
        batchSection.Controls.Add(batchGrid)
        content.Controls.Add(batchSection)

        AddProductDetailSection(content, "4. Pricing Information", {
            {"Retail Price / Unit", "Retail Price"}, {"Wholesale Price / Box", "Wholesale Price"}
        }, product)

        Dim activitySection As New Panel With {.Width = sectionWidth, .Height = 68, .BackColor = Color.FromArgb(248, 250, 248), .Margin = New Padding(0, 6, 0, 6), .BorderStyle = BorderStyle.FixedSingle, .Padding = New Padding(10)}
        Dim activityTitle As New Label With {.Text = "5. Product Activity", .AutoSize = True, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(10, 6)}
        Dim activityText As New Label With {.Text = If(active, "Status: Product is Active", "Status: Product is Inactive"), .AutoSize = True, .Location = New Point(10, 34)}
        activitySection.Controls.Add(activityTitle)
        activitySection.Controls.Add(activityText)
        content.Controls.Add(activitySection)

        Dim productActivityButton As New Button With {
            .Text = If(active, "Deactivate Product", "Reactivate Product"),
            .Enabled = True,
            .Size = New Size(170, 34),
            .BackColor = If(active, Color.FromArgb(170, 45, 45), darkGreen),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Margin = New Padding(0, 2, 0, 15)
        }
        productActivityButton.FlatAppearance.BorderSize = 0
        productActivityButton.Location = New Point(18, 13)
        AddHandler productActivityButton.Click,
            Sub(sender, e)
                Dim makeActive = Not active
                Dim confirmation = If(makeActive,
                    "Reactivate this product? Staff will be able to sell it again.",
                    "Deactivate this product? It will remain in inventory but staff will no longer be able to sell it.")
                Dim dialogTitle = If(makeActive, "Confirm reactivation", "Confirm deactivation")
                Dim dialogIcon = If(makeActive, MessageBoxIcon.Question, MessageBoxIcon.Warning)
                If ThemedMessageBox.Show(confirmation, dialogTitle, MessageBoxButtons.YesNo, dialogIcon) <> DialogResult.Yes Then Return
                Dim enteredPin = PromptForPin(details)
                If enteredPin Is Nothing Then Return
                Try
                    If Not manager.VerifyUserPin(CurrentUserID, enteredPin) Then
                        ThemedMessageBox.Show("The PIN is incorrect or no PIN is set for your account.", "PIN verification", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End If
                    If manager.SetProductActive(productId, makeActive) Then
                        Dim successMessage = If(makeActive,
                            "Product reactivated and available for staff to sell.",
                            "Product deactivated. It remains visible in inventory and is now unavailable to staff.")
                        Dim successTitle = If(makeActive, "Product reactivated", "Product deactivated")
                        ThemedMessageBox.Show(successMessage, successTitle, MessageBoxButtons.OK, MessageBoxIcon.Information)
                        details.Close()
                        LoadInventoryData()
                    End If
                Catch ex As Exception
                    ThemedMessageBox.Show("Could not deactivate this product. " & ex.Message, "Update failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Sub
        footer.Controls.Add(productActivityButton)

        details.Controls.Add(content)
        details.Controls.Add(footer)
        productActivityButton.Location = New Point(18, 14)
        productActivityButton.Anchor = AnchorStyles.Left Or AnchorStyles.Top
        ThemedDialogStyler.Apply(details)
        details.ShowDialog(Me)
    End Sub

    Private Sub AddProductDetailSection(parent As FlowLayoutPanel, heading As String, fields As String(,), product As DataRow)
        Dim scrollbarSpace = If(parent.VerticalScroll.Visible, SystemInformation.VerticalScrollBarWidth, 0)
        Dim sectionWidth = Math.Max(540, parent.ClientSize.Width - parent.Padding.Horizontal - 4 + scrollbarSpace)
        Dim rowCount = CInt(Math.Ceiling(fields.GetLength(0) / 2.0))
        Dim rowSpacing As Integer = 66
        Dim section As New Panel With {.Width = sectionWidth, .Height = rowCount * rowSpacing + 58, .BackColor = Color.White, .BorderStyle = BorderStyle.FixedSingle, .Margin = New Padding(0, 0, 0, 12)}
        section.Controls.Add(New Label With {.Text = heading, .AutoSize = True, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(12, 10)})
        Dim fieldLabels As New List(Of Label)
        Dim fieldValues As New List(Of Label)
        For index = 0 To fields.GetLength(0) - 1
            Dim col = index Mod 2
            Dim row = index \ 2
            Dim colWidth = (sectionWidth - 24) \ 2
            Dim x = 12 + col * colWidth
            Dim y = 44 + row * rowSpacing
            Dim value As String = "—"
            Dim columnName = fields(index, 1)
            If product.Table.Columns.Contains(columnName) AndAlso Not product.IsNull(columnName) Then value = Convert.ToString(product(columnName))
            If columnName = "Stock Quantity" AndAlso product.Table.Columns.Contains("Unit") AndAlso Not product.IsNull("Unit") Then value &= " " & Convert.ToString(product("Unit"))
            If columnName = "Qty/Box" AndAlso product.Table.Columns.Contains("Unit") AndAlso Not product.IsNull("Unit") Then value &= " " & Convert.ToString(product("Unit"))
            If columnName = "Retail Price" OrElse columnName = "Wholesale Price" Then
                Dim price As Decimal
                If Decimal.TryParse(value, price) Then value = "₱" & price.ToString("N2")
            End If
            Dim fieldLabel As New Label With {.Text = fields(index, 0), .AutoSize = True, .ForeColor = Color.FromArgb(115, 115, 115), .Location = New Point(x, y), .Tag = col}
            Dim fieldValue As New Label With {.Text = value, .AutoSize = True, .MaximumSize = New Size(colWidth - 24, 0), .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(35, 35, 35), .Location = New Point(x, y + 18), .Tag = col}
            fieldLabels.Add(fieldLabel)
            fieldValues.Add(fieldValue)
            section.Controls.Add(fieldLabel)
            section.Controls.Add(fieldValue)
        Next
        AddHandler section.Resize,
            Sub(sender, e)
                Dim colWidth = (section.ClientSize.Width - 24) \ 2
                For Each label In fieldLabels
                    label.Left = 12 + CInt(label.Tag) * colWidth
                Next
                For Each valueLabel In fieldValues
                    valueLabel.Left = 12 + CInt(valueLabel.Tag) * colWidth
                    valueLabel.MaximumSize = New Size(colWidth - 18, 0)
                Next
            End Sub
        parent.Controls.Add(section)
    End Sub

    Private Function PromptForPin(owner As IWin32Window) As String
        Using prompt As New Form With {
            .Text = "Verify PIN",
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.None,
            .ControlBox = False,
            .ClientSize = New Size(380, 224),
            .MinimizeBox = False,
            .MaximizeBox = False,
            .ShowInTaskbar = False,
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F)
        }
            AddBlackDialogBorder(prompt)

            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 72, .BackColor = Color.White}
            header.Controls.Add(New Label With {.Text = "Verify Account PIN", .AutoSize = True, .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(20, 14)})
            header.Controls.Add(New Label With {.Text = "Enter your 4-digit PIN to authorize this action", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(21, 42)})
            header.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})

            Dim body As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
            body.Controls.Add(New Label With {.Text = "Account PIN *", .AutoSize = True, .Location = New Point(20, 16), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(105, 115, 110)})
            Dim pinBox As New TextBox With {
                .Location = New Point(20, 38),
                .Width = 340,
                .UseSystemPasswordChar = True,
                .MaxLength = 12,
                .BorderStyle = BorderStyle.FixedSingle,
                .BackColor = Color.FromArgb(243, 246, 244),
                .Font = New Font("Segoe UI", 10.0F)
            }
            body.Controls.Add(pinBox)

            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 58, .BackColor = Color.White}
            footer.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})
            Dim okButton As New Button With {.Text = "Verify", .Size = New Size(96, 34), .Location = New Point(168, 12), .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
            okButton.FlatAppearance.BorderSize = 0
            ApplyRoundedRegion(okButton, 8)
            Dim cancelButton As New Button With {.Text = "Cancel", .DialogResult = DialogResult.Cancel, .Size = New Size(86, 34), .Location = New Point(274, 12), .BackColor = Color.White, .ForeColor = Color.FromArgb(55, 65, 60), .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
            cancelButton.FlatAppearance.BorderColor = Color.FromArgb(195, 205, 200)

            AddHandler okButton.Click,
                Sub(s, e)
                    If String.IsNullOrWhiteSpace(pinBox.Text) Then
                        ThemedMessageBox.Show("Please enter your PIN.", "Verify PIN", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        pinBox.Focus()
                        Return
                    End If
                    prompt.DialogResult = DialogResult.OK
                    prompt.Close()
                End Sub

            footer.Controls.Add(okButton)
            footer.Controls.Add(cancelButton)
            prompt.Controls.Add(body)
            prompt.Controls.Add(footer)
            prompt.Controls.Add(header)
            prompt.AcceptButton = okButton
            prompt.CancelButton = cancelButton
            ThemedDialogStyler.Apply(prompt)
            If prompt.ShowDialog(owner) = DialogResult.OK Then Return pinBox.Text
        End Using
        Return Nothing
    End Function

    Private Sub InventoryFilterButton_Click(sender As Object, e As EventArgs)
        Dim button = TryCast(sender, Button)
        If button IsNot Nothing Then SetInventoryFilter(Convert.ToString(button.Tag))
    End Sub

    Private Sub InventoryParentFilterButton_Click(sender As Object, e As EventArgs)
        Dim button = TryCast(sender, Button)
        If button IsNot Nothing Then SetInventoryParentFilter(Convert.ToString(button.Tag))
    End Sub

    Private Sub SetInventoryParentFilter(parentName As String)
        inventorySearchDebounceTimer?.Stop()
        inventorySelectedParentCategory = If(String.IsNullOrWhiteSpace(parentName), "All", parentName)
        For Each entry In inventoryParentFilterButtons
            Dim active = String.Equals(entry.Key, inventorySelectedParentCategory, StringComparison.OrdinalIgnoreCase)
            entry.Value.BackColor = If(active, Color.FromArgb(20, 100, 60), Color.FromArgb(235, 246, 240))
            entry.Value.ForeColor = If(active, Color.White, Color.FromArgb(20, 100, 60))
            entry.Value.FlatAppearance.BorderSize = 0
            entry.Value.FlatAppearance.MouseOverBackColor = If(active, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
        ApplyInventoryFilters(resetScroll:=True)
    End Sub

    Private Sub InventorySearchBox_TextChanged(sender As Object, e As EventArgs)
        If inventorySearchDebounceTimer IsNot Nothing Then
            inventorySearchDebounceTimer.Stop()
            inventorySearchDebounceTimer.Start()
        Else
            ApplyInventoryFilters(resetScroll:=True)
        End If
    End Sub

    Private Sub SetInventoryFilter(filterName As String)
        inventorySearchDebounceTimer?.Stop()
        inventoryActiveFilter = If(String.IsNullOrWhiteSpace(filterName), "All", filterName)
        For Each entry In inventoryFilterButtons
            Dim active = String.Equals(entry.Key, inventoryActiveFilter, StringComparison.OrdinalIgnoreCase)
            entry.Value.BackColor = If(active, Color.FromArgb(20, 100, 60), Color.FromArgb(235, 246, 240))
            entry.Value.ForeColor = If(active, Color.White, Color.FromArgb(20, 100, 60))
            entry.Value.FlatAppearance.BorderSize = 0
            entry.Value.FlatAppearance.MouseOverBackColor = If(active, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
        ApplyInventoryFilters(resetScroll:=True)
    End Sub

    Private Sub ApplyInventoryFilters(Optional resetScroll As Boolean = False)
        If inventoryRows Is Nothing OrElse Not inventoryRows.Columns.Contains("Status") Then Return

        Dim search = If(inventorySearchBox Is Nothing, String.Empty, inventorySearchBox.Text.Trim())
        Dim hasSearch = search.Length > 0
        Dim filterByStatus = Not String.Equals(inventoryActiveFilter, "All", StringComparison.OrdinalIgnoreCase)
        Dim filterByParent = inventorySelectedParentCategory <> "All" AndAlso inventoryRows.Columns.Contains("Parent Category")
        Dim hasPlacementColumn = inventoryRows.Columns.Contains("Item Placement")
        Dim nearExpiryCutoff = Date.Today.AddDays(ExpiryMonitorSettings.LoadNearExpiryDays())

        Dim matchedRows As New List(Of DataRow)(inventoryRows.Rows.Count)
        For Each row As DataRow In inventoryRows.Rows
            If filterByParent AndAlso
               Not String.Equals(Convert.ToString(row("Parent Category")), inventorySelectedParentCategory, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            If filterByStatus Then
                Dim status = GetInventoryStatus(row, nearExpiryCutoff)
                Dim includeByStatus = True
                Select Case inventoryActiveFilter
                    Case "Low Stock"
                        includeByStatus = status.IsLowStock
                    Case "Near Expiry"
                        includeByStatus = status.IsNearExpiry
                    Case "Expired"
                        includeByStatus = status.IsExpired
                    Case "In Stock"
                        includeByStatus = status.IsInStock
                End Select
                If Not includeByStatus Then Continue For
            End If

            If hasSearch Then
                Dim placementText = If(hasPlacementColumn AndAlso Not row.IsNull("Item Placement"), Convert.ToString(row("Item Placement")), String.Empty)
                Dim includeBySearch =
                    Convert.ToString(row("ID")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    placementText.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(row("Category")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(row("Brand Name")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(row("Generic Name")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(row("Status")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                If Not includeBySearch Then Continue For
            End If

            matchedRows.Add(row)
        Next

        inventoryFilteredRows = matchedRows
        ApplyInventorySort()

        dgvInventory.RowCount = inventoryFilteredRows.Count
        If resetScroll AndAlso dgvInventory.RowCount > 0 Then
            Try
                dgvInventory.FirstDisplayedScrollingRowIndex = 0
            Catch
            End Try
        End If
        dgvInventory.Invalidate()

        Dim totalMatching = inventoryFilteredRows.Count
        If inventoryCountLabel IsNot Nothing Then
            inventoryCountLabel.Text = "(" & totalMatching.ToString("N0") & " of " & inventoryRows.Rows.Count.ToString("N0") & " products)"
        End If
        If inventoryShowingLabel IsNot Nothing Then
            inventoryShowingLabel.Text = If(totalMatching = 0,
                "No matching products",
                "Showing " & totalMatching.ToString("N0") & " of " & inventoryRows.Rows.Count.ToString("N0") & " products")
        End If
    End Sub

    Private Sub ApplyInventorySort()
        If String.IsNullOrEmpty(inventorySortColumn) OrElse inventoryFilteredRows.Count <= 1 Then Return
        Dim colName = inventorySortColumn
        Dim asc = inventorySortAscending

        inventoryFilteredRows.Sort(
            Function(a As DataRow, b As DataRow) As Integer
                Dim cmp As Integer
                Select Case colName
                    Case "Stock Quantity"
                        Dim va = If(a.IsNull("Stock Quantity"), 0, Convert.ToInt32(a("Stock Quantity")))
                        Dim vb = If(b.IsNull("Stock Quantity"), 0, Convert.ToInt32(b("Stock Quantity")))
                        cmp = va.CompareTo(vb)
                    Case "Expiry Date"
                        Dim hasA = Not a.IsNull("Expiry Date")
                        Dim hasB = Not b.IsNull("Expiry Date")
                        If Not hasA AndAlso Not hasB Then
                            cmp = 0
                        ElseIf Not hasA Then
                            cmp = 1
                        ElseIf Not hasB Then
                            cmp = -1
                        Else
                            cmp = Convert.ToDateTime(a("Expiry Date")).CompareTo(Convert.ToDateTime(b("Expiry Date")))
                        End If
                    Case Else
                        Dim sa = If(a.Table.Columns.Contains(colName) AndAlso Not a.IsNull(colName), Convert.ToString(a(colName)), String.Empty)
                        Dim sb = If(b.Table.Columns.Contains(colName) AndAlso Not b.IsNull(colName), Convert.ToString(b(colName)), String.Empty)
                        cmp = StringComparer.OrdinalIgnoreCase.Compare(sa, sb)
                End Select
                Return If(asc, cmp, -cmp)
            End Function)
    End Sub

    Private Sub InventoryGrid_ColumnHeaderMouseClick(sender As Object, e As DataGridViewCellMouseEventArgs)
        If e.ColumnIndex < 0 OrElse e.ColumnIndex >= dgvInventory.Columns.Count Then Return
        Dim clickedColumn = dgvInventory.Columns(e.ColumnIndex)
        If String.Equals(inventorySortColumn, clickedColumn.Name, StringComparison.OrdinalIgnoreCase) Then
            inventorySortAscending = Not inventorySortAscending
        Else
            inventorySortColumn = clickedColumn.Name
            inventorySortAscending = True
        End If

        For Each col As DataGridViewColumn In dgvInventory.Columns
            col.HeaderCell.SortGlyphDirection = If(col Is clickedColumn,
                If(inventorySortAscending, SortOrder.Ascending, SortOrder.Descending),
                SortOrder.None)
        Next

        ApplyInventorySort()
        dgvInventory.Invalidate()
    End Sub

    Private Sub InventoryGrid_CellValueNeeded(sender As Object, e As DataGridViewCellValueEventArgs)
        If e.RowIndex < 0 OrElse e.RowIndex >= inventoryFilteredRows.Count OrElse e.ColumnIndex < 0 Then Return
        Dim row = inventoryFilteredRows(e.RowIndex)
        Dim columnName = dgvInventory.Columns(e.ColumnIndex).Name

        Select Case columnName
            Case "Item Placement"
                e.Value = If(row.Table.Columns.Contains("Item Placement") AndAlso Not row.IsNull("Item Placement"), Convert.ToString(row("Item Placement")), "Unassigned")
            Case "Stock Quantity"
                Dim quantity = If(row.IsNull("Stock Quantity"), 0, Convert.ToInt32(row("Stock Quantity")))
                Dim unitValue = If(row.Table.Columns.Contains("Unit") AndAlso Not row.IsNull("Unit"), Convert.ToString(row("Unit")), String.Empty)
                e.Value = quantity.ToString(CultureInfo.InvariantCulture) & " " & FormatInventoryUnit(unitValue, quantity)
            Case "Expiry Date"
                e.Value = If(row.IsNull("Expiry Date"), String.Empty, Convert.ToDateTime(row("Expiry Date")).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture))
            Case Else
                e.Value = If(row.Table.Columns.Contains(columnName) AndAlso Not row.IsNull(columnName), Convert.ToString(row(columnName)), String.Empty)
        End Select
    End Sub

    Private Shared Sub EnableDoubleBuffering(ctrl As Control)
        If ctrl Is Nothing Then Return
        Try
            Dim prop = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If prop IsNot Nothing Then prop.SetValue(ctrl, True, Nothing)
        Catch
        End Try
    End Sub

    Private Function GetInventoryStatus(row As DataRow, Optional nearExpiryCutoff As Date? = Nothing) As InventoryStatusInfo
        Dim stock = If(row.IsNull("Stock Quantity"), 0, Convert.ToInt32(row("Stock Quantity")))
        Dim reorderPoint = If(row.IsNull("Reorder Point"), 0, Convert.ToInt32(row("Reorder Point")))
        Dim isLowStock = stock <= reorderPoint
        Dim expiry As DateTime? = Nothing
        If Not row.IsNull("Expiry Date") Then expiry = Convert.ToDateTime(row("Expiry Date")).Date
        Dim cutoff = If(nearExpiryCutoff.HasValue, nearExpiryCutoff.Value, Date.Today.AddDays(ExpiryMonitorSettings.LoadNearExpiryDays()))
        Dim isExpired = expiry.HasValue AndAlso expiry.Value <= Date.Today
        Dim isNearExpiry = expiry.HasValue AndAlso Not isExpired AndAlso expiry.Value <= cutoff
        Dim labels As New List(Of String)
        If row.Table.Columns.Contains("Active") AndAlso Not row.IsNull("Active") AndAlso Not Convert.ToBoolean(row("Active")) Then labels.Add("Inactive")
        If isExpired Then labels.Add("Expired")
        If isLowStock Then labels.Add("Low Stock")
        If isNearExpiry Then labels.Add("Near Expiry")
        Dim isInStock = labels.Count = 0
        Dim label = If(isInStock, "In Stock", String.Join(" · ", labels))
        Return New InventoryStatusInfo With {.Label = label, .IsLowStock = isLowStock, .IsNearExpiry = isNearExpiry, .IsExpired = isExpired, .IsInStock = isInStock}
    End Function

    Private Class InventoryStatusInfo
        Public Property Label As String
        Public Property IsLowStock As Boolean
        Public Property IsNearExpiry As Boolean
        Public Property IsExpired As Boolean
        Public Property IsInStock As Boolean
    End Class

    Private Sub InventoryGrid_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim columnName = dgvInventory.Columns(e.ColumnIndex).Name
        If columnName = "Status" Then
            e.CellStyle.BackColor = If(e.RowIndex Mod 2 = 1, Color.FromArgb(248, 250, 252), Color.White)
            e.CellStyle.ForeColor = Color.FromArgb(30, 36, 42)
            e.CellStyle.SelectionBackColor = Color.FromArgb(229, 244, 236)
            e.CellStyle.SelectionForeColor = Color.FromArgb(24, 54, 40)
        End If
    End Sub

    Private Sub InventoryGrid_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs)
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        If dgvInventory.Columns(e.ColumnIndex).Name <> "Status" Then
            e.Paint(e.CellBounds, DataGridViewPaintParts.All And Not DataGridViewPaintParts.Focus)
            e.Handled = True
            Return
        End If

        e.PaintBackground(e.CellBounds, True)
        Dim text = Convert.ToString(e.FormattedValue)
        Dim fillColor As Color
        Dim textColor As Color
        If text.IndexOf("Expired", StringComparison.OrdinalIgnoreCase) >= 0 Then
            fillColor = Color.FromArgb(255, 226, 226)
            textColor = Color.FromArgb(176, 35, 35)
        ElseIf text.IndexOf("Low Stock", StringComparison.OrdinalIgnoreCase) >= 0 OrElse text.IndexOf("Near Expiry", StringComparison.OrdinalIgnoreCase) >= 0 Then
            fillColor = Color.FromArgb(255, 239, 199)
            textColor = Color.FromArgb(150, 86, 0)
        ElseIf text.IndexOf("Inactive", StringComparison.OrdinalIgnoreCase) >= 0 Then
            fillColor = Color.FromArgb(235, 238, 240)
            textColor = Color.FromArgb(90, 98, 106)
        Else
            fillColor = Color.FromArgb(216, 244, 228)
            textColor = Color.FromArgb(18, 112, 69)
        End If

        Dim textSize = TextRenderer.MeasureText(text, e.CellStyle.Font)
        Dim chipWidth = Math.Min(e.CellBounds.Width - 16, textSize.Width + 18)
        If chipWidth > 0 Then
            Dim chipBounds As New Rectangle(e.CellBounds.Left + 8, e.CellBounds.Top + (e.CellBounds.Height - 26) \ 2, chipWidth, 26)
            Using path As New Drawing2D.GraphicsPath()
                Dim radius = 8
                Dim diameter = radius * 2
                path.AddArc(chipBounds.Left, chipBounds.Top, diameter, diameter, 180, 90)
                path.AddArc(chipBounds.Right - diameter, chipBounds.Top, diameter, diameter, 270, 90)
                path.AddArc(chipBounds.Right - diameter, chipBounds.Bottom - diameter, diameter, diameter, 0, 90)
                path.AddArc(chipBounds.Left, chipBounds.Bottom - diameter, diameter, diameter, 90, 90)
                path.CloseFigure()
                Using brush As New SolidBrush(fillColor)
                    e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                    e.Graphics.FillPath(brush, path)
                End Using
            End Using
            Dim textBounds = Rectangle.Inflate(chipBounds, -7, 0)
            TextRenderer.DrawText(e.Graphics, text, e.CellStyle.Font, textBounds, textColor,
                                  TextFormatFlags.VerticalCenter Or TextFormatFlags.Left Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding)
        End If
        e.Paint(e.CellBounds, DataGridViewPaintParts.Border)
        e.Handled = True
    End Sub

    Private Function FormatInventoryUnit(unitValue As String, quantity As Integer) As String
        Dim unit = If(unitValue, String.Empty).Trim()
        If quantity = 1 OrElse unit.Length = 0 Then Return unit.ToLowerInvariant()
        If unit.StartsWith("Bottle", StringComparison.OrdinalIgnoreCase) Then
            Return "Bottles" & unit.Substring("Bottle".Length).ToLowerInvariant()
        End If
        If unit.EndsWith("Tablet", StringComparison.OrdinalIgnoreCase) OrElse
           unit.EndsWith("Capsule", StringComparison.OrdinalIgnoreCase) Then
            Return unit.ToLowerInvariant() & "s"
        End If
        Return If(unit.EndsWith("s", StringComparison.OrdinalIgnoreCase), unit.ToLowerInvariant(), unit.ToLowerInvariant() & "s")
    End Function

    Private Sub LoadPriceManagerData(Optional skipDiscountBackfill As Boolean = False)
        Try
            If Not skipDiscountBackfill Then
                ApplyWholesaleDiscountRule()
            End If
            priceManagerProducts = New ProductManager().GetProducts(includeInactive:=True)
            If priceManagerProducts Is Nothing Then priceManagerProducts = New DataTable()
            LoadPriceManagerCategories()
            PopulatePriceManagerCategoryFilter()
            RenderPriceManagerProducts()
        Catch ex As Exception
            If LiveSyncService.SuppressErrorDialogs Then Throw
            ThemedMessageBox.Show("Could not load product prices. " & ex.Message, "Price Manager", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ApplyWholesaleDiscountRule()
        Using connection = GetConnection()
            connection.Open()
            Const query As String = "UPDATE product SET wholesale_price_per_box = ROUND(retail_price * quantity_per_box * 0.90, 2) " &
                                    "WHERE retail_price IS NOT NULL AND quantity_per_box > 0 " &
                                    "AND (wholesale_price_per_box IS NULL OR wholesale_price_per_box <> ROUND(retail_price * quantity_per_box * 0.90, 2))"
            Using command As New MySqlCommand(query, connection)
                command.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub UpdatePriceManagerParentFilterButtons(activeCategory As String)
        If priceManagerParentFilterButtons Is Nothing Then Return

        For Each kvp In priceManagerParentFilterButtons
            Dim isMatch As Boolean = String.Equals(kvp.Key, activeCategory, StringComparison.OrdinalIgnoreCase)
            SetSmoothFilterButtonActive(kvp.Value, isMatch)
        Next
    End Sub

    Private Sub InitializePriceManagerUi()
        priceManagerView.Controls.Clear()
        priceManagerView.Padding = New Padding(16, 14, 16, 16)
        priceManagerView.BackColor = lightGray

        Dim page As New TableLayoutPanel With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 1,
            .RowCount = 2,
            .BackColor = lightGray,
            .Margin = New Padding(0)
        }
        page.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        page.RowStyles.Add(New RowStyle(SizeType.Absolute, 136))
        page.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim filterCard As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12), .Padding = New Padding(18, 14, 18, 12)}
        AddSubtleCardOutline(filterCard)
        AddHandler filterCard.Resize, Sub(sender, e) ApplyRoundedRegion(filterCard, 12)
        ApplyRoundedRegion(filterCard, 12)
        filterCard.Controls.Add(New Label With {.Text = "Filter by parent category", .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(30, 36, 42), .Location = New Point(18, 12)})

        Dim parentFilterPanel As New FlowLayoutPanel With {.Location = New Point(18, 39), .Size = New Size(560, 36), .WrapContents = False, .BackColor = Color.White, .Padding = Padding.Empty, .Margin = Padding.Empty}
        priceManagerParentFilterButtons = New Dictionary(Of String, Button)(StringComparer.OrdinalIgnoreCase)
        For Each category In {"All", "Medicine", "Supplements", "Medical Supply"}
            Dim isSelected As Boolean = (category = "All")
            Dim filterButton As New Button With {
                .Text = category,
                .Tag = category,
                .Size = New Size(112, 34),
                .Margin = New Padding(0, 0, 8, 0),
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .Cursor = Cursors.Hand
            }

            ApplySmoothFilterButtonStyle(
                filterButton,
                radius:=8.0F,
                activeFillColor:=darkGreen,
                inactiveFillColor:=Color.FromArgb(235, 246, 240),
                inactiveHoverColor:=Color.FromArgb(222, 240, 230),
                activeTextColor:=Color.White,
                inactiveTextColor:=darkGreen,
                initiallyActive:=isSelected
            )

            priceManagerParentFilterButtons.Add(category, filterButton)
            parentFilterPanel.Controls.Add(filterButton)
            AddHandler filterButton.Click, AddressOf PriceManagerParentFilter_Click
        Next
        priceManagerCategoryFilter = New ComboBox With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Font = New Font("Segoe UI", 9.0F)
        }
        priceManagerCategoryFilter.Items.Add("All Categories")
        priceManagerCategoryFilter.SelectedIndex = 0
        filterCard.Controls.Add(parentFilterPanel)
        filterCard.Controls.Add(New Label With {.Text = "Category", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 87, 99), .Location = New Point(18, 88)})
        priceManagerCategoryFilter.SetBounds(100, 82, 260, 32)
        filterCard.Controls.Add(priceManagerCategoryFilter)

        Dim productsCard As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0), .Padding = New Padding(18, 12, 18, 10)}
        AddSubtleCardOutline(productsCard)
        AddHandler productsCard.Resize, Sub(sender, e) ApplyRoundedRegion(productsCard, 12)
        ApplyRoundedRegion(productsCard, 12)
        Dim productHeader As New Panel With {.Dock = DockStyle.Top, .Height = 54, .BackColor = Color.White, .Margin = Padding.Empty}
        productHeader.Controls.Add(New Label With {.Text = "Product Details", .AutoSize = False, .Size = New Size(140, 25), .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(30, 36, 42), .Location = New Point(0, 1)})
        priceManagerCountLabel = New Label With {.AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(95, 108, 121), .Location = New Point(145, 8)}
        productHeader.Controls.Add(priceManagerCountLabel)

        Dim searchPanel As New Panel With {.BackColor = Color.White, .Size = New Size(420, 38), .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
        AddHandler searchPanel.Resize, Sub(sender, e) ApplyRoundedRegion(searchPanel, 8)
        AddHandler searchPanel.Paint,
            Sub(sender, e)
                Using pen As New Pen(Color.FromArgb(216, 224, 232))
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path As New GraphicsPath()
                        Dim bounds As New Rectangle(0, 0, Math.Max(1, searchPanel.Width - 1), Math.Max(1, searchPanel.Height - 1))
                        Dim d = 16
                        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90)
                        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90)
                        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90)
                        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90)
                        path.CloseFigure()
                        e.Graphics.DrawPath(pen, path)
                    End Using
                End Using
            End Sub
        Dim searchIcon As New Label With {.Text = "⌕", .Font = New Font("Segoe UI Symbol", 17.0F), .ForeColor = Color.FromArgb(115, 128, 142), .TextAlign = ContentAlignment.MiddleCenter, .Location = New Point(8, 2), .Size = New Size(24, 32)}
        priceManagerSearchBox = New TextBox With {.Location = New Point(34, 6), .Size = New Size(350, 26), .Font = New Font("Segoe UI", 9.5F), .PlaceholderText = "Search product ID, category, brand, generic name...", .BackColor = Color.White, .BorderStyle = BorderStyle.None}
        searchPanel.Controls.Add(searchIcon)
        searchPanel.Controls.Add(priceManagerSearchBox)
        productHeader.Controls.Add(searchPanel)
        Dim layoutProductSearch As Action =
            Sub()
                searchPanel.Width = Math.Max(300, Math.Min(460, productHeader.ClientSize.Width * 0.48))
                searchPanel.Left = Math.Max(260, productHeader.ClientSize.Width - searchPanel.Width)
                searchPanel.Top = Math.Max(0, (productHeader.ClientSize.Height - searchPanel.Height) \ 2)
                priceManagerSearchBox.Width = Math.Max(180, searchPanel.ClientSize.Width - 46)
            End Sub
        AddHandler productHeader.Resize, Sub(sender, e) layoutProductSearch()
        layoutProductSearch()

        priceManagerProductList = New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoScroll = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .BackColor = Color.White, .Padding = New Padding(0, 4, 4, 0), .Margin = Padding.Empty}
        EnableDoubleBuffering(priceManagerProductList)

        Dim priceManagerFooter As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 48,
            .BackColor = Color.White,
            .Padding = New Padding(0, 8, 0, 2),
            .Margin = Padding.Empty
        }
        priceManagerPageShowingLabel = New Label With {
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 9.0F),
            .ForeColor = Color.FromArgb(95, 108, 121),
            .TextAlign = ContentAlignment.MiddleLeft
        }
        priceManagerPager = New FlowLayoutPanel With {
            .Dock = DockStyle.Right,
            .AutoSize = True,
            .WrapContents = False,
            .FlowDirection = FlowDirection.LeftToRight,
            .BackColor = Color.White,
            .Padding = New Padding(0, 2, 0, 0),
            .Margin = Padding.Empty
        }
        priceManagerFooter.Controls.Add(priceManagerPageShowingLabel)
        priceManagerFooter.Controls.Add(priceManagerPager)
        priceManagerFooter.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(232, 239, 235)})

        productsCard.Controls.Add(priceManagerProductList)
        productsCard.Controls.Add(priceManagerFooter)
        productsCard.Controls.Add(productHeader)
        page.Controls.Add(filterCard, 0, 0)
        page.Controls.Add(productsCard, 0, 1)
        priceManagerView.Controls.Add(page)

        priceManagerSearchDebounceTimer = New System.Windows.Forms.Timer With {.Interval = 220}
        AddHandler priceManagerSearchDebounceTimer.Tick,
            Sub(sender, e)
                priceManagerSearchDebounceTimer.Stop()
                priceManagerCurrentPage = 1
                RenderPriceManagerProducts(resetScroll:=True)
            End Sub

        AddHandler priceManagerSearchBox.TextChanged,
            Sub(sender, e)
                If priceManagerSearchDebounceTimer IsNot Nothing Then
                    priceManagerSearchDebounceTimer.Stop()
                    priceManagerSearchDebounceTimer.Start()
                Else
                    priceManagerCurrentPage = 1
                    RenderPriceManagerProducts(resetScroll:=True)
                End If
            End Sub
        AddHandler priceManagerCategoryFilter.SelectedIndexChanged,
            Sub(sender, e)
                If Not priceManagerUpdatingCategoryFilter Then
                    priceManagerSearchDebounceTimer?.Stop()
                    priceManagerCurrentPage = 1
                    RenderPriceManagerProducts(resetScroll:=True)
                End If
            End Sub
        AddHandler priceManagerCategoryFilter.DrawItem, AddressOf PriceManagerCategoryFilter_DrawItem
        AddHandler priceManagerProductList.ClientSizeChanged, AddressOf PriceManagerProductList_Resize
    End Sub

    Private Sub PriceManagerParentFilter_Click(sender As Object, e As EventArgs)
        Dim filterButton = TryCast(sender, Button)
        If filterButton Is Nothing Then Return

        priceManagerSearchDebounceTimer?.Stop()
        priceManagerSelectedParentCategory = Convert.ToString(filterButton.Tag)
        For Each entry In priceManagerParentFilterButtons
            Dim isSelected = String.Equals(entry.Key, priceManagerSelectedParentCategory, StringComparison.OrdinalIgnoreCase)
            SetSmoothFilterButtonActive(entry.Value, isSelected)
        Next

        priceManagerCurrentPage = 1
        PopulatePriceManagerCategoryFilter()
        RenderPriceManagerProducts(resetScroll:=True)
    End Sub

    Private Sub PopulatePriceManagerCategoryFilter()
        If priceManagerCategoryFilter Is Nothing OrElse priceManagerProducts Is Nothing Then Return

        priceManagerUpdatingCategoryFilter = True
        priceManagerCategoryFilter.BeginUpdate()
        Try
            Dim previousCategory = Convert.ToString(priceManagerCategoryFilter.SelectedItem)
            priceManagerCategoryFilter.Items.Clear()
            priceManagerCategoryFilter.Items.Add("All Categories")
            Dim categories = priceManagerProducts.AsEnumerable()
            If priceManagerSelectedParentCategory <> "All" AndAlso priceManagerProducts.Columns.Contains("Parent Category") Then
                categories = categories.Where(Function(row) String.Equals(
                    Convert.ToString(row("Parent Category")), priceManagerSelectedParentCategory, StringComparison.OrdinalIgnoreCase))
            End If

            Dim categoryNames As IEnumerable(Of String)
            If priceManagerCategories IsNot Nothing AndAlso priceManagerCategories.Columns.Contains("Parent Category") Then
                categoryNames = priceManagerCategories.AsEnumerable().
                    Where(Function(row) priceManagerSelectedParentCategory = "All" OrElse
                        String.Equals(Convert.ToString(row("Parent Category")), priceManagerSelectedParentCategory, StringComparison.OrdinalIgnoreCase)).
                    Select(Function(row) Convert.ToString(row("Category"))).
                    Where(Function(value) Not String.IsNullOrWhiteSpace(value)).
                    Distinct(StringComparer.OrdinalIgnoreCase).
                    OrderBy(Function(value) value)
            Else
                categoryNames = categories.Select(Function(row) Convert.ToString(row("Category"))).
                Where(Function(value) Not String.IsNullOrWhiteSpace(value)).
                Distinct(StringComparer.OrdinalIgnoreCase).
                OrderBy(Function(value) value)
            End If
            For Each category In categoryNames
                priceManagerCategoryFilter.Items.Add(category)
            Next
            If Not String.IsNullOrWhiteSpace(previousCategory) AndAlso priceManagerCategoryFilter.Items.Contains(previousCategory) Then
                priceManagerCategoryFilter.SelectedItem = previousCategory
            Else
                priceManagerCategoryFilter.SelectedIndex = 0
            End If
        Finally
            priceManagerCategoryFilter.EndUpdate()
            priceManagerUpdatingCategoryFilter = False
        End Try
    End Sub

    Private Sub LoadPriceManagerCategories()
        Const query As String = "SELECT child.category_name AS 'Category', parent.category_name AS 'Parent Category' " &
                                "FROM product_category child " &
                                "INNER JOIN product_category parent ON child.parent_category_id = parent.category_ID " &
                                "WHERE child.is_active = 1 AND parent.is_active = 1 " &
                                "ORDER BY parent.category_name, child.category_name"
        priceManagerCategories = New DataTable()
        Using connection = GetConnection()
            connection.Open()
            Using adapter As New MySqlDataAdapter(query, connection)
                adapter.Fill(priceManagerCategories)
            End Using
        End Using
    End Sub

    Private Sub PriceManagerCategoryFilter_DrawItem(sender As Object, e As DrawItemEventArgs)
        If e.Index < 0 Then Return

        Dim isSelected = (e.State And DrawItemState.Selected) = DrawItemState.Selected
        Dim background = If(isSelected, Color.FromArgb(218, 240, 229), Color.White)
        Dim foreground = If(isSelected, darkGreen, Color.Black)
        Using brush As New SolidBrush(background)
            e.Graphics.FillRectangle(brush, e.Bounds)
        End Using
        TextRenderer.DrawText(e.Graphics,
                              Convert.ToString(priceManagerCategoryFilter.Items(e.Index)),
                              e.Font,
                              e.Bounds,
                              foreground,
                              TextFormatFlags.Left Or TextFormatFlags.VerticalCenter)
    End Sub

    Private Sub RenderPriceManagerProducts(Optional resetScroll As Boolean = False)
        If priceManagerProductList Is Nothing OrElse priceManagerProducts Is Nothing Then Return

        Dim search = If(priceManagerSearchBox Is Nothing, String.Empty, priceManagerSearchBox.Text.Trim())
        Dim selectedCategory = If(priceManagerCategoryFilter Is Nothing, "All Categories", Convert.ToString(priceManagerCategoryFilter.SelectedItem))
        Dim filterByParent = priceManagerSelectedParentCategory <> "All" AndAlso priceManagerProducts.Columns.Contains("Parent Category")
        Dim filterByCategory = Not String.Equals(selectedCategory, "All Categories", StringComparison.OrdinalIgnoreCase)
        Dim hasSearch = search.Length > 0

        Dim matchedProducts As New List(Of DataRow)()
        For Each product As DataRow In priceManagerProducts.Rows
            If filterByParent AndAlso
               Not String.Equals(Convert.ToString(product("Parent Category")), priceManagerSelectedParentCategory, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            Dim category = Convert.ToString(product("Category"))
            If filterByCategory AndAlso Not String.Equals(category, selectedCategory, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            If hasSearch Then
                Dim matchesSearch =
                    Convert.ToString(product("ID")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    category.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(product("Brand Name")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    Convert.ToString(product("Generic Name")).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                If Not matchesSearch Then Continue For
            End If

            matchedProducts.Add(product)
        Next

        Dim totalMatching = matchedProducts.Count
        priceManagerTotalPages = Math.Max(1, CInt(Math.Ceiling(totalMatching / CDbl(PriceManagerPageSize))))
        If priceManagerCurrentPage < 1 Then priceManagerCurrentPage = 1
        If priceManagerCurrentPage > priceManagerTotalPages Then priceManagerCurrentPage = priceManagerTotalPages

        Dim startIndex = (priceManagerCurrentPage - 1) * PriceManagerPageSize
        Dim endIndex = Math.Min(totalMatching, startIndex + PriceManagerPageSize)

        priceManagerProductList.SuspendLayout()
        Try
            For Each existing As Control In priceManagerProductList.Controls.Cast(Of Control)().ToArray()
                existing.Dispose()
            Next
            priceManagerProductList.Controls.Clear()

            If totalMatching = 0 Then
                priceManagerProductList.Controls.Add(New Label With {.Text = "No products match your search.", .AutoSize = True, .ForeColor = Color.Gray, .Margin = New Padding(8, 20, 8, 8)})
            Else
                For i As Integer = startIndex To endIndex - 1
                    priceManagerProductList.Controls.Add(CreatePriceProductCard(matchedProducts(i)))
                Next
            End If
        Finally
            priceManagerProductList.ResumeLayout(True)
        End Try

        If resetScroll Then
            priceManagerProductList.AutoScrollPosition = New Point(0, 0)
        End If

        If priceManagerCountLabel IsNot Nothing Then
            priceManagerCountLabel.Text = "(" & totalMatching.ToString("N0") & " of " & priceManagerProducts.Rows.Count.ToString("N0") & " products)"
        End If
        If priceManagerPageShowingLabel IsNot Nothing Then
            If totalMatching = 0 Then
                priceManagerPageShowingLabel.Text = "No matching products"
            ElseIf totalMatching = priceManagerProducts.Rows.Count Then
                priceManagerPageShowingLabel.Text = "Showing " & (startIndex + 1).ToString("N0") & "–" & endIndex.ToString("N0") & " of " & totalMatching.ToString("N0") & " products"
            Else
                priceManagerPageShowingLabel.Text = "Showing " & (startIndex + 1).ToString("N0") & "–" & endIndex.ToString("N0") & " of " & totalMatching.ToString("N0") & " matching (" & priceManagerProducts.Rows.Count.ToString("N0") & " total)"
            End If
        End If
        RebuildPriceManagerPager()
    End Sub

    Private Sub RebuildPriceManagerPager()
        If priceManagerPager Is Nothing OrElse priceManagerPager.IsDisposed Then Return

        priceManagerPager.SuspendLayout()
        Try
            For Each ctrl As Control In priceManagerPager.Controls.Cast(Of Control)().ToArray()
                ctrl.Dispose()
            Next
            priceManagerPager.Controls.Clear()

            If priceManagerTotalPages <= 1 Then Return

            Dim prevBtn = CreateSmoothPagerPillButton("‹ Prev", 68, isActive:=False, isEnabled:=(priceManagerCurrentPage > 1),
                onClick:=Sub()
                             If priceManagerCurrentPage > 1 Then
                                 priceManagerCurrentPage -= 1
                                 RenderPriceManagerProducts(resetScroll:=True)
                             End If
                         End Sub)
            prevBtn.Margin = New Padding(0, 0, 6, 0)
            priceManagerPager.Controls.Add(prevBtn)

            Dim pageSlots = BuildPageSlotList(priceManagerCurrentPage, priceManagerTotalPages)
            For Each slot In pageSlots
                If slot < 0 Then
                    priceManagerPager.Controls.Add(New Label With {
                        .Text = "···",
                        .AutoSize = False,
                        .Size = New Size(24, 32),
                        .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                        .ForeColor = Color.FromArgb(130, 145, 138),
                        .TextAlign = ContentAlignment.MiddleCenter,
                        .Margin = New Padding(1, 0, 1, 0)
                    })
                Else
                    Dim targetPage As Integer = slot
                    Dim caption = targetPage.ToString(CultureInfo.InvariantCulture)
                    Dim pillWidth = Math.Max(34, 18 + (caption.Length * 9))
                    Dim pageBtn = CreateSmoothPagerPillButton(caption, pillWidth, isActive:=(targetPage = priceManagerCurrentPage), isEnabled:=True,
                        onClick:=Sub()
                                     If targetPage <> priceManagerCurrentPage Then
                                         priceManagerCurrentPage = targetPage
                                         RenderPriceManagerProducts(resetScroll:=True)
                                     End If
                                 End Sub)
                    pageBtn.Margin = New Padding(2, 0, 2, 0)
                    priceManagerPager.Controls.Add(pageBtn)
                End If
            Next

            Dim nextBtn = CreateSmoothPagerPillButton("Next ›", 68, isActive:=False, isEnabled:=(priceManagerCurrentPage < priceManagerTotalPages),
                onClick:=Sub()
                             If priceManagerCurrentPage < priceManagerTotalPages Then
                                 priceManagerCurrentPage += 1
                                 RenderPriceManagerProducts(resetScroll:=True)
                             End If
                         End Sub)
            nextBtn.Margin = New Padding(6, 0, 0, 0)
            priceManagerPager.Controls.Add(nextBtn)
        Finally
            priceManagerPager.ResumeLayout(True)
        End Try
    End Sub

    Private Shared Function BuildPageSlotList(currentPage As Integer, totalPages As Integer) As List(Of Integer)
        Dim slots As New List(Of Integer)()
        If totalPages <= 7 Then
            For p = 1 To totalPages
                slots.Add(p)
            Next
            Return slots
        End If

        slots.Add(1)
        Dim windowStart As Integer
        Dim windowEnd As Integer
        If currentPage <= 3 Then
            windowStart = 2
            windowEnd = 4
        ElseIf currentPage >= totalPages - 2 Then
            windowStart = totalPages - 3
            windowEnd = totalPages - 1
        Else
            windowStart = currentPage - 1
            windowEnd = currentPage + 1
        End If

        If windowStart > 2 Then slots.Add(-1)
        For p = windowStart To windowEnd
            slots.Add(p)
        Next
        If windowEnd < totalPages - 1 Then slots.Add(-1)
        slots.Add(totalPages)
        Return slots
    End Function

    Private Function CreateSmoothPagerPillButton(caption As String, width As Integer, isActive As Boolean, isEnabled As Boolean, onClick As Action) As Button
        Dim btn As New Button With {
            .Text = caption,
            .Size = New Size(width, 32),
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .UseVisualStyleBackColor = False,
            .Enabled = isEnabled,
            .Cursor = If(isEnabled AndAlso Not isActive, Cursors.Hand, Cursors.Default),
            .TabStop = False
        }
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent
        EnableDoubleBuffering(btn)

        Dim hovered As Boolean = False
        Dim pressed As Boolean = False
        Const pillRadius As Single = 8.0F

        Dim updateClip As Action =
            Sub()
                If btn.Width <= 1 OrElse btn.Height <= 1 Then Return
                Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btn.Width), CSng(btn.Height))
                Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, pillRadius + 0.5F)
                    Dim oldRegion = btn.Region
                    btn.Region = New Region(path)
                    oldRegion?.Dispose()
                End Using
            End Sub

        updateClip()
        AddHandler btn.HandleCreated, Sub(s, e) updateClip()
        AddHandler btn.Resize, Sub(s, e) updateClip()
        AddHandler btn.MouseEnter, Sub(s, e)
                                       If btn.Enabled AndAlso Not isActive Then
                                           hovered = True
                                           btn.Invalidate()
                                       End If
                                   End Sub
        AddHandler btn.MouseLeave, Sub(s, e)
                                       hovered = False
                                       pressed = False
                                       btn.Invalidate()
                                   End Sub
        AddHandler btn.MouseDown, Sub(s, e)
                                      If btn.Enabled AndAlso Not isActive AndAlso e.Button = MouseButtons.Left Then
                                          pressed = True
                                          btn.Invalidate()
                                      End If
                                  End Sub
        AddHandler btn.MouseUp, Sub(s, e)
                                    pressed = False
                                    btn.Invalidate()
                                End Sub
        AddHandler btn.Paint,
            Sub(s, e)
                If btn.ClientSize.Width <= 2 OrElse btn.ClientSize.Height <= 2 Then Return
                Dim g = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.Clear(Color.White)

                Dim fillColor As Color
                Dim textColor As Color
                If isActive Then
                    fillColor = darkGreen
                    textColor = Color.White
                ElseIf Not btn.Enabled Then
                    fillColor = Color.FromArgb(244, 247, 245)
                    textColor = Color.FromArgb(168, 179, 174)
                ElseIf pressed Then
                    fillColor = Color.FromArgb(202, 232, 217)
                    textColor = darkGreen
                ElseIf hovered Then
                    fillColor = Color.FromArgb(218, 240, 229)
                    textColor = darkGreen
                Else
                    fillColor = Color.FromArgb(235, 246, 240)
                    textColor = darkGreen
                End If

                Dim drawRect As New RectangleF(1.0F, 1.0F, btn.ClientSize.Width - 2.0F, btn.ClientSize.Height - 2.0F)
                Dim safeRadius As Single = Math.Min(pillRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)
                Using path As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                      brush As New SolidBrush(fillColor)
                    g.FillPath(brush, path)
                End Using

                TextRenderer.DrawText(
                    g,
                    btn.Text,
                    btn.Font,
                    btn.ClientRectangle,
                    textColor,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine
                )
            End Sub

        If isEnabled AndAlso onClick IsNot Nothing Then
            AddHandler btn.Click, Sub(s, e) onClick()
        End If
        Return btn
    End Function

    Private Sub PriceManagerProductList_Resize(sender As Object, e As EventArgs)
        If priceManagerProductList Is Nothing Then Return
        For Each card As Control In priceManagerProductList.Controls
            If TypeOf card Is Panel Then card.Width = GetPriceManagerProductCardWidth()
        Next
    End Sub

    Private Function GetPriceManagerProductCardWidth() As Integer
        If priceManagerProductList Is Nothing Then Return 320
        Return Math.Max(320, priceManagerProductList.ClientSize.Width - priceManagerProductList.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4)
    End Function

    Private Function CreatePriceProductCard(product As DataRow) As Control
        Dim card As New Panel With {
        .Width = GetPriceManagerProductCardWidth(),
        .Height = 104,
        .BackColor = Color.White,
        .Margin = New Padding(0, 0, 0, 10),
        .BorderStyle = BorderStyle.None
    }
        AddSubtleCardOutline(card)

        Dim brand = Convert.ToString(product("Brand Name"))
        Dim generic = Convert.ToString(product("Generic Name"))
        Dim id = Convert.ToString(product("ID"))
        Dim unit = Convert.ToString(product("Unit"))
        Dim qtyPerBox = If(product.IsNull("Qty/Box"), 0, Convert.ToInt32(product("Qty/Box")))

        Dim edit As New Button With {
        .Text = "Edit Prices",
        .Size = New Size(112, 32),
        .Location = New Point(card.Width - 128, 10),
        .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
        .BackColor = activeGreen,
        .ForeColor = Color.White,
        .FlatStyle = FlatStyle.Flat,
        .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
        .Cursor = Cursors.Hand,
        .UseVisualStyleBackColor = False
    }
        edit.FlatAppearance.BorderSize = 0
        edit.FlatAppearance.MouseOverBackColor = Color.Transparent
        edit.FlatAppearance.MouseDownBackColor = Color.Transparent

        Try
            Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
            If btnProp IsNot Nothing Then btnProp.SetValue(edit, True, Nothing)
        Catch
        End Try

        Dim isHovered As Boolean = False
        Dim isPressed As Boolean = False
        Dim buttonRadius As Single = 6.0F

        Dim updateEditRegion As Action =
        Sub()
            If edit.Width <= 1 OrElse edit.Height <= 1 Then Return
            Dim clipRect As New RectangleF(0.5F, 0.5F, edit.Width - 1.0F, edit.Height - 1.0F)
            Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, buttonRadius)
                Dim oldRegion = edit.Region
                edit.Region = New Region(path)
                oldRegion?.Dispose()
            End Using
        End Sub

        updateEditRegion()

        AddHandler edit.HandleCreated,
        Sub()
            updateEditRegion()
            edit.Invalidate()
        End Sub

        AddHandler edit.Resize,
        Sub()
            updateEditRegion()
            edit.Invalidate()
        End Sub

        AddHandler edit.MouseEnter,
        Sub()
            isHovered = True
            edit.Invalidate()
        End Sub

        AddHandler edit.MouseLeave,
        Sub()
            isHovered = False
            isPressed = False
            edit.Invalidate()
        End Sub

        AddHandler edit.MouseDown,
        Sub(sender, e)
            If e.Button = MouseButtons.Left Then
                isPressed = True
                edit.Invalidate()
            End If
        End Sub

        AddHandler edit.MouseUp,
        Sub()
            isPressed = False
            edit.Invalidate()
        End Sub

        AddHandler edit.Paint,
        Sub(sender, e)
            If edit.ClientSize.Width <= 1 OrElse edit.ClientSize.Height <= 1 Then Return

            Dim g As Graphics = e.Graphics
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
            g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

            g.Clear(card.BackColor)

            Dim fillColor As Color = If(isPressed OrElse isHovered, darkGreen, activeGreen)
            Dim drawRect As New RectangleF(1.0F, 1.0F, edit.ClientSize.Width - 2.0F, edit.ClientSize.Height - 2.0F)
            Dim safeRadius As Single = Math.Min(buttonRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

            Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                  brush As New SolidBrush(fillColor)
                g.FillPath(brush, fillPath)
            End Using

            TextRenderer.DrawText(
                g,
                edit.Text,
                edit.Font,
                edit.ClientRectangle,
                Color.White,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            )
        End Sub

        Dim title As New Label With {.Text = brand, .AutoSize = False, .AutoEllipsis = True, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(30, 55, 43)}
        title.SetBounds(12, 8, Math.Max(120, card.ClientSize.Width - 152), 20)

        Dim description As New Label With {.Text = "P" & id & " · " & generic & " " & Convert.ToString(product("Dosage")), .AutoSize = False, .AutoEllipsis = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(95, 108, 121)}
        description.SetBounds(12, 29, Math.Max(120, card.ClientSize.Width - 152), 17)

        Dim priceArea As New TableLayoutPanel With {.Location = New Point(10, 52), .Size = New Size(card.Width - 20, 42), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right, .ColumnCount = 2, .RowCount = 1, .BackColor = Color.White, .Margin = Padding.Empty}
        priceArea.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        priceArea.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))

        Dim retail = CreatePriceValuePanel("Retail Price", product("Retail Price"), "Per " & unit)
        Dim wholesale = CreatePriceValuePanel("Wholesale Price", product("Wholesale Price"), "Per box (" & qtyPerBox.ToString() & " " & unit & ")")
        priceArea.Controls.Add(retail, 0, 0)
        priceArea.Controls.Add(wholesale, 1, 0)

        card.Controls.Add(priceArea)
        card.Controls.Add(description)
        card.Controls.Add(title)
        card.Controls.Add(edit)

        AddHandler card.Resize,
        Sub(sender, e)
            ApplyRoundedRegion(card, 10)
            title.SetBounds(12, 8, Math.Max(120, card.ClientSize.Width - 152), 20)
            description.SetBounds(12, 29, Math.Max(120, card.ClientSize.Width - 152), 17)
            priceArea.Width = Math.Max(200, card.ClientSize.Width - 20)
        End Sub

        ApplyRoundedRegion(card, 10)
        AddHandler edit.Click, Sub(sender, e) EditProductPrices(product)
        Return card
    End Function

    Private Function CreatePriceValuePanel(caption As String, amount As Object, unitText As String) As Panel
        Dim panel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(244, 247, 245), .Margin = New Padding(0, 0, 8, 0)}
        AddHandler panel.Resize, Sub(sender, e) ApplyRoundedRegion(panel, 6)
        ApplyRoundedRegion(panel, 6)
        Dim price As Decimal = If(amount Is Nothing OrElse Convert.IsDBNull(amount), 0D, Convert.ToDecimal(amount))
        Dim unitLabel As New Label With {.Text = unitText, .AutoSize = False, .ForeColor = Color.FromArgb(95, 108, 121), .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleRight}
        Dim positionUnit As Action =
            Sub()
                Dim width = Math.Min(195, Math.Max(1, panel.ClientSize.Width - 108))
                unitLabel.SetBounds(Math.Max(100, panel.ClientSize.Width - width - 8), 11, width, 18)
            End Sub
        AddHandler panel.Resize, Sub(sender, e) positionUnit()
        panel.Controls.Add(unitLabel)
        panel.Controls.Add(New Label With {.Text = "₱" & price.ToString("N2", CultureInfo.CurrentCulture), .AutoSize = True, .ForeColor = Color.FromArgb(30, 55, 43), .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .Location = New Point(8, 16)})
        panel.Controls.Add(New Label With {.Text = caption, .AutoSize = True, .ForeColor = Color.FromArgb(95, 108, 121), .Font = New Font("Segoe UI", 8.0F), .Location = New Point(8, 2)})
        positionUnit()
        Return panel
    End Function

    Private Sub EditProductPrices(product As DataRow)
        Dim retailText = Convert.ToDecimal(product("Retail Price")).ToString("0.00", CultureInfo.CurrentCulture)
        Dim wholesaleText = Convert.ToDecimal(product("Wholesale Price")).ToString("0.00", CultureInfo.CurrentCulture)
        Dim originalRetail = Convert.ToDecimal(product("Retail Price"))
        Dim originalWholesale = Convert.ToDecimal(product("Wholesale Price"))
        Dim quantityPerBox = If(product.IsNull("Qty/Box"), 0D, Convert.ToDecimal(product("Qty/Box")))
        Using prompt As New Form With {.Text = "Edit Prices", .StartPosition = FormStartPosition.CenterParent, .FormBorderStyle = FormBorderStyle.None, .ControlBox = False, .ClientSize = New Size(420, 250), .MinimizeBox = False, .MaximizeBox = False, .BackColor = Color.White}
            AddBlackDialogBorder(prompt)
            prompt.Controls.Add(New Label With {.Text = Convert.ToString(product("Brand Name")), .AutoSize = True, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(18, 16)})
            prompt.Controls.Add(New Label With {.Text = "Retail price per " & Convert.ToString(product("Unit")), .AutoSize = True, .Location = New Point(18, 58)})
            Dim retailBox As New TextBox With {.Text = retailText, .Location = New Point(18, 80), .Width = 150}
            prompt.Controls.Add(retailBox)
            prompt.Controls.Add(New Label With {.Text = "Wholesale price per box", .AutoSize = True, .Location = New Point(195, 58)})
            Dim wholesaleBox As New TextBox With {.Text = wholesaleText, .Location = New Point(195, 80), .Width = 200, .ReadOnly = True}
            prompt.Controls.Add(wholesaleBox)
            Dim autoWholesaleCheck As New CheckBox With {.Text = "Auto-calculate wholesale at 10% below box retail value", .AutoSize = True, .Checked = True, .Location = New Point(18, 118), .ForeColor = Color.FromArgb(65, 80, 70)}
            prompt.Controls.Add(autoWholesaleCheck)
            Dim boxQuantityNote As New Label With {.Text = "Box quantity: " & quantityPerBox.ToString("0.##", CultureInfo.CurrentCulture) & " " & Convert.ToString(product("Unit")), .AutoSize = True, .ForeColor = Color.Gray, .Location = New Point(18, 146)}
            prompt.Controls.Add(boxQuantityNote)

            Dim saveButton As New Button With {
            .Text = "Save",
            .Location = New Point(230, 194),
            .Size = New Size(78, 34),
            .DialogResult = DialogResult.None,
            .BackColor = activeGreen,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False
        }
            saveButton.FlatAppearance.BorderSize = 0
            saveButton.FlatAppearance.MouseOverBackColor = Color.Transparent
            saveButton.FlatAppearance.MouseDownBackColor = Color.Transparent

            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(saveButton, True, Nothing)
            Catch
            End Try

            Dim saveHovered As Boolean = False
            Dim savePressed As Boolean = False
            Dim saveRadius As Single = 6.5F

            Dim updateSaveRegion As Action =
            Sub()
                If saveButton.Width <= 1 OrElse saveButton.Height <= 1 Then Return
                Dim clipRect As New RectangleF(0.0F, 0.0F, saveButton.Width, saveButton.Height)
                Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, saveRadius)
                    Dim oldRegion = saveButton.Region
                    saveButton.Region = New Region(path)
                    oldRegion?.Dispose()
                End Using
            End Sub

            updateSaveRegion()

            AddHandler saveButton.HandleCreated,
            Sub()
                updateSaveRegion()
                saveButton.Invalidate()
            End Sub

            AddHandler saveButton.Resize,
            Sub()
                updateSaveRegion()
                saveButton.Invalidate()
            End Sub

            AddHandler saveButton.MouseEnter,
            Sub()
                saveHovered = True
                saveButton.Invalidate()
            End Sub

            AddHandler saveButton.MouseLeave,
            Sub()
                saveHovered = False
                savePressed = False
                saveButton.Invalidate()
            End Sub

            AddHandler saveButton.MouseDown,
            Sub(sender, e)
                If e.Button = MouseButtons.Left Then
                    savePressed = True
                    saveButton.Invalidate()
                End If
            End Sub

            AddHandler saveButton.MouseUp,
            Sub()
                savePressed = False
                saveButton.Invalidate()
            End Sub

            AddHandler saveButton.Paint,
            Sub(sender, e)
                If saveButton.ClientSize.Width <= 1 OrElse saveButton.ClientSize.Height <= 1 Then Return

                Dim g As Graphics = e.Graphics
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
                g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
                g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

                g.Clear(prompt.BackColor)

                Dim fillColor As Color = If(savePressed OrElse saveHovered, darkGreen, activeGreen)
                Dim drawRect As New RectangleF(1.0F, 1.0F, saveButton.ClientSize.Width - 2.0F, saveButton.ClientSize.Height - 2.0F)
                Dim safeRadius As Single = Math.Min(saveRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

                Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
                      brush As New SolidBrush(fillColor),
                      edgePen As New Pen(fillColor, 1.0F)
                    edgePen.LineJoin = Drawing2D.LineJoin.Round
                    g.FillPath(brush, fillPath)
                    g.DrawPath(edgePen, fillPath)
                End Using

                TextRenderer.DrawText(
                    g,
                    saveButton.Text,
                    saveButton.Font,
                    saveButton.ClientRectangle,
                    Color.White,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
                )
            End Sub

            Dim cancelButton As New Button With {.Text = "Cancel", .Location = New Point(318, 194), .Size = New Size(78, 34), .DialogResult = DialogResult.Cancel}
            prompt.Controls.Add(saveButton)
            prompt.Controls.Add(cancelButton)
            prompt.CancelButton = cancelButton
            Dim updateAutoWholesale As Action =
            Sub()
                If Not autoWholesaleCheck.Checked Then Return
                Dim retailPrice As Decimal
                If Decimal.TryParse(retailBox.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, retailPrice) AndAlso retailPrice >= 0D Then
                    Dim calculated = Decimal.Round(retailPrice * quantityPerBox * 0.9D, 2, MidpointRounding.AwayFromZero)
                    wholesaleBox.Text = calculated.ToString("0.00", CultureInfo.CurrentCulture)
                End If
            End Sub
            AddHandler retailBox.TextChanged, Sub(sender, e) updateAutoWholesale()
            updateAutoWholesale()
            AddHandler autoWholesaleCheck.CheckedChanged,
            Sub(sender, e)
                wholesaleBox.ReadOnly = autoWholesaleCheck.Checked
                If autoWholesaleCheck.Checked Then
                    updateAutoWholesale()
                Else
                    ' Turning auto-calculate off restores the saved wholesale price as the manual starting point.
                    wholesaleBox.Text = originalWholesale.ToString("0.00", CultureInfo.CurrentCulture)
                End If
            End Sub
            AddHandler saveButton.Click,
                Sub(sender, e)
                    Dim retailPrice As Decimal
                    Dim wholesalePrice As Decimal
                    If Not Decimal.TryParse(retailBox.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, retailPrice) OrElse retailPrice < 0D OrElse
                       Not Decimal.TryParse(wholesaleBox.Text, NumberStyles.Currency, CultureInfo.CurrentCulture, wholesalePrice) OrElse wholesalePrice < 0D Then
                        ThemedMessageBox.Show("Enter valid non-negative prices.", "Invalid price", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End If
                    Dim pricesChanged = retailPrice <> originalRetail OrElse wholesalePrice <> originalWholesale
                    If Not pricesChanged Then
                        prompt.DialogResult = DialogResult.OK
                        prompt.Close()
                        Return
                    End If

                    If Not ConfirmPriceChange(prompt,
                                          Convert.ToString(product("Brand Name")),
                                          Convert.ToString(product("Unit")),
                                          originalRetail, retailPrice,
                                          originalWholesale, wholesalePrice) Then Return

                    Try
                        Using connection = GetConnection()
                            connection.Open()
                            Const query As String = "UPDATE product SET retail_price = @retail, wholesale_price_per_box = @wholesale WHERE product_ID = @id"
                            Using command As New MySqlCommand(query, connection)
                                command.Parameters.AddWithValue("@retail", retailPrice)
                                command.Parameters.AddWithValue("@wholesale", wholesalePrice)
                                command.Parameters.AddWithValue("@id", Convert.ToInt32(product("ID")))
                                command.ExecuteNonQuery()
                            End Using

                            Const verifyQuery As String = "SELECT retail_price, wholesale_price_per_box FROM product WHERE product_ID = @id"
                            Using verifyCommand As New MySqlCommand(verifyQuery, connection)
                                verifyCommand.Parameters.AddWithValue("@id", Convert.ToInt32(product("ID")))
                                Using reader = verifyCommand.ExecuteReader()
                                    If Not reader.Read() Then Throw New InvalidOperationException("The product was not found in the connected database.")
                                    Dim savedRetail = reader.GetDecimal("retail_price")
                                    Dim savedWholesale = reader.GetDecimal("wholesale_price_per_box")
                                    If savedRetail <> retailPrice OrElse savedWholesale <> wholesalePrice Then
                                        Throw New InvalidOperationException("The database values did not match the prices you entered.")
                                    End If
                                    retailPrice = savedRetail
                                    wholesalePrice = savedWholesale
                                End Using
                            End Using
                        End Using
                        product("Retail Price") = retailPrice
                        product("Wholesale Price") = wholesalePrice
                        prompt.DialogResult = DialogResult.OK
                        prompt.Close()
                    Catch ex As Exception
                        ThemedMessageBox.Show("Could not update prices. " & ex.Message, "Price update failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End Sub
            ThemedDialogStyler.Apply(prompt)
            If prompt.ShowDialog(Me) = DialogResult.OK Then RenderPriceManagerProducts()
        End Using
    End Sub

    Private Function ConfirmPriceChange(owner As IWin32Window,
                                        brandName As String,
                                        unit As String,
                                        currentRetail As Decimal,
                                        newRetail As Decimal,
                                        currentWholesale As Decimal,
                                        newWholesale As Decimal) As Boolean
        Using confirmation As New Form With {
            .Text = "Confirm Price Change",
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.None,
            .ControlBox = False,
            .ClientSize = New Size(440, 250),
            .MinimizeBox = False,
            .MaximizeBox = False,
            .ShowInTaskbar = False,
            .BackColor = Color.White
        }
            AddBlackDialogBorder(confirmation)
            confirmation.Controls.Add(New Label With {.Text = "Save these prices for " & brandName & "?", .AutoSize = True, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(20, 18)})
            confirmation.Controls.Add(New Label With {.Text = "Retail price per " & unit, .AutoSize = True, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Location = New Point(20, 64)})
            confirmation.Controls.Add(New Label With {.Text = "Current: ₱" & currentRetail.ToString("N2", CultureInfo.CurrentCulture) & "     New: ₱" & newRetail.ToString("N2", CultureInfo.CurrentCulture), .AutoSize = True, .Location = New Point(20, 88)})
            confirmation.Controls.Add(New Label With {.Text = "Wholesale price per box", .AutoSize = True, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Location = New Point(20, 124)})
            confirmation.Controls.Add(New Label With {.Text = "Current: ₱" & currentWholesale.ToString("N2", CultureInfo.CurrentCulture) & "     New: ₱" & newWholesale.ToString("N2", CultureInfo.CurrentCulture), .AutoSize = True, .Location = New Point(20, 148)})
            Dim confirmButton As New Button With {.Text = "Confirm", .Location = New Point(244, 196), .Size = New Size(82, 34), .DialogResult = DialogResult.Yes, .BackColor = activeGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat}
            Dim cancelButton As New Button With {.Text = "Cancel", .Location = New Point(336, 196), .Size = New Size(82, 34), .DialogResult = DialogResult.Cancel}
            confirmation.Controls.Add(confirmButton)
            confirmation.Controls.Add(cancelButton)
            confirmation.AcceptButton = confirmButton
            confirmation.CancelButton = cancelButton
            ThemedDialogStyler.Apply(confirmation)
            Return confirmation.ShowDialog(owner) = DialogResult.Yes
        End Using
    End Function

    Private Sub AddBlackDialogBorder(dialog As Form)
        AddHandler dialog.Paint,
            Sub(sender, e)
                If dialog.ClientSize.Width < 2 OrElse dialog.ClientSize.Height < 2 Then Return
                Using borderPen As New Pen(Color.FromArgb(211, 226, 218), 1.0F)
                    e.Graphics.DrawRectangle(borderPen, 0, 0, dialog.ClientSize.Width - 1, dialog.ClientSize.Height - 1)
                End Using
            End Sub
    End Sub

    Private Sub bodyPanel_Paint(sender As Object, e As PaintEventArgs) Handles bodyPanel.Paint

    End Sub


    Private Class ProductDetailsWindow
        Inherits Form

        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.ResizeRedraw, True)
            Me.UpdateStyles()
        End Sub

        Protected Overrides ReadOnly Property CreateParams As CreateParams
            Get
                Dim parameters = MyBase.CreateParams
                parameters.ClassStyle = parameters.ClassStyle And Not &H20000
                Return parameters
            End Get
        End Property

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias

            Using borderPen As New Pen(Color.FromArgb(90, 100, 95), 1.0F)
                e.Graphics.DrawRectangle(
                    borderPen,
                    0, 0,
                    Me.ClientSize.Width - 1,
                    Me.ClientSize.Height - 1
                )
            End Using
        End Sub
    End Class

    Private Sub PharName_Click(sender As Object, e As EventArgs)

    End Sub

    Private Sub card2Value_Click(sender As Object, e As EventArgs) Handles card2Value.Click

    End Sub

    Private Sub ShowEmployeeSalesReport()
        activeReportRefreshAction = AddressOf LoadEmpSalesReportRows
        activeReportChangeMask = SyncChangeMask.Sales Or SyncChangeMask.Users Or SyncChangeMask.Reconnected
        reportsView.Controls.Clear()
        reportsView.Padding = New Padding(14)
        reportsView.BackColor = lightGray

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 190))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12)}
        AddHandler header.Paint, Sub(sender, e)
                                     Using brush As New LinearGradientBrush(header.ClientRectangle, Color.White, Color.FromArgb(214, 246, 230), 0.0F)
                                         e.Graphics.FillRectangle(brush, header.ClientRectangle)
                                     End Using
                                 End Sub
        header.Controls.Add(New Label With {.Text = "Employee Sales Report", .AutoSize = True, .Font = New Font("Segoe UI", 17.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .Location = New Point(76, 18)})
        header.Controls.Add(New Label With {.Text = "Generated: " & DateTime.Now.ToString("MMMM dd, yyyy, h:mm tt", CultureInfo.CurrentCulture) & "  |  By: " & CurrentFullName, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(90, 105, 125), .Location = New Point(78, 51)})

        Dim backButton As New Button With {.Text = String.Empty, .Size = New Size(42, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Left, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        backButton.Location = New Point(18, 18)
        StyleReportBackButton(backButton)
        AddHandler backButton.Click, Sub(sender, e) InitializeReportsUi()
        header.Controls.Add(backButton)

        Dim printReportButton As New Button With {.Text = "▣  Print Report", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        printReportButton.FlatAppearance.BorderSize = 0
        StyleReportActionButton(printReportButton)
        printReportButton.Location = New Point(header.ClientSize.Width - printReportButton.Width - 18, 18)
        AddHandler header.Resize, Sub(sender, e) printReportButton.Left = header.ClientSize.Width - printReportButton.Width - 18
        AddHandler printReportButton.Click, AddressOf PrintEmployeeSalesReport
        header.Controls.Add(printReportButton)

        empSalesReportPeriodButtons.Clear()
        AddSalesReportButtonGroup(header, {"Daily", "Monthly", "Yearly"}, empSalesReportPeriodButtons, 76, 88, AddressOf SelectEmpSalesReportPeriod, 100, 38)
        For Each kvp In empSalesReportPeriodButtons
            ApplySmoothSalesFilterButtonStyle(kvp.Value, header, 8.5F)
        Next
        UpdateEmpSalesReportButtonStyles()

        Dim body As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = lightGray, .Margin = New Padding(0)}
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 270))
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        empSalesReportFilterPanel = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(14), .Margin = New Padding(0, 0, 12, 0)}
        AddHandler empSalesReportFilterPanel.Resize, Sub(sender, e) ApplyRoundedRegion(empSalesReportFilterPanel, 16)

        Dim reportPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(8), .Margin = New Padding(0)}
        AddHandler reportPanel.Resize, Sub(sender, e) ApplyRoundedRegion(reportPanel, 16)
        salesReportGrid = New DataGridView With {
            .Dock = DockStyle.Fill,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .RowHeadersVisible = False,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .GridColor = Color.FromArgb(225, 235, 230),
            .EnableHeadersVisualStyles = False,
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            .ColumnHeadersHeight = 42,
            .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        }
        salesReportGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 245, 235)
        salesReportGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(25, 55, 45)
        salesReportGrid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        salesReportGrid.ColumnHeadersDefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        salesReportGrid.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        salesReportGrid.DefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        salesReportGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 245, 230)
        salesReportGrid.DefaultCellStyle.SelectionForeColor = Color.Black
        salesReportGrid.RowTemplate.Height = 40

        empSalesReportTotalLabel = New Label With {.Text = "TOTAL SALES: ₱0.00", .Dock = DockStyle.Bottom, .Height = 46, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .BackColor = Color.FromArgb(225, 245, 235), .TextAlign = ContentAlignment.MiddleRight, .Padding = New Padding(0, 0, 18, 0)}
        Dim detailsLabel As New Label With {.Text = "▤  Employee Sales Details", .Dock = DockStyle.Top, .Height = 42, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(25, 40, 55), .Padding = New Padding(12, 10, 0, 0)}

        reportPanel.Controls.Add(salesReportGrid)
        reportPanel.Controls.Add(empSalesReportTotalLabel)
        reportPanel.Controls.Add(detailsLabel)
        empSalesReportEmptyState = CreateReportEmptyState(salesReportGrid, "No employee sales found", "Try selecting a different date or period.")

        body.Controls.Add(empSalesReportFilterPanel, 0, 0)
        body.Controls.Add(reportPanel, 1, 0)
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(body, 0, 1)
        reportsView.Controls.Add(layout)

        ConfigureEmpSalesReportFilters()
        AddHandler header.Resize, Sub(sender, e) ApplyRoundedRegion(header, 16)
        ApplyRoundedRegion(header, 16)
        PositionReportEmptyState(salesReportGrid, empSalesReportEmptyState)
    End Sub

    Private Sub SelectEmpSalesReportPeriod(period As String)
        If String.Equals(empSalesReportPeriod, period, StringComparison.OrdinalIgnoreCase) Then Return
        empSalesReportPeriod = period
        UpdateEmpSalesReportButtonStyles()
        ConfigureEmpSalesReportFilters()
    End Sub

    Private Sub UpdateEmpSalesReportButtonStyles()
        For Each pair In empSalesReportPeriodButtons
            Dim isSelected = String.Equals(pair.Key, empSalesReportPeriod, StringComparison.OrdinalIgnoreCase)
            pair.Value.BackColor = If(isSelected, darkGreen, Color.FromArgb(235, 246, 240))
            pair.Value.ForeColor = If(isSelected, Color.White, darkGreen)
            pair.Value.FlatAppearance.BorderSize = 0
            pair.Value.FlatAppearance.MouseOverBackColor = If(isSelected, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
    End Sub

    Private Sub ConfigureEmpSalesReportFilters()
        If empSalesReportFilterPanel Is Nothing Then Return
        empSalesReportFilterPanel.Controls.Clear()
        empSalesReportDatePicker = Nothing
        empSalesReportMonthCombo = Nothing
        empSalesReportYearCombo = Nothing
        Dim period = empSalesReportPeriod

        empSalesReportFilterPanel.Controls.Add(New Label With {.Text = "▼  " & If(String.Equals(period, "Daily", StringComparison.Ordinal), "Filter by date", "Filter by " & period.ToLowerInvariant()), .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(14, 14)})

        If String.Equals(period, "Daily", StringComparison.Ordinal) Then
            empSalesReportFilterPanel.Controls.Add(New Label With {.Text = "Date", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 90, 115), .Location = New Point(14, 60)})
            empSalesReportDatePicker = New DateTimePicker With {
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "MMMM dd, yyyy",
                .MinDate = New DateTime(2020, 1, 1),
                .MaxDate = Date.Today.AddYears(2),
                .Value = Date.Today,
                .Location = New Point(14, 84),
                .Width = Math.Max(190, empSalesReportFilterPanel.ClientSize.Width - 28),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .Font = New Font("Segoe UI", 10.0F)
            }
            empSalesReportFilterPanel.Controls.Add(empSalesReportDatePicker)
        ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
            empSalesReportMonthCombo = AddEmpFilterCombo("Month", AllMonthNames, Date.Today.ToString("MMMM", CultureInfo.InvariantCulture), 60)
            empSalesReportYearCombo = AddEmpFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 145)
        Else
            empSalesReportYearCombo = AddEmpFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 60)
        End If

        If empSalesReportDatePicker IsNot Nothing Then AddHandler empSalesReportDatePicker.ValueChanged, Sub(sender, e) LoadEmpSalesReportRows()
        If empSalesReportMonthCombo IsNot Nothing Then AddHandler empSalesReportMonthCombo.SelectedIndexChanged, Sub(sender, e) LoadEmpSalesReportRows()
        If empSalesReportYearCombo IsNot Nothing Then AddHandler empSalesReportYearCombo.SelectedIndexChanged, Sub(sender, e) LoadEmpSalesReportRows()
        LoadEmpSalesReportRows()
    End Sub

    Private Function AddEmpFilterCombo(labelText As String, items As String(), selected As String, top As Integer) As ComboBox
        empSalesReportFilterPanel.Controls.Add(New Label With {.Text = labelText, .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, top)})
        Dim combo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, top + 20), .Width = 190}
        combo.Items.AddRange(items.Cast(Of Object)().ToArray())
        combo.SelectedItem = selected
        empSalesReportFilterPanel.Controls.Add(combo)
        Return combo
    End Function

    Private Function AddExpFilterCombo(labelText As String, items As String(), selected As String, top As Integer) As ComboBox
        expReportFilterPanel.Controls.Add(New Label With {.Text = labelText, .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, top)})
        Dim combo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, top + 20), .Width = 190}
        combo.Items.AddRange(items.Cast(Of Object)().ToArray())
        combo.SelectedItem = selected
        expReportFilterPanel.Controls.Add(combo)
        Return combo
    End Function

    Private Sub LoadEmpSalesReportRows()
        If salesReportGrid Is Nothing Then Return
        Try
            Dim period = empSalesReportPeriod
            Dim year As Integer = Date.Today.Year
            If Not String.Equals(period, "Daily", StringComparison.Ordinal) Then
                If empSalesReportYearCombo Is Nothing OrElse empSalesReportYearCombo.SelectedItem Is Nothing Then Return
                year = Integer.Parse(Convert.ToString(empSalesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
            End If
            Dim startDate As DateTime
            Dim endDate As DateTime

            If String.Equals(period, "Daily", StringComparison.Ordinal) Then
                If empSalesReportDatePicker Is Nothing Then Return
                startDate = empSalesReportDatePicker.Value.Date
                endDate = startDate.AddDays(1)
            ElseIf String.Equals(period, "Yearly", StringComparison.Ordinal) Then
                startDate = New DateTime(year, 1, 1)
                endDate = startDate.AddYears(1)
            Else
                If empSalesReportMonthCombo Is Nothing OrElse empSalesReportMonthCombo.SelectedItem Is Nothing Then Return
                Dim month = DateTime.ParseExact(Convert.ToString(empSalesReportMonthCombo.SelectedItem), "MMMM", CultureInfo.InvariantCulture).Month
                startDate = New DateTime(year, month, 1)
                endDate = startDate.AddMonths(1)
            End If

            Dim repo As New SalesRepository()
            Dim rows = repo.GetEmployeeSalesReport(startDate, endDate)
            ' CHANGE: Format the transaction table columns to match the reference layout.
            salesReportGrid.DataSource = rows
            UpdateReportEmptyState(salesReportGrid, empSalesReportEmptyState)
            If salesReportGrid.Columns.Contains("Total Sales Revenue") Then
                salesReportGrid.Columns("Total Sales Revenue").DefaultCellStyle.Format = "₱#,##0.00"
            End If

            Dim total As Decimal = rows.AsEnumerable().Sum(Function(row) If(row.IsNull("Total Sales Revenue"), 0D, Convert.ToDecimal(row("Total Sales Revenue"))))
            empSalesReportTotalLabel.Text = "TOTAL SALES: ₱" & total.ToString("N2", CultureInfo.CurrentCulture)
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load the employee sales report. " & ex.Message, "Sales Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub PrintEmployeeSalesReport(sender As Object, e As EventArgs)
        Try
            If salesReportGrid Is Nothing Then Return
            Dim rows = TryCast(salesReportGrid.DataSource, DataTable)
            If rows Is Nothing Then Return

            Dim period = empSalesReportPeriod
            Dim title = period & " Employee Sales Report"
            Dim destinationFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "employee_sales_report", period.ToLowerInvariant())
            Dim fileSuffix As String
            Dim periodCaption As String

            If String.Equals(period, "Daily", StringComparison.Ordinal) Then
                Dim saleDate = empSalesReportDatePicker.Value.Date
                fileSuffix = saleDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                periodCaption = saleDate.ToString("MMMM dd, yyyy", CultureInfo.CurrentCulture)
            ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
                Dim year = Integer.Parse(Convert.ToString(empSalesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
                Dim month = DateTime.ParseExact(Convert.ToString(empSalesReportMonthCombo.SelectedItem), "MMMM", CultureInfo.InvariantCulture).Month
                Dim saleDate = New DateTime(year, month, 1)
                destinationFolder = Path.Combine(destinationFolder, year.ToString(CultureInfo.InvariantCulture), saleDate.ToString("MMMM", CultureInfo.InvariantCulture))
                fileSuffix = saleDate.ToString("MMMM_yyyy", CultureInfo.InvariantCulture)
                periodCaption = saleDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture)
            Else
                Dim year = Integer.Parse(Convert.ToString(empSalesReportYearCombo.SelectedItem), CultureInfo.InvariantCulture)
                destinationFolder = Path.Combine(destinationFolder, year.ToString(CultureInfo.InvariantCulture))
                fileSuffix = year.ToString(CultureInfo.InvariantCulture)
                periodCaption = year.ToString(CultureInfo.InvariantCulture)
            End If

            Dim total = rows.AsEnumerable().Sum(Function(row) If(row.IsNull("Total Sales Revenue"), 0D, Convert.ToDecimal(row("Total Sales Revenue"))))
            Dim totalTransactions = rows.AsEnumerable().Sum(Function(row) If(row.IsNull("Total Transactions"), 0, Convert.ToInt32(row("Total Transactions"))))

            Dim lines As New List(Of String) From {
                "CABRERA'S DRUGSTORE AND MEDICAL SUPPLIES",
                title,
                "@META|Report Period: " & periodCaption,
                "@META|Generated: " & DateTime.Now.ToString("MMMM dd, yyyy h:mm tt", CultureInfo.CurrentCulture) & "|Prepared by: " & CurrentFullName,
                "@SECTION|EMPLOYEE SALES SUMMARY",
                "@SUMMARY|Active Cashiers|" & rows.Rows.Count.ToString(CultureInfo.InvariantCulture) & "|Total Transactions|" & totalTransactions.ToString(CultureInfo.InvariantCulture),
                "@TOTAL|TOTAL REVENUE|PHP " & total.ToString("N2", CultureInfo.InvariantCulture),
                "@SECTION|EMPLOYEE BREAKDOWN",
                "@TABLE|EMPLOYEE NAME|ROLE|TOTAL TRANSACTIONS|TOTAL SALES REVENUE"
            }

            For Each row As DataRow In rows.Rows
                lines.Add(String.Join("|", {
                    "@TABLE",
                    Convert.ToString(row("Employee Name")),
                    Convert.ToString(row("Role")),
                    Convert.ToString(row("Total Transactions"), CultureInfo.InvariantCulture),
                    "PHP " & Convert.ToDecimal(row("Total Sales Revenue")).ToString("N2", CultureInfo.InvariantCulture)
                }))
            Next

            If rows.Rows.Count = 0 Then lines.Add("@NOTE|No transactions were recorded for this period.")

            Directory.CreateDirectory(destinationFolder)
            Dim outputPath = Path.Combine(destinationFolder, "employee_sales_" & fileSuffix & ".pdf")
            Staff.CreateReportPdf(outputPath, lines)
            Process.Start(New ProcessStartInfo(outputPath) With {.UseShellExecute = True})
        Catch ex As Exception
            ThemedMessageBox.Show("Unable to create or open the employee sales report PDF. " & ex.Message, "Print Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ShowExpenseReport()
        activeReportRefreshAction = AddressOf LoadExpenseReportRows
        activeReportChangeMask = SyncChangeMask.Expenses Or SyncChangeMask.Users Or SyncChangeMask.Reconnected
        reportsView.Controls.Clear()
        reportsView.Padding = New Padding(14)
        reportsView.BackColor = lightGray

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 190))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12)}
        AddHandler header.Paint, Sub(sender, e)
                                     Using brush As New LinearGradientBrush(header.ClientRectangle, Color.White, Color.FromArgb(214, 246, 230), 0.0F)
                                         e.Graphics.FillRectangle(brush, header.ClientRectangle)
                                     End Using
                                 End Sub
        header.Controls.Add(New Label With {.Text = "Financial Expense Report", .AutoSize = True, .Font = New Font("Segoe UI", 17.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .Location = New Point(76, 18)})
        header.Controls.Add(New Label With {.Text = "Generated: " & DateTime.Now.ToString("MMMM dd, yyyy, h:mm tt", Globalization.CultureInfo.CurrentCulture) & "  |  By: " & CurrentFullName, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(90, 105, 125), .Location = New Point(78, 51)})

        Dim backButton As New Button With {.Text = String.Empty, .Size = New Size(42, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Left, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        backButton.Location = New Point(18, 18)
        StyleReportBackButton(backButton)
        AddHandler backButton.Click, Sub(sender, e) InitializeReportsUi()

        Dim addExpenseBtn As New Button With {.Text = "+  Add Expense", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        addExpenseBtn.FlatAppearance.BorderSize = 0
        StyleReportActionButton(addExpenseBtn)
        addExpenseBtn.Location = New Point(header.ClientSize.Width - addExpenseBtn.Width - 18, 18)
        AddHandler header.Resize, Sub(sender, e) addExpenseBtn.Left = header.ClientSize.Width - addExpenseBtn.Width - 18
        AddHandler addExpenseBtn.Click, AddressOf ShowAddExpenseModal

        Dim printExpBtn As New Button With {.Text = "▣  Print Report", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = activeGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        printExpBtn.FlatAppearance.BorderSize = 0
        StyleReportActionButton(printExpBtn)
        printExpBtn.Location = New Point(addExpenseBtn.Left - printExpBtn.Width - 10, 18)
        AddHandler header.Resize, Sub(sender, e) printExpBtn.Left = addExpenseBtn.Left - printExpBtn.Width - 10
        AddHandler printExpBtn.Click, Sub(sender, e) ExportAdminGridToPdf(dgvExpenses, expReportPeriod & " Financial Expense Report", expReportTotalLabel.Text, "expense_report")

        header.Controls.Add(backButton)
        header.Controls.Add(addExpenseBtn)
        header.Controls.Add(printExpBtn)

        expReportPeriodButtons.Clear()
        AddSalesReportButtonGroup(header, {"Daily", "Monthly", "Yearly"}, expReportPeriodButtons, 76, 88, AddressOf SelectExpReportPeriod, 100, 38)
        For Each kvp In expReportPeriodButtons
            ApplySmoothSalesFilterButtonStyle(kvp.Value, header, 8.5F)
        Next
        UpdateExpReportButtonStyles()

        Dim body As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = lightGray, .Margin = New Padding(0)}
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 270))
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        expReportFilterPanel = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(14), .Margin = New Padding(0, 0, 12, 0)}
        AddHandler expReportFilterPanel.Resize, Sub(sender, e) ApplyRoundedRegion(expReportFilterPanel, 16)

        Dim reportPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(8), .Margin = New Padding(0)}
        AddHandler reportPanel.Resize, Sub(sender, e) ApplyRoundedRegion(reportPanel, 16)
        dgvExpenses = New DataGridView With {
    .Dock = DockStyle.Fill,
    .ReadOnly = True,
    .AllowUserToAddRows = False,
    .AllowUserToDeleteRows = False,
    .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
    .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
    .RowHeadersVisible = False,
    .BackgroundColor = Color.White,
    .BorderStyle = BorderStyle.None,
    .GridColor = Color.FromArgb(225, 235, 230),
    .EnableHeadersVisualStyles = False,
    .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
    .ColumnHeadersHeight = 42,
    .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
}
        dgvExpenses.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 245, 235)
        dgvExpenses.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(25, 55, 45)
        dgvExpenses.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        dgvExpenses.ColumnHeadersDefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        dgvExpenses.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        dgvExpenses.DefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        dgvExpenses.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 245, 230)
        dgvExpenses.DefaultCellStyle.SelectionForeColor = Color.Black
        dgvExpenses.RowTemplate.Height = 40

        expReportTotalLabel = New Label With {.Text = "TOTAL EXPENSES: ₱0.00", .Dock = DockStyle.Bottom, .Height = 46, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .BackColor = Color.FromArgb(225, 245, 235), .TextAlign = ContentAlignment.MiddleRight, .Padding = New Padding(0, 0, 18, 0)}
        Dim detailsLabel As New Label With {.Text = "▤  Expense Details", .Dock = DockStyle.Top, .Height = 42, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(25, 40, 55), .Padding = New Padding(12, 10, 0, 0)}

        reportPanel.Controls.Add(dgvExpenses)
        reportPanel.Controls.Add(expReportTotalLabel)
        reportPanel.Controls.Add(detailsLabel)
        expReportEmptyState = CreateReportEmptyState(dgvExpenses, "No expenses found", "Try selecting a different date or period.")

        body.Controls.Add(expReportFilterPanel, 0, 0)
        body.Controls.Add(reportPanel, 1, 0)
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(body, 0, 1)
        reportsView.Controls.Add(layout)

        ConfigureExpReportFilters()
        AddHandler header.Resize, Sub(sender, e) ApplyRoundedRegion(header, 16)
        ApplyRoundedRegion(header, 16)
        PositionReportEmptyState(dgvExpenses, expReportEmptyState)
    End Sub

    ' --- Expense Report Filter Logic ---
    Private Sub SelectExpReportPeriod(period As String)
        If String.Equals(expReportPeriod, period, StringComparison.OrdinalIgnoreCase) Then Return
        expReportPeriod = period
        UpdateExpReportButtonStyles()
        ConfigureExpReportFilters()
    End Sub

    Private Sub UpdateExpReportButtonStyles()
        For Each pair In expReportPeriodButtons
            Dim isSelected = String.Equals(pair.Key, expReportPeriod, StringComparison.OrdinalIgnoreCase)
            pair.Value.BackColor = If(isSelected, darkGreen, Color.FromArgb(235, 246, 240))
            pair.Value.ForeColor = If(isSelected, Color.White, darkGreen)
            pair.Value.FlatAppearance.BorderSize = 0
            pair.Value.FlatAppearance.MouseOverBackColor = If(isSelected, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
    End Sub

    Private Sub ConfigureExpReportFilters()
        If expReportFilterPanel Is Nothing Then Return
        expReportFilterPanel.Controls.Clear()
        expReportDatePicker = Nothing
        expReportMonthCombo = Nothing
        expReportYearCombo = Nothing
        Dim period = expReportPeriod

        expReportFilterPanel.Controls.Add(New Label With {.Text = "▼  " & If(String.Equals(period, "Daily", StringComparison.Ordinal), "Filter by date", "Filter by " & period.ToLowerInvariant()), .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(14, 14)})

        If String.Equals(period, "Daily", StringComparison.Ordinal) Then
            expReportFilterPanel.Controls.Add(New Label With {.Text = "Date", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 90, 115), .Location = New Point(14, 60)})
            expReportDatePicker = New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = "MMMM dd, yyyy", .MinDate = New DateTime(2020, 1, 1), .MaxDate = Date.Today.AddYears(2), .Value = Date.Today, .Location = New Point(14, 84), .Width = Math.Max(190, expReportFilterPanel.ClientSize.Width - 28), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right, .Font = New Font("Segoe UI", 10.0F)}
            expReportFilterPanel.Controls.Add(expReportDatePicker)
            AddHandler expReportDatePicker.ValueChanged, Sub(sender, e) LoadExpenseReportRows()
        ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
            expReportMonthCombo = AddExpFilterCombo("Month", AllMonthNames, Date.Today.ToString("MMMM", CultureInfo.InvariantCulture), 60)
            expReportYearCombo = AddExpFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 145)
            AddHandler expReportMonthCombo.SelectedIndexChanged, Sub(sender, e) LoadExpenseReportRows()
            AddHandler expReportYearCombo.SelectedIndexChanged, Sub(sender, e) LoadExpenseReportRows()
        Else
            expReportYearCombo = AddExpFilterCombo("Year", AllYearOptions, Date.Today.Year.ToString(CultureInfo.InvariantCulture), 60)
            AddHandler expReportYearCombo.SelectedIndexChanged, Sub(sender, e) LoadExpenseReportRows()
        End If

        LoadExpenseReportRows()
    End Sub

    Private Sub LoadExpenseReportRows()
        If dgvExpenses Is Nothing Then Return
        Try
            Dim startDate As DateTime
            Dim endDate As DateTime
            Dim yr As Integer = Date.Today.Year
            If Not String.Equals(expReportPeriod, "Daily", StringComparison.OrdinalIgnoreCase) AndAlso expReportYearCombo IsNot Nothing AndAlso expReportYearCombo.SelectedItem IsNot Nothing Then
                Integer.TryParse(Convert.ToString(expReportYearCombo.SelectedItem), yr)
            End If

            If String.Equals(expReportPeriod, "Daily", StringComparison.OrdinalIgnoreCase) Then
                startDate = If(expReportDatePicker IsNot Nothing, expReportDatePicker.Value.Date, Date.Today)
                endDate = startDate.AddDays(1)
            ElseIf String.Equals(expReportPeriod, "Yearly", StringComparison.OrdinalIgnoreCase) Then
                startDate = New DateTime(yr, 1, 1)
                endDate = startDate.AddYears(1)
            Else
                Dim mName = If(expReportMonthCombo IsNot Nothing AndAlso expReportMonthCombo.SelectedItem IsNot Nothing, Convert.ToString(expReportMonthCombo.SelectedItem), Date.Today.ToString("MMMM", CultureInfo.InvariantCulture))
                Dim m = DateTime.ParseExact(mName, "MMMM", CultureInfo.InvariantCulture).Month
                startDate = New DateTime(yr, m, 1)
                endDate = startDate.AddMonths(1)
            End If

            Dim filteredRows = New SalesRepository().GetExpenseReport(startDate, endDate)
            dgvExpenses.DataSource = filteredRows
            UpdateReportEmptyState(dgvExpenses, expReportEmptyState)
            If dgvExpenses.Columns.Contains("Amount") Then dgvExpenses.Columns("Amount").DefaultCellStyle.Format = "₱#,##0.00"
            If dgvExpenses.Columns.Contains("Date") Then dgvExpenses.Columns("Date").DefaultCellStyle.Format = "MM/dd/yyyy"

            Dim total As Decimal = filteredRows.AsEnumerable().Sum(Function(row) If(row.IsNull("Amount"), 0D, Convert.ToDecimal(row("Amount"))))
            expReportTotalLabel.Text = "TOTAL EXPENSES: ₱" & total.ToString("N2", CultureInfo.CurrentCulture)
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load expenses. " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' --- Add Expense Modal ---
    ' --- Add Expense Modal ---
    Private Sub ShowAddExpenseModal()
        Using modal As New Form With {
            .Text = "Log Financial Expense",
            .ClientSize = New Size(450, 440),
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.None,
            .ControlBox = False,
            .MaximizeBox = False,
            .MinimizeBox = False,
            .ShowInTaskbar = False,
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F)
        }
            AddBlackDialogBorder(modal)

            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 74, .BackColor = Color.White}
            header.Controls.Add(New Label With {.Text = "Log Financial Expense", .AutoSize = True, .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(22, 14)})
            header.Controls.Add(New Label With {.Text = "Record a business expense entry", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(23, 44)})
            header.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})

            Dim body As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
            Dim dtpExpenseDate As New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = "MMMM dd, yyyy", .MinDate = New DateTime(2020, 1, 1), .MaxDate = Date.Today.AddYears(2), .Value = Date.Today, .Location = New Point(22, 34), .Width = 406, .Font = New Font("Segoe UI", 9.5F)}
            Dim cboCategory As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(22, 92), .Width = 406, .Font = New Font("Segoe UI", 9.5F), .BackColor = Color.FromArgb(243, 246, 244)}
            cboCategory.Items.AddRange({"Utilities", "Payroll", "Store Supplies", "Maintenance", "Marketing", "Logistics", "Other"})
            cboCategory.SelectedIndex = 0
            Dim numAmount As New NumericUpDown With {.DecimalPlaces = 2, .Maximum = 1000000, .Location = New Point(22, 150), .Width = 406, .Font = New Font("Segoe UI", 9.5F), .BackColor = Color.FromArgb(243, 246, 244)}
            Dim txtDesc As New TextBox With {.Multiline = True, .Location = New Point(22, 208), .Size = New Size(406, 78), .Font = New Font("Segoe UI", 9.5F), .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(243, 246, 244), .PlaceholderText = "Optional notes or receipt details..."}

            body.Controls.Add(New Label With {.Text = "Expense Date *", .AutoSize = True, .Location = New Point(22, 14), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(105, 115, 110)})
            body.Controls.Add(dtpExpenseDate)
            body.Controls.Add(New Label With {.Text = "Expense Category *", .AutoSize = True, .Location = New Point(22, 72), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(105, 115, 110)})
            body.Controls.Add(cboCategory)
            body.Controls.Add(New Label With {.Text = "Amount (₱) *", .AutoSize = True, .Location = New Point(22, 130), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(105, 115, 110)})
            body.Controls.Add(numAmount)
            body.Controls.Add(New Label With {.Text = "Description", .AutoSize = True, .Location = New Point(22, 188), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(105, 115, 110)})
            body.Controls.Add(txtDesc)

            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 62, .BackColor = Color.White}
            footer.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})
            Dim actions As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False, .Padding = New Padding(0, 12, 20, 0), .BackColor = Color.White}

            Dim btnSave As New Button With {
                .Text = "Save Expense",
                .BackColor = darkGreen,
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .Size = New Size(130, 36),
                .Cursor = Cursors.Hand,
                .UseVisualStyleBackColor = False
            }
            btnSave.FlatAppearance.BorderSize = 0
            btnSave.FlatAppearance.MouseOverBackColor = Color.Transparent
            btnSave.FlatAppearance.MouseDownBackColor = Color.Transparent

            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(btnSave, True, Nothing)
            Catch
            End Try

            Dim saveExpHovered As Boolean = False
            Dim saveExpPressed As Boolean = False
            Dim saveExpRadius As Single = 8.0F

            Dim updateBtnSaveExpenseRegion As Action =
    Sub()
        If btnSave.Width <= 1 OrElse btnSave.Height <= 1 Then Return
        Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btnSave.Width), CSng(btnSave.Height))
        Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, saveExpRadius + 1.0F)
            Dim oldRegion = btnSave.Region
            btnSave.Region = New Region(path)
            oldRegion?.Dispose()
        End Using
    End Sub

            updateBtnSaveExpenseRegion()

            AddHandler btnSave.HandleCreated,
    Sub()
        updateBtnSaveExpenseRegion()
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.Resize,
    Sub()
        updateBtnSaveExpenseRegion()
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseEnter,
    Sub()
        saveExpHovered = True
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseLeave,
    Sub()
        saveExpHovered = False
        saveExpPressed = False
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseDown,
    Sub(sender, e)
        If e.Button = MouseButtons.Left Then
            saveExpPressed = True
            btnSave.Invalidate()
        End If
    End Sub

            AddHandler btnSave.MouseUp,
    Sub()
        saveExpPressed = False
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.Paint,
    Sub(sender, e)
        If btnSave.ClientSize.Width <= 2 OrElse btnSave.ClientSize.Height <= 2 Then Return

        Dim g As Graphics = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
        g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
        g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

        Dim bgColor As Color = If(actions.BackColor <> Color.Transparent, actions.BackColor, footer.BackColor)
        g.Clear(bgColor)

        Dim fillColor As Color = If(saveExpPressed OrElse saveExpHovered, Color.FromArgb(24, 132, 82), darkGreen)
        Dim rimColor As Color = Color.FromArgb(54, 140, 96)
        Dim drawRect As New RectangleF(1.5F, 1.5F, btnSave.ClientSize.Width - 3.0F, btnSave.ClientSize.Height - 3.0F)
        Dim safeRadius As Single = Math.Min(saveExpRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

        Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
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
            btnSave.Text,
            btnSave.Font,
            Rectangle.Round(drawRect),
            Color.White,
            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
        )
    End Sub

            Dim btnCancel As New Button With {.Text = "Cancel", .DialogResult = DialogResult.Cancel, .BackColor = Color.White, .ForeColor = Color.FromArgb(55, 65, 60), .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F), .Size = New Size(92, 36), .Cursor = Cursors.Hand}
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(195, 205, 200)
            actions.Controls.Add(btnSave)
            actions.Controls.Add(btnCancel)
            footer.Controls.Add(actions)

            AddHandler btnSave.Click, Sub(s, ev)
                                          If numAmount.Value <= 0 Then
                                              ThemedMessageBox.Show("Please enter an amount greater than 0.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                              numAmount.Focus()
                                              Return
                                          End If
                                          Try
                                              Dim repo As New SalesRepository()
                                              repo.AddExpense(cboCategory.Text, txtDesc.Text.Trim(), numAmount.Value, dtpExpenseDate.Value.Date)
                                              modal.DialogResult = DialogResult.OK
                                              modal.Close()
                                          Catch ex As Exception
                                              ThemedMessageBox.Show("Could not save expense: " & ex.Message, "Expense Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                          End Try
                                      End Sub

            modal.Controls.Add(body)
            modal.Controls.Add(footer)
            modal.Controls.Add(header)
            modal.AcceptButton = btnSave
            modal.CancelButton = btnCancel

            ThemedDialogStyler.Apply(modal)
            If modal.ShowDialog(Me) = DialogResult.OK Then
                LoadExpenseReportRows()
                LoadDashboardStats()
            End If
        End Using
    End Sub

    ' =========================================================
    ' INVENTORY, NEAR EXPIRY, EXPIRED & FINANCIAL REPORTS (ADMIN)
    ' =========================================================
    Private Function CreateStyledAdminReportGrid() As DataGridView
        Dim grid As New DataGridView With {
            .Dock = DockStyle.Fill,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .MultiSelect = False,
            .RowHeadersVisible = False,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .GridColor = Color.FromArgb(225, 235, 230),
            .EnableHeadersVisualStyles = False,
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            .ColumnHeadersHeight = 42,
            .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        }
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 245, 235)
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(25, 55, 45)
        grid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        grid.ColumnHeadersDefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        grid.DefaultCellStyle.Font = New Font("Segoe UI", 9.0F)
        grid.DefaultCellStyle.Padding = New Padding(8, 0, 0, 0)
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 245, 230)
        grid.DefaultCellStyle.SelectionForeColor = Color.Black
        grid.RowTemplate.Height = 40
        EnableDoubleBuffering(grid)
        Return grid
    End Function

    Private Sub ShowInventoryStockReport(Optional initialStatusFilter As String = "All")
        ShowAdminDatasetReport(
            reportTitle:="Inventory Stock Report",
            filterHeading:="Filter by status",
            filterOptions:={"All", "In Stock", "Low Stock", "Near Expiry", "Expired"},
            dataLoader:=Function(selectedFilter)
                            Dim dt = New SalesRepository().GetInventoryStockReport()
                            If String.IsNullOrWhiteSpace(selectedFilter) OrElse String.Equals(selectedFilter, "All", StringComparison.OrdinalIgnoreCase) Then
                                Return dt
                            End If
                            Dim filtered = dt.Clone()
                            For Each row As DataRow In dt.Rows
                                If String.Equals(Convert.ToString(row("Status")), selectedFilter, StringComparison.OrdinalIgnoreCase) Then
                                    filtered.ImportRow(row)
                                End If
                            Next
                            Return filtered
                        End Function,
            summaryFormatter:=Function(dt)
                                  Dim totalUnits = dt.AsEnumerable().Sum(Function(r) If(r.IsNull("Stock Qty"), 0, Convert.ToInt32(r("Stock Qty"))))
                                  Return "TOTAL PRODUCTS: " & dt.Rows.Count.ToString() & "   |   TOTAL UNITS IN STOCK: " & totalUnits.ToString("N0")
                              End Function,
            emptyHeading:="No inventory records found",
            emptyMessage:="Try selecting a different status filter.",
            pdfFolderName:="inventory_stock_report",
            initialFilter:=initialStatusFilter)
    End Sub

    Private Sub ShowNearExpiryReport()
        ShowAdminDatasetReport(
            reportTitle:="Near Expiry Report",
            filterHeading:="Threshold window",
            filterOptions:={"90 Days (Standard)", "180 Days (6 Months)", "365 Days (1 Year)"},
            dataLoader:=Function(selectedFilter)
                            Dim days As Integer = 90
                            If selectedFilter IsNot Nothing AndAlso selectedFilter.StartsWith("180") Then
                                days = 180
                            ElseIf selectedFilter IsNot Nothing AndAlso selectedFilter.StartsWith("365") Then
                                days = 365
                            End If
                            Return New SalesRepository().GetNearExpiryReport(days)
                        End Function,
            summaryFormatter:=Function(dt)
                                  Dim totalUnits = dt.AsEnumerable().Sum(Function(r) If(r.IsNull("Remaining Qty"), 0, Convert.ToInt32(r("Remaining Qty"))))
                                  Return "NEAR-EXPIRY BATCHES: " & dt.Rows.Count.ToString() & "   |   AFFECTED UNITS: " & totalUnits.ToString("N0")
                              End Function,
            emptyHeading:="No near-expiry batches found",
            emptyMessage:="All active batches are outside this expiry threshold.",
            pdfFolderName:="near_expiry_report")
    End Sub

    Private Sub ShowExpiredStockReport()
        ShowAdminDatasetReport(
            reportTitle:="Expired Stock Report",
            filterHeading:="Batch status",
            filterOptions:={"All Expired Batches"},
            dataLoader:=Function(selectedFilter) New SalesRepository().GetExpiredStockReport(),
            summaryFormatter:=Function(dt)
                                  Dim totalUnits = dt.AsEnumerable().Sum(Function(r) If(r.IsNull("Expired Qty"), 0, Convert.ToInt32(r("Expired Qty"))))
                                  Return "EXPIRED BATCHES: " & dt.Rows.Count.ToString() & "   |   EXPIRED UNITS: " & totalUnits.ToString("N0")
                              End Function,
            emptyHeading:="No expired batches found",
            emptyMessage:="There are currently no expired product batches in stock.",
            pdfFolderName:="expired_stock_report")
    End Sub

    Private Sub ShowAdminDatasetReport(reportTitle As String,
                                       filterHeading As String,
                                       filterOptions As String(),
                                       dataLoader As Func(Of String, DataTable),
                                       summaryFormatter As Func(Of DataTable, String),
                                       emptyHeading As String,
                                       emptyMessage As String,
                                       pdfFolderName As String,
                                       Optional initialFilter As String = Nothing)
        reportsView.Controls.Clear()
        reportsView.Padding = New Padding(14)
        reportsView.BackColor = lightGray

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 110))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12)}
        AddHandler header.Paint, Sub(sender, e)
                                     Using brush As New LinearGradientBrush(header.ClientRectangle, Color.White, Color.FromArgb(214, 246, 230), 0.0F)
                                         e.Graphics.FillRectangle(brush, header.ClientRectangle)
                                     End Using
                                 End Sub
        header.Controls.Add(New Label With {.Text = reportTitle, .AutoSize = True, .Font = New Font("Segoe UI", 17.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .Location = New Point(76, 18)})
        header.Controls.Add(New Label With {.Text = "Generated: " & DateTime.Now.ToString("MMMM dd, yyyy, h:mm tt", CultureInfo.CurrentCulture) & "  |  By: " & CurrentFullName, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(90, 105, 125), .Location = New Point(78, 51)})

        Dim backButton As New Button With {.Text = String.Empty, .Size = New Size(42, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Left, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        backButton.Location = New Point(18, 18)
        StyleReportBackButton(backButton)
        AddHandler backButton.Click, Sub(sender, e) InitializeReportsUi()
        header.Controls.Add(backButton)

        Dim grid = CreateStyledAdminReportGrid()
        Dim totalLabel As New Label With {.Text = "", .Dock = DockStyle.Bottom, .Height = 46, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .BackColor = Color.FromArgb(225, 245, 235), .TextAlign = ContentAlignment.MiddleRight, .Padding = New Padding(0, 0, 18, 0)}

        Dim printReportButton As New Button With {.Text = "▣  Print Report", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        printReportButton.FlatAppearance.BorderSize = 0
        StyleReportActionButton(printReportButton)
        printReportButton.Location = New Point(header.ClientSize.Width - printReportButton.Width - 18, 18)
        AddHandler header.Resize, Sub(sender, e) printReportButton.Left = header.ClientSize.Width - printReportButton.Width - 18
        AddHandler printReportButton.Click, Sub(sender, e) ExportAdminGridToPdf(grid, reportTitle, totalLabel.Text, pdfFolderName)
        header.Controls.Add(printReportButton)

        Dim body As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = lightGray, .Margin = New Padding(0)}
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 270))
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        Dim filterPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(14), .Margin = New Padding(0, 0, 12, 0)}
        AddHandler filterPanel.Resize, Sub(sender, e) ApplyRoundedRegion(filterPanel, 16)
        filterPanel.Controls.Add(New Label With {.Text = "▼  " & filterHeading, .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(14, 14)})
        filterPanel.Controls.Add(New Label With {.Text = "Option", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, 60)})
        Dim filterCombo As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.5F), .Location = New Point(14, 82), .Width = 220}
        filterCombo.Items.AddRange(filterOptions.Cast(Of Object)().ToArray())
        If Not String.IsNullOrWhiteSpace(initialFilter) AndAlso filterCombo.Items.Contains(initialFilter) Then
            filterCombo.SelectedItem = initialFilter
        Else
            filterCombo.SelectedIndex = 0
        End If
        filterPanel.Controls.Add(filterCombo)

        Dim reportPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(8), .Margin = New Padding(0)}
        AddHandler reportPanel.Resize, Sub(sender, e) ApplyRoundedRegion(reportPanel, 16)
        Dim detailsLabel As New Label With {.Text = "▤  " & reportTitle & " Details", .Dock = DockStyle.Top, .Height = 42, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(25, 40, 55), .Padding = New Padding(12, 10, 0, 0)}
        reportPanel.Controls.Add(grid)
        reportPanel.Controls.Add(totalLabel)
        reportPanel.Controls.Add(detailsLabel)
        Dim emptyState = CreateReportEmptyState(grid, emptyHeading, emptyMessage)

        Dim refreshData As Action =
            Sub()
                Dim selected = If(filterCombo.SelectedItem IsNot Nothing, Convert.ToString(filterCombo.SelectedItem), filterOptions(0))
                Dim dt = dataLoader(selected)
                grid.DataSource = dt
                UpdateReportEmptyState(grid, emptyState)
                If grid.Columns.Contains("Expiry Date") Then grid.Columns("Expiry Date").DefaultCellStyle.Format = "MM/dd/yyyy"
                If grid.Columns.Contains("Earliest Expiry") Then grid.Columns("Earliest Expiry").DefaultCellStyle.Format = "MM/dd/yyyy"
                totalLabel.Text = summaryFormatter(dt)
            End Sub

        AddHandler filterCombo.SelectedIndexChanged, Sub(s, e) refreshData()

        body.Controls.Add(filterPanel, 0, 0)
        body.Controls.Add(reportPanel, 1, 0)
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(body, 0, 1)
        reportsView.Controls.Add(layout)

        AddHandler header.Resize, Sub(sender, e) ApplyRoundedRegion(header, 16)
        ApplyRoundedRegion(header, 16)
        activeReportRefreshAction = refreshData
        activeReportChangeMask = SyncChangeMask.Inventory Or SyncChangeMask.Catalog Or SyncChangeMask.BatchControls Or SyncChangeMask.Sales Or SyncChangeMask.Reconnected
        refreshData()
        PositionReportEmptyState(grid, emptyState)
    End Sub

    Private Sub ShowFinancialReport()
        activeReportRefreshAction = AddressOf LoadFinReportRows
        activeReportChangeMask = SyncChangeMask.Sales Or SyncChangeMask.Expenses Or SyncChangeMask.Reconnected
        reportsView.Controls.Clear()
        reportsView.Padding = New Padding(14)
        reportsView.BackColor = lightGray

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2, .BackColor = lightGray, .Margin = New Padding(0)}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 150))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))

        Dim header As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 0, 0, 12)}
        AddHandler header.Paint, Sub(sender, e)
                                     Using brush As New LinearGradientBrush(header.ClientRectangle, Color.White, Color.FromArgb(214, 246, 230), 0.0F)
                                         e.Graphics.FillRectangle(brush, header.ClientRectangle)
                                     End Using
                                 End Sub
        header.Controls.Add(New Label With {.Text = "Financial Report", .AutoSize = True, .Font = New Font("Segoe UI", 17.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(20, 30, 55), .Location = New Point(76, 18)})
        header.Controls.Add(New Label With {.Text = "Generated: " & DateTime.Now.ToString("MMMM dd, yyyy, h:mm tt", CultureInfo.CurrentCulture) & "  |  By: " & CurrentFullName, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(90, 105, 125), .Location = New Point(78, 51)})

        Dim backButton As New Button With {.Text = String.Empty, .Size = New Size(42, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Left, .BackColor = Color.White, .ForeColor = darkGreen, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        backButton.Location = New Point(18, 18)
        StyleReportBackButton(backButton)
        AddHandler backButton.Click, Sub(sender, e) InitializeReportsUi()
        header.Controls.Add(backButton)

        Dim printReportButton As New Button With {.Text = "▣  Print Report", .Size = New Size(150, 40), .Anchor = AnchorStyles.Top Or AnchorStyles.Right, .BackColor = darkGreen, .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Cursor = Cursors.Hand}
        printReportButton.FlatAppearance.BorderSize = 0
        StyleReportActionButton(printReportButton)
        printReportButton.Location = New Point(header.ClientSize.Width - printReportButton.Width - 18, 18)
        AddHandler header.Resize, Sub(sender, e) printReportButton.Left = header.ClientSize.Width - printReportButton.Width - 18
        AddHandler printReportButton.Click, Sub(sender, e) ExportAdminGridToPdf(finReportGrid, finReportPeriod & " Financial Report", finReportTotalLabel.Text, "financial_report")
        header.Controls.Add(printReportButton)

        finReportPeriodButtons.Clear()
        AddSalesReportButtonGroup(header, {"Daily", "Monthly", "Yearly"}, finReportPeriodButtons, 76, 88, AddressOf SelectFinReportPeriod, 100, 38)
        For Each kvp In finReportPeriodButtons
            ApplySmoothSalesFilterButtonStyle(kvp.Value, header, 8.5F)
        Next
        UpdateFinReportButtonStyles()

        Dim body As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = lightGray, .Margin = New Padding(0)}
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 270))
        body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        finReportFilterPanel = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(14), .Margin = New Padding(0, 0, 12, 0)}
        AddHandler finReportFilterPanel.Resize, Sub(sender, e) ApplyRoundedRegion(finReportFilterPanel, 16)

        Dim reportPanel As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(8), .Margin = New Padding(0)}
        AddHandler reportPanel.Resize, Sub(sender, e) ApplyRoundedRegion(reportPanel, 16)

        finReportGrid = CreateStyledAdminReportGrid()
        finReportDetailsLabel = New Label With {.Text = "▤  Financial Summary", .Dock = DockStyle.Top, .Height = 42, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(25, 40, 55), .Padding = New Padding(12, 10, 0, 0)}
        finReportTotalLabel = New Label With {.Text = "GROSS REVENUE: ₱0.00   |   EXPENSES: ₱0.00   |   NET PROFIT: ₱0.00", .Dock = DockStyle.Bottom, .Height = 46, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .BackColor = Color.FromArgb(225, 245, 235), .TextAlign = ContentAlignment.MiddleRight, .Padding = New Padding(0, 0, 18, 0)}

        reportPanel.Controls.Add(finReportGrid)
        reportPanel.Controls.Add(finReportTotalLabel)
        reportPanel.Controls.Add(finReportDetailsLabel)
        finReportEmptyState = CreateReportEmptyState(finReportGrid, "No financial records found", "Try selecting a different date or period.")

        body.Controls.Add(finReportFilterPanel, 0, 0)
        body.Controls.Add(reportPanel, 1, 0)
        layout.Controls.Add(header, 0, 0)
        layout.Controls.Add(body, 0, 1)
        reportsView.Controls.Add(layout)

        ConfigureFinReportFilters()
        AddHandler header.Resize, Sub(sender, e) ApplyRoundedRegion(header, 16)
        ApplyRoundedRegion(header, 16)
        PositionReportEmptyState(finReportGrid, finReportEmptyState)
    End Sub

    Private Sub SelectFinReportPeriod(period As String)
        If String.Equals(finReportPeriod, period, StringComparison.OrdinalIgnoreCase) Then Return
        finReportPeriod = period
        UpdateFinReportButtonStyles()
        ConfigureFinReportFilters()
    End Sub

    Private Sub UpdateFinReportButtonStyles()
        For Each pair In finReportPeriodButtons
            Dim isSelected = String.Equals(pair.Key, finReportPeriod, StringComparison.OrdinalIgnoreCase)
            pair.Value.BackColor = If(isSelected, darkGreen, Color.FromArgb(235, 246, 240))
            pair.Value.ForeColor = If(isSelected, Color.White, darkGreen)
            pair.Value.FlatAppearance.BorderSize = 0
            pair.Value.FlatAppearance.MouseOverBackColor = If(isSelected, Color.FromArgb(24, 132, 82), Color.FromArgb(222, 240, 230))
        Next
    End Sub

    Private Sub ConfigureFinReportFilters()
        If finReportFilterPanel Is Nothing Then Return
        finReportFilterPanel.Controls.Clear()
        finReportDatePicker = Nothing
        finReportMonthCombo = Nothing
        finReportYearCombo = Nothing
        Dim period = finReportPeriod

        finReportFilterPanel.Controls.Add(New Label With {.Text = "▼  " & If(String.Equals(period, "Daily", StringComparison.Ordinal), "Filter by date", "Filter by " & period.ToLowerInvariant()), .AutoSize = True, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(14, 14)})

        If String.Equals(period, "Daily", StringComparison.Ordinal) Then
            finReportFilterPanel.Controls.Add(New Label With {.Text = "Date", .AutoSize = True, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.FromArgb(75, 90, 115), .Location = New Point(14, 60)})
            finReportDatePicker = New DateTimePicker With {.Format = DateTimePickerFormat.Custom, .CustomFormat = "MMMM dd, yyyy", .MinDate = New DateTime(2020, 1, 1), .MaxDate = Date.Today.AddYears(2), .Value = Date.Today, .Location = New Point(14, 84), .Width = Math.Max(190, finReportFilterPanel.ClientSize.Width - 28), .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right, .Font = New Font("Segoe UI", 10.0F)}
            finReportFilterPanel.Controls.Add(finReportDatePicker)
            AddHandler finReportDatePicker.ValueChanged, Sub(s, e) LoadFinReportRows()
        ElseIf String.Equals(period, "Monthly", StringComparison.Ordinal) Then
            finReportFilterPanel.Controls.Add(New Label With {.Text = "Month", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, 60)})
            finReportMonthCombo = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, 80), .Width = 190}
            finReportMonthCombo.Items.AddRange(AllMonthNames.Cast(Of Object)().ToArray())
            finReportMonthCombo.SelectedItem = Date.Today.ToString("MMMM", CultureInfo.InvariantCulture)
            finReportFilterPanel.Controls.Add(finReportMonthCombo)

            finReportFilterPanel.Controls.Add(New Label With {.Text = "Year", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, 145)})
            finReportYearCombo = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, 165), .Width = 190}
            finReportYearCombo.Items.AddRange(AllYearOptions.Cast(Of Object)().ToArray())
            finReportYearCombo.SelectedItem = Date.Today.Year.ToString(CultureInfo.InvariantCulture)
            finReportFilterPanel.Controls.Add(finReportYearCombo)

            AddHandler finReportMonthCombo.SelectedIndexChanged, Sub(s, e) LoadFinReportRows()
            AddHandler finReportYearCombo.SelectedIndexChanged, Sub(s, e) LoadFinReportRows()
        Else
            finReportFilterPanel.Controls.Add(New Label With {.Text = "Year", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(14, 60)})
            finReportYearCombo = New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 9.0F), .Location = New Point(14, 80), .Width = 190}
            finReportYearCombo.Items.AddRange(AllYearOptions.Cast(Of Object)().ToArray())
            finReportYearCombo.SelectedItem = Date.Today.Year.ToString(CultureInfo.InvariantCulture)
            finReportFilterPanel.Controls.Add(finReportYearCombo)
            AddHandler finReportYearCombo.SelectedIndexChanged, Sub(s, e) LoadFinReportRows()
        End If

        LoadFinReportRows()
    End Sub

    Private Sub LoadFinReportRows()
        If finReportGrid Is Nothing Then Return
        Try
            Dim startDate As DateTime
            Dim endDate As DateTime
            Dim caption As String
            Dim yr As Integer = Date.Today.Year
            If Not String.Equals(finReportPeriod, "Daily", StringComparison.OrdinalIgnoreCase) AndAlso finReportYearCombo IsNot Nothing AndAlso finReportYearCombo.SelectedItem IsNot Nothing Then
                Integer.TryParse(Convert.ToString(finReportYearCombo.SelectedItem), yr)
            End If

            If String.Equals(finReportPeriod, "Daily", StringComparison.OrdinalIgnoreCase) Then
                startDate = If(finReportDatePicker IsNot Nothing, finReportDatePicker.Value.Date, Date.Today)
                endDate = startDate.AddDays(1)
                caption = startDate.ToString("MMMM dd, yyyy", CultureInfo.CurrentCulture)
            ElseIf String.Equals(finReportPeriod, "Yearly", StringComparison.OrdinalIgnoreCase) Then
                startDate = New DateTime(yr, 1, 1)
                endDate = startDate.AddYears(1)
                caption = "Year " & yr.ToString(CultureInfo.InvariantCulture)
            Else
                Dim mName = If(finReportMonthCombo IsNot Nothing AndAlso finReportMonthCombo.SelectedItem IsNot Nothing, Convert.ToString(finReportMonthCombo.SelectedItem), Date.Today.ToString("MMMM", CultureInfo.InvariantCulture))
                Dim m = DateTime.ParseExact(mName, "MMMM", CultureInfo.InvariantCulture).Month
                startDate = New DateTime(yr, m, 1)
                endDate = startDate.AddMonths(1)
                caption = startDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture)
            End If

            If finReportDetailsLabel IsNot Nothing Then finReportDetailsLabel.Text = "▤  Financial Summary — " & caption

            Dim rows = New SalesRepository().GetFinancialReport(startDate, endDate)
            finReportGrid.DataSource = rows
            UpdateReportEmptyState(finReportGrid, finReportEmptyState)
            If finReportGrid.Columns.Contains("Date") Then finReportGrid.Columns("Date").DefaultCellStyle.Format = "MM/dd/yyyy"
            For Each colName In {"Retail Revenue", "Wholesale Revenue", "Discounts", "Gross Revenue", "Expenses", "Net Profit"}
                If finReportGrid.Columns.Contains(colName) Then finReportGrid.Columns(colName).DefaultCellStyle.Format = "₱#,##0.00"
            Next

            Dim gross = rows.AsEnumerable().Sum(Function(r) If(r.IsNull("Gross Revenue"), 0D, Convert.ToDecimal(r("Gross Revenue"))))
            Dim expenses = rows.AsEnumerable().Sum(Function(r) If(r.IsNull("Expenses"), 0D, Convert.ToDecimal(r("Expenses"))))
            Dim netProfit = gross - expenses
            finReportTotalLabel.Text = String.Format(CultureInfo.CurrentCulture, "GROSS REVENUE: ₱{0:N2}   |   EXPENSES: ₱{1:N2}   |   NET PROFIT: ₱{2:N2}", gross, expenses, netProfit)
            finReportTotalLabel.ForeColor = If(netProfit < 0D, Color.DarkRed, darkGreen)
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load financial report. " & ex.Message, "Financial Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ExportAdminGridToPdf(grid As DataGridView, reportTitle As String, summaryText As String, folderName As String)
        Try
            If grid Is Nothing OrElse grid.DataSource Is Nothing Then Return
            Dim dt = TryCast(grid.DataSource, DataTable)
            If dt Is Nothing Then Return

            Dim destinationFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), folderName)
            Directory.CreateDirectory(destinationFolder)

            Dim headers = dt.Columns.Cast(Of DataColumn)().Select(Function(c) c.ColumnName.ToUpperInvariant()).ToArray()
            Dim lines As New List(Of String) From {
                "CABRERA'S DRUGSTORE AND MEDICAL SUPPLIES",
                reportTitle,
                "@META|Generated: " & DateTime.Now.ToString("MMMM dd, yyyy h:mm tt", CultureInfo.CurrentCulture) & "|Prepared by: " & CurrentFullName,
                "@SECTION|REPORT SUMMARY",
                "@TOTAL|" & summaryText.Replace("|", " - "),
                "@SECTION|REPORT DETAILS",
                "@TABLE|" & String.Join("|", headers)
            }

            For Each row As DataRow In dt.Rows
                Dim cells = dt.Columns.Cast(Of DataColumn)().Select(Function(col)
                                                                        If row.IsNull(col) Then Return "-"
                                                                        If col.DataType Is GetType(DateTime) Then
                                                                            Return Convert.ToDateTime(row(col)).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
                                                                        ElseIf col.DataType Is GetType(Decimal) Then
                                                                            Return "PHP " & Convert.ToDecimal(row(col)).ToString("N2", CultureInfo.InvariantCulture)
                                                                        End If
                                                                        Return Convert.ToString(row(col), CultureInfo.CurrentCulture)
                                                                    End Function).ToArray()
                lines.Add("@TABLE|" & String.Join("|", cells))
            Next

            If dt.Rows.Count = 0 Then lines.Add("@NOTE|No records found for the selected filter.")

            Dim outputPath = Path.Combine(destinationFolder, folderName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) & ".pdf")
            Staff.CreateReportPdf(outputPath, lines)
            Process.Start(New ProcessStartInfo(outputPath) With {.UseShellExecute = True})
        Catch ex As Exception
            ThemedMessageBox.Show("Unable to export PDF report: " & ex.Message, "Print Report", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ShowAddProductModal()
        Dim pm As New ProductManager()
        Dim categories As DataTable
        Dim suppliers As DataTable
        Try
            categories = pm.GetActiveCategories()
            suppliers = pm.GetActiveSuppliers()
        Catch ex As Exception
            ThemedMessageBox.Show("Could not load categories or suppliers: " & ex.Message, "Add Product", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End Try

        Using modal As New Form With {
            .Text = "Add New Product",
            .ClientSize = New Size(660, 640),
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.None,
            .ControlBox = False,
            .MaximizeBox = False,
            .MinimizeBox = False,
            .ShowInTaskbar = False,
            .BackColor = Color.White,
            .Font = New Font("Segoe UI", 9.0F)
        }
            AddBlackDialogBorder(modal)

            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 76, .BackColor = Color.White}
            header.Controls.Add(New Label With {.Text = "Add New Product", .AutoSize = True, .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = darkGreen, .Location = New Point(22, 14)})
            header.Controls.Add(New Label With {.Text = "Register a new medicine or medical supply item into inventory", .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Location = New Point(23, 44)})
            header.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})

            Dim makeInput = Function(placeholder As String) As TextBox
                                Return New TextBox With {
                                    .PlaceholderText = placeholder,
                                    .BorderStyle = BorderStyle.FixedSingle,
                                    .BackColor = Color.FromArgb(243, 246, 244),
                                    .ForeColor = Color.FromArgb(35, 45, 40),
                                    .Font = New Font("Segoe UI", 9.5F),
                                    .Height = 28
                                }
                            End Function

            Dim makeSection = Function(title As String, rowCount As Integer) As TableLayoutPanel
                                  Dim sec As New TableLayoutPanel With {
                                      .Dock = DockStyle.Top,
                                      .AutoSize = True,
                                      .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                      .ColumnCount = 2,
                                      .RowCount = rowCount + 1,
                                      .BackColor = Color.White,
                                      .Margin = New Padding(0, 0, 0, 8),
                                      .Padding = New Padding(0, 4, 0, 6)
                                  }
                                  sec.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
                                  sec.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
                                  sec.RowStyles.Add(New RowStyle(SizeType.Absolute, 28))
                                  For r = 0 To rowCount - 1
                                      sec.RowStyles.Add(New RowStyle(SizeType.Absolute, 58))
                                  Next
                                  Dim secTitle As New Label With {.Text = "▣  " & title, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = Color.FromArgb(25, 105, 68), .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold)}
                                  sec.Controls.Add(secTitle, 0, 0)
                                  sec.SetColumnSpan(secTitle, 2)
                                  Return sec
                              End Function

            Dim addField = Sub(sec As TableLayoutPanel, caption As String, ctrl As Control, r As Integer, c As Integer, span As Integer)
                               Dim p As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Margin = New Padding(0, 2, 12, 2)}
                               p.Controls.Add(New Label With {.Text = caption, .Location = New Point(0, 0), .AutoSize = True, .ForeColor = Color.FromArgb(105, 115, 110), .Font = New Font("Segoe UI", 8.0F)})
                               ctrl.Location = New Point(0, 19)
                               ctrl.Width = Math.Max(180, p.ClientSize.Width)
                               AddHandler p.Resize, Sub(s, e) ctrl.Width = Math.Max(120, p.ClientSize.Width - 2)
                               p.Controls.Add(ctrl)
                               sec.Controls.Add(p, c, r)
                               If span > 1 Then sec.SetColumnSpan(p, span)
                           End Sub

            Dim cboCategory As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .DataSource = categories, .DisplayMember = "display_name", .ValueMember = "category_ID", .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}
            Dim cboSupplier As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .DataSource = suppliers, .DisplayMember = "company_name", .ValueMember = "supplier_ID", .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}
            Dim txtBrand = makeInput("e.g., Biogesic")
            Dim txtGeneric = makeInput("e.g., Paracetamol")
            Dim txtCpr = makeInput("e.g., DR-XY1011")
            txtCpr.CharacterCasing = CharacterCasing.Upper
            Dim txtPlacement = makeInput("e.g., Shelf A - Row 1")
            txtPlacement.Text = "Shelf A - Row 1"
            Dim txtDosage = makeInput("e.g., 500 mg")
            Dim txtUnit = makeInput("e.g., Tablet, Capsule, Bottle")
            Dim txtMfg = makeInput("e.g., Unilab")
            Dim numQtyBox As New NumericUpDown With {.Minimum = 1, .Maximum = 10000, .Value = 100, .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}
            Dim numReorder As New NumericUpDown With {.Minimum = 0, .Maximum = 10000, .Value = 25, .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}
            Dim numRetail As New NumericUpDown With {.DecimalPlaces = 2, .Minimum = 0.01D, .Maximum = 100000, .Value = 10D, .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}
            Dim numWholesale As New NumericUpDown With {.DecimalPlaces = 2, .Minimum = 0.01D, .Maximum = 1000000, .Value = 900D, .BackColor = Color.FromArgb(243, 246, 244), .Font = New Font("Segoe UI", 9.5F)}

            Dim recalcWholesale As EventHandler =
                Sub(s, ev)
                    Dim calc = Decimal.Round(numRetail.Value * numQtyBox.Value * 0.9D, 2)
                    If calc >= numWholesale.Minimum AndAlso calc <= numWholesale.Maximum Then numWholesale.Value = calc
                End Sub
            AddHandler numRetail.ValueChanged, recalcWholesale
            AddHandler numQtyBox.ValueChanged, recalcWholesale

            Dim productSection = makeSection("Product Information", 4)
            addField(productSection, "Category *", cboCategory, 1, 0, 1)
            addField(productSection, "Supplier *", cboSupplier, 1, 1, 1)
            addField(productSection, "Brand Name *", txtBrand, 2, 0, 1)
            addField(productSection, "Generic Name *", txtGeneric, 2, 1, 1)
            addField(productSection, "Dosage Strength *", txtDosage, 3, 0, 1)
            addField(productSection, "Unit of Measure *", txtUnit, 3, 1, 1)
            addField(productSection, "Manufacturer *", txtMfg, 4, 0, 1)
            addField(productSection, "CPR Number *", txtCpr, 4, 1, 1)

            Dim stockPriceSection = makeSection("Placement, Packaging & Pricing", 3)
            addField(stockPriceSection, "Item Placement *", txtPlacement, 1, 0, 2)
            addField(stockPriceSection, "Qty per Box *", numQtyBox, 2, 0, 1)
            addField(stockPriceSection, "Reorder Point *", numReorder, 2, 1, 1)
            addField(stockPriceSection, "Retail Price (₱) *", numRetail, 3, 0, 1)
            addField(stockPriceSection, "Wholesale / Box (₱) *", numWholesale, 3, 1, 1)

            Dim content As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .ColumnCount = 1, .BackColor = Color.White}
            content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            content.Controls.Add(productSection)
            content.Controls.Add(stockPriceSection)

            Dim scrollHost As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = Color.White, .Padding = New Padding(22, 12, 22, 12)}
            scrollHost.Controls.Add(content)
            AddHandler scrollHost.Resize, Sub(s, e) content.Width = Math.Max(300, scrollHost.ClientSize.Width - 46)

            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 62, .BackColor = Color.White}
            footer.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(230, 236, 232)})
            Dim actions As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False, .Padding = New Padding(0, 12, 20, 0), .BackColor = Color.White}

            Dim btnSave As New Button With {
    .Text = "Save Product",
    .Size = New Size(130, 36),
    .BackColor = darkGreen,
    .ForeColor = Color.White,
    .FlatStyle = FlatStyle.Flat,
    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
    .Cursor = Cursors.Hand,
    .UseVisualStyleBackColor = False
}
            btnSave.FlatAppearance.BorderSize = 0
            btnSave.FlatAppearance.MouseOverBackColor = Color.Transparent
            btnSave.FlatAppearance.MouseDownBackColor = Color.Transparent

            Try
                Dim btnProp = GetType(Control).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic)
                If btnProp IsNot Nothing Then btnProp.SetValue(btnSave, True, Nothing)
            Catch
            End Try

            Dim saveBtnHovered As Boolean = False
            Dim saveBtnPressed As Boolean = False
            Dim saveBtnRadius As Single = 8.0F

            Dim updateBtnSaveRegion As Action =
    Sub()
        If btnSave.Width <= 1 OrElse btnSave.Height <= 1 Then Return
        Dim clipRect As New RectangleF(0.0F, 0.0F, CSng(btnSave.Width), CSng(btnSave.Height))
        Using path As Drawing2D.GraphicsPath = GetRoundPath(clipRect, saveBtnRadius + 1.0F)
            Dim oldRegion = btnSave.Region
            btnSave.Region = New Region(path)
            oldRegion?.Dispose()
        End Using
    End Sub

            updateBtnSaveRegion()

            AddHandler btnSave.HandleCreated,
    Sub()
        updateBtnSaveRegion()
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.Resize,
    Sub()
        updateBtnSaveRegion()
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseEnter,
    Sub()
        saveBtnHovered = True
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseLeave,
    Sub()
        saveBtnHovered = False
        saveBtnPressed = False
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.MouseDown,
    Sub(sender, e)
        If e.Button = MouseButtons.Left Then
            saveBtnPressed = True
            btnSave.Invalidate()
        End If
    End Sub

            AddHandler btnSave.MouseUp,
    Sub()
        saveBtnPressed = False
        btnSave.Invalidate()
    End Sub

            AddHandler btnSave.Paint,
    Sub(sender, e)
        If btnSave.ClientSize.Width <= 2 OrElse btnSave.ClientSize.Height <= 2 Then Return

        Dim g As Graphics = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality
        g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality
        g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic

        Dim bgColor As Color = If(actions.BackColor <> Color.Transparent, actions.BackColor, footer.BackColor)
        g.Clear(bgColor)

        Dim fillColor As Color = If(saveBtnPressed OrElse saveBtnHovered, Color.FromArgb(24, 132, 82), darkGreen)
        Dim rimColor As Color = Color.FromArgb(54, 140, 96)
        Dim drawRect As New RectangleF(1.5F, 1.5F, btnSave.ClientSize.Width - 3.0F, btnSave.ClientSize.Height - 3.0F)
        Dim safeRadius As Single = Math.Min(saveBtnRadius, Math.Min(drawRect.Width, drawRect.Height) / 2.0F)

        Using fillPath As Drawing2D.GraphicsPath = GetRoundPath(drawRect, safeRadius),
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
            btnSave.Text,
            btnSave.Font,
            Rectangle.Round(drawRect),
            Color.White,
            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
        )
    End Sub

            Dim btnCancel As New Button With {.Text = "Cancel", .Size = New Size(92, 36), .DialogResult = DialogResult.Cancel, .BackColor = Color.White, .ForeColor = Color.FromArgb(55, 65, 60), .FlatStyle = FlatStyle.Flat, .Font = New Font("Segoe UI", 9.0F), .Cursor = Cursors.Hand}
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(195, 205, 200)
            actions.Controls.Add(btnSave)
            actions.Controls.Add(btnCancel)
            footer.Controls.Add(actions)

            AddHandler btnSave.Click,
                Sub(s, ev)
                    If cboCategory.SelectedValue Is Nothing OrElse cboSupplier.SelectedValue Is Nothing OrElse
                       String.IsNullOrWhiteSpace(txtBrand.Text) OrElse String.IsNullOrWhiteSpace(txtGeneric.Text) OrElse
                       String.IsNullOrWhiteSpace(txtCpr.Text) OrElse String.IsNullOrWhiteSpace(txtDosage.Text) OrElse
                       String.IsNullOrWhiteSpace(txtUnit.Text) OrElse String.IsNullOrWhiteSpace(txtMfg.Text) Then
                        ThemedMessageBox.Show("Please complete all required (*) fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End If
                    Try
                        pm.AddProduct(
                            Convert.ToInt32(cboCategory.SelectedValue),
                            Convert.ToInt32(cboSupplier.SelectedValue),
                            txtBrand.Text.Trim(),
                            txtGeneric.Text.Trim(),
                            txtCpr.Text.Trim(),
                            CInt(numQtyBox.Value),
                            CInt(numReorder.Value),
                            numRetail.Value,
                            numWholesale.Value,
                            txtDosage.Text.Trim(),
                            txtUnit.Text.Trim(),
                            txtMfg.Text.Trim(),
                            txtPlacement.Text.Trim())
                        modal.DialogResult = DialogResult.OK
                        modal.Close()
                    Catch ex As MySqlException When ex.Number = 1062
                        ThemedMessageBox.Show("A product with that CPR number already exists.", "Duplicate CPR Number", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        txtCpr.Focus()
                    Catch ex As Exception
                        ThemedMessageBox.Show("Could not save product: " & ex.Message, "Add Product", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End Sub

            modal.Controls.Add(scrollHost)
            modal.Controls.Add(footer)
            modal.Controls.Add(header)
            modal.AcceptButton = btnSave
            modal.CancelButton = btnCancel

            ThemedDialogStyler.Apply(modal)
            If modal.ShowDialog(Me) = DialogResult.OK Then
                LoadInventoryData()
                LoadDashboardStats()
            End If
        End Using
    End Sub

    Private Sub InitializeLiveSync()
        If headerPanel IsNot Nothing AndAlso liveSyncBadge Is Nothing Then
            liveSyncBadge = LiveSyncService.CreateStatusBadge(headerPanel)
            LiveSyncService.UpdateStatusBadge(liveSyncBadge, True)
            AddHandler headerPanel.Resize, Sub(s, ev) PositionLiveSyncBadge()
            PositionLiveSyncBadge()
        End If

        ' When embedded inside SuperAdmin, SuperAdmin drives live sync centrally to avoid duplicate LAN polling.
        If IsEmbeddedInSuperAdmin Then Return
        If liveSyncTimer IsNot Nothing Then Return
        liveSyncTimer = New System.Windows.Forms.Timer With {.Interval = LiveSyncService.GetConfiguredIntervalMs()}
        AddHandler liveSyncTimer.Tick, AddressOf LiveSyncTimer_Tick
        liveSyncTimer.Start()
    End Sub

    Private Sub PositionLiveSyncBadge()
        If liveSyncBadge Is Nothing OrElse liveSyncBadge.IsDisposed OrElse headerPanel Is Nothing Then Return
        Dim rightAnchor As Integer = If(userPanel IsNot Nothing, userPanel.Left - 14, headerPanel.ClientSize.Width - 16)
        Dim badgeLeft = Math.Max(430, rightAnchor - liveSyncBadge.Width)
        Dim badgeTop = Math.Max(8, (headerPanel.ClientSize.Height - liveSyncBadge.Height) \ 2)
        liveSyncBadge.Location = New Point(badgeLeft, badgeTop)
        liveSyncBadge.BringToFront()
    End Sub

    Public Sub UpdateLiveSyncStatus(isConnected As Boolean)
        liveSyncConnected = isConnected
        LiveSyncService.UpdateStatusBadge(liveSyncBadge, isConnected)
        PositionLiveSyncBadge()
    End Sub

    Private Async Sub LiveSyncTimer_Tick(sender As Object, e As EventArgs)
        If IsEmbeddedInSuperAdmin Then Return
        If isSyncPolling OrElse Me.IsDisposed OrElse Not Me.Visible Then Return

        isSyncPolling = True
        Try
            Dim snapshot = Await Task.Run(Function() LiveSyncService.FetchSnapshot(CurrentUserID))
            If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return

            If Not snapshot.Success Then
                If liveSyncConnected Then UpdateLiveSyncStatus(False)
                Return
            End If

            Dim reconnected = Not liveSyncConnected
            If reconnected Then UpdateLiveSyncStatus(True)

            If LiveSyncService.ShouldEnforceSessionLogout(snapshot) Then
                If Me.OwnedForms.Length = 0 AndAlso Not LiveSyncService.HasOpenModalDialog(Me) Then
                    If liveSyncTimer IsNot Nothing Then liveSyncTimer.Stop()
                    ThemedMessageBox.Show(Me, "Your account has been deactivated by an administrator. You will now be signed out.", "Session Ended", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Me.Close()
                End If
                Return
            End If

            If lastSyncSnapshot Is Nothing Then
                lastSyncSnapshot = snapshot
                If reconnected Then pendingSyncChanges = pendingSyncChanges Or SyncChangeMask.All Or SyncChangeMask.Reconnected
            Else
                Dim changes = snapshot.Diff(lastSyncSnapshot)
                If reconnected Then changes = changes Or SyncChangeMask.Reconnected Or SyncChangeMask.All
                lastSyncSnapshot = snapshot
                If changes <> SyncChangeMask.None Then
                    pendingSyncChanges = pendingSyncChanges Or changes
                End If
            End If

            If pendingSyncChanges <> SyncChangeMask.None Then
                Dim toApply = pendingSyncChanges
                pendingSyncChanges = SyncChangeMask.None
                If Not ApplyLiveSyncChange(toApply) Then
                    pendingSyncChanges = pendingSyncChanges Or toApply
                End If
            End If
        Catch
            If liveSyncConnected Then UpdateLiveSyncStatus(False)
        Finally
            isSyncPolling = False
        End Try
    End Sub

    Public Function ApplyLiveSyncChange(changes As SyncChangeMask) As Boolean
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return False
        If changes = SyncChangeMask.None Then Return True
        If Me.OwnedForms.Length > 0 OrElse LiveSyncService.HasOpenModalDialog(Me) Then Return False

        LiveSyncService.EnterSilentSync()
        Try
            If dashboardView.Visible Then
                If (changes And (SyncChangeMask.Sales Or SyncChangeMask.Inventory Or SyncChangeMask.Catalog Or SyncChangeMask.Expenses Or SyncChangeMask.BatchControls Or SyncChangeMask.Reconnected)) <> SyncChangeMask.None Then
                    LoadDashboardStats()
                    LoadSalesTrend(activeTrendPeriod)
                End If
            ElseIf inventoryView.Visible Then
                If (changes And (SyncChangeMask.Inventory Or SyncChangeMask.Catalog Or SyncChangeMask.Sales Or SyncChangeMask.BatchControls Or SyncChangeMask.Reconnected)) <> SyncChangeMask.None Then
                    LoadInventoryData()
                End If
            ElseIf priceManagerView.Visible Then
                If (changes And (SyncChangeMask.Catalog Or SyncChangeMask.Inventory Or SyncChangeMask.Sales Or SyncChangeMask.Reconnected)) <> SyncChangeMask.None Then
                    LoadPriceManagerData(skipDiscountBackfill:=True)
                End If
            ElseIf reportsView.Visible AndAlso activeReportRefreshAction IsNot Nothing Then
                If (changes And activeReportChangeMask) <> SyncChangeMask.None Then
                    activeReportRefreshAction.Invoke()
                End If
            End If
            Return True
        Catch
            Return False
        Finally
            LiveSyncService.ExitSilentSync()
        End Try
    End Function

    Private Sub Admin_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If liveSyncTimer IsNot Nothing Then
            liveSyncTimer.Stop()
            liveSyncTimer.Dispose()
            liveSyncTimer = Nothing
        End If
        If inventorySearchDebounceTimer IsNot Nothing Then
            inventorySearchDebounceTimer.Stop()
            inventorySearchDebounceTimer.Dispose()
            inventorySearchDebounceTimer = Nothing
        End If
        If priceManagerSearchDebounceTimer IsNot Nothing Then
            priceManagerSearchDebounceTimer.Stop()
            priceManagerSearchDebounceTimer.Dispose()
            priceManagerSearchDebounceTimer = Nothing
        End If
    End Sub

End Class
