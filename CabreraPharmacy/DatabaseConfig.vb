Imports System.Diagnostics
Imports System.IO
Imports System.Text.Json
Imports MySql.Data.MySqlClient

Public Class DatabaseSettings
    Public Property Server As String = "localhost"
    Public Property Port As UInteger = 3306UI
    Public Property Database As String = "cabreradb"
    Public Property Username As String = "root"
    Public Property Password As String = String.Empty
    Public Property SslMode As String = "Preferred"
    Public Property SyncIntervalMs As Integer = 2000
    Public Property ConnectionTimeoutSeconds As UInteger = 8UI
    Public Property CommandTimeoutSeconds As UInteger = 30UI
    Public Property DeviceName As String = Environment.MachineName

    Public Function Clone() As DatabaseSettings
        Return New DatabaseSettings With {
            .Server = Me.Server,
            .Port = Me.Port,
            .Database = Me.Database,
            .Username = Me.Username,
            .Password = Me.Password,
            .SslMode = Me.SslMode,
            .SyncIntervalMs = Me.SyncIntervalMs,
            .ConnectionTimeoutSeconds = Me.ConnectionTimeoutSeconds,
            .CommandTimeoutSeconds = Me.CommandTimeoutSeconds,
            .DeviceName = Me.DeviceName
        }
    End Function
End Class

Public Class DatabaseConnectionTestResult
    Public Property Success As Boolean
    Public Property Message As String = String.Empty
    Public Property ServerVersion As String = String.Empty
    Public Property ServerTime As DateTime?
    Public Property SchemaReady As Boolean
    Public Property V001Ready As Boolean
    Public Property LatencyMs As Long
End Class

