Public Class Form_SecurityLogin

    Dim SQL As New SQLControl

    Public Admin As New Administrator("", "")

    Private Sub Form_SecurityLogin_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load

        txt_Username.PlaceholderText = "USERNAME"
        txt_Password.PlaceholderText = "PASSWORD"

        ' Apollo branding (logo file: Application_Images\company_logo.png)
        Me.Text = Branding.WindowTitle
        Branding.ApplyIcon(Me)
        Branding.ApplyLogo(Guna2PictureBox1)
        Guna2HtmlLabel2.Text = "APOLLO SOLAR VENTURES INC.<br>SECURITY LOGIN"
        Guna2HtmlLabel2.Height = 48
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