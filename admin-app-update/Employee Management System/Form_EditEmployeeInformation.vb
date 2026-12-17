Imports System.IO

Public Class Form_EditEmployeeInformation

    Dim Employee As New Employee(Form_Employee.gv_EmployeeTable.SelectedCells(0).Value)
    Dim SQL As New SQLControl

    Private Sub btn_Cancel_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Cancel.Click, btn_Close.Click
        Me.Dispose()
    End Sub

    Private Sub Form_EditEmployeeInformation_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load


        dt_DateHired.Value = Format(Employee.DateHired, "yyyy-MMM-dd").ToString.ToUpper

        LoadOptions(cb_Department, Employee.Department, "RETRIEVE_DEPARTMENT", "Department_Name")
        LoadOptions(cb_Position, Employee.Position, "RETRIEVE_POSITION", "Position")
        cb_Status.SelectedItem = Employee.PositionStatus
        txtRFID.Text = Employee.RFIDcode
        txtEmployeeID.Text = Employee.EmployeeID

        txtFirstName.Text = Employee.FirstName
        txt_NameExtension.Text = Employee.NameExtension
        txtLastname.Text = Employee.LastName
        txtMiddleName.Text = Employee.MiddleName
        cb_Gender.SelectedItem = Employee.Gender
        cb_MaritalStatus.SelectedItem = Employee.MaritalStatus
        dt_Birthdate.Value = Format(Employee.BirthDate, "yyyy-MMM-dd").ToString.ToUpper
        txtBirthPlace.Text = Employee.BirthPlace
        txtHouseNo.Text = Employee.HouseNo
        txtStreetName.Text = Employee.StreetName
        txtBarangay.Text = Employee.Barangay
        txtMunicipality.Text = Employee.Municipality
        txtCityProvince.Text = Employee.CityProviince
        txtContact.Text = Employee.ContactNo
        txtEmail.Text = Employee.EmailAddress

        txtSSS.Text = Employee.SSS
        txtPagibig.Text = Employee.PAGIBIG
        txtPhilhealth.Text = Employee.PHILHEALTH
        txtTin.Text = Employee.TIN

        CompareCHKBOX(chk_SSS, Employee.DeductSSS)
        CompareCHKBOX(chk_PHILHEALTH, Employee.DeductPhilhealth)
        CompareCHKBOX(chk_PAGIBIG, Employee.DeductPAGIBIG)
        CompareCHKBOX(chk_TIN, Employee.DeductTIN)

        txt_PersonToNotifyName.Text = Employee.ContactPerson
        txt_Relationship.Text = Employee.ContactPersonRelationship
        txt_PersonToNotifyContact.Text = Employee.ContactPersonContactNo

        ' No photo saved: keep the default picture so SAVE still works
        Dim pic As Image = Employee.EmployeePicture
        If pic IsNot Nothing Then pbox_EmployeeImage.Image = pic
    End Sub

    Private Sub dt_Birthdate_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles dt_Birthdate.ValueChanged
        txt_BirthDate.Text = "BIRTHDATE: " & Format(dt_Birthdate.Value, "yyyy-MMM-dd").ToString.ToUpper
    End Sub

    Private Sub btn_ShowCalendar_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_ShowCalendar.Click, txt_BirthDate.Click
        dt_Birthdate.Focus()
        SendKeys.Send("{F4}")
    End Sub

    Private Sub dt_DateHired_ValueChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles dt_DateHired.ValueChanged
        txt_DateHired.Text = "DATEHIRED: " & Format(dt_DateHired.Value, "yyyy-MMM-dd").ToString.ToUpper
    End Sub

    Private Sub cb_Position_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles cb_Position.Click
        LoadOptions(cb_Position, Employee.Position, "RETRIEVE_POSITION", "Position")
        RemoveComboBoxPlaceHolder(cb_Position, Employee.Position)
        cb_Position.SelectedItem = Employee.Position
    End Sub

    Private Sub cb_Department_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles cb_Department.Click
        LoadOptions(cb_Department, Employee.Department, "RETRIEVE_DEPARTMENT", "Department_Name")
        RemoveComboBoxPlaceHolder(cb_Department, Employee.Department)
        cb_Department.SelectedItem = Employee.Department
    End Sub

    Private Sub cb_Status_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles cb_Status.Click
        RemoveComboBoxPlaceHolder(cb_Status, "CHOOSE STATUS")
        cb_Status.SelectedItem = Employee.PositionStatus
    End Sub

    Private Sub btn_ShowHiredCalendar_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_ShowHiredCalendar.Click
        dt_DateHired.Focus()
        SendKeys.Send("{F4}")
    End Sub

    Private Sub UpdateEmployeeToDB()

        Dim ms As New MemoryStream
        pbox_EmployeeImage.Image.Save(ms, pbox_EmployeeImage.Image.RawFormat)

        SQL.AddParam("@Employee_ID", txtEmployeeID.Text)
        SQL.AddParam("@Position", cb_Position.Text)
        SQL.AddParam("@Position_Status", cb_Status.Text)
        SQL.AddParam("@Department", cb_Department.Text)
        SQL.AddParam("@Date_Hired", dt_DateHired.Value)
        SQL.AddParam("@Lastname", txtLastname.Text)
        SQL.AddParam("@Firstname", txtFirstName.Text)
        SQL.AddParam("@Middlename", txtMiddleName.Text)
        SQL.AddParam("@NameExtension", txt_NameExtension.Text)
        SQL.AddParam("@Gender", cb_Gender.Text)
        SQL.AddParam("@Marital_Status", cb_MaritalStatus.Text)
        SQL.AddParam("@Birthdate", dt_Birthdate.Value)
        SQL.AddParam("@Birthplace", txtBirthPlace.Text)
        SQL.AddParam("@Contact_No", txtContact.Text)
        SQL.AddParam("@Email_Address", txtEmail.Text)
        SQL.AddParam("@House_No", txtHouseNo.Text)
        SQL.AddParam("@Street_Name", txtStreetName.Text)
        SQL.AddParam("@Barangay", txtBarangay.Text)
        SQL.AddParam("@Municipality", txtMunicipality.Text)
        SQL.AddParam("@City_Province", txtCityProvince.Text)
        SQL.AddParam("@SSS", txtSSS.Text)
        SQL.AddParam("@PHILHEALTH", txtPhilhealth.Text)
        SQL.AddParam("@PAGIBIG", txtPagibig.Text)
        SQL.AddParam("@TIN", txtTin.Text)
        SQL.AddParam("@Employee_Image", ms.ToArray)
        SQL.AddParam("@RFID_Code", txtRFID.Text)
        SQL.AddParam("@Employee_Status", "ACTIVE")
        SQL.AddParam("@Contact_Person", txt_PersonToNotifyName.Text)
        SQL.AddParam("@Contact_Person_Contact", txt_PersonToNotifyContact.Text)
        SQL.AddParam("@Contact_Person_Relationship", txt_Relationship.Text)

        If chk_PHILHEALTH.Checked Then
            SQL.AddParam("@DeducT_PHILHEALTH", "YES")
        Else
            SQL.AddParam("@DeducT_PHILHEALTH", "NO")
        End If

        If chk_SSS.Checked Then
            SQL.AddParam("@Deduct_SSS", "YES")
        Else
            SQL.AddParam("@Deduct_SSS", "NO")
        End If

        If chk_PAGIBIG.Checked Then
            SQL.AddParam("@Deduct_PAGIBIG", "YES")
        Else
            SQL.AddParam("@Deduct_PAGIBIG", "NO")
        End If

        If chk_TIN.Checked Then
            SQL.AddParam("@Deduct_TIN", "YES")
        Else
            SQL.AddParam("@Deduct_TIN", "NO")
        End If

        SQL.ExecQuery("UPDATE_EMPLOYEE_INFORMATION")

        If SQL.HasException(True) Then Exit Sub

        MyMessageBoxShow("EMPLOYEE UPDATE SUCCESSFULLY")
    End Sub

    Private Sub btn_Save_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Save.Click
        If All_ComboBox_Is_Valid() And All_TextBox_Is_Valid() Then
            UpdateEmployeeToDB()
        Else
            MyMessageBoxShow("UPDATE FAILED, PLEASE CHECK ALL INPUT IS VALID THEN TRY AGAIN")
        End If


    End Sub

    Private Function All_ComboBox_Is_Valid() As Boolean
        Dim retVal = False

        If isSelectedValid(cb_Department, "CHOOSE DEPARTMENT") And isSelectedValid(cb_Position, "CHOOSE POSITION") And isSelectedValid(cb_Status, "CHOOSE STATUS") Then
            retVal = True
        Else
            retVal = False
        End If

        Return retVal
    End Function

    Private Function All_TextBox_Is_Valid() As Boolean
        Dim retVal = False

        If Not isEmpty(txtLastname) Or Not isEmpty(txtFirstName) Or Not isEmpty(txtEmployeeID) Or Not isEmpty(txtContact) Or Not isEmpty(txtEmail) Or
            Not isEmpty(txt_PersonToNotifyName) Or Not isEmpty(txt_PersonToNotifyContact) Or Not isEmpty(txt_Relationship) Or Not isEmpty(txtBirthPlace) Then
            retVal = True
        Else
            retVal = False
        End If

        Return retVal
    End Function

    Private Sub btn_Browse_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles btn_Browse.Click
        Dim opf As New OpenFileDialog

        opf.Filter = "Choose Image(*.jpg;*.png;*.gif)|*.jpg;*.png;*.gif"

        If opf.ShowDialog = DialogResult.OK Then

            pbox_EmployeeImage.Image = Image.FromFile(opf.FileName)

        End If
    End Sub
End Class