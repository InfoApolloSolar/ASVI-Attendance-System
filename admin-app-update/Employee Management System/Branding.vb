Imports System.IO

''' <summary>
''' Company branding in one place. The logo and icon load from files beside the .exe,
''' so they can be replaced later without rebuilding the program:
'''   Application_Images\company_logo.png   (login screen logo, transparent PNG works best)
'''   Application_Images\company_icon.ico   (window and taskbar icon)
''' If a file is missing, the screen keeps its original image.
''' </summary>
Public Module Branding

    Public Const CompanyName As String = "APOLLO SOLAR VENTURES INC."
    Public Const SystemName As String = "EMPLOYEE MANAGEMENT SYSTEM"

    Public ReadOnly Property WindowTitle As String
        Get
            Return CompanyName & "  |  " & SystemName
        End Get
    End Property

    Private Function ImagesFolder() As String
        Return Path.Combine(Application.StartupPath, "Application_Images")
    End Function

    ''' <summary>Loads an image without locking the file, or returns Nothing.</summary>
    Public Function LoadCompanyLogo() As Image
        Dim file As String = Path.Combine(ImagesFolder(), "company_logo.png")
        If Not System.IO.File.Exists(file) Then Return Nothing
        Try
            Using fs As New FileStream(file, FileMode.Open, FileAccess.Read)
                Using img As Image = Image.FromStream(fs)
                    Return New Bitmap(img)
                End Using
            End Using
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Public Sub ApplyLogo(ByVal box As PictureBox)
        Dim logo As Image = LoadCompanyLogo()
        If logo IsNot Nothing Then
            box.Image = logo
            box.SizeMode = PictureBoxSizeMode.Zoom
        End If
    End Sub

    Public Sub ApplyIcon(ByVal frm As Form)
        Dim file As String = Path.Combine(ImagesFolder(), "company_icon.ico")
        If Not System.IO.File.Exists(file) Then Exit Sub
        Try
            frm.Icon = New Icon(file)
        Catch ex As Exception
        End Try
    End Sub

End Module
