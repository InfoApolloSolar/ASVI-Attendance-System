Public Class Form_Main

    Public currentForm As Form

    'for Dragging the form
    Dim draggable As Boolean
    Dim mouseX As Integer
    Dim mouseY As Integer
    Private Declare Auto Function SetWindowLong Lib "User32.Dll" (ByVal hWnd As IntPtr, ByVal nIndex As Integer, ByVal dwNewLong As Integer) As Integer
    Private Declare Auto Function GetWindowLong Lib "User32.Dll" (ByVal hWnd As System.IntPtr, ByVal nIndex As Integer) As Integer
    Private Const GWL_EXSTYLE = (-20)
    Private Const WS_EX_CLIENTEDGE = &H200

    Dim Signout As Boolean = False

    Private Sub Form_Main_FormClosed(ByVal sender As Object, ByVal e As System.Windows.Forms.FormClosedEventArgs) Handles Me.FormClosed
        If Signout = True Then
            Form_SecurityLogin.Visible = True
        Else
            Application.Exit()
        End If

    End Sub

    Private Sub Form_Main_FormClosing(ByVal sender As Object, ByVal e As System.Windows.Forms.FormClosingEventArgs) Handles Me.FormClosing
        If Not Signout Then
            If Not MyConfirmationMessageBoxShow("ARE YOU SURE YOU WANT TO CLOSE THE SYSTEM?") = "YES" Then
                e.Cancel = True
            End If
        End If
        

    End Sub


    Private Sub Form_Main_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        CheckNotifications(btn_Notification)

        ' Apollo branding on the title bar and taskbar
        Me.Text = Branding.WindowTitle
        Guna2HtmlLabel1.Text = Branding.WindowTitle
        Branding.ApplyIcon(Me)

        Me.StartPosition = FormStartPosition.WindowsDefaultLocation
        Me.Top = Screen.PrimaryScreen.Bounds.Top + ((Screen.PrimaryScreen.Bounds.Height * 0.03) / 2)
        Me.Left = Screen.PrimaryScreen.Bounds.Left + ((Screen.PrimaryScreen.Bounds.Width * 0.15) / 2)
        Me.Height = Screen.PrimaryScreen.Bounds.Height - (Screen.PrimaryScreen.Bounds.Height * 0.07)
        Me.Width = Screen.PrimaryScreen.Bounds.Width - (Screen.PrimaryScreen.Bounds.Width * 0.15)

        If Form_SecurityLogin.Admin.Account_Type.Equals("EXECUTIVE") Then 'Or Form_SecurityLogin.Admin.Account_Type.Equals("IT SPECIALIST") Then
            currentForm = Form_ViewDashboard
            openChildForm(Form_ViewDashboard)
            btn_SystemLog.Visible = True
        Else
            btn_Dashboard.Visible = False
            btn_Employee.Checked = True
            currentForm = Form_Employee
            openChildForm(Form_Employee)
        End If
    End Sub

    Public Sub openChildForm(ByVal childForm As Form)
        childForm.TopLevel = False
        childForm.Dock = DockStyle.Fill
        panel_FormContainer.Controls.Add(childForm)
        panel_FormContainer.Tag = childForm
        childForm.BringToFront()
        childForm.Show()
    End Sub

    Public Sub closeCurrentForm(ByVal curForm As Form)
        curForm.Close()
    End Sub

    Private Sub btn_Employee_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Employee.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_Employee)
        currentForm = Form_Employee
    End Sub

    Private Sub btn_Close_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Close.Click
        Me.Close()
    End Sub

    Private Sub btn_Maximize_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Maximize.Click
        If Me.WindowState = FormWindowState.Maximized Then
            Me.WindowState = FormWindowState.Normal
        Else
            Me.WindowState = FormWindowState.Maximized
        End If

    End Sub

    Private Sub btn_Minimize_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Minimize.Click
        Me.WindowState = FormWindowState.Minimized
    End Sub

    Private Sub btn_Position_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Position.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ManagePosition)
        currentForm = Form_ManagePosition
    End Sub

    Private Sub btn_Holiday_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Holiday.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ManageHoliday)
        currentForm = Form_ManageHoliday
    End Sub

    Private Sub btn_Payroll_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Payroll.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ManagePayroll)
        currentForm = Form_ManagePayroll
    End Sub

    Private Sub btn_Department_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Department.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ManageDepartment)
        currentForm = Form_ManageDepartment
    End Sub

    Private Sub btn_SignOut_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_SignOut.Click
        If MyConfirmationMessageBoxShow("ARE YOU SURE YOU WANT TO SIGNOUT YOUR ACCOUNT?").Equals("YES") Then
            Signout = True
            Me.Close()
        Else
            Signout = False
        End If
    End Sub

    Private Sub btn_Reports_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Reports.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ManageReport)
        currentForm = Form_ManageReport
    End Sub

    Private Sub panel_ControlBox_MouseUp(ByVal sender As System.Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles panel_ControlBox.MouseUp
        draggable = False
    End Sub

    Private Sub panel_ControlBox_MouseMove(ByVal sender As System.Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles panel_ControlBox.MouseMove
        If draggable Then
            Me.Top = Cursor.Position.Y - mouseY
            Me.Left = Cursor.Position.X - mouseX
        End If
    End Sub

    Private Sub panel_ControlBox_MouseDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.MouseEventArgs) Handles panel_ControlBox.MouseDown
        draggable = True
        mouseX = Cursor.Position.X - Me.Left
        mouseY = Cursor.Position.Y - Me.Top
    End Sub

    Private Sub btn_SystemLog_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_SystemLog.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ViewSystemLog)
        currentForm = Form_ViewSystemLog
    End Sub

    Private Sub btn_Dashboard_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Dashboard.Click
        closeCurrentForm(currentForm)
        openChildForm(Form_ViewDashboard)
        currentForm = Form_ViewDashboard
    End Sub

    Private Sub btn_ComposeRequest_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_ComposeRequest.Click
        Form_RegisterOvertimeRequest.ShowDialog()
    End Sub

    Private Sub btn_Inbox_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Inbox.Click, btn_Notification.Click
        Form_ViewRequestInbox.ShowDialog()
    End Sub
End Class
