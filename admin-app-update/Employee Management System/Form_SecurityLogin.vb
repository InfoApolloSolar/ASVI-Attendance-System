Public Class Form_SecurityLogin

    Dim SQL As New SQLControl

    Public Admin As New Administrator("", "")

    Private Sub Form_SecurityLogin_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load

        txt_Username.PlaceholderText = "USERNAME"
        txt_Password.PlaceholderText = "PASSWORD"

        ' Apollo branding (logo file: Application_Images\company_logo.png)
        Me.Text = Branding.WindowTitle
        Branding.StartAutoRounding()   ' soft 3 px corners on every screen and popup
        Branding.ApplyIcon(Me)
        Branding.ApplyLogo(Guna2PictureBox1)
        ' Keep a gap between the logo and the company name under it
        Guna2PictureBox1.Location = New Point(12, 62)   ' top lines up with the picture on the right
        Guna2PictureBox1.Size = New Size(231, 96)
        ' Company name + SECURITY LOGIN in a plain label with room for both lines
        ' (the old HTML label was too narrow and cut the top of the text off)
        Guna2HtmlLabel2.Visible = False
        Dim lb As New Label
        lb.AutoSize = False
        lb.BackColor = Color.Transparent
        lb.ForeColor = Color.FromArgb(179, 186, 195)
        lb.Font = New Font("Segoe UI", 11.0!, FontStyle.Regular)
        lb.TextAlign = ContentAlignment.MiddleCenter
        lb.Text = "APOLLO SOLAR VENTURES INC." & vbCrLf & "SECURITY LOGIN"
        lb.Location = New Point(4, 170)
        lb.Size = New Size(247, 54)
        Guna2HtmlLabel2.Parent.Controls.Add(lb)
        lb.BringToFront()
    End Sub

    

    Private Function ValidAccount(ByVal user As String, ByVal pass As String) As Boolean
        Dim retVal As Boolean = False

        SQL.AddParam("@Admin_Username", user)
        SQL.AddParam("@Admin_Password", pass)
        SQL.ExecQuery("CHECK_ACOUNT")

        If SQL.HasException(True) Then Return retVal

        For Each r As DataRow In SQL.DBDT.Rows
            If r("HasRecord").ToString.Equals("1") Then
                retVal = True
            Else
                retVal = False
            End If
        Next

        Return retVal
    End Function

    Private Sub SetUpAccount()
        Admin = New Administrator(txt_Username.Text, txt_Password.Text)
        Form_Main.pbox_EmployeeImage.Image = Admin.EmployeeImage
        Form_Main.lb_Name.Text = Admin.FullName
        Form_Main.lb_EmployeeID.Text = Admin.Employee_ID
    End Sub

    Private Sub Check_Login()
        If ValidAccount(txt_Username.Text, txt_Password.Text) Then
            SetUpAccount()
            txt_Password.Clear()
            Form_Main.Show()
            Me.Hide()
        Else
            txt_Password.Clear()
            txt_Password.Focus()
            MyMessageBoxShow("UNAUTHORIZED LOGIN DETAILS, ACCESS DENIED!", "WARNING")
        End If
    End Sub

    Private Sub btn_SignIn_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_SignIn.Click
        Check_Login()
        
    End Sub

    Private Sub btn_Close_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Close.Click
        Me.Close()
    End Sub

    Private Sub txt_Password_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txt_Password.KeyDown
        If e.KeyCode = Keys.Enter Then
            Check_Login()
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