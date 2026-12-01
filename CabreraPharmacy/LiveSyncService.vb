Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

<Flags>
Public Enum SyncChangeMask
    None = 0
    Sales = 1
    Inventory = 2
    Catalog = 4
    Wholesale = 8
    Users = 16
    Expenses = 32
    BatchControls = 64
    Reconnected = 128
    All = Sales Or Inventory Or Catalog Or Wholesale Or Users Or Expenses Or BatchControls
End Enum

Public Class SyncSnapshot
    Public Property Success As Boolean
    Public Property ErrorMessage As String = String.Empty
    Public Property CapturedAtUtc As DateTime = DateTime.UtcNow
    Public Property SalesSignature As String = String.Empty
    Public Property InventorySignature As String = String.Empty
    Public Property CatalogSignature As String = String.Empty
    Public Property WholesaleSignature As String = String.Empty
    Public Property UsersSignature As String = String.Empty
    Public Property ExpensesSignature As String = String.Empty
    Public Property BatchControlSignature As String = String.Empty
    Public Property CurrentUserActive As Boolean?
    Public Property CurrentUserRole As String = String.Empty

    Public ReadOnly Property CombinedSignature As String
        Get
            If Not Success Then Return String.Empty
            Return String.Join("||", {
                SalesSignature,
                InventorySignature,
                CatalogSignature,
                WholesaleSignature,
                UsersSignature,
                ExpensesSignature,
                BatchControlSignature
            })
        End Get
    End Property

    Public Function Diff(previous As SyncSnapshot) As SyncChangeMask
        If Not Success Then Return SyncChangeMask.None
        If previous Is Nothing OrElse Not previous.Success Then Return SyncChangeMask.All

        Dim changes As SyncChangeMask = SyncChangeMask.None
        If Not String.Equals(SalesSignature, previous.SalesSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Sales
        End If
        If Not String.Equals(InventorySignature, previous.InventorySignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Inventory
        End If
        If Not String.Equals(CatalogSignature, previous.CatalogSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Catalog
        End If
        If Not String.Equals(WholesaleSignature, previous.WholesaleSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Wholesale
        End If
        If Not String.Equals(UsersSignature, previous.UsersSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Users
        End If
        If Not String.Equals(ExpensesSignature, previous.ExpensesSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.Expenses
        End If
        If Not String.Equals(BatchControlSignature, previous.BatchControlSignature, StringComparison.Ordinal) Then
            changes = changes Or SyncChangeMask.BatchControls
        End If
        Return changes
    End Function
End Class

Public NotInheritable Class LiveSyncService
    Private Shared ReadOnly CapabilityLock As New Object()
    Private Shared capabilitiesProbed As Boolean
    Private Shared hasExpensesTable As Boolean
    Private Shared hasV001Tables As Boolean
    Private Shared hasItemPlacementColumn As Boolean
    Private Shared hasSupplierTable As Boolean
    Private Shared hasCategoryTable As Boolean
    Private Shared hasWholesaleTable As Boolean
    Private Shared silentSyncDepth As Integer

    Public Shared ReadOnly Property SuppressErrorDialogs As Boolean
        Get
            Return System.Threading.Volatile.Read(silentSyncDepth) > 0
        End Get
    End Property

    Public Shared Sub EnterSilentSync()
        System.Threading.Interlocked.Increment(silentSyncDepth)
    End Sub

    Public Shared Sub ExitSilentSync()
        Dim remaining = System.Threading.Interlocked.Decrement(silentSyncDepth)
        If remaining < 0 Then
            System.Threading.Interlocked.Exchange(silentSyncDepth, 0)
        End If
    End Sub

    Private Sub New()
    End Sub

    Public Shared Sub ResetCapabilitiesCache()
        SyncLock CapabilityLock
            capabilitiesProbed = False
            hasExpensesTable = False
            hasV001Tables = False
            hasItemPlacementColumn = False
            hasSupplierTable = False
            hasCategoryTable = False
            hasWholesaleTable = False
        End SyncLock
    End Sub

    Public Shared Function GetConfiguredIntervalMs() As Integer
        Return DatabaseConfig.Current.SyncIntervalMs
    End Function

    Public Shared Function FetchSnapshot(Optional activeUserId As Integer = 0) As SyncSnapshot
        Dim snapshot As New SyncSnapshot With {.CapturedAtUtc = DateTime.UtcNow}

        Try
            Using conn = GetConnection()
                conn.Open()
                EnsureCapabilitiesProbed(conn)

                Dim salesExpr = "CAST((SELECT CONCAT_WS(':', COUNT(*), COALESCE(MAX(sale_id), 0), COALESCE(SUM(total_amount), 0)) FROM pharmacy_sales) AS CHAR)"
                Dim inventoryExpr = "CAST((SELECT CONCAT_WS(':', COUNT(*), COALESCE(MAX(batch_id), 0), COALESCE(SUM(quantity_remaining), 0), COALESCE(SUM(CRC32(CONCAT_WS('|', batch_id, COALESCE(batch_no, ''), COALESCE(DATE_FORMAT(expiry_date, '%Y-%m-%d'), ''), quantity_remaining))), 0)) FROM inventory_batch) AS CHAR)"

                Dim placementExpr = If(hasItemPlacementColumn, "COALESCE(item_placement, '')", "''")
                Dim productExpr = "(SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(CRC32(CONCAT_WS('|', product_ID, category_ID, supplier_ID, COALESCE(brand_name, ''), COALESCE(generic_name, ''), COALESCE(CPR_number, ''), COALESCE(dosage_strength, ''), COALESCE(unit_of_measure, ''), COALESCE(manufacturer_name, ''), " & placementExpr & ", quantity_per_box, reorder_point, retail_price, wholesale_price_per_box, is_active))), 0)) FROM product)"
                Dim supplierExpr = If(hasSupplierTable, "(SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(is_active), 0)) FROM supplier)", "'0:0'")
                Dim categoryExpr = If(hasCategoryTable, "(SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(is_active), 0)) FROM product_category)", "'0:0'")
                Dim catalogExpr = "CAST(CONCAT_WS('/', " & productExpr & ", " & supplierExpr & ", " & categoryExpr & ") AS CHAR)"

                Dim wholesaleExpr = If(hasWholesaleTable,
                    "CAST((SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(CRC32(CONCAT_WS('|', client_id, COALESCE(company_name, ''), COALESCE(fda_lto_no, ''), COALESCE(first_name, ''), COALESCE(last_name, ''), COALESCE(contact_no_1, ''), COALESCE(preferred_payment_method, ''), is_active))), 0)) FROM wholesale_clients) AS CHAR)",
                    "'0:0'")

                Dim usersExpr = "CAST((SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(CRC32(CONCAT_WS('|', user_id, COALESCE(username, ''), COALESCE(full_name, ''), COALESCE(staff_initials, ''), COALESCE(role, ''), is_active))), 0)) FROM users) AS CHAR)"

                Dim expensesExpr = If(hasExpensesTable,
                    "CAST((SELECT CONCAT_WS(':', COUNT(*), COALESCE(MAX(expense_id), 0), COALESCE(SUM(amount), 0)) FROM pharmacy_expenses) AS CHAR)",
                    "'0:0:0'")

                Dim batchControlExpr = If(hasV001Tables,
                    "CAST(CONCAT_WS('/', " &
                    "(SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(CASE WHEN status = 'Active' THEN quantity ELSE 0 END), 0), COALESCE(SUM(CRC32(CONCAT_WS('|', quarantine_id, status, quantity))), 0)) FROM inventory_batch_quarantines), " &
                    "(SELECT CONCAT_WS(':', COUNT(*), COALESCE(SUM(CASE WHEN status = 'Pending' THEN quantity ELSE 0 END), 0), COALESCE(SUM(CRC32(CONCAT_WS('|', action_id, status, quantity))), 0)) FROM inventory_batch_actions)) AS CHAR)",
                    "'0/0'")

                Dim userActiveExpr = If(activeUserId > 0,
                    "(SELECT is_active FROM users WHERE user_id = @activeUserId LIMIT 1)",
                    "NULL")
                Dim userRoleExpr = If(activeUserId > 0,
                    "CAST((SELECT role FROM users WHERE user_id = @activeUserId LIMIT 1) AS CHAR)",
                    "NULL")

                Dim sql = "SELECT " &
                          salesExpr & " AS SalesSig, " &
                          inventoryExpr & " AS InventorySig, " &
                          catalogExpr & " AS CatalogSig, " &
                          wholesaleExpr & " AS WholesaleSig, " &
                          usersExpr & " AS UsersSig, " &
                          expensesExpr & " AS ExpensesSig, " &
                          batchControlExpr & " AS BatchControlSig, " &
                          userActiveExpr & " AS ActiveUserFlag, " &
                          userRoleExpr & " AS ActiveUserRole"

                Using cmd As New MySqlCommand(sql, conn)
                    cmd.CommandTimeout = 8
                    If activeUserId > 0 Then
                        cmd.Parameters.AddWithValue("@activeUserId", activeUserId)
                    End If
                    Using reader = cmd.ExecuteReader()
                        If reader.Read() Then
                            snapshot.SalesSignature = SafeString(reader, "SalesSig")
                            snapshot.InventorySignature = SafeString(reader, "InventorySig")
                            snapshot.CatalogSignature = SafeString(reader, "CatalogSig")
                            snapshot.WholesaleSignature = SafeString(reader, "WholesaleSig")
                            snapshot.UsersSignature = SafeString(reader, "UsersSig")
                            snapshot.ExpensesSignature = SafeString(reader, "ExpensesSig")
                            snapshot.BatchControlSignature = SafeString(reader, "BatchControlSig")

                            Dim activeOrdinal = reader.GetOrdinal("ActiveUserFlag")
                            If Not reader.IsDBNull(activeOrdinal) Then
                                snapshot.CurrentUserActive = Convert.ToBoolean(reader.GetValue(activeOrdinal))
                            End If
                            snapshot.CurrentUserRole = SafeString(reader, "ActiveUserRole")
                            snapshot.Success = True
                        End If
                    End Using
                End Using
            End Using
        Catch ex As Exception
            snapshot.Success = False
            snapshot.ErrorMessage = ex.Message
            ' Re-probe capabilities on next reconnect in case schema or server changed.
            ResetCapabilitiesCache()
        End Try

        Return snapshot
    End Function

    Public Shared Function CreateStatusBadge(hostControl As Control) As Label
        Dim badge As New Label With {
            .Name = "liveSyncStatusBadge",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .Padding = New Padding(8, 3, 8, 3),
            .BackColor = Color.FromArgb(232, 246, 238),
            .ForeColor = Color.FromArgb(20, 108, 64),
            .Text = "● Live Sync",
            .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
            .Cursor = Cursors.Default
        }
        If hostControl IsNot Nothing Then
            hostControl.Controls.Add(badge)
            badge.BringToFront()
        End If
        Return badge
    End Function

    Public Shared Sub UpdateStatusBadge(badge As Label, isConnected As Boolean, Optional detail As String = Nothing)
        If badge Is Nothing OrElse badge.IsDisposed Then Return

        Dim endpoint = DatabaseConfig.Current.Server
        If isConnected Then
            badge.BackColor = Color.FromArgb(232, 246, 238)
            badge.ForeColor = Color.FromArgb(20, 108, 64)
            badge.Text = If(String.IsNullOrWhiteSpace(detail),
                            "● Live Sync (" & endpoint & ")",
                            "● " & detail)
        Else
            badge.BackColor = Color.FromArgb(255, 241, 224)
            badge.ForeColor = Color.FromArgb(170, 74, 0)
            badge.Text = If(String.IsNullOrWhiteSpace(detail),
                            "● Reconnecting (" & endpoint & ")...",
                            "● " & detail)
        End If
    End Sub

    Public Shared Function HasOpenModalDialog(Optional ignoreForm As Form = Nothing) As Boolean
        Dim ignored As New HashSet(Of Form)()
        If ignoreForm IsNot Nothing Then
            ignored.Add(ignoreForm)
            Dim topHost = TryCast(ignoreForm.TopLevelControl, Form)
            If topHost IsNot Nothing Then ignored.Add(topHost)
            Dim ownerCursor = ignoreForm.Owner
            While ownerCursor IsNot Nothing
                ignored.Add(ownerCursor)
                ownerCursor = ownerCursor.Owner
            End While
        End If

        For Each openForm As Form In Application.OpenForms
            If openForm IsNot Nothing AndAlso Not openForm.IsDisposed AndAlso openForm.Visible AndAlso openForm.Modal Then
                If Not ignored.Contains(openForm) Then
                    Return True
                End If
            End If
        Next
        Return False
    End Function

    Public Shared Function ShouldEnforceSessionLogout(snapshot As SyncSnapshot) As Boolean
        If snapshot Is Nothing OrElse Not snapshot.Success OrElse CurrentUserID <= 0 Then Return False
        If snapshot.CurrentUserActive.HasValue AndAlso Not snapshot.CurrentUserActive.Value Then
            Return True
        End If
        Return False
    End Function

    Private Shared Sub EnsureCapabilitiesProbed(conn As MySqlConnection)
        SyncLock CapabilityLock
            If capabilitiesProbed Then Return

            hasExpensesTable = TableExists(conn, "pharmacy_expenses")
            hasItemPlacementColumn = ColumnExists(conn, "product", "item_placement")
            hasSupplierTable = TableExists(conn, "supplier")
            hasCategoryTable = TableExists(conn, "product_category")
            hasWholesaleTable = TableExists(conn, "wholesale_clients")
            Try
                hasV001Tables = BatchControlRepository.IsMigrationApplied(conn, Nothing)
            Catch
                hasV001Tables = False
            End Try

            capabilitiesProbed = True
        End SyncLock
    End Sub

    Private Shared Function SafeString(reader As MySqlDataReader, columnName As String) As String
        Dim ordinal = reader.GetOrdinal(columnName)
        If reader.IsDBNull(ordinal) Then Return String.Empty
        Dim rawValue = reader.GetValue(ordinal)
        If rawValue Is Nothing OrElse rawValue Is DBNull.Value Then Return String.Empty
        Dim bytes = TryCast(rawValue, Byte())
        If bytes IsNot Nothing Then
            Return System.Text.Encoding.UTF8.GetString(bytes)
        End If
        Return Convert.ToString(rawValue, System.Globalization.CultureInfo.InvariantCulture)
    End Function
End Class
