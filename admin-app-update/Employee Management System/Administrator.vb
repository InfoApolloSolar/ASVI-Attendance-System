Imports System.IO

Public Class Administrator

    Dim SQL As New SQLControl

    Private iEmployee_ID As String
    Private iFullName As String
    Private iPosition As String
    Private iDepartment As String
    Private iEmployee_Image() As Byte
    Private iAccount_Type As String

    Public Sub New(ByVal Username, ByVal Password)

        SQL.AddParam("@Username", Username)
        SQL.AddParam("@Password", Password)
        SQL.ExecQuery("RETRIEVE_ADMIN_ACCOUNT_INFORMATION")

        If SQL.HasException(True) Then Exit Sub

        For Each r As DataRow In SQL.DBDT.Rows
            iEmployee_ID = r("Employee_ID").ToString
            iFullName = r("FullName").ToString
            iPosition = r("Position").ToString
            iDepartment = r("Department").ToString
            ' No photo saved = Nothing (was a crash: DBNull to Byte())
            If IsDBNull(r("Employee_Image")) Then iEmployee_Image = Nothing Else iEmployee_Image = CType(r("Employee_Image"), Byte())
            iAccount_Type = r("Account_Type").ToString
        Next

    End Sub

    Public ReadOnly Property Employee_ID()
        Get
            Return iEmployee_ID
        End Get
    End Property

    Public ReadOnly Property FullName()
        Get
            Return iFullName
        End Get
    End Property

    Public ReadOnly Property Position()
        Get
            Return iPosition
        End Get
    End Property

    Public ReadOnly Property Department()
        Get
            Return iDepartment
        End Get
    End Property

    Public ReadOnly Property EmployeeImage()
        Get
            If iEmployee_Image Is Nothing OrElse iEmployee_Image.Length = 0 Then Return Nothing
            Try
                Return Image.FromStream(New MemoryStream(iEmployee_Image))
            Catch ex As Exception
                Return Nothing   ' damaged picture: show none instead of crashing
            End Try
        End Get
    End Property

    Public ReadOnly Property Account_Type()
        Get
            Return iAccount_Type
        End Get
    End Property

    Public Function isAuthorized() As Boolean
        Dim retVal As Boolean = False
        If iAccount_Type = "EXECUTIVE" Then
            retVal = True
        End If
        Return retVal
    End Function
End Class
