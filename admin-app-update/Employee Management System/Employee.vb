Imports System.IO

Public Class Employee

    Dim SQL As New SQLControl

    Private iID As String
    Private iName As String
    Private iLName As String
    Private iNameExtension As String
    Private iFName As String
    Private iMName As String
    Private iGender As String
    Private iPosition As String
    Private iPosition_Status As String
    Private iDepartment As String
    Private iDateHired As Date
    Private iMaritalStatus As String
    Private iBirthDate As Date
    Private iBirthPlace As String
    Private iCompleteAddress As String
    Private iHouseNo As String
    Private iStreetName As String
    Private iBarangay As String
    Private iMunicipality As String
    Private iCityProvince As String
    Private iContactNo As String
    Private iEmailAddress As String
    Private iSSS As String
    Private iPHILHEALTH As String
    Private iPAGIBIG As String
    Private iTIN As String
    Private iEmployeePicture() As Byte
    Private iContact_Person As String
    Private iContact_Person_Relationship As String
    Private iContact_Person_ContactNo As String

    Private iDeductSSS As String
    Private iDeductPHILHEALTH As String
    Private iDeducTPAGIBIG As String
    Private iDeductTIN As String

    Private iPositionType As String
    Private iSalary As Double
    Private iSalaryType As String
    Private iTotalRegularHours As Double
    Private iTotalOverTimeHours As Double
    Private iTotalRegularMinutes As Double
    Private iRFIDcode As String


    Public Sub New(Optional ByVal id As String = "")
        SQL.AddParam("@Employee_ID", id)
        SQL.ExecQuery("RETRIEVE_EMPLOYEE_INFORMATION_BY_ID")
        For Each r As DataRow In SQL.DBDT.Rows
            iID = id
            iName = r("Lastname").ToString & " " & r("NameExtension").ToString & ", " & r("Firstname").ToString & " " & r("Middlename")
            iNameExtension = r("NameExtension").ToString
            iLName = r("Lastname").ToString
            iFName = r("FirstName").ToString
            iMName = r("Middlename").ToString
            iPosition = r("Position").ToString
            iPosition_Status = r("Position_Status").ToString
            iDepartment = r("Department").ToString
            iPositionType = r("Salary_Type").ToString
            iGender = r("Gender").ToString
            iDateHired = Format(r("Date_Hired"), "yyyy-MMM-dd")
            iMaritalStatus = r("Marital_Status").ToString
            iBirthDate = Format(r("Birthdate"), "yyyy-MMM-dd")
            iBirthPlace = r("BirthPlace").ToString
            iCompleteAddress = r("House_No").ToString & " " & r("Street_Name").ToString & " " & r("Barangay").ToString & " " & r("Municipality").ToString & " " & r("City_Province").ToString
            iHouseNo = r("House_No").ToString
            iStreetName = r("Street_Name").ToString
            iBarangay = r("Barangay").ToString
            iMunicipality = r("Municipality").ToString
            iCityProvince = r("City_Province").ToString
            iContactNo = r("Contact_No").ToString
            iEmailAddress = r("Email_Address").ToString
            iSSS = r("SSS").ToString
            iPHILHEALTH = r("PHILHEALTH").ToString
            iPAGIBIG = r("PAGIBIG").ToString
            iTIN = r("TIN").ToString
            iDeductSSS = r("Deduct_SSS").ToString
            iDeductPHILHEALTH = r("Deduct_Philhealth").ToString
            iDeducTPAGIBIG = r("Deduct_PAGIBIG").ToString
            iDeductTIN = r("Deduct_TIN").ToString
            iContact_Person = r("Contact_Person").ToString
            iContact_Person_Relationship = r("Contact_Person_Relationship").ToString
            iContact_Person_ContactNo = r("Contact_Person_Contact").ToString
            ' No photo saved = Nothing (was a crash: DBNull to Byte())
            If IsDBNull(r("Employee_Image")) Then iEmployeePicture = Nothing Else iEmployeePicture = CType(r("Employee_Image"), Byte())
            iSalary = Val(r("Salary_Rate").ToString)
            iRFIDcode = r("RFID_Code").ToString
        Next


    End Sub

    Public ReadOnly Property DeductTIN
        Get
            Return iDeductTIN
        End Get
    End Property

    Public ReadOnly Property DeductPAGIBIG
        Get
            Return iDeducTPAGIBIG
        End Get
    End Property

    Public ReadOnly Property DeductPhilhealth
        Get
            Return iDeductPHILHEALTH
        End Get
    End Property

    Public ReadOnly Property DeductSSS
        Get
            Return iDeductSSS
        End Get
    End Property

    Public ReadOnly Property NameExtension
        Get
            Return iNameExtension
        End Get
    End Property

    Public ReadOnly Property ContactPersonRelationship
        Get
            Return iContact_Person_Relationship
        End Get
    End Property

    Public ReadOnly Property ContactPersonContactNo
        Get
            Return iContact_Person_ContactNo
        End Get
    End Property

    Public ReadOnly Property ContactPerson
        Get
            Return iContact_Person
        End Get
    End Property

    Public ReadOnly Property PositionType
        Get
            Return iPositionType
        End Get
    End Property

    Public ReadOnly Property DateHired
        Get
            Return iDateHired
        End Get
    End Property

    Public ReadOnly Property Department
        Get
            Return iDepartment
        End Get
    End Property

    Public ReadOnly Property PositionStatus
        Get
            Return iPosition_Status
        End Get
    End Property

    Public ReadOnly Property RFIDcode
        Get
            Return iRFIDcode
        End Get
    End Property

    Public ReadOnly Property Salary
        Get
            Return iSalary
        End Get
    End Property

    Public ReadOnly Property TotalRegularHours
        Get
            Return iTotalRegularHours
        End Get
    End Property

    Public ReadOnly Property TotalOvertimeHours
        Get
            Return iTotalOverTimeHours
        End Get
    End Property

    Public ReadOnly Property TotalRMinutes
        Get
            Return iTotalRegularMinutes
        End Get
    End Property

    Public ReadOnly Property EmployeeID
        Get
            Return iID
        End Get
    End Property

    Public ReadOnly Property FirstName()
        Get
            Return iFName
        End Get
    End Property

    Public ReadOnly Property LastName()
        Get
            Return iLName
        End Get
    End Property

    Public ReadOnly Property MiddleName()
        Get
            Return iMName
        End Get
    End Property

    Public ReadOnly Property Name()
        Get
            Return iName
        End Get
    End Property

    Public ReadOnly Property Position()
        Get
            Return iPosition
        End Get
    End Property

    Public ReadOnly Property Gender()
        Get
            Return iGender
        End Get
    End Property

    Public ReadOnly Property BirthDate() As Date
        Get
            Return iBirthDate
        End Get
    End Property

    Public ReadOnly Property BirthPlace()
        Get
            Return iBirthPlace
        End Get
    End Property

    Public ReadOnly Property MaritalStatus()
        Get
            Return iMaritalStatus
        End Get
    End Property

    Public ReadOnly Property CompleteAddress()
        Get
            Return iCompleteAddress
        End Get
    End Property

    Public ReadOnly Property HouseNo()
        Get
            Return iHouseNo
        End Get
    End Property

    Public ReadOnly Property StreetName()
        Get
            Return iStreetName
        End Get
    End Property

    Public ReadOnly Property Barangay()
        Get
            Return iBarangay
        End Get
    End Property

    Public ReadOnly Property Municipality()
        Get
            Return iMunicipality
        End Get
    End Property

    Public ReadOnly Property CityProviince()
        Get
            Return iCityProvince
        End Get
    End Property

    Public ReadOnly Property ContactNo()
        Get
            Return iContactNo
        End Get
    End Property

    Public ReadOnly Property EmailAddress()
        Get
            Return iEmailAddress
        End Get
    End Property

    Public ReadOnly Property SSS()
        Get
            Return iSSS
        End Get
    End Property

    Public ReadOnly Property PHILHEALTH()
        Get
            Return iPHILHEALTH
        End Get
    End Property

    Public ReadOnly Property PAGIBIG()
        Get
            Return iPAGIBIG
        End Get
    End Property

    Public ReadOnly Property TIN()
        Get
            Return iTIN
        End Get
    End Property

    Public ReadOnly Property EmployeePicture()
        Get
            If iEmployeePicture Is Nothing OrElse iEmployeePicture.Length = 0 Then Return Nothing
            Try
                Return Image.FromStream(New MemoryStream(iEmployeePicture))
            Catch ex As Exception
                Return Nothing   ' damaged picture: show none instead of crashing
            End Try
        End Get
    End Property

    Public ReadOnly Property RatePerHour() As Double
        Get
            Return iSalary / 8
        End Get
    End Property

    Public ReadOnly Property OverTimeRate() As Double
        Get
            Return iSalary / 8 + ((iSalary / 8) * 0.25)
        End Get
    End Property

    Public ReadOnly Property ComputeTotalPayment(ByVal rph As Double, ByVal totalhours As Double) As Double
        Get
            Return rph * totalhours
        End Get
    End Property

    Public Sub LoadEmployeeWorkHoursFromDB(ByVal gv As DataGridView, ByVal ID As String, ByVal start As String, ByVal enddate As String)
        SQL.AddParam("@ID", ID)
        SQL.AddParam("@Start", start)
        SQL.AddParam("@End", enddate)

        SQL.ExecQuery("RETRIEVE_EMPLOYEE_WORK_HOURS")

        If SQL.HasException(True) Then Exit Sub

        Dim regHours As Double
        Dim otHours As Double

        gv.Rows.Clear()
        For Each r As DataRow In SQL.DBDT.Rows
            regHours = Val(r("Regular_Hours")) + ((Val(r("Regular_Minutes")) / 60) * 100) / 100
            otHours = Val(r("Overtime_Hours")) + ((Val(r("Overtime_Minutes")) / 60) * 100) / 100


            gv.Rows.Add(New String() {Format(r("Time_In_Date"), "MMM-dd-yyyy hh:mm tt").ToUpper,
                                                    Format(r("Time_Out_Date"), "MMM-dd-yyyy hh:mm tt").ToUpper,
                                                    regHours.ToString("N2"),
                                                    otHours.ToString("N2")})
        Next
    End Sub

End Class