Public NotInheritable Class DatabaseConfig
    Private Const ConfigFileName As String = "dbconfig.json"
    Private Const MinSyncIntervalMs As Integer = 1000
    Private Const MaxSyncIntervalMs As Integer = 10000
    Private Shared ReadOnly SyncRoot As New Object()
    Private Shared cachedSettings As DatabaseSettings
    Private Shared activeConfigPath As String = String.Empty

    Private Sub New()
    End Sub

    Public Shared ReadOnly Property Current As DatabaseSettings
        Get
            SyncLock SyncRoot
                If cachedSettings Is Nothing Then
                    cachedSettings = LoadInternal()
                End If
                Return cachedSettings.Clone()
            End SyncLock
        End Get
    End Property

    Public Shared ReadOnly Property ActiveConfigFilePath As String
        Get
            SyncLock SyncRoot
                If cachedSettings Is Nothing Then
                    cachedSettings = LoadInternal()
                End If
                Return activeConfigPath
            End SyncLock
        End Get
    End Property

    Public Shared Function Reload() As DatabaseSettings
        SyncLock SyncRoot
            cachedSettings = LoadInternal()
            Return cachedSettings.Clone()
        End SyncLock
    End Function

    Public Shared Function BuildConnectionString(settings As DatabaseSettings) As String
        Dim normalized = Normalize(settings)

        Dim envConnectionString = Environment.GetEnvironmentVariable("CABRERA_DB_CONNECTION_STRING")
        If Not String.IsNullOrWhiteSpace(envConnectionString) AndAlso settings Is Nothing Then
            Return envConnectionString.Trim()
        End If

        Dim parsedSslMode As MySqlSslMode = MySqlSslMode.Preferred
        If Not [Enum].TryParse(normalized.SslMode, True, parsedSslMode) Then
            parsedSslMode = MySqlSslMode.Preferred
        End If

        Dim builder As New MySqlConnectionStringBuilder With {
            .Server = normalized.Server,
            .Port = normalized.Port,
            .Database = normalized.Database,
            .UserID = normalized.Username,
            .Password = normalized.Password,
            .AllowZeroDateTime = True,
            .ConvertZeroDateTime = True,
            .Pooling = True,
            .MinimumPoolSize = 0UI,
            .MaximumPoolSize = 50UI,
            .ConnectionLifeTime = 300UI,
            .ConnectionReset = True,
            .ConnectionTimeout = normalized.ConnectionTimeoutSeconds,
            .DefaultCommandTimeout = normalized.CommandTimeoutSeconds,
            .Keepalive = 30UI,
            .SslMode = parsedSslMode,
            .AllowPublicKeyRetrieval = True,
            .CharacterSet = "utf8mb4"
        }

        Return builder.ConnectionString
    End Function

    Public Shared Function GetDisplayEndpoint(Optional settings As DatabaseSettings = Nothing) As String
        Dim target = If(settings IsNot Nothing, Normalize(settings), Current)
        Dim host = target.Server
        If target.Port <> 3306UI Then
            host &= ":" & target.Port.ToString()
        End If
        Return host & " / " & target.Database
    End Function

    Public Shared Function IsRemoteLanEndpoint(Optional settings As DatabaseSettings = Nothing) As Boolean
        Dim target = If(settings IsNot Nothing, Normalize(settings), Current)
        Dim host = If(target.Server, String.Empty).Trim()
        Return Not String.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) AndAlso
               Not String.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) AndAlso
               Not String.Equals(host, "::1", StringComparison.OrdinalIgnoreCase)
    End Function

    Public Shared Function Save(settings As DatabaseSettings) As String
        Dim normalized = Normalize(settings)
        Dim jsonOptions As New JsonSerializerOptions With {.WriteIndented = True}
        Dim serialized = JsonSerializer.Serialize(normalized, jsonOptions)

        Dim savedPath As String = Nothing
        Dim lastError As Exception = Nothing
        For Each candidatePath In GetWritableConfigPaths()
            Try
                Dim directoryPath = Path.GetDirectoryName(candidatePath)
                If Not String.IsNullOrWhiteSpace(directoryPath) Then
                    Directory.CreateDirectory(directoryPath)
                End If
                File.WriteAllText(candidatePath, serialized)
                savedPath = candidatePath
                Exit For
            Catch ex As Exception
                lastError = ex
            End Try
        Next

        If String.IsNullOrWhiteSpace(savedPath) Then
            Throw New IOException("Unable to save database configuration file.", lastError)
        End If

        SyncLock SyncRoot
            cachedSettings = normalized.Clone()
            activeConfigPath = savedPath
        End SyncLock

        Return savedPath
    End Function

    Public Shared Function TestConnection(settings As DatabaseSettings) As DatabaseConnectionTestResult
        Dim result As New DatabaseConnectionTestResult()
        Dim watch = Stopwatch.StartNew()

        Try
            Dim normalized = Normalize(settings)
            Dim testBuilder As New MySqlConnectionStringBuilder(BuildConnectionString(normalized)) With {
                .Pooling = False,
                .ConnectionTimeout = Math.Min(normalized.ConnectionTimeoutSeconds, 8UI)
            }

            Using connection As New MySqlConnection(testBuilder.ConnectionString)
                connection.Open()
                watch.Stop()

                result.LatencyMs = watch.ElapsedMilliseconds
                result.ServerVersion = connection.ServerVersion

                Using timeCmd As New MySqlCommand("SELECT NOW()", connection)
                    Dim serverNow = timeCmd.ExecuteScalar()
                    If serverNow IsNot Nothing AndAlso Not Convert.IsDBNull(serverNow) Then
                        result.ServerTime = Convert.ToDateTime(serverNow)
                    End If
                End Using

                Const coreTablesQuery = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES " &
                                        "WHERE TABLE_SCHEMA = DATABASE() " &
                                        "AND TABLE_NAME IN ('users', 'product', 'inventory_batch', 'pharmacy_sales', 'pharmacy_sale_items', 'wholesale_clients')"
                Using tablesCmd As New MySqlCommand(coreTablesQuery, connection)
                    result.SchemaReady = Convert.ToInt32(tablesCmd.ExecuteScalar()) >= 6
                End Using

                Try
                    result.V001Ready = BatchControlRepository.IsMigrationApplied(connection, Nothing)
                Catch
                    result.V001Ready = False
                End Try

                result.Success = True
                result.Message = "Connected to MySQL " & result.ServerVersion & " (" & result.LatencyMs.ToString() & " ms)."
            End Using
        Catch ex As Exception
            watch.Stop()
            result.LatencyMs = watch.ElapsedMilliseconds
            result.Success = False
            result.Message = ex.Message
        End Try

        Return result
    End Function

    Private Shared Function LoadInternal() As DatabaseSettings
        Dim settings As New DatabaseSettings()
        activeConfigPath = String.Empty

        For Each candidatePath In GetReadableConfigPaths()
            Try
                If File.Exists(candidatePath) Then
                    Dim rawJson = File.ReadAllText(candidatePath)
                    Dim parsed = JsonSerializer.Deserialize(Of DatabaseSettings)(rawJson)
                    If parsed IsNot Nothing Then
                        settings = parsed
                        activeConfigPath = candidatePath
                        Exit For
                    End If
                End If
            Catch
                ' Ignore malformed file and fall through to next candidate or defaults
            End Try
        Next

        ApplyEnvironmentOverrides(settings)
        Return Normalize(settings)
    End Function

    Private Shared Sub ApplyEnvironmentOverrides(settings As DatabaseSettings)
        Dim envServer = Environment.GetEnvironmentVariable("CABRERA_DB_SERVER")
        If Not String.IsNullOrWhiteSpace(envServer) Then settings.Server = envServer.Trim()

        Dim envPort = Environment.GetEnvironmentVariable("CABRERA_DB_PORT")
        Dim parsedPort As UInteger
        If Not String.IsNullOrWhiteSpace(envPort) AndAlso UInteger.TryParse(envPort.Trim(), parsedPort) AndAlso parsedPort > 0UI Then
            settings.Port = parsedPort
        End If

        Dim envDb = Environment.GetEnvironmentVariable("CABRERA_DB_NAME")
        If Not String.IsNullOrWhiteSpace(envDb) Then settings.Database = envDb.Trim()

        Dim envUser = Environment.GetEnvironmentVariable("CABRERA_DB_USER")
        If Not String.IsNullOrWhiteSpace(envUser) Then settings.Username = envUser.Trim()

        Dim envPass = Environment.GetEnvironmentVariable("CABRERA_DB_PASSWORD")
        If envPass IsNot Nothing Then settings.Password = envPass

        Dim envSync = Environment.GetEnvironmentVariable("CABRERA_SYNC_INTERVAL_MS")
        Dim parsedSync As Integer
        If Not String.IsNullOrWhiteSpace(envSync) AndAlso Integer.TryParse(envSync.Trim(), parsedSync) Then
            settings.SyncIntervalMs = parsedSync
        End If
    End Sub

    Private Shared Function Normalize(settings As DatabaseSettings) As DatabaseSettings
        Dim normalized = If(settings IsNot Nothing, settings.Clone(), New DatabaseSettings())
        normalized.Server = If(String.IsNullOrWhiteSpace(normalized.Server), "localhost", normalized.Server.Trim())
        If normalized.Port = 0UI OrElse normalized.Port > 65535UI Then normalized.Port = 3306UI
        normalized.Database = If(String.IsNullOrWhiteSpace(normalized.Database), "cabreradb", normalized.Database.Trim())
        normalized.Username = If(String.IsNullOrWhiteSpace(normalized.Username), "root", normalized.Username.Trim())
        If normalized.Password Is Nothing Then normalized.Password = String.Empty
        normalized.SslMode = If(String.IsNullOrWhiteSpace(normalized.SslMode), "Preferred", normalized.SslMode.Trim())
        normalized.SyncIntervalMs = Math.Max(MinSyncIntervalMs, Math.Min(MaxSyncIntervalMs, normalized.SyncIntervalMs))
        If normalized.ConnectionTimeoutSeconds < 3UI OrElse normalized.ConnectionTimeoutSeconds > 60UI Then
            normalized.ConnectionTimeoutSeconds = 8UI
        End If
        If normalized.CommandTimeoutSeconds < 5UI OrElse normalized.CommandTimeoutSeconds > 300UI Then
            normalized.CommandTimeoutSeconds = 30UI
        End If
        normalized.DeviceName = If(String.IsNullOrWhiteSpace(normalized.DeviceName), Environment.MachineName, normalized.DeviceName.Trim())
        Return normalized
    End Function

    Private Shared Function GetReadableConfigPaths() As List(Of String)
        Dim paths As New List(Of String)()

        ' 1. LocalAppData (user-level override saved by UI if executable folder isn't writable)
        Dim localAppPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CabreraPharmacy", ConfigFileName)
        ' 2. App directory (portable LAN deployment: drop dbconfig.json beside CabreraPharmacy.exe)
        Dim appDirPath = Path.Combine(AppContext.BaseDirectory, ConfigFileName)
        ' 3. CommonApplicationData (shared across Windows accounts on the same POS PC)
        Dim programDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CabreraPharmacy", ConfigFileName)

        ' Prefer machine/user saved config if present; fall back to portable dbconfig.json beside the .exe.
        paths.Add(localAppPath)
        paths.Add(programDataPath)
        paths.Add(appDirPath)
        Return paths
    End Function

    Private Shared Function GetWritableConfigPaths() As List(Of String)
        Dim paths As New List(Of String)()

        Dim appDirPath = Path.Combine(AppContext.BaseDirectory, ConfigFileName)
        Dim programDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CabreraPharmacy", ConfigFileName)
        Dim localAppPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CabreraPharmacy", ConfigFileName)

        ' If an existing file was loaded, try updating it first so there are no conflicting copies.
        If Not String.IsNullOrWhiteSpace(activeConfigPath) Then
            paths.Add(activeConfigPath)
        End If
        If Not paths.Contains(appDirPath) Then paths.Add(appDirPath)
        If Not paths.Contains(programDataPath) Then paths.Add(programDataPath)
        If Not paths.Contains(localAppPath) Then paths.Add(localAppPath)
        Return paths
    End Function
End Class
