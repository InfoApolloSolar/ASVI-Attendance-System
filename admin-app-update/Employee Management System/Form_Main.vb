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


    ' Profile photo: a perfect circle (the designer box was 116 x 103, so it showed an oval),
    ' and the two icons beside it at their real proportions (they were squeezed into 35 x 30).
    Private Sub FixProfileArea()
        pbox_EmployeeImage.Location = New Point(14, 14)
        pbox_EmployeeImage.Size = New Size(104, 104)
        pbox_EmployeeImage.SizeMode = PictureBoxSizeMode.StretchImage
        If pbox_EmployeeImage.Image IsNot Nothing Then
            pbox_EmployeeImage.Image = CropToSquare(pbox_EmployeeImage.Image)
        End If

        For Each b As Guna.UI2.WinForms.Guna2ImageButton In New Guna.UI2.WinForms.Guna2ImageButton() {btn_ComposeRequest, btn_Inbox}
            b.Size = New Size(34, 34)
            b.ImageSize = New Size(26, 26)
        Next
        btn_ComposeRequest.Location = New Point(144, 26)
        btn_Inbox.Location = New Point(144, 72)
        btn_Notification.Location = New Point(btn_Inbox.Right - 12, btn_Inbox.Top - 6)
        btn_Notification.Size = New Size(20, 20)
        btn_Notification.BringToFront()

        ' Windows display scaling stretches width more than height after this runs,
        ' so keep the photo square whenever its size changes.
        RemoveHandler pbox_EmployeeImage.SizeChanged, AddressOf KeepPhotoRound
        AddHandler pbox_EmployeeImage.SizeChanged, AddressOf KeepPhotoRound
        RemoveHandler pbox_EmployeeImage.LocationChanged, AddressOf KeepPhotoRound
        AddHandler pbox_EmployeeImage.LocationChanged, AddressOf KeepPhotoRound
        RemoveHandler pbox_Border.SizeChanged, AddressOf KeepPhotoRound
        AddHandler pbox_Border.SizeChanged, AddressOf KeepPhotoRound
        KeepPhotoRound(Nothing, EventArgs.Empty)
        AddMenuBanner()
    End Sub

    ' Apollo banner at the bottom of the left menu (below SIGN OUT).
    ' Loads Application_Images\company_banner.png; if the file is missing, nothing shows.
    Private menuBanner As PictureBox
    Private Sub AddMenuBanner()
        Try
            Dim file As String = IO.Path.Combine(Application.StartupPath, "Application_Images\company_banner.png")
            If Not IO.File.Exists(file) OrElse menuBanner IsNot Nothing Then Exit Sub
            menuBanner = New PictureBox
            Using fs As New IO.FileStream(file, IO.FileMode.Open, IO.FileAccess.Read)
                Using img As Image = Image.FromStream(fs)
                    menuBanner.Image = New Bitmap(img)
                End Using
            End Using
            menuBanner.SizeMode = PictureBoxSizeMode.Zoom
            menuBanner.BackColor = Color.Transparent
            panel_Menu.Controls.Add(menuBanner)
            menuBanner.BringToFront()
            AddHandler panel_Menu.SizeChanged, AddressOf PlaceMenuBanner
            PlaceMenuBanner(Nothing, EventArgs.Empty)
        Catch ex As Exception
            ' a missing or broken picture must never stop the program
        End Try
    End Sub

    Private Sub PlaceMenuBanner(ByVal sender As Object, ByVal e As EventArgs)
        If menuBanner Is Nothing OrElse menuBanner.Image Is Nothing Then Exit Sub
        Dim w As Integer = panel_Menu.ClientSize.Width - 20
        Dim h As Integer = CInt(w * menuBanner.Image.Height / menuBanner.Image.Width)
        menuBanner.Size = New Size(w, h)
        menuBanner.Location = New Point(10, panel_Menu.ClientSize.Height - h - 12)
        ' hide it if the window is so short that it would cover the SIGN OUT button
        menuBanner.Visible = menuBanner.Top > btn_SignOut.Bottom + 6
        Using p As New Drawing2D.GraphicsPath
            Dim r As Integer = Branding.CornerRadius * 2
            p.AddArc(0, 0, r, r, 180, 90) : p.AddArc(w - r, 0, r, r, 270, 90)
            p.AddArc(w - r, h - r, r, r, 0, 90) : p.AddArc(0, h - r, r, r, 90, 90)
            p.CloseFigure()
            menuBanner.Region = New Region(p)
        End Using
    End Sub

    Private keepingRound As Boolean = False
    Private Sub KeepPhotoRound(ByVal sender As Object, ByVal e As EventArgs)
        If keepingRound Then Exit Sub
        keepingRound = True
        Dim side As Integer = Math.Min(pbox_EmployeeImage.Width, pbox_EmployeeImage.Height)
        pbox_EmployeeImage.Size = New Size(side, side)
        ' The white ring behind the photo (pbox_Border) must also be a circle, centred on the photo
        Dim ring As Integer = side + 8
        pbox_Border.Size = New Size(ring, ring)
        pbox_Border.Location = New Point(pbox_EmployeeImage.Left - 4, pbox_EmployeeImage.Top - 4)
        pbox_Border.SendToBack()
        keepingRound = False
    End Sub

    Private Sub Form_Main_Shown(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Shown
        KeepPhotoRound(Nothing, EventArgs.Empty)
    End Sub

    ' Cuts the middle square out of a photo so a circle shows the face without stretching it.
    Private Function CropToSquare(ByVal src As Image) As Image
        Dim side As Integer = Math.Min(src.Width, src.Height)
        If src.Width = src.Height Then Return src
        Dim bmp As New Bitmap(side, side)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            g.DrawImage(src, New Rectangle(0, 0, side, side),
                        New Rectangle((src.Width - side) \ 2, (src.Height - side) \ 2, side, side), GraphicsUnit.Pixel)
        End Using
        Return bmp
    End Function

    Private Sub Form_Main_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        CheckNotifications(btn_Notification)

        ' Apollo branding on the title bar and taskbar
        Me.Text = Branding.WindowTitle
        Guna2HtmlLabel1.AutoSize = True   ' the old label was sized for the shorter title
        Guna2HtmlLabel1.Text = Branding.WindowTitle
        Branding.ApplyIcon(Me)
        FixProfileArea()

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
