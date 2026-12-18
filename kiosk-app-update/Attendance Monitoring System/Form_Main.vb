Imports System.IO

Public Class Form_Main

    Implements DPFP.Capture.EventHandler
    Private Capturer As DPFP.Capture.Capture
    Delegate Sub FunctionCall(ByVal param)

    Private Event OnTemplate(ByVal template)

    Private Enroller As DPFP.Processing.Enrollment
    Public Sel_UsrID As String

    Dim RFIDcode As String


    Dim SQL As New SQLControl

    Dim ResetCounter As Integer = 0

    Private Sub btn_Close_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Close.Click
        Me.Close()
    End Sub

    Public Sub OnComplete(ByVal Capture As Object, ByVal ReaderSerialNumber As String, ByVal Sample As DPFP.Sample) Implements DPFP.Capture.EventHandler.OnComplete
        Try

            Process_Verify(Sample)
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Public Sub OnFingerGone(ByVal Capture As Object, ByVal ReaderSerialNumber As String) Implements DPFP.Capture.EventHandler.OnFingerGone

    End Sub

    Public Sub OnFingerTouch(ByVal Capture As Object, ByVal ReaderSerialNumber As String) Implements DPFP.Capture.EventHandler.OnFingerTouch

    End Sub

    Public Sub OnReaderConnect(ByVal Capture As Object, ByVal ReaderSerialNumber As String) Implements DPFP.Capture.EventHandler.OnReaderConnect
        Try
            CheckScannerReport("CONNECTED")
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try

    End Sub

    Public Sub OnReaderDisconnect(ByVal Capture As Object, ByVal ReaderSerialNumber As String) Implements DPFP.Capture.EventHandler.OnReaderDisconnect
        Try
            CheckScannerReport("DISCONNECTED")
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Public Sub OnSampleQuality(ByVal Capture As Object, ByVal ReaderSerialNumber As String, ByVal CaptureFeedback As DPFP.Capture.CaptureFeedback) Implements DPFP.Capture.EventHandler.OnSampleQuality

    End Sub

    Private Sub CheckScannerReport(ByVal status)
        Try
            Invoke(New FunctionCall(AddressOf _CheckScanner), status)

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub _CheckScanner(ByVal status)
        Try
            If status.Equals("CONNECTED") Then
                lb_ScannerStatus.ForeColor = Color.FromArgb(0, 192, 0)
                lb_ScannerStatus.Text = "CONNECTED"
            Else
                lb_ScannerStatus.ForeColor = Color.FromArgb(192, 0, 0)
                lb_ScannerStatus.Text = "DISCONNECTED"
            End If

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    'Template Verify
    Private Sub Process_Verify(ByVal Sample As DPFP.Sample)
        Try

            Dim Features_Verify As DPFP.FeatureSet = Extract_Features(Sample, DPFP.Processing.DataPurpose.Verification)
            Dim Verificator As New DPFP.Verification.Verification
            Dim result As New DPFP.Verification.Verification.Result()

            Dim hasMatch As Boolean = False

            If Not Features_Verify Is Nothing Then
                SQL.AddParam("@RFID_Code", RFIDcode)
                SQL.ExecQuery("RETRIEVE_EMPLOYEEINFO_BY_ID")
                For Each r As DataRow In SQL.DBDT.Rows
                    Dim bytes As Byte() = Nothing
                    bytes = r("Fingerprint_Template")

                    Dim saved_temp As New DPFP.Template
                    saved_temp.DeSerialize(bytes)
                    Verificator.Verify(Features_Verify, saved_temp, result)

                    If result.Verified Then
                        ShowAuthentication("AUTHENTICATION SUCCESS")
                        AddAttendanceDetailsByID(r("Employee_ID").ToString, Format(Date.Now, "yyyy-MM-dd HH:mm:ss"), "REGULAR DAY")
                    Else
                        ShowAuthentication("ACCESS DENIED")
                    End If
                Next
            End If
        Catch ex As Exception
            MsgBox(ex.ToString)
        End Try
    End Sub

    Private Sub ValidateRFIDCode(ByVal rfid As String)
        SQL.AddParam("@RFID_Code", rfid)
        SQL.ExecQuery("RETRIEVE_EMPLOYEEINFO_BY_ID")

        If SQL.HasException(True) Then Exit Sub
        If SQL.DBDT.Rows.Count > 0 Then
            For Each r As DataRow In SQL.DBDT.Rows
                ShowEmployeeInformationByID(r("Employee_ID").ToString)
            Next
            txtRFID.Clear()
        Else
            ShowAuthentication("ACCESS DENIED")
            txtRFID.Clear()
        End If

    End Sub

    Private Sub ShowAuthentication(ByVal status)
        Try
            Invoke(New FunctionCall(AddressOf _ShowAuthentication), status)

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub _ShowAuthentication(ByVal status)
        Try
            StopCapture()
            txtRFID.Enabled = False
            If status.Equals("ACCESS DENIED") Then
                panel_Main.FillColor = Color.FromArgb(139, 31, 29)
                panel_Main.FillColor2 = Color.FromArgb(247, 159, 155)
                My.Computer.Audio.Play(Application.StartupPath & "\Sounds\Error.wav")
            Else
                panel_Main.FillColor = Color.FromArgb(6, 125, 105)
                panel_Main.FillColor2 = Color.FromArgb(80, 213, 184)
                lb_Status.Visible = True
                My.Computer.Audio.Play(Application.StartupPath & "\Sounds\Success.wav")
            End If
            Me.lb_Authentication.Text = status

            ResetCounter = 0
            tmr_ResetBiometrics.Enabled = True
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub ShowEmployeeInformationByID(ByVal id)
        Try
            Invoke(New FunctionCall(AddressOf _ShowEmployeeInformationByID), id)

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub _ShowEmployeeInformationByID(ByVal id)
        Try
            Dim Employee As New Employee(id)

            lb_EmployeeID.Text = Employee.EmployeeID
            lb_FullName.Text = Employee.Name
            pbox_EmployeeImage.Image = Employee.EmployeePicture

            If hasTimeInToday(id) Then
                lb_Status.Text = "TIME OUT : " & Format(Now, "hh : mm tt")
            Else
                lb_Status.Text = "TIME IN : " & Format(Now, "hh : mm tt")
            End If

            lb_EmployeeID.Visible = True
            lb_FullName.Visible = True

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Function Extract_Features(ByVal Sample As DPFP.Sample, ByVal Purpose As DPFP.Processing.DataPurpose) As DPFP.FeatureSet
        Try

            Dim extractor As New DPFP.Processing.FeatureExtraction() 'create feature extractor
            Dim feedback As DPFP.Capture.CaptureFeedback = DPFP.Capture.CaptureFeedback.None
            Dim features As New DPFP.FeatureSet()

            extractor.CreateFeatureSet(Sample, Purpose, feedback, features) 'TODO: return option as result?

            If (feedback = DPFP.Capture.CaptureFeedback.Good) Then
                Return features
            End If

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try

        Return Nothing
    End Function

    Private Sub StartCapture()
        Try

            If (Not Capturer Is Nothing) Then
                Capturer.StartCapture()
            End If

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub StopCapture()
        Try

            If (Not Capturer Is Nothing) Then
                Capturer.StopCapture()
            End If

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub tmr_TimeUpdate_Tick(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles tmr_TimeUpdate.Tick
        UpdateTime()
    End Sub

    Private Sub UpdateTime()
        lb_Date.Text = Format(Now, "dd MMM yyyy").ToString.ToUpper
        lb_Time.Text = Format(Now, "hh : mm : ss tt").ToString
    End Sub

    Private Sub Form_Main_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        AddCompanyLogo()
        UpdateTime()
        Init()
        StartCapture()
    End Sub

    ' Apollo logo and name at the top of the left panel, above SCAN ID (added Dec 2026).
    ' The picture loads from bin\Debug\Application_Images\company_logo.png, so it can be
    ' replaced without rebuilding. If the file is missing, only the name is shown.
    Private Sub AddCompanyLogo()
        Try
            Dim w As Integer = panel_Main.Width
            Dim file As String = System.IO.Path.Combine(Application.StartupPath, "Application_Images\company_logo.png")
            If System.IO.File.Exists(file) Then
                Dim logo As New PictureBox
                Using fs As New System.IO.FileStream(file, System.IO.FileMode.Open, System.IO.FileAccess.Read)
                    Using img As Image = Image.FromStream(fs)
                        logo.Image = New Bitmap(img)
                    End Using
                End Using
                logo.SizeMode = PictureBoxSizeMode.Zoom
                logo.BackColor = Color.Transparent
                logo.Size = New Size(124, 98)
                logo.Location = New Point((w - logo.Width) \ 2, 30)
                panel_Main.Controls.Add(logo)
                logo.BringToFront()
            End If

            Dim name As New Label
            name.Text = "APOLLO SOLAR" & vbCrLf & "VENTURES INC."
            name.Font = New Font("Segoe UI Semibold", 11.0!, FontStyle.Bold)
            name.ForeColor = Color.White
            name.BackColor = Color.Transparent
            name.TextAlign = ContentAlignment.MiddleCenter
            name.AutoSize = False
            name.Size = New Size(w, 46)
            name.Location = New Point(0, 132)
            panel_Main.Controls.Add(name)
            name.BringToFront()

            Dim ico As String = System.IO.Path.Combine(Application.StartupPath, "Application_Images\company_icon.ico")
            If System.IO.File.Exists(ico) Then Me.Icon = New Icon(ico)

            ' SCAN ID moves down under the logo (still well above the fingerprint picture)
            lb_Authentication.Location = New Point(lb_Authentication.Left, 186)
        Catch ex As Exception
            ' never let the logo stop the attendance screen
        End Try
    End Sub

    Public Overridable Sub Init()
        Try

            Capturer = New DPFP.Capture.Capture() 'create a capture operation
            Enroller = New DPFP.Processing.Enrollment()

            If (Not Capturer Is Nothing) Then
                Capturer.EventHandler = Me 'capturing events
            Else
                MsgBox("Can't initiate capture operation")
            End If

        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Private Sub txtRFID_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txtRFID.KeyDown
        If e.KeyCode = Keys.Return Then
            e.SuppressKeyPress = True
            lb_Authentication.Text = "SCAN FINGERPRINT"
            RFIDcode = txtRFID.Text
            ValidateRFIDCode(txtRFID.Text)
            StartCapture()
            ResetCounter = 0
            tmr_ResetBiometrics.Enabled = True
        End If
    End Sub

    Private Sub tmr_ResetBiometrics_Tick(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles tmr_ResetBiometrics.Tick
        ResetCounter = ResetCounter + 1

        If ResetCounter.Equals(3) Then
            panel_Main.FillColor = Color.FromArgb(75, 86, 103)
            panel_Main.FillColor2 = Color.FromArgb(32, 38, 45)

            lb_EmployeeID.Visible = False
            lb_FullName.Visible = False
            lb_Status.Visible = False
            lb_Authentication.Text = "SCAN ID"
            RFIDcode = ""
            pbox_EmployeeImage.Image = Nothing

            tmr_ResetBiometrics.Enabled = False
            ResetCounter = 0
            txtRFID.Enabled = True
            txtRFID.Focus()
        End If
    End Sub

    Private Sub tmr_Connection_Tick(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles tmr_Connection.Tick
        If SQL.HasConnection Then
            lb_ConnectionStatus.Text = "CONNECTED"
            lb_ConnectionStatus.ForeColor = Color.Green
            tmr_Connection.Enabled = False
        Else
            lb_ConnectionStatus.Text = "DISCONNECTED"
            lb_ConnectionStatus.ForeColor = Color.Red
            tmr_Connection.Enabled = True
        End If
    End Sub
End Class
